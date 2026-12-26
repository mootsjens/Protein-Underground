# Networking decision record

## Decision

- **Stack:** Netcode for GameObjects (`com.unity.netcode.gameobjects`).
- **Topology:** one player hosts (listen server); no dedicated servers.
- **Prototype connection:** host and join by code through Unity Multiplayer Services.
- **Steam (before the demo):** Steam lobbies and invites through Steamworks, with Steam networking as the transport via a community transport. Gameplay code must not depend on the transport.

## Requirement that decided it

Trusted, casual co-op for up to 4 friends with no competitive or twitch gameplay, built on regular GameObjects, physics and animation. That matches the "trusted co-op or party game, a few players, no responsiveness requirement" case, where Netcode for GameObjects needs the least code and setup. Unity Netcode (formerly Netcode for Entities) adds prediction, rollback and lag compensation, which this game does not need.

If the game later adds competitive play, physics contact between players that must feel instant, or many more players, revisit this decision.

## Rules

1. The host decides everything that matters (money, heat, searches, prices, customer moods). Clients send requests.
2. One writer per value.
3. Sync state, not presentation: sounds, animation, VFX and UI are derived locally.
4. Persistent or late-join data is synced state; one-shot effects are RPCs.
5. Every feature is tested with 2 players using Multiplayer Play Mode before it is considered done.
6. Solo play is a host with no clients, using the same code path.
7. The Multiplayer Services handler starts and stops the `NetworkManager`; nothing else calls `StartHost`. The one exception is
   `SessionService.StartOffline`: when the online services refuse or are too slow there is no session, so no handler owns it.

Exception: player movement is owner-authoritative (trusted co-op); every gameplay value stays host-decided.

## Who writes what (milestones 3 and 4)

| Value | Lives on | Writer | Clients ask with |
|---|---|---|---|
| Game clock (anchor day + server time) | `GameState` (scene) | host | â€” |
| Team dirty cash | `GameState` | host | (spent through purchases) |
| Backpack slots (one per player) | `InventoryContainer` on the player prefab | host | `MoveRpc`, `DiscardRpc` (owner only) |
| Garage fridge slots | `InventoryContainer` (scene) | host | `MoveRpc`, `DiscardRpc` (within reach) |
| Vendor trust and today's purchases | `VendorNpc` (scene) | host | `BuyRpc` (within reach), answered by `PurchaseResultRpc` to the buyer only |

| Orders, phone messages, customer loyalty and referrals | `SalesDirector` (scene) | host | `RespondRpc` (accept, decline, counter), `DealRpc` (answered by `DealResultRpc` to that player only) |
| Customer position and "waiting at the meeting" | `CustomerNpc` (scene, NavMesh on the host) | host | â€” (players interact; the host checks the deal) |

## Who writes what (milestone 5)

| Value | Lives on | Writer | Clients ask with |
|---|---|---|---|
| Personal heat, "being searched" (officer position, line, start time), jailed and release time | `PlayerHeat` on the player prefab | host (through `HeatDirector`) | — |
| District heat, searches in progress, checkpoint checks, fines, arrests, releases | `HeatDirector` (scene) | host | `BailRpc` (within reach of the jail desk), answered by `BailAnswerRpc` to that player only |
| Search results and notices (waved through, deal seen, released, bailed) | `HeatDirector` | host | — (one-shot `SearchResultRpc` / `NoticeRpc` to everyone) |
| Team cover stock and Ministry flag per cover | `DisguiseDirector` (scene) | host | `BuyRpc` (within reach of the crate), `PackRpc` (within reach of the workbench), answered by `AnswerRpc` to that player only |
| Officer position, mode and alert level | `OfficerNpc` (scene, NavMesh on the host) | host | — |
| Teleport to the cell or the jail door | the owner's `FirstPersonController` | owner, when the host asks with `PlayerHeat.TeleportRpc` (movement is owner-authoritative) | — |

Every product counts as contraband. A disguise is part of the stack (`ItemStack.Cover`), so it moves and syncs with it.
The rules (`HeatRules`, `DisguiseRules`, `SearchRules`, `JailRules`) are plain C# with Edit Mode tests.

Phone texts are synced as facts (customer, kind, order id, time, a number); each client writes the words
from the customer data, so dialogue can change without touching the network code.

The rules themselves (`InventoryRules`, `VendorRules`, `Spoilage`, `SalesRules`) are plain C# with Edit Mode tests; the
networked components only gather inputs, run a rule on a copy of the slots and write the result back.

## Who writes what (milestone 6)

| Value | Lives on | Writer | Clients ask with |
|---|---|---|---|
| Game day number, who is in bed | `DayDirector` (scene) | host | `SleepRpc` (in the garage, within reach of the bed), answered by `SleepAnswerRpc` to that player only |
| End-of-day summary | `DayDirector` | host | — (one-shot `SummaryRpc` to everyone; each client writes the words) |
| Curfew report, heat and the chase it starts | `OfficerNpc` → `HeatDirector` | host | — |
| Morning teleport home, release from jail at the end of the night | the owner's `FirstPersonController` | owner, when the host asks with `PlayerHeat.TeleportRpc` | — |
| The save file | `Application.persistentDataPath` on the host's PC | host, at the end of each day | — (clients never save; a joiner's backpack is matched by name) |

The day runs from 07:00 to 02:00 on the shared `GameState` clock; curfew starts at 21:00. The garage and the jail
are safe places. The hours, the safe areas and how often an officer can report the same player live in
`Data/DaySettings.asset`. The day ends at 02:00 (later while a player is chased or searched, up to `ChaseOvertimeHours`), or earlier when every free player is in bed and the host presses the
bed once more. Jailed players don't hold the night up, and they stay in their cell until their timer runs out.

The host keeps a `DayLedger` (cash in and out, deals, missed orders, arrests) and closes it into a `DaySummary`.
`DayRules`, `DayLedger` and `SaveRules` are plain C# with Edit Mode tests. The save is JSON in one slot with a version
number: `FromJson` turns down saves from a newer or unknown version, and the menu then hides **Continue**.

## Who writes what (milestone 7)

| Value | Lives on | Writer | Clients ask with |
|---|---|---|---|
| Active decrees (indices into `RegimeSettings.Decrees`, oldest first), the last decree picked, recent arrests | `RegimeDirector` (scene) | host | — |
| What the team did since the last decree (units sold, covers packed, curfew breaks, deals, arrests) | `RegimeDirector` (host memory and the save) | host | — |
| Minister Thyme's broadcast | `RegimeDirector` | host | — (one-shot `BroadcastRpc` to everyone; each client shows it once no other panel is open) |
| Muscle, Noodle or Toned, training and when the set ends | `PlayerMuscle` (player prefab) | host | `TrainRpc` (within reach of the crate bench; pressing again stops the set), `EatRpc` (F: one unit from your own backpack), answered by `AnswerRpc` to that player only |
| Usable backpack slots (6, or 8 when Toned) | `InventoryContainer` on the player | host | — |
| Decree effects, slogans on the billboards and the Ministry TV, the sun and street lamps | every peer | worked out locally from synced state (active decrees, district heat, the shared clock) | — |

At the end of every third day (`RegimeSettings.DecreeEveryDays`) the host picks a decree by weight: each decree has
a base weight plus a weight per thing the team did that it reacts to (eggs sold for the Hen Registration Act, curfew
breaks for the Early Curfew Order, and so on). The same decree never comes twice in a row and an active one is never
picked again. At most three are in force; enacting a fourth expires the oldest. `RegimeModifiers` combines the active
decrees on every peer, and the host reads it when it decides a price, a daily limit, a search chance, a fine, a pack
fee, the curfew hour or whether the decree officer (Officer Turnip) is on duty. Clients use the same numbers only to
show them.

Muscle rises by training at the crate bench in the garage (a 30-minute set gives 8) and a little by eating your own
eggs or milk, and decays slowly. It turns Toned at 50 and drops back to Noodle below 44. Toned gives two extra backpack
slots, a faster sprint and better deals, but officers grow suspicious faster when they see contraband. A player who
drops back to Noodle keeps whatever is in the extra slots, but picks nothing new up until it is moved out. All the
numbers live in `Data/MuscleSettings.asset`, `Data/Regime/RegimeSettings.asset` and the six `Decree_*.asset` files.
`RegimeRules`, `RegimeModifiers` and `MuscleRules` are plain C# with Edit Mode tests. Save version 2 adds the decrees,
the activity and each player's muscle; version 1 saves still load.

## Installed version

- Unity Editor: 6000.6.12f1
- Netcode for GameObjects (com.unity.netcode.gameobjects): 2.14.0
- Multiplayer Services (com.unity.services.multiplayer): 2.5.1

## How to test co-op

The project must be linked to Unity Cloud (Edit > Project Settings > Services) so the game can sign in and host through Relay. Until it is, games start offline (below) and joining fails.

**On one PC (Multiplayer Play Mode):**

1. Open Window > Multiplayer > Multiplayer Play Mode and make sure the active scenario is `CoopTest` (`Assets/Settings/PlayMode/CoopTest.asset`). It runs the main Editor plus one virtual player; add a second virtual player for 3 players in total.
2. Press Play. Every player starts on the main menu.
3. In the main Editor, type a name and press **New Game** (or **Continue** to load the saved day). The join code appears top right.
4. In the virtual player window, type the code and press **Join**. Both players appear in the garage with different colours and name tags.

**Between two PCs:**

1. Both PCs open the same commit of the project (or run the same build).
2. One player presses **New Game** or **Continue** and sends the join code shown top right.
3. The other player types the code and presses **Join**. Relay connects them across home networks; no port forwarding is needed.

Up to 4 players fit in one game. Esc opens the menu with Resume and Leave Game.

## Quitting, crashing and coming back

The online service keeps a player in the session for about two and a half minutes after their program stops, and refuses to let them
join again meanwhile (`SessionConflict`).

- **Closing the game** (`SessionService.OnWantsToQuit`): the host saves or is asked first (`DayDirector.ServerMayQuit`). Then the window
  stays open for up to 3 seconds until the service knows that we left. Closing it again doesn't wait.
- **After a crash** (`ComeBackAsync`): on `SessionConflict` we look up the sessions that still count us as inside and reconnect to the
  one with this code. The others are left. A host who crashed has no world to return to and reads `HostRules.YouHosted`.
- **On the host** (`PlayerIdentity.TakeName`): the old connection can still be there for 30 seconds. The new one sends its anonymous
  account id along with its name. If somebody with the same account is still in the game (`HostRules.IsOldSelf`), they are disconnected
  first. `DayDirector` keeps their backpack, and the new one gets it with the name, together with their colour.
- Things are still kept **by name**. Two friends with exactly the same name don't kick each other out, but one of them can lose their
  backpack when they leave and come back.

## Playing offline

`SessionService.HostAsync` races the online services against `HostRules.PatienceSeconds` (8). If they refuse or are too slow, it
cancels the attempt and hosts with `UnityTransport` on 127.0.0.1, on a free port, without Relay or a session (`IsOffline`).

- A cancelled attempt never reaches the `NetworkManager`, and the services delete the session if it was made anyway. A sign-in that
  is still going is left alone, and the next attempt waits for the same one.
- If the world had already started over Relay when things broke down, it gets `StartedExtraSeconds` more. After that the network
  stops, the scene loads again and hosts offline there with the same save.
- Players are matched to the save by name, not by online identity, so a save goes back and forth between offline and online.
- Development builds can pretend: `-services fail` (no internet), `-services hang` (no answer), `-patience 2` (seconds to wait).

## Sound, juice and the playtest log (milestone 9)

Nothing new is synced. `GameAudio`, `JuiceController`, `GamepadFocus` and `PlaytestLogger` run on every peer and react to
state and one-shot RPCs that already exist: phone messages, `DealResolved`, `SearchResolved`, `NoticeReceived`, the summary,
the broadcast, team cash, and the local player's search and jail state. Each PC chooses its own sounds, pop-ups and log lines.
Volumes are per PC (PlayerPrefs). The playtest log is `playtest_log.txt` in `Application.persistentDataPath`, next to the save,
on every player's PC. See `docs/AUDIO_CREDITS.md` for the sounds and the mixer.

## Wrapping goods (0.1.3)

Empty wrappers (tofu boxes, oat-milk cartons) are ordinary backpack items, so they sync like any other stack and the team
cover stock is gone (`SaveData.CoverStock` is still read from old saves but ignored). Only a stack whose `ItemStack.Cover` is set
is disguised.

- **Buying:** `DisguiseDirector.BuyRpc` puts a bundle of wrappers into the buyer's backpack (or answers `NoRoom`).
- **Workbench (0.1.4: replaced by physical packing, below).** The 0.1.3 bench packed everything at once, and hold R / Y wrapped
  one stack by hand anywhere. Both are gone.
- **Officers:** on the host, `OfficerNpc` treats a player it can see packing (`DisguiseDirector.IsWrapping`) as suspicious, with
  `WrapSeenSuspicionMultiplier` and `WrapSeenHeatPerSecond`.
- **Searches:** `ProductDefinition.IsContraband` (off for wrappers) feeds a mask into `SearchRules`: wrappers are never
  confiscated and add nothing to the checkpoint chance. A search that finds `LooseWrapperThreshold` or more empty wrappers adds a
  little heat and sends `LawNotice.LooseWrappers` (the officer's line index travels in the notice's `other` field).

## Physical packing (0.1.4)

Packing is a local minigame at the garage workbench; the host only checks and applies the result, one unit at a time.

- **Spots:** the bench has two `PackingBench` spots (A and B, one per end), so two players can pack side by side. The host owns
  `DisguiseDirector.m_SpotOwners` (a `NetworkList<ulong>`, free = `ulong.MaxValue`), and everyone else sees a little cardboard box
  hopping on a spot that someone else holds (local presentation from that list).
- **Start:** pressing E sends `StartPackRpc(spot)`. The host checks the player is in range of the spot, isn't busy or already
  packing, the spot is free, and there is something to pack with a wrapper for it, then answers `PackStarted` (or `SpotTaken`,
  `NeedWrappers`, `NothingToPack`, `TooFar`, `Busy`).
- **The minigame** (`UI.PackingSession`, local only): the player camera is swapped for a packing camera over the spot, the
  cursor is freed through `PanelState`, and greybox props are spawned locally under the spot. Milk: pour, fold, seal, optional
  stamp. Eggs: nest 12 eggs, wipe yolk, tofu slab, cling film, label. Scores come from the pure `PackingRules` with the tuning in
  `Data/Law/PackingSettings.asset`.
- **Each unit:** the client sends `PackUnitRpc(slot, cover, quality, ruined)`. The host runs `PackingRules.Validate`: the player
  is still at the spot, the slot holds fresh, unpacked goods of that cover's product, there's an empty wrapper, and at least
  `CoverDefinition.MinPackSeconds` passed since the last unit (6 s for a dozen eggs, 3 s for a carton). Then
  `PackingRules.Apply` takes one unit and one wrapper and puts the unit back as a packed stack with that quality (packed stacks of
  one cover merge, averaging their quality). A ruined dozen (6 cracked eggs) is thrown away and keeps its wrapper. The blender
  licence fee and the Ministry flag (`FlagPerUse`, now 5 per unit, was 12 per stack) apply per unit.
- **Quality:** `ItemStack.Quality` (1-100, saved; stacks from older saves count as 70). In searches and at the checkpoint,
  `PackingRules.QualityProtection` halves a cover's protection below `HeatSettings.LowPackQuality` (40) and adds
  `HighPackProtectionBonus` (+0.05) from `HighPackQuality` (85).
- **End:** Esc / B sends `EndPackRpc`; the host also ends a job if the player leaves the spot's range, is searched or jailed, or
  disconnects, and answers `PackEnded`. A half-done unit stays unpacked (nothing was sent). On leaving, the client puts the player
  back exactly where they stood (owner-side `FirstPersonController.TeleportTo`, which turns the controller off while it moves
  and teleports the owner-authoritative `NetworkTransform`), unless something moved them more than 2.5 m meanwhile (jail, bed).
- **Practice** is counted locally (`PlayerPrefs` `ProteinUnderground.Practice.<cover id>`): after `PracticeUnits` (10) of one
  kind, the tolerances loosen by `PracticeLoosen`. Later, a hired packer or a packing machine could automate this; not built yet.

## Edda's back table (0.1.5)

Two more packing spots (C and D) on a table by Granny Edda's barn, so goods bought at the farm can be packed before the
checkpoint. They are ordinary entries in `DisguiseDirector.m_PackingSpots` (indexes 2 and 3), so packing there works exactly
like at the garage bench. Edda's crates (`CoverStall` with `m_AtFarm`) send `BuyRpc(cover, atFarm: true)`; the host checks
range against `m_FarmStalls` and charges `CoverDefinition.FarmPrice` per wrapper ($1.50, via `DisguiseRules.BundleCost`).

## Street sales, the phone map and conversations (0.1.6)

**Offers.** Anyone you can offer to implements `IOfferTarget`: `CitizenNpc` (in-scene NetworkObjects under `Sales/Citizens`,
wandering on the host only), `CustomerNpc` when there is no deal at the spot, and `OfficerNpc` on patrol or post. The offer
panel (`OfferPanel`, local UI) calls `SalesDirector.RequestOffer`, which sends `OfferRpc(NetworkObjectReference, product,
quantity, tier)` to the host. The host checks range (4.5 m), whether the player is busy, fresh stock, the per-target cooldown
and whether an officer can see the player, then rolls `StreetSaleRules.Resolve` with the target's hidden `OfferTarget` (likes,
budget, regime loyalty, known customer and loyalty, officer). Only the host knows those values. Results: cash and stock change
through the usual host-owned writers (`AddCash`, `TryTakeFresh`), heat through `HeatDirector.ServerAddHeat`, a report alerts the
nearest **patrolling** officer within `ReportAlertRadius` with a full suspicion bar (so it chases), and an offer to an officer
starts a search. The asker gets `OfferResultRpc(outcome, payment, line, liked)` only, with `RpcTarget.Single`. Tuning and the
lines are in `Data/StreetSaleSettings.asset`; the citizens are in `Data/CitizenRoster.asset`.

**Map.** `PhoneMap` renders the town once per client from above with a URP render request (people hidden, no fog) and copies
it into a `Texture2D`. Pins are `MapPin` components under `Map` in the scene. Friends' markers read player transforms, which
are already synced; officers are never drawn. The waypoint (`Waypoint`) is local only: a beacon in the world and a HUD marker.

**Conversations.** Grouping is presentation: `PhoneThreads.Group` groups the synced texts and Big Ron's local tips by sender
on each client, and read state is local. No new network state.

**The selling fix.** Unanswered orders now lapse after `SalesSettings.ResponseHours` (raised to 3) with one reminder at
`ReminderShare`; customers only check for watchers within `SpookCheckRadius` (12 m) of the spot; a spooked customer comes back
at `SalesRules.SpookedBackAt`, which the host sends in the text so the player knows the deal is still on.

## Edda's kitchen (0.1.7)

Level change only, no new network state. The greybox farmhouse is a hollow shell (`GreyboxBuilder.BuildFarmhouse`: walls,
a doorway in the north wall, floor, ceiling and a lamp), so the baked NavMesh now covers its interior. Packing spots C and D
(`DisguiseDirector.m_PackingSpots` indexes 2 and 3) and Edda's wrapper crates (`m_FarmStalls`) moved inside, so the host's
range checks follow them automatically. Officers' line of sight is a physics linecast, so the walls hide anyone packing in
there. Leaving the packing view restores the position the player had when they started, which is inside the kitchen.

## Street rank, Big Ron's loan, whey and upgrades (0.1.8)

One new in-scene NetworkObject, `ProgressDirector` (under the `Progress` root), owns all of it. Its tuning is
`Data/Progress/ProgressSettings.asset` (ranks, reputation per event, the loan, dust, the lookout) and one
`UpgradeDefinition` asset per upgrade; the rules are pure C# in `ProgressRules` with Edit Mode tests in `ProgressTests`.

| Value | Writer | How clients change it |
|---|---|---|
| `Reputation` (the rank is derived from it) | Host: `ServerOnDeal`, `ServerOnStreetSale`, arrests, paying off the loan | Never directly |
| `LoanOwed`, `LoanDueDay`, `LoanPaidOff`, `LoanMissed` | Host: `RequestPayLoan` and the day-end deadline check | `RequestPayLoan(amount)` at the envelope (range-checked) |
| `Upgrades` (a bitmask over the settings' upgrade list) | Host: `RequestBuyUpgrade` | `RequestBuyUpgrade(index)` at the board (range-checked; rank, loan and cash checked by `ProgressRules.CanBuy`) |
| `PermitUsedDay` | Host: the checkpoint check in `HeatDirector` | Never directly |
| Dust (`NetworkList<DustEntry>`: client id and the game time it wears off) | Host: a powder spill reported with a packed unit, a sink wash, the end of the day | `RequestWash()` at a sink (range-checked) |

- **Deals.** `SalesDirector` tells the director about each completed deal with whether it was late, the worst packing grade
  among the units it took (`ProgressRules.PackedQuality`) and the loyalty change. Street sales and arrests do the same.
- **The day end.** `DayDirector` calls `ServerOnDayEnded` after the ledger closes: it checks Big Ron's deadline (interest,
  a new due day, a guilt-trip text to the crew) and fills the new `DaySummary` fields (reputation start and end, the loan),
  which travel in the existing summary RPC.
- **Texts.** Rank-ups go to everyone as `RankUpRpc` (the banner); Dmitri's introduction, Big Ron's guilt trips and Lookout
  Lenny go to everyone as `CrewTextRpc` and land in the phone as local texts. Answers to a request (paid, too far, no cash)
  go back to the sender only.
- **Effects** are read where they apply, on the host: the fridge's spoil rate (`InventoryContainer`; buying the fridge
  rebases the stacks' spoil times), backpack slots (`PlayerMuscle.ServerApplyBackpackSlots`), the locked packing spot
  (`DisguiseDirector.SpotUnlocked`, and `PackingBench` hides it locally), the permit (`HeatDirector`) and dust
  (`OfficerNpc` multiplies its suspicion by `DustSuspicionMultiplier`, and a dusty player is noticed even with nothing on
  them). `PlayerDust` shows the white coat on every client from the synced list.
- **Whey** is product 4 and the kale smoothie bag is cover 2. `ProgressDirector.IsProductAvailable` keeps whey out of
  orders until the crew is a Hustler; Dmitri's `VendorDefinition.RequiredRank` refuses to sell before that.
- **Saves** are version 3. `SaveData` gains the reputation, loan, upgrades, permit day and whether Dmitri has texted. A
  version 2 save loads with the full $500 owed and at least `MigratedDaysToPay` days to pay (`ProgressRules.MigrateLoan`).

## Hired help: runners (0.1.9)

One new in-scene NetworkObject, `RunnerDirector` (under the `Runners` root), owns the crew's runners. Its tuning is
`Data/Runners/RunnerSettings.asset` (max runners by rank, the offer loyalty, walking, noticing, searches, jail, bail,
skimming and all the runner texts). Each customer's runner traits (speed, stealth, honesty, wage, signing fee, notice and
caught-heat multipliers) live on their `CustomerDefinition`. The rules are pure C# in `RunnerRules` with Edit Mode tests
in `RunnerTests`.

| Value | Writer | How clients change it |
|---|---|---|
| `Runners` (`NetworkList<RunnerState>`: customer, status, order, unpaid days, jail time, auto, what they carry) | Host: the hire, fire, send and bail requests, and the per-runner state machine in `ServerDrive` | `RequestHire`, `RequestFire`, `RequestSend(orderId)`, `RequestCallBack`, `RequestAuto`, `RequestBail` (at the jail desk, range-checked) |
| `Tin` (the wage tin) | Host: `RequestTin` and the morning wages | `RequestTin(amount)` at the tin (range-checked; 0 or less takes it all out) |
| `PackedOnly` | Host | `RequestPackedOnly(bool)` from the CREW tab |
| `Offered` (a bitmask over the roster: who has offered to run) | Host: the once-a-second offer check, hiring and firing | Never directly |

- **Runners are the customers' own NPCs.** `CustomerNpc.Update` hands its `NavMeshAgent` to `RunnerDirector.ServerDrive`
  on the host while the customer is employed; the NPC's transform is already synced, so clients see the runner walk.
  `SalesDirector` skips employed customers when it makes orders and declines their open orders when they're hired.
- **Goods and cash stay on the host.** What a runner carries (`ItemStack[]`) and any skimmed cash live in a host-only
  `Brain`; only the product, quantity and cash are copied into `RunnerState` for the phone. The deal goes through
  `SalesDirector.ServerRunnerDeal`, which uses the same validation and payment rules as a player's deal. The cash reaches
  `GameState` only when the runner drops it at the cash drop (`AddCash`); anything not delivered goes back in the fridge.
- **Officers.** `OfficerNpc.Watch` asks `RunnerDirector.ServerTargets` for runners carrying something and raises its
  suspicion with `RunnerRules.NoticeMultiplier` (raw goods, packed goods or cash, stealth, the runner's own multiplier).
  Runner suspicion uses keys from `RunnerRules.SuspicionKey` (2^40 plus the customer index), far above any client id.
  A chase that reaches a runner calls `ServerStartRunnerSearch`; the outcome (`RunnerRules.Search`: talked out, clean,
  cash taken, caught) is resolved by the host after the search time. Caught runners go to the jail cell for
  `JailHours` and add `CaughtDistrictHeat` times their multiplier to the district heat (`HeatDirector.ServerAddDistrictHeat`).
- **Days.** `DayDirector` calls `ServerOnDayEnding` before the ledger closes (runners on a job put their goods back) and
  `ServerOnNewDay` before the save: wages come out of the tin, unpaid runners stay home, and three unpaid days in a row
  make them quit (back to a customer with less loyalty).
- **Texts and answers.** Runner updates go to everyone as `TextRpc` and land in the phone as local texts from
  "{name} (runner)". Offers are ordinary customer messages (`MessageKind.RunnerOffer`) with a HIRE button. Answers to a
  request (hired, crew full, too far, no cash) go back to the sender only through `Answered`.
- **Saves** are version 4. `SaveData` gains `Runners` (customer, unpaid days, auto, jail time, off duty), `WageTin`,
  `RunnersPackedOnly` and `RunnerOffers`. A version 3 save loads with no runners, an empty tin and packed-only on
  (`RunnerRules.Migrate`). Jobs in progress are not saved: the day end already cleared them.

## The bench shelf (0.1.10)

The garage workbench is now the owner's model (`Art/Models/Workbench`, one copy under `GarageBench`, with packing spots A and B on its top), with its own
shelf underneath: the in-scene NetworkObject `BenchShelf`. Its tuning is `Data/Bench/BenchShelfSettings.asset` (slots,
wrappers per prop, prop jitter). The rules are pure C# in `BenchShelfRules`, plus an optional `wrapperSlots` argument on
`DisguiseRules.CheckWrap`/`NextWrappable` and `PackingRules.Validate`/`Apply`, with Edit Mode tests in `BenchShelfTests`.

| Value | Writer | How clients change it |
|---|---|---|
| The shelf's slots (`InventoryContainer`, kind `Shelf`, 12 slots, `PackagingOnly`) | Host: `MoveRpc` like the fridge, and packing at the garage bench | The storage panel (`RequestMove`, range-checked); anything but empty packaging is refused by the host (`Accepts` → `BenchShelfRules.IsPackaging`) |

- **The garage bench packs from the shelf.** `PackSpot_0` and `PackSpot_1` have `PackingBench.UsesBenchShelf`. For those
  spots `DisguiseDirector.WrapperSlots(spot)` returns the shelf's slots, and the start check, each unit's validation and
  `PackingRules.Apply` count and take the wrapper there instead of in the packer's backpack; the host then applies both
  the backpack and the shelf. With no matching packaging on the shelf the answer is `NeedWrappers`, so the bench can't be
  used. Other spots (Edda's kitchen, spot X) still use the backpack's wrappers. Clients read the same synced slots for
  the prompt and the packing view.
- **Props are presentation only.** `BenchShelfView` (a plain MonoBehaviour on every peer) listens to the container's
  synced slots and shows one placeholder prop per `UnitsPerProp` wrappers (4) at 28 anchors on the shelves, in slot order,
  with the packaging kind deciding the prop. Nothing about the props is synced or saved; the jitter is seeded per anchor
  so every peer sees the same bench.
- **Saves** are version 5. `SaveData` gains `BenchShelf` (the slots). A version 4 save loads with an empty shelf.

## Groceries (0.1.11)

The Green Leaf Co-op (`GrocerySetupBuilder`, root `GreenLeafCoop` on Main Street) sells each cover's `Grocery` product. A
cover's `StoreWrapper` is the packaging that grocery becomes: silken tofu is its own wrapper; oat milk and kale smoothies
must be poured out at a sink first (`CoverDefinition.NeedsPouring`). Tuning is `Data/Grocery/GrocerySettings.asset`; the
five products are in `Data/Grocery` and appended to the catalog (saved slots refer to products by index, so no save
version bump). The rules are pure C# in `GroceryRules` plus an optional `storeWrapperProduct` on `DisguiseRules` and
`PackingRules`, with Edit Mode tests in `GroceryTests`.

| Value | Writer | How clients change it |
|---|---|---|
| Groceries in the backpack | Host: `DisguiseDirector.ServerBuyGrocery` | `GroceryStall.Interact` → `RequestBuyGrocery(cover)` (range-checked against the stall, cash spent on the host) |
| Groceries bought today, per client | Host only (`m_BoughtToday`, not synced or saved) | Past `FreeUnitsPerDay` the host adds heat to the buyer (`HeatDirector.ServerAddHeat`) |
| Poured cartons | Host: `ServerPour` | The garage or kitchen `Sink` → `RequestPour()` (range-checked against `m_Sinks`, one pour per `PourCooldownSeconds`) |
| Store-packaging bonus | Host: `ServerPackUnit` adds `StorePackQualityBonus` when `UsesStorePackaging` held before `Apply` | The packing view shows it from the same synced slots; the answer carries the real quality |

- **Store packaging first.** `PackingRules.Apply` takes the store wrapper before the crate wrapper. The bench shelf
  accepts store wrappers (`BenchShelfRules.IsPackaging`) but refuses unpoured drinks.
- **Scooping the tofu** is presentation plus score: the packing view's `Scrape` step is local, and torn cups lower the
  egg score (`EggPack.TornCups`) the client sends like every other packing score.

## No more crates (0.1.12)

`NoCratesSetupBuilder` removes every `CoverStall` (garage, Edda's kitchen, Dmitri's truck) and empties
`DisguiseDirector.m_Stalls`/`m_FarmStalls`. `GrocerySettings.CratesRetired` makes `WrapperProducts` return -1 for every cover,
so only store packaging counts in `CheckWrap`, `Apply` and the bench shelf, and `ServerBuy` refuses. The crate wrapper
products stay in the catalog so product indices don't move.

- **Saves** are version 6. On load, before anything is applied, the host turns loose crate wrappers in a version 5 or
  older save (fridge, bench shelf, every backpack) into the cover's store packaging, unit for unit
  (`SaveRules.ReplaceProducts`, `DisguiseDirector.CrateToStore`). Packed goods are not touched.
- Decree `PriceMultiplier`s on a cover now scale the co-op's price (`GroceryBundlePrice`).

## Big Ron, the guide (0.1.13)

`RonGuideSetupBuilder` keeps three day-1 clock texts in `BigRonHints.m_Hints` and moves every other tip to
`Data/Progress/GuideSettings.asset`. Rules are pure C# in `GuideRules` with Edit Mode tests in `GuideTests`.

| Value | Writer | How clients change it |
|---|---|---|
| Ron's Plan (`ProgressDirector.m_Plan`, `PlanStep` flags) | Host: on `VendorNpc.ServerBought`, `DisguiseDirector.ServerGroceryBought`, `ServerPacked`, `SalesDirector.ServerDealDone`; paying Ron back is read from `LoanPaidOff` | They don't: it follows what the crew does |
| Which tips a player has had | That player's PC (`PlayerPrefs` `Guide.Sent`), never synced | Ron's tips are local presentation |

- **Tips are local.** `BigRonHints` watches the local backpack, the bench shelf, pending orders, the player's heat, jail
  and the hour, and `GuideRules.NextTip` picks the first useful tip not yet sent. While a Ron text is unread the next one
  waits (`GuideRules.CanSend`, up to `PatienceMinutes`). After the plan is complete only warnings and comments come:
  `RegimeDirector.BroadcastReceived` (decrees), `ProgressDirector.RankReached` and district heat, at most one per
  `CommentGapMinutes`.
- **Saves** are version 7: `SaveData.PlanSteps`. An older save with any reputation has the first four steps done
  (`GuideRules.Migrate`); paying Ron back always follows the loan.

## The cartoon street (0.1.14)

Presentation only; nothing new is synced. `StreetLookSetupBuilder` repaints the roads, merges the painted lines, patches and
kerbs into a few static meshes and rebuilds the street lamps (`DayNightLighting.m_Bulbs` points at the new bulbs).

- **Labels.** `NameTag` hides its text and registers itself. Each player's `PlayerInteractor` shows the label of what its
  crosshair hits (a person's own tag, or the nearest tag over the hit point) above the interaction prompt. Label text is
  still set the same way (a customer's name follows the customer's synced state).
- **Officer alert mark.** `OfficerNpc` builds a primitive "!" at runtime and drives it from the synced `Mode` and `Alert`,
  exactly as the old text was.

## Pouring by hand (0.1.15)

`SinkSession` is local presentation: the tipping, the stream, the splashes and the rinse are drawn only for the pouring
player. When a carton is empty it sends the same `DisguiseDirector.RequestPour` as before; the host checks range, its
cooldown (`GrocerySettings.PourCooldownSeconds`, now 0.8 s) and the backpack, and pours `PourUnitsPerUse` (now 1) unit.
The carton shown is `GroceryRules.NextPour`, the one the host will pour. If the answer arrives before the backpack change,
the view waits for the change before showing the next carton.

## Furniture (0.1.16)

| Value | Writer | How clients change it |
|---|---|---|
| Furniture poses (`FurnitureDirector.m_Poses`, id, x, z, yaw) | Host | `MoveRpc`: the host snaps the pose, checks it (`FurnitureDirector.Check`: reach to where it goes, not in use, inside a `PropertyArea`, clear of its door strips via `FurnitureRules.CheckRoom`, and a physics overlap test) and answers the sender with a `PlaceCheck` |

- Every machine applies the list to the scene's `Furniture` objects; pieces never moved keep their scene pose. The bench's
  packing spots and the bench shelf are children of the bench, so the host's range checks and the packing camera follow it.
- **Move mode** (`FurnitureMover`) is local: the ghost runs the same check every frame for its colour, and the
  host checks again. Holding E on furniture lifts it; a tap still uses it (on release).
- **Saves** are version 8: `SaveData.Furniture`. Older saves have none, so everything stands where the scene puts it.

## Places and the catalogue (0.1.17)

| Value | Writer | How clients change it |
|---|---|---|
| What the crew owns (`ProgressDirector.m_Upgrades`, a bit per catalogue entry) | Host | `BuyUpgradeRpc`, from the SHOP tab or the garage's FOR SALE sign (`PropertyForSale`) |

- Nothing new is synced: every machine works out the rest from the owned bits and the furniture poses. A
  `PropertyArea` with `RequiresUpgrade` counts (for curfew, sleeping and placing furniture) only once that entry is owned;
  its `LockedDoor` (the garage's roller door) is shown until then.
- A `Furniture` with `RequiresUpgrade` is hidden until bought. Bought but with no pose, it is **boxed**: each machine
  builds a `DeliveryBox` at the lock-up door. E on the box starts move mode; the host's placement (`MoveRpc`, same checks)
  adds the pose, which shows the piece and removes the box everywhere. A packing spot on such furniture only works once
  it's put up (`PackingBench.Unlocked`).
- **Saves** are version 9 (`HideoutRules.Migrate`): an older save with progress gets the garage bit and every piece's
  pre-0.1.17 garage pose; one without progress drops its 0.1.16 poses and starts in the lock-up.

## Big Ron's loan (0.1.18)

| Value | Writer | How clients change it |
|---|---|---|
| Loan taken (`ProgressDirector.m_LoanTaken`), owed, due day, crew cash | Host | `TakeLoanRpc` from E on Big Ron (`BigRonNpc`): the host checks range to `m_RonPoint` and that it isn't taken yet, applies `ProgressRules.TakeLoan` (cash in, owed, due day) and texts the crew |

- A new game starts with $0 (`GameSettings.StartingCash`) and nothing owed; `MeetRon` is the first step of Ron's Plan and
  is derived from the synced flag. Ron turning towards the local player is presentation only.
- **Saves** are version 10: `SaveData.LoanTaken`. Older saves count as taken.

## Flexlist listings (0.1.19)

| Value | Writer | How clients change it |
|---|---|---|
| Listed products (`SalesDirector.m_Listed`, a bit per catalog index) | Host | `SetListedRpc` from LIST IT / TAKE DOWN in the phone's Onion Browser app: the host checks the product is one customers want and (for listing) unlocked, flips the bit, answers the sender and marks Ron's Plan step |

- The host only creates orders for listed (and unlocked) products; a customer with nothing listed checks again later.
- **Saves** are version 11: `SaveData.ListedProducts`. Older saves list everything.

## Homemade powder (0.1.23)

| Value | Writer | How clients change it |
|---|---|---|
| Who is blending, motor running, how far the noise carries (`BlendDirector`) | Host | `StartRpc`, `MotorRpc` and `EndRpc` from `BlendSession`: the host checks range, that the blender is put up and free, and that the player isn't busy |
| Milk and tubs in the backpack, the licence fee | Host | `MilkInRpc` (takes 4 fresh milk and the fee, all or nothing) and `FinishRpc` (hands out the tubs; refused sooner than `MinBatchSeconds` after the milk) |
| Brand name, flavour, tubs made | Host | `BrandRpc` from Flexlist: the host cleans the text again and checks the blender is owned |

- The three steps are played and scored on the player's own machine; the score in `FinishRpc` is **trusted** (clamped to
  1-100), like packing quality. Everything it costs and gives is decided by the host.
- `ItemStack.Grade` is the powder's own quality. It moves with the stack, averages when stacks merge, survives packing and
  is saved. `SalesDirector` reads the grade of the tubs a deal will take before taking them, and adds the price change.
- While the motor runs the host adds suspicion to patrolling officers in earshot (a full bar starts a chase) and, after
  curfew, district heat. The shaking jug and the sound are presentation, from the synced motor flag.
- The brand is put on the product (`ProductDefinition.Brand`, not serialized) on every machine, so every text uses it.
- `Furniture.OnlyIn` limits a piece to one property area; the ghost and the host run the same check.
- **Saves** are version 12: `SaveData.PowderBrand`, `PowderFlavour`, `PowderTubsMade` and `StackSave.Grade`.

## Shakes and bars (0.1.24)

| Value | Writer | How clients change it |
|---|---|---|
| Which recipe a batch is | Host | `MilkInRpc(recipe)`: the host takes that recipe's ingredients (all or nothing, the product before its stand-in: whey before homemade powder) and the fee, and remembers the recipe for `FinishRpc` |
| Recipes the crew has made (`m_RecipesMade`, a bit each) | Host | Set by `FinishRpc`; the first batch of each sends Big Ron's text to everyone |
| Kale Krunch flag level | Host | `FinishRpc` for bars: the units come out already in the cover, and `DisguiseDirector.ServerAddFlagUses` counts them like packed units |

- Recipes are by position: powder is 0 (built from the old `BlendSettings` fields), then `BlendSettings.Recipes`. Only append.
- Picking the recipe is local to the player at the blender; nothing is sent until the jug is full.
- Bars are stored as packed stacks (`Cover` = the Kale Krunch cover, `Quality` = the batch score) with their grade, so the
  search and the price work as for any packed stack. The cover has no wrapper product, so the workbench never offers to pack them.
- Every blender product is priced by its grade (`BlendDirector.IsMade`); only powder takes the flavour and the brand.
- **Saves** are version 13: `SaveData.RecipesMade`. Older saves load with the powder bit set if they had made any tubs.

## Your own prices (0.1.26)

| Value | Writer | How clients change it |
|---|---|---|
| Price per product on Flexlist (`m_ListPrices`, by catalog index, 0 = the normal price) | Host | `ListPriceRpc(product, price)`: only products that can be listed, clamped to 1.5 times the most anyone pays |
| An order's price after a counter-offer | Host | `CounterRpc(order, price)`: the host works out the chance itself and rolls; once per order |

- `PriceRules` is pure and used on both sides: clients only use it to describe the chance in words.
- `OrderResponse` lost its +10% and +25% values and `MessageKind` gained `CounterWalkedAway`, so 0.1.25 and 0.1.26 can't play together.
- **Saves** are version 15: `SaveData.ListPrices`.

## Pump Dust (0.1.27)

| Value | Writer | How clients change it |
|---|---|---|
| The dose in a stack (`ItemStack.Dust`: 0 none, 1 a pinch, 2 a scoop) | Host | `MilkInRpc(recipe, dust)`: the host takes the dust with the ingredients and keeps the dose for the batch |
| How hooked a customer is (`CustomerState.Hook`, `CraveAt`, `Craving`) | Host | Never directly: deliveries and time change it |
| The dose an order asks for (`Order.Dust`) | Host | Never |

- `DustRules` is pure. `SalesRules.NextFresh` picks the units of a deal by dose, then by what spoils first; the grade, the packing quality, runners and the deal itself all use the same order.
- Stacks with different doses never merge. Pink powder used as an ingredient makes pink bars.
- Pump Dust is product 14 in the catalog and isn't contraband yet.
- `ItemStack`, `Order` and `CustomerState` each send more fields, so 0.1.26 and 0.1.27 can't play together.
- **Saves** are version 16: `StackSave.Dust`, and `Hook`, `CraveAt` and `Craving` per customer.

## More additives (0.1.28)

- `ItemStack.Extra` (sent to everyone) is the additive in a stack: 0 none, otherwise its position in `BlendSettings.Additives` + 1. Only add additives at the end of that list. Stacks with another additive never merge. Pump Dust keeps its own field, because it has a dose.
- `BlendDirector.Additives.cs` is the host's side. Clients send `PickUpRpc(spot)`; the host checks the distance and room, and answers only that player. (Since 0.1.29 the co-op's additives are bought at the counter, see below.)
- `m_FindReady` is a `NetworkList<int>`: per spot, the first day there's something to take. Spots only show it. The host rolls how many you find.
- `MilkInRpc` also sends the additive. The host takes it with the ingredients and refuses Pump Dust and another additive in one batch. The grade and the extra unit are worked out on the host in `ServerFinish`.
- Price, heat and loyalty effects are averaged over the units a deal takes (`AdditiveRules.Taken`), in player, runner and street deals.
- Save version 17 adds `StackSave.Extra` and `FindReady`. Older saves have no additives, and every spot is full.
- `ItemStack` sends one more field, so 0.1.27 and 0.1.28 can't play together.

## The shop screen (0.1.29)

- `IShop` is a shopkeeper the screen can show: `CoopCounter` (Cashier Fern) and `VendorNpc` (Granny Edda, Dmitri). `ShopScreen` connects it to `ShopView`, which only shows things.
- The client sends one basket: packs per item, in the order of `IShop.Items()`. That order comes from shared data, so it's the same on every machine. The RPCs are `DisguiseDirector.CoopCheckoutRpc` and `VendorNpc.CheckoutRpc`; they replace the buy-one-thing RPCs.
- The host builds its own list with its own prices and stock, and runs `ShopRules.TryCheckout` on it: all of the basket or nothing. The screen runs the same rules on local data for its preview only.
- `CoopBoughtRpc` tells one player how many groceries they bought today, for the "Packaging today" badge.
- Nothing new is saved. The RPCs changed, so 0.1.28 and 0.1.29 can't play together.

## Raids (0.1.30)

- `RaidDirector` belongs to the host. Everyone sees the phase, its end in server time, the place (an index in `FurnitureDirector`'s areas), the rounded case and how often Nigel was paid. The case itself and the next raid day stay on the host.
- `RaidRules` is pure: the case, when a raid may start, the place, the verdict, the fine and the arrest.
- `RaidSquad` (the Minister and his officers) isn't networked. Every machine works out where they walk from the phase and the server time.
- Clients send `HushRpc` (pay Nigel) and `WipeRpc` (the blender). The host checks distance, price and phase. `ReportRpc` tells everyone the verdict, `TextRpc` sends the phone texts.
- During the search `InventoryContainer.MoveRpc` refuses moves in and out of storage in that place (`RaidDirector.Blocks`). Blending can't start while a raid is on its way.
- A loose floorboard is an `InventoryContainer` of kind `Stash` (the last in the enum) with a `HideoutStash`, which syncs how many raids it has come through.
- Save version 18 adds `RaidCase`, `NextRaidDay`, `NigelPaid`, `Stashes` (sorted by object name) and `BlenderDirty`. Older saves start with none of it.
- There are new scene objects and RPCs, so 0.1.29 and 0.1.30 can't play together.

## The Kevin Job (0.1.31)

- Nothing new is synced or saved. The story runs while Ron's Plan (already synced) has no sale and the player hasn't chosen "I know the drill" (`StoryMission.Skipped`, in PlayerPrefs).
- Each machine decides Ron's briefings, calls and the Ministry text locally from the plan, like his other tips.
- The host's own choice decides the host-side parts: `SalesDirector` lets Kevin text first, and `HeatDirector` goes easy on searches. A guest who skipped the story still gets those if the host didn't.
- No RPCs changed, so 0.1.30 and 0.1.31 can play together, but the host's version decides how the first day plays.

## Story chapters (0.1.32)

- Nothing new is synced or saved. Each machine works out the chapter from synced state: the loan, the rank, upgrades, the blender's brand and the runner count.
- Ron's chapter texts and Minister Thyme's broadcasts (`BroadcastController.ShowSpecial`) are local, like Ron's tips. A player who first sees the chapters in a loaded game gets no fanfare for chapters already done.
- New ranks and `MaxRunnersByRank` are data only. Host and guests should run the same build so their rank names agree.

## Street events (0.1.33)

- `RegimeDirector` syncs today's event as an index into `RegimeSettings.StreetEvents` (-1: none). Every peer adds it to `RegimeModifiers` as one more decree (`StreetEvent.AsDecree`).
- The host picks it each morning in `DayDirector.ServerUpdateDemand`, from the same saved seed as the trend, so nothing new is saved and a load gets the same event. `EventTextRpc` sends the morning text.
- A new `NetworkVariable` was added, so 0.1.32 and 0.1.33 can't play together.
- Clerk Parsnip: clients send `RepealRpc` (a decree index); the host checks rank, cash and `m_RepealUsed` (synced, not saved, reset by the next decree) with `RegimeRules.CheckRepeal`. `RepealAnswerRpc` answers the sender and `RepealedRpc` texts everyone.

## Peptides

| What | Who writes it | Client requests |
| --- | --- | --- |
| Vials on an order and what they pay (`Order.Peptides`, `Order.PeptidePrice`) | Host, when the order is made | Never |
| Vials offered on the street | | `OfferRpc(..., peptides)`: the host checks the backpack, the rank and that the product they ride on is protein |

- `PeptideRules` is pure. Peptides are an add-on (`ProductDefinition.SoldWithProtein`): never the product of an order, never offered alone.
- `SalesRules.ValidateDeal` and `TryCompleteDeal` need the vials as well as the protein, all or nothing; `RunnerRules.TryTakeForOrder(fridge, order, ...)` does the same for runners.
- Peptides are the last product in the catalog. Orders aren't saved (special orders never carry peptides), so the save version doesn't change.
- Dmitri's offer has its own `RequiredRank` (Supplier); `ShopItem.Left` is 0 below it on every machine.

## Regulars' stories (0.1.34)

- `CustomerState` has a new synced field, `Arc` (beats told), saved as `CustomerSave.Arc`. Older saves load with 0.
- The host sends each beat as a normal phone message of kind `ArcBeat` (Value: the beat). Every peer writes the text from the customer's data, like other messages. The gift (cash, reputation or cooler district heat) is applied on the host.
- `CustomerState` serialises one more field, so 0.1.33 and 0.1.34 can't play together.

## Stories that grow, and crew posters

| What | Who writes it | Client requests |
| --- | --- | --- |
| Size texts sent per customer (`CustomerState.Size`) | Host, from the growth tick and loyalty changes | Never |
| Crew posters up (`RegimeDirector` `m_CrewPosters`, a bit per billboard) | Host | `PasteRpc(billboard)`: the host checks reach, cash and that it isn't ours yet |
| When the painters come for each poster | Host only, saved | Never |

- Story beats need loyalty (`ArcThresholds`) and muscle from your product (`ArcMuscle`); `ServerCheckStory` runs on every loyalty change and growth tick.
- Billboards are numbered by `PropagandaDisplay.Billboards`: every `Billboard_...` display, sorted by position, so all machines agree without scene ids. The Ministry TV is not one.
- Saves are version 19: `CustomerSave.Size`, `CrewPosters` and `PosterPaintAt`. A poster with no saved paint time is treated as painted over.

## Handing goods over

| What | Who writes it | Client requests |
| --- | --- | --- |
| Who is mid-handover (`SalesDirector` host dictionary, with a real-time timeout) | Host | `HandoverRpc(true/false)` when the screen opens or is cancelled; `DealRpc` and `OfferRpc` end it |
| Officers who saw a handover or a deal (`OfficerNpc.m_Witnessed`) | Host only | Never |

- The screen (`UI/HandoverView`, built in code inside the offer panel's document) only counts what has been dragged (`HandoverRules`). Nothing leaves the bag until the host settles the sale with the same `DealRpc`/`OfferRpc` as before, and the host still picks the stacks.
- An officer who reaches a witnessed player starts a `SearchKind.Witnessed` search. Any contraband in the bag, packed or not, means a fine and jail (`SearchRules.ContrabandUnits`).

## Steroids

| What | Who writes it | Client requests |
| --- | --- | --- |
| How far the crew is into the story (`ProgressDirector.m_SteroidStep`: none, read the book, asked Ron) | Host | `ReadBookRpc` at the book, `AskRonRpc` at Big Ron |
| The lab table (an upgrade like any other, `UpgradeEffect.Lab`, `SoldElsewhere`) | Host, in `m_Upgrades` | `ChemistCheckoutRpc(basket)` at the Professor |
| A batch at the lab (takes whey and syringes, adds doses and heat) | Host | `CookRpc` at the placed lab table |

- The book, the Professor and the lab table are built at runtime on every machine (`SteroidWorld`, from `ProgressDirector.Awake`), at positions in `ProgressSettings`. None of them is a network object. The lab is furniture id 20, so its pose is synced and saved by `FurnitureDirector` as usual.
- `SteroidRules` is pure. The book needs the loan paid, the garage, blender and brand, and Supplier rank with Maple Heights open. The Professor only deals once Ron has sent you. The lab is left out of the Bolt & Brick catalogue (`ProgressRules.CanBuy` answers Unknown for it).
- Steroids and syringes are the last two products in the catalog, and the lab table is the last upgrade. Saves are version 20, with `SteroidStep`. Older saves start at the beginning of the story.
- **Past the max:** `ProductDefinition.BreaksMuscleCap` (steroids). Buyers can grow up to `BuyerGrowth.Limit` (150) on such doses, while other doses stop at `Max` (100). Players can reach `MaxMuscle + JuicedExtraMuscle` (`MuscleRules.Gain(..., breaksCap)`), and the part above the max decays `JuicedDecayMultiplier` times faster. Both are the same synced values as before (`m_Growth`, `PlayerMuscle.m_Muscle`), so nothing new is sent over the network. Every machine works out `Overgrowth` (0 to 1) and passes it to `CharacterModel.SetOvergrowth`. The frame and clothing grow with this value. Exposed arms gain sculpted muscle and vein relief on the same skinned mesh as the flex pose. The original mesh returns at the natural cap.
- **Hidden anger:** `ProductDefinition.AngerPerUnit` (steroids 30) fills a 0 to 100 meter that drains `MuscleSettings.AngerFadePerHour` (1) per game hour (`AngerRules`). It's stored as a value at a moment, so it costs no per-frame writes. For buyers that's `BuyerGrowth.Anger`/`AngerSince` (synced in `m_Growth`, saved with it). For players it's `PlayerMuscle.m_Anger`/`m_AngerSince` (synced, and saved as `PlayerSave.Anger`). Read it with `SalesDirector.AngerAt(buyer, now)` / `AngerLevelAt` and `PlayerMuscle.Anger` / `AngerLevel`. The host fires `SalesDirector.ServerBuyerAngerChanged` and `PlayerMuscle.ServerAngerChanged` when someone moves between Calm, Grumpy (25), Angry (50) and Raging (75). Nothing listens yet.
- **Rage:** the host rolls `RageRules.OutburstChance` for Angry and Raging customers on the growth tick (`SalesDirector.Rage`). `CustomerNpc.m_Raging` is synced (`IsRaging`, for visuals), and the host walks them to the target. Officers get `OfficerMode.Brawl` through `ServerRespondToBrawl`. A chased player keeps 0.5 suspicion. Reaching the customer calls `ServerCaughtRaging` → `SalesDirector.ServerRageEnded` (vents anger, and questions them if caught). `SalesDirector.ServerRageStarted` is there for effects. `MessageKind.Rage` sends the text. Tuning is on Sales Settings → Rage.
- **Where anger comes from:** `ProductDefinition.AngerPerUnit` (steroids 30, peptides 8), `BlendAdditive.AngerPerUnit` (Ancient Creatine 8, Beetroot 4; averaged into `AdditiveEffect.Anger`) and `SalesSettings.AngerPerDustDose` (5 per Pump Dust step). Deals pass `RageRules.FromGoods` to `ServerFeedBuyer`, and eating uses the stack's `Extra` and `Dust`.
- **Player anger effects** (`PlayerMuscle.Rage`, rules in `AngerRules`, tuning in Muscle Settings → What anger does to a player). The thresholds are checked from the synced anger on both sides. The client refuses early with a toast (`LocalDelicateBlock`, `LocalDealBlock`), and the host refuses again (`ServerBlocksDelicate` in packing, blending, pouring and cooking; `ServerBlocksDeal` in `ServerDeal` → `DealResult.TooAngry` and `ServerOffer`). Losing control is `m_OutOfControlUntil` in server time (synced). `HeatDirector.ServerStartSearch` turns a search of an out-of-control player into `OfficerNpc.ServerKnockDown` (new `OfficerMode.Down`). Officers multiply suspicion by `AngerSuspicionMultiplier` and notice shaking players empty-handed. The camera shake is `FirstPersonController.ShakeDegrees`, a stand-in for the real visuals; `PlayerMuscle.IsShaking`/`IsOutOfControl` are the hooks.

## Dealers (save version 29)

- A dealer is an entry in `RunnerDirector`'s `Runners` list with `Bag` > 0. `Clients` is a bit per roster index and `CarryCash` the crew's money they hold. Walking, searches, jail and bail are the runners' code; `RunnerDirector.Dealers.cs` has the rest and `DealerRules` the pure rules.
- Clients send `DealerRpc`, `AssignRpc` and `CollectRpc`. The host checks the offer, the free place, the cap of eight and (for the cash) the distance to the dealer.
- The bag is an in-scene `InventoryContainer` of kind `Dealer`. Every machine moves it to its dealer each frame, so the ordinary move request and its range check work. It is closed while an officer has hold of the dealer, and raids don't treat it as furniture.
- Sales are ordinary orders, created already accepted by `SalesDirector.ServerDealerOrder` and claimed by the dealer at once. `RunnerDirector.IsDealerOrder` keeps them out of the phone's lists, the crew's order limit and the saved orders.
- `MaxDealers` can go up: run **Protein Underground > Set Up Dealers** again to add a bag for each.
- Saves: `RunnerSave` gains `Dealer`, `Clients`, `Cash` and `Stock`, and `SaveData` gains `DealerOffers`. Older saves have none. `RunnerState` sends more fields, so everyone needs the same build.

## Snitching on friends (save version 31)

| What | Who writes it | Client requests |
| --- | --- | --- |
| Whether it's allowed (`SalesDirector.m_FriendsCanSnitch`) | Host, from the pause menu | Never |
| Tips about crew members (`SnitchTip.Author`, host list; clients only see the number of tips in a box) | Host | `ReportFriendRpc(box, target)`, answered to the sender only; needs a fresh photo |
| Each player's last tip and until when they're watched (`CrewSnitchRecord`, by name) | Host only | Never |

- The warning (`FriendTipWarningRpc`) and the ending (`AboutYouEndedRpc`) never carry the author. The author's name leaves the host only in `FoundNoteRpc`, sent to the named player when they smash the box themselves.
- The time runs from the warning. While the named player is away or jailed the tip waits (`FriendTipStep.Hold`), and they are warned again. `Warned` isn't saved, so a load warns again too.
- Heat changes for both only when the tip is collected. `ServerSettleFriendTips` collects open ones as the day ends.
- `DaySummary` has a new field (`ModelCitizens`) and `SalesDirector` a new synced value, so everyone needs the same build.

## Photos as evidence (save version 33)

| What | Who writes it | Client requests |
| --- | --- | --- |
| Who an NPC's phone points at (`m_FilmTarget` on citizens and customers, `WardenState.Filming`; network object id + 1, 0 for nobody) | Host | Never |
| What the photo in a tip shows and the picture (`SnitchTip.Act`, `By`, `Picture`) | Host only | Never |
| Photos on players' phones (`CrewPhoto`, by name) | Host only | `PhotoRpc(subject, jpeg)`, `MyPhotosRpc()`, both answered to the sender only |

- `SalesDirector.ServerActOf` is the one rule for what counts as illegal. NPCs, wardens and players all go through it. A sale, a smashed box, a poster and a cooked batch are over at once, so `ServerMarkAct` keeps them photographable for `RedHandedSeconds`.
- `CitizenProfile.AlwaysSnitches` (roster data, never synced or saved) marks the true believers. `ServerBelieversNotice` has no dice and doesn't need a decree, and `StopTipRpc` refuses to stop them.
- `SnitchShot` holds the aiming for every NPC. The act and the line of sight have to last until the picture is taken.
- The host renders NPCs' pictures itself (`PhotoCamera`). A player's own machine renders theirs and sends the JPEG (256 x 192, usually under 15 KB, 48 KB at most). The host never trusts the picture: it checks range, direction, line of sight and the act before it keeps one.
- Pictures aren't synced. They go to one player at a time: their own photos when they open Form 7B, what falls out of a box they smash, and the photo of them that the Ministry acted on.
- `WardenState` and the NPCs have new synced fields, so everyone needs the same build.

## Nests (save version 34)

| What | Who writes it | Client requests |
| --- | --- | --- |
| The first day each nest has eggs again (`NestDirector.m_ReadyDay`) | Host | `TakeRpc(nest)`, answered to the sender only |

- The eggs go straight into the sender's backpack, all or nothing. Taking the ducks' eggs also calls `ServerMarkAct`, so it can be photographed like a sale.
- `TakenRpc` goes to everyone and only makes the birds panic.
- Birds, ripples and splashes are local. Every PC moves its own birds, so no rule may depend on where one is.
- Wading speed is part of owner-authoritative movement (`WillowPond.Pace`). Officers use the same rule on the host.
- `NestDirector` is a new NetworkBehaviour in the scene, so everyone needs the same build.

## The Evidence Room (save version 35)

| What | Who writes it | Client requests |
| --- | --- | --- |
| Whether the job is on, open doors and empty crates left (`HeistDirector`) | Host | `DoorRpc`, `VentRpc`, `EmptyCrateRpc` |
| The shelves (`m_Lots`) | Host | `GrabRpc(spot)`: the host decides how much goes in the crate |
| The crates (`m_Crates`): who holds each, or where it stands, its weight and units | Host | `PickUpRpc`, `PutDownRpc`, `UnpackRpc` |

- Only the host knows what's in a crate. A refused request is answered to the sender only.
- Crates aren't network objects. Every PC draws them from the list, in the holder's arms or on the ground.
- Walking speed with a crate is part of owner-authoritative movement (`HeistDirector.PaceOf`), like wading. How much fits is decided by the host (`HeistRules`).
- The room, its colliders and its doors are generated on every PC (`EvidenceRoom`). A closed door carves the navmesh, so officers can only follow you in once it's open.
- `DayDirector.IsSafe` doesn't protect anyone in the Detention Wing after curfew while the job is on.
- Officer Radish, the night guard, is only on duty then. `OfficerNpc.ServerInvestigate` sends patrolling officers to a noise.
- `HeistDirector` and Officer Radish are new in the scene, so everyone needs the same build.

## The delivery at the ration depot (save version 40)

| What | Who writes it | Client requests |
| --- | --- | --- |
| Whether a delivery is planned, announced or in, whether the shutter is down, and how deep the clerk sleeps (`HeistDirector`) | Host | `ShutterRpc` |
| The crates: in the same `m_Crates` as other crates, with `FromDepot` | Host | As in the Evidence Room |

- The shutter comes down every night at curfew, not before 19:30, and only when no citizen, customer or officer is inside. Customers who hang around there walk out (`HeistDirector.ShutsOut`). A closed shutter carves the navmesh. Each PC animates its own.
- The host measures how fast players move inside, from their synced positions. Running and groaning are the only noises that count (`DepotRules.Hear`).
- The clerk is part of the scene on every PC. Only his sleep is synced; snores are local and no rule depends on them.

## Routines and street chatter

| What | Who writes it | Client requests |
| --- | --- | --- |
| What a citizen is doing (`m_Break`: a partner, a coffee, a seat; `m_Groceries`: carrying the shopping) | Host | Never |
| What somebody says (`SalesDirector.SayRpc`, one line of text) | Host, to everyone | Never |

- `CitizenRoutine` is pure and works from the shared clock. Only the host acts on it, so nothing about it is synced or saved.
- `m_Break` holds the seat as `Bench - seat`. The seats come from `Seating.All`, which has the same order on every PC.
- Lines are sent only while a player is within earshot. Somebody who joins halfway through a talk sees the next line. No rule may depend on a line.
- The town's news (`ServerNews`) is host memory. It's empty after loading a game.
- Every PC works out who lives where (`CitizenNpc.TryGetHome`) for the lights in the windows. Citizens now always live on their own side of the gates.
- `m_Groceries` is a new synced field and `SayRpc` a new message, so everyone needs the same build.

## Deal reactions and mumbling

| What | Who decides | Saved |
|---|---|---|
| How a buyer reacts to a deal (`SalesDirector.ReactRpc`: buyer, seller, mood, product, line number) | Host, to everyone | Never |
| Mumbling voices (`MumbleSynth`) | Nobody: every PC makes the same sound from the same line and person | Never |

- The host keeps a customer in place while they react (`CustomerNpc.ServerHoldFor`). The gestures themselves are local.
- `ReactRpc` is a new message, so everyone needs the same build.

## Police tackles

- The host starts every leap and moves the officer. For the host's own player it also decides whether he catches them.
- A player who joined sees the leap late, and their sidestep reaches the host later still, so the host used to catch them every time. Their own game now judges the leap against what is on their screen (`OfficerNpc.JudgeLeap`) and sends `CaughtRpc` when he has them. Hearing nothing means they stepped aside.
- What a guest sees of the officer, and what the host sees of the guest, add up to the round trip plus about 0.3 seconds. So for a guest the host chases, aims and stops at where they will be by then (`OfficerNpc.Expected`, `TackleRules.Lead`), not at the body it sees. Without that, a guest who keeps walking is never caught.
- The call says where they were caught, and the host brings the officer there.
- The host only checks that the call is about the latest leap, in time and not from too far away (`TackleRules.Believable`). Strength, rage, the search and everything after it are still the host's.
- `CaughtRpc`, `m_LungeDirection` and `m_LeapFrom` are new, so everyone needs the same build.

## Police dogs

| What | Who writes it | Client requests |
|---|---|---|
| Which officers have a dog (`OfficerNpc.m_Dog`), who it smells and how sure it is (`m_ScentOf`, `m_Scent`), when it last ate (`m_DogAteAt`) | Host | Never |

- The dog isn't a network object. Every PC draws its own next to the officer (`PoliceDog`) from those values, so no rule may depend on where the dog stands. The host measures the smell from the officer.
- `HeatDirector.ServerTickDogs` hands dogs out and takes them back only where no player can see it.
- `SearchKind.Sniffed` is a search that ignores packaging. Dogs aren't saved: after loading, heat and decrees bring them back.
- The synced fields, the notices and the decree (added at the end of the list) are new, so everyone needs the same build.
