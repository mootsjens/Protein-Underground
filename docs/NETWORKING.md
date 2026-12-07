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
`Data/DaySettings.asset`. The day ends at 02:00, or earlier when every free player is in bed and the host presses the
bed once more. Jailed players don't hold the night up, and they stay in their cell until their timer runs out.

The host keeps a `DayLedger` (cash in and out, deals, missed orders, arrests) and closes it into a `DaySummary`.
`DayRules`, `DayLedger` and `SaveRules` are plain C# with Edit Mode tests. The save is JSON in one slot with a version
number: `FromJson` turns down saves from a newer or unknown version, and the menu then hides **Continue**.

## Installed version

- Unity Editor: 6000.6.12f1
- Netcode for GameObjects (com.unity.netcode.gameobjects): 2.14.0
- Multiplayer Services (com.unity.services.multiplayer): 2.5.1

## How to test co-op

The project must be linked to Unity Cloud (Edit > Project Settings > Services) so the game can sign in and host through Relay. Until it is, pressing Host shows "online services are not set up".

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
