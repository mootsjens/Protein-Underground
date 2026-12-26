# Protein Underground playtest (0.1.34-greybox)

This is an early greybox build: there's no art yet, just blocks, signs and placeholder UI. We want to know whether the loop is fun: buy protein, pack it into vegan packaging, smuggle it past the regime, sell it, and make it home before curfew. It plays solo or in co-op for 2 to 4 friends.

## Install and run

1. Unzip `ProteinUnderground-0.1.34-greybox-win64.zip` anywhere, for example to your Desktop. Keep all the files together.
2. Run `ProteinUnderground.exe`. It fills the screen. You can switch to a window under **Settings** > **Picture**, in the main menu or the pause menu (Esc).
3. The build isn't signed, so Windows SmartScreen may warn you about it. Choose **More info**, then **Run anyway**.
4. You need Windows 10 or 11 (64-bit). Playing with friends needs an internet connection on every PC. Playing alone doesn't.

The version shows at the bottom of the main menu, for example `v0.1.34-greybox (abc1234)`. Please include it in your feedback.

Your save is kept at `%USERPROFILE%\AppData\LocalLow\DefaultCompany\Protein Underground\`. The game saves at the end of every day, and **Continue** loads that save.

To check that Continue works without a restart: play past day 1, choose **Leave to main menu** in the pause menu, then press **Continue**. Your day, money and backpack should be back. Then leave and continue once more.

To check that a new game really starts from nothing: choose **Leave**, then start a new game without restarting. It should be day 1 with the starting money, no reputation or upgrades, and an empty fridge and stashes. This replaces your save at the first autosave, so do it with a save you don't need.

**Please send us your playtest log with your answers.** It's `playtest_log.txt` in the same folder; paste `%USERPROFILE%\AppData\LocalLow\DefaultCompany\Protein Underground` into the File Explorer address bar to open it. Every player gets one, host or not. It records each session, day summary, search, deal, missed order, decree and cash change with the time, which helps us match your answers to what happened. If something went wrong, also send `Player.log` from the same folder.

## Host and join

- **Solo or host:** type a name and press **New Game**. A join code appears in the top right.
- **Join a friend:** type a name and the host's code, then press **Join**. Relay connects you across home networks, so nobody needs to forward ports.
- The game holds up to 4 players. Everyone must run the same build; the version label shows if you don't.
- Esc opens the pause menu (**Resume**, **Settings**, **Controls**, **Leave to main menu**, **Quit to desktop**), with the join code and who is in the crew. When the host leaves, the game ends for everyone.

**Two copies on one PC (for testing):** each copy needs its own sign-in profile, or the second one can't join the first. Start them from a command prompt in the game folder:

```
ProteinUnderground.exe -name Host -host -screen-fullscreen 0 -screen-width 1280 -screen-height 720
ProteinUnderground.exe -name Guest -profile guest -join ABC123 -screen-fullscreen 0 -screen-width 1280 -screen-height 720
```

`-host` starts a new game straight away. `-join CODE` joins with the code the host shows. `-name` sets your name and `-profile` picks a separate sign-in. The `-screen` options keep both copies in a window, whatever the settings say. To keep separate logs, add `-logFile host.log` to one copy and `-logFile guest.log` to the other.

## Controls

The full list is under **Controls** in the main menu and the pause menu. The essentials:

| Action | Keyboard and mouse | Gamepad |
|---|---|---|
| Move or look | WASD and the mouse | Both sticks |
| Sprint, jump, crouch | Shift, Space, Left Ctrl | Left stick press, A, B |
| Emote | Hold C, hover a pose and release C. Release in the centre or press Esc to cancel. | — |
| Use, talk, buy, deal, train, sleep, offer goods, pay Big Ron, upgrades, wash, wage tin | E | X / Square |
| Eat or drink one of your own goods | F | D-pad up |
| Throw the banned food in your hand | G | RB / R1 |
| Packing at the workbench: hand, grab, tilt, skip, stop | Mouse, click, drag up, Space, Esc | Left stick, A, RT, Y, B |
| Burner phone (texts, map, contacts, decrees, rank, crew) | Tab | View / Select |
| Phone straight to the map | M | - |
| Pause | Esc | Start / Menu |

With a gamepad you can use every menu, the phone, the shop and the summary: the d-pad or left stick moves between buttons, A presses, B backs out (out of a conversation first, then out of the phone), and d-pad left/right moves a volume slider.

## Movement, camera and mouse

- Sprinting takes half a second to reach full speed, and you take a step or two to stop. First steps, turns and sidesteps stay quick, so you can still dodge a tackle.
- The view gets a little wider while you sprint.
- The settings have sliders for **Field of view** (60 to 95 degrees, measured top to bottom) and **Mouse speed** (0.2 to 3 times normal). They work straight away and are saved on your PC.

**Please try:** dodging an officer's leap, and stopping next to a door or a customer. Does it feel heavy in a good way, or sluggish?

## Sound

**Settings** > **Sound** has volume sliders for Master, Music, Ambience, Effects, Phone + menus and Voices. They are saved on your PC. **Vibration** sets how hard a controller shakes when you are tackled, shoved, land hard, eat or drink. At 0% it never does. Only the controller you are playing with shakes, not one lying next to the keyboard. Every sound in this build is a placeholder we made ourselves. Tell us if one gets annoying, or if you missed a sound somewhere.

## New: Protein Liberation Day, the march

The story has a last chapter. It starts at **Liberator**, and you can do Ron's four goals in any order:

1. **Tell the town.** Go on air in the Ministry's studio and tell the truth about Thyme's dinner.
2. **Find the proof.** Get a crate of steak home from the freezer behind the Minister's bookcase.
3. **Feed the crowd.** Put 20 portions of anything you sell on the long table behind the fountain in Maple Square. Press E there: the cheapest food in your backpack goes first. The whole crew can add to it, over as many days as you like.
4. **Get every customer in town jacked.** All 20 customers who can text you have to reach 75 muscle on your product, the same as Buff for you. That means meeting all of them too. Once somebody has been that big it counts, even if they shrink later. Ron's chat shows how many you have, and **Contacts** on the phone shows who isn't there yet and how far they are. Neighbours who only buy in the street don't count. Runners and dealers don't order anything while they work for you, so they eat one of everything they deliver, at no cost to you.

Then somebody nails a notice to the table: **PROTEIN LIBERATION DAY, TOMORROW AT NOON.** Nothing starts until you do.

![The long table, with the notice on it](images/liberation-table.png)

![Ron's goals for the last chapter](images/liberation-chapter.png)

**At noon** the clock stops. There are no orders, raids, searches or arrests until it's over, and nobody can lose.

- **Flex by the houses** (hold C) and people come out: at least three each time, more if you're muscular. They're the customers and neighbours you know. The neighbours are as big as you made them, and your customers are all jacked. They follow whoever is closest to the gate. The loyal ones come last.
- **Officers block the gate.** With too few people behind you they laugh. With about a third of the town they get nervous, and with most of the town one flex each is enough. You can also hand them food (E). Sergeant Sprout, the police dog, always goes first.
- **When the last officer joins,** everybody walks onto the Minister's square.

![The town behind you in Maple Square](images/liberation-march.png)

![The officers across the gate](images/liberation-line.png)

![Everybody on the Minister's square](images/liberation-square.png)

Big crowds also draw about five times faster than before, which helps wherever many people are in view.

For now the day ends there, and you can nail up a new notice to march again. The last decree, the statue and what happens to Thyme come in the next updates.

Older saves work. If you're already Liberator, you start at this chapter. If telling the truth was the last thing you said on air, it counts. The story no longer goes back a chapter when a runner quits or is fired.

**Please tell us:** was it clear what to do at noon? Did it feel like the whole town came? Did it take too long to get everybody jacked? Did the game stay smooth with everybody at the gate? How long did the march take?

## New: properties you can afford at your rank

Ranks came much faster than money: a careful player was a Kingpin before the first gym was affordable. The garage, the halls and the gyms are cheaper now.

| What | From | Was | Now |
|---|---|---|---|
| The big garage | Hustler | $900 | $500 |
| Blender setup | Hustler | $400 | $250 |
| Westside Hall | Supplier | $2,200 | $800 |
| Westside Gym | Supplier | $650 | $400 |
| Eastside Depot | Distributor | $4,800 | $1,800 |
| Eastside Club | Distributor | $1,350 | $800 |

Selling alone should now pay for the garage and blender by Distributor and the first gym by about Kingpin. The second gym should follow before Liberator, with the first one's fees. Membership fees are the same, so a full gym pays for itself in about four days instead of nine. What you already own in an older save stays yours.

**Please tell us:** on which day did you buy each one? Were you ever saving with nothing else to do, or swimming in money?

## New: a job for every rank

![The next rank's job, under the bar](images/rank-job-hud.png)
![Only the job is left, and Ron says so](images/rank-job-waiting.png)
![Every job on the phone's Rank tab](images/rank-job-phone.png)

Reputation alone no longer makes you a Hustler or a Kingpin. Every rank also has one job, and you get the rank when you have both.

| Rank | Reputation | Job |
|---|---|---|
| Hustler | 60 | paste a crew poster over a Ministry billboard |
| Supplier | 200 | pay Big Ron back |
| Distributor | 500 | have two people working for you |
| Kingpin | 1,000 | bring home a crate from the Evidence Room or the night boat |
| Liberator | 2,000 | get the Ministry's grip down to half, which takes 30 resistance |

- **The box in the bottom left** shows the next rank's job under the bar. The phone's **Rank** tab lists all five, and the summary at the end of the day shows the next one.
- **You can do a job early.** A finished job stays finished, even if the poster is painted over or a runner quits.
- **Big Ron texts you** when only the job is left. Reputation keeps counting while you wait, so nothing is lost.
- **Resistance** comes from posters and smashed snitch boxes (1 each), decrees you force out (3) and Radio Gains (1 a day). Every bit counts from day one.

Older saves keep their rank. Only the ranks after it need their job. In a development build, **F9** has **Next rank: reputation** and **Next rank: job**, so you can see either half first.

**Please tell us:** did you know what to do for each rank? Did a job ever hold you up for more than a day? Was 30 resistance too much, or already there?

## New: train, eat, sleep, grow

![Today's training and protein, and what tonight will bring](images/muscle-hud.png)
![The morning after](images/muscle-overnight.png)
![A new perk](images/muscle-perk.png)

Muscle no longer comes straight from the bench. **Training** and **protein** each fill a bar during the day, and while you sleep the smaller of the two turns into muscle. Then both start again. The box in the bottom left shows both bars, what tonight will bring, and what to do about it.

- **Training.** Ten clean reps in Big Ron's yard give 6 to 12, depending on the weight. The crate gym at home takes no skill and gives 4 a set.
- **Protein.** What you sell is what you eat (**F**), and it does for you what it does for customers: a litre of milk is 3, a dozen eggs 6, homemade powder 10, a tub of whey 14, a steak 22. When you're full, you stop eating, so nothing is wasted.
- **A daily limit.** One night adds at most 16 for a beginner, and less as you grow, down to 10 at full muscle. With perfect days you reach 50 after four nights and 100 after ten. Do a bit less each day and it takes about two weeks.
- **Fading is slower**: about 2 to 3 muscle a day instead of 10. At full muscle, a light day keeps you there.

| Muscle | You are | You get |
|---|---|---|
| 25 | Wiry | 15% faster sprint |
| 50 | Toned | 2 more backpack slots, and customers with an order pay 10% extra |
| 75 | Buff | people you offer goods to report you half as often (true believers still do) |
| 100 | Absolute Unit | customers with an order pay 20% extra |

You keep a perk until you're 6 below its mark. Officers still notice big people sooner. Steroids still work straight away.

Older saves keep their muscle. In a development build, **F9** has **Trained and fed for today** and the buttons for your muscle, so you can sleep and see it work.

**Please tell us:** did you eat your own goods or sell them all? Was a daily limit clear, or did you keep lifting for nothing? Did you notice each perk?

## New: play alone without internet

![An offline game says so where the join code would be](images/late-offline.png)

- **New Game** and **Continue** still open a game friends can join. When the online services refuse, or don't answer within about 8 seconds, the game starts anyway, on your PC only. The corner then says **OFFLINE** instead of a join code.
- It's the same save. Play a day offline, continue online the next, and go back: your money, backpack and spot come along. Friends can only join a game that started online, so leave and press **Continue** when your internet is back.
- Joining a friend still needs internet, and the menu now says so.

**Please try:** pull the network cable or switch Wi-Fi off, press **Continue**, sell something and leave. Then switch it back on and continue.

## New: something to spend a Kingpin's money on

![The crew's statue on Willow Green](images/late-statue.png)
![Up close](images/late-statue-close.png)
![On Willow Green at night](images/late-statue-night.png)
![Behind the fountain in Maple Square](images/late-statue-maple.png)
![Outside the Ministry, in front of the Minister's own statue](images/late-statue-ministry.png)
![Minister Thyme's own statue, sculpted anew](images/late-thyme.png)
![Up close: the inspection glass, the moustache and the sprig](images/late-thyme-close.png)
![At night](images/late-thyme-night.png)
![The Maple Heights fountain, with strawberry shake](images/late-fountain.png)
![Up close](images/late-fountain-close.png)
![At night](images/late-fountain-night.png)

[Watch it pour (5 seconds)](images/late-fountain.mp4)

**Bigger sales make a bigger name.** An order still earns 4 to 12 reputation for being there, on time, neatly packed and with a happy customer. On top of that comes 1 for every full $20 they pay, up to 8, and from **Kingpin** on twice that. Street sales get up to 3 extra. A crate from the Evidence Room, the boat or the Minister's freezer is worth 10, once, when it first gets home. Every rank starts at the same number as before, so your save keeps its rank. Liberator should now take about 5 days from Kingpin instead of 9.

**Five new things in the Bolt & Brick catalogue.** Everybody in the crew shares them, and they're saved.

| What | Price | From | What it does |
|---|---|---|---|
| **Cargo bikes** | $3,000 | Kingpin | runners and dealers move 35% faster |
| **A friend at the Ministry** | $4,500, cash only | Kingpin | raid warnings last twice as long, and deals warm up the district 25% less |
| **Radio Gains** | $6,000, cash only | Kingpin | about 25% more orders, and 1 resistance at the end of every day |
| **The crew's statue** | $8,000 | Liberator | a bodybuilder in polished bronze, on Willow Green to begin with, with your brand on it (name one on Flexlist first). People stop to look, clap, flex back or complain |
| **The shake fountain** | $12,000 | Liberator | the Maple Heights fountain runs with thick strawberry shake, with whipped cream, a cherry and three giant straws, and people are 10% less loyal to the regime |

**The statue has a new body, and it can move.** It's one smooth sculpture now instead of loose shapes. Once you own it, its row in the catalogue has a **MOVE IT** button. That's free, as often as you like, and anybody in the crew can press it. It goes round three spots: **Willow Green**, **Maple Square** (behind the fountain, looking down Main Street) and **outside the Ministry** (in front of the Minister's own statue). Everybody gets a message, and the spot is saved. It won't land on top of you: if you're standing there, it waits until you step aside.

**Minister Thyme has a proper statue too.** The tubes outside the Ministry are gone. He's one smooth casting now, more than 7 metres tall without the plinth, in a bronze tailcoat with dark trousers, a gold sash, an inspection glass in one hand and a sprig of thyme in the other. He still watches what you eat.

**Three signs were wrong.** "FREE BOOKS (APPROVED)" on the little library in Maple Heights, the Professor's "FERNS" and the lab table's "DEFINITELY NOT A LAB" showed through walls, and you could only read them from behind. Now they're on the front, the right way round, and nothing shines through.

**The shake is a real liquid now.** It rolls over the rim in one thick sheet, tears into strands and melts together in the basin, with slow ripples, bubbles and foam. It even sounds thicker than water.

**The white flashes are gone.** Whenever somebody gaped in surprise, their hidden teeth were still being drawn with no width at all, and the glow effect turned that into a white ball. People gape at the statue, so you saw it most there.

**Please try:** buy the statue with a friend in the game and stand next to it for a minute. Walk around it and tell me if any part still looks strange. Then let your friend move it to the Ministry, and look at the Ministry's screens. Then buy the shake fountain, stand by the basin and tell me if it looks like something you'd drink. And walk all the way round Minister Thyme's statue, by day and by night: does anything on it still look strange?

## New: picture settings, and fewer hiccups

![The picture settings](images/settings-picture.png)

- The settings have a **Picture** page: full screen or a window, resolution, V-Sync, frame limit (60, 120, 144 or unlimited) and graphics (Low, Medium, High). Your choice stays on this PC. The first time you get full screen, V-Sync on and High. With V-Sync on, your monitor sets the pace, so the frame limit is greyed out.
- Medium drops the soft shading in corners and the shadows of lamps, and draws sun shadows less far. Low also has hard, shorter shadows and a slightly less sharp picture.
- Bloom, a light vignette and softer highlights, which only the main menu had, now show while you play too. Please tell us about any place that is too dark, too bright or hard to read.

![Maple Square before and after](images/video-maple-square.png)

![Ministry Square before and after](images/video-ministry-square.png)

![The lock-up at night before and after](images/video-lockup-night.png)

![The sewers before and after](images/video-sewers.png)

- The game no longer hiccups at the rooster's first crow, and less when you first open the map. The map also always shows the town by day; opened first at night, it used to stay dark.
- **Controls** opens properly again. It used to show an empty screen.
- An officer who has just written up thrown food says so when you try it again: "Not falling for that again, citizen."
- Big Ron's line only says "No money" when you really have none.

## Autosave

The host's game now saves itself every 3 in-game hours (about every 2½ minutes), when the host leaves or quits, and at the end of the day as before. A save keeps the time, money, heat, stock, accepted orders and where everyone stands. Load it and everyone appears where they were. A friend who leaves early keeps their backpack, heat and spot too, and comes back there when they rejoin under the same name. Whatever a runner was carrying goes back into the fridge and cash.

Quitting doesn't get you out of trouble. No autosave happens while anyone is being searched or chased, or during a raid. If the host quits in the middle of a raid, the raid comes again. If you leave, or the host quits, while you're being searched or chased, you're arrested when you come back. Older saves still load, and everyone wakes at their usual spot.

**Please test:** play for 10 minutes, then quit from the pause menu in the middle of the day and load the game. Is everything where you left it? In co-op, have a friend leave and rejoin. Do they come back where they stood, with their backpack? Tell us if anyone appears inside a wall or under the map.

## Decrees come with reasons

Minister Thyme now tells you why he enacted each decree, and the reason is about what you did since the last decree: "Since my last address, 14 dozen eggs have been sold in the Burrows. Ministry experts have traced the yolk to Gainz & Co." Once you've named your brand on Flexlist, he uses it. Before that you're "a certain protein hooligan". If you did nothing to cause it, he gives an official reason instead. The reason also shows in the phone's Decrees app.

**Please tell us:** did a reason ever make you laugh, or make you feel the Ministry was watching you? Did one not match what you did?

## Walk, Don't Run and the Assembly Limit

Two new decrees, and each lasts only a few days. The phone's Decrees app shows when each one ends.

- **Walk, Don't Run Act** (2 days): sprinting, or cycling faster than walking pace, in town is against the law. The first time you hurry, the phone reminds you. If an officer sees you hurrying, your heat goes up. Your home, the road out past the checkpoint and Edda's farm don't count.
- **Assembly Limit** (3 days): no more than two people together in public. If three or more of your crew stand within about 4 m of each other in town and an officer sees it, everyone in the group gets heat. Co-op crews will have to split up.

Each player can be caught for this once every 20 seconds at most.

**Please test:** in co-op, walk around town together as three while the Assembly Limit is on. Is splitting up fun or just annoying? Under the Walk, Don't Run Act, does walking past officers feel tense? Did you get caught when it felt unfair?

## People with a day of their own, and a lot to say

Townspeople no longer wander at random. Every citizen has a timetable and keeps it every day, so you can learn who is where and when.

- **Work:** most of them walk to the same workplace every day. Now and then they step outside for a coffee, and that's a good moment to offer them something. Knocking on the door still works too.
- **The co-op queue:** they line up beside the Green Leaf Co-op door, wait their turn and carry a bag of kale away.
- **Lunch:** they sit on the benches on Willow Green, or by the fountain in Maple Heights, two to a bench.
- **Home:** in the evening everyone walks home. A citizen's house stays dark until somebody is in, and then the lights come on.
- **Different shifts:** Juniper, Chad and Doris start early. Herbert and Mrs Pumpernickel are retired and shop in the morning. The vegans who always snitch don't work, they watch. Rain, curfew and a player who wants to talk come before the timetable.

**Street chatter:** people talk in speech bubbles, about ducks, turnips and their knees, about the Ministry, and about what really happened: raids, arrests, chases, smashed snitch boxes, new decrees and customers who lost their temper. Now and then somebody tells you when a neighbour is at the co-op.

**You're looking big, bro:** once your protein starts to show, friends notice. The compliments grow with the person, from "Looking tight, bro" to "Your back has its own postcode". Two big ones greet each other as bros. When you get big yourself, passers-by tell you. The true believers are less pleased.

**Mumbling voices:** everyone who gets a speech bubble now mumbles along in gibberish, in the rhythm of the line. Big people sound deep and slow, the vegans who always snitch sound thin and hurried, and customers get deeper as your protein makes them grow. The **Voices** slider sets how loud it is.

**Customers react to a deal:** after a sale the buyer sniffs the goods, flexes, hides them inside their jacket or looks around for witnesses. With an officer nearby nobody flexes. Late or poor goods get a shake of the head, and somebody who says no waves you off. It's only for show: prices, loyalty and heat are the same as before.

**Rank-ups are a moment:** when the crew goes up a rank, everybody flexes. The camera shows you from outside while people nearby clap or stare, and the true believers beg you to cover yourself. With an officer nearby nobody dares to clap. It waits until you stand still and nobody is chasing you, and walking off ends it straight away. Press F9 and choose **Rank-up moment**, then close the menu to see it again.

To test in a development build, press F9 and choose **Street chatter** or **...about muscle**. Press the second one again to see the next size. **Next deal reaction** has somebody act out each reaction in turn.

**Please test:** follow one person for a day. Does it make sense? Is it easier or harder to find buyers than before? Is there too much talking, or too little? Can you read the bubbles in time? Which line made you laugh, and which one do you never want to see again?

## Snitch boxes and block wardens

While any decree is in force, yellow Ministry snitch boxes stand beside shop doors in town.

- **No photo, no tip:** nobody can snitch on you without a picture of you doing something illegal: holding protein that isn't disguised, selling, disguising goods, blending, cooking, smashing a box or pasting posters. What's in your bag doesn't count.
- **Snitches:** citizens and customers who dislike the crew (you insulted them, overcharged them, annoyed them with offers or missed a meeting) and see you at it stop, raise their phone and point it at you. You get a message and about two and a half seconds. Get out of sight, or put the protein away, and there's no photo. After a sale only getting out of sight helps. With a photo, their name tag says "(photo in hand)" and they walk it to the nearest box. Talk them out of it on the way. If they get there, the Ministry empties the box about two game hours later, and the heat goes to whoever is in the picture.
- **Who doesn't:** a customer with a meeting or delivery on, working as a runner, raging or at the gym. If an order comes up on the way, they drop the photo and come to the deal. Nobody photographs their own deal.
- **Offers and doorstep deals:** someone who wants to report your offer has to photograph you before they can show an officer. A loyal neighbour who sees a home delivery takes a photo too, and sends it straight to the Ministry when no box is up.
- **Smash a box:** use it to smash it. Every photo still inside is lost, and you see the pictures as they fall out. If an officer sees you, your heat goes up. A new box goes up the next day.
- **Vegans who always snitch:** six very thin people with brightly dyed hair and hippie clothes, four in the Burrows and one in each later area. They photograph anything illegal they notice, every time, whether or not they know you and whether or not a decree is in force. With no box up, the photo goes straight to the Ministry. They never buy, any offer gets reported, and you can't talk them out of it. Get out of sight before the photo, or smash the box they're heading for. To test: press F9 and choose **Bring a vegan**.
- **Block wardens:** the most loyal citizen on a few streets is a block warden. Their house has a green Ministry flag and a lamp in the window. While they're home and the lamp is lit, anything illegal they can see gets a phone pointed at it from the window, and the photo lands in the nearest box. Ways around a warden: sell to them or wave until they're Friendly, slip $150 under their door (they look away for 2 days), or deal while the lamp is off.

In a development build, press F9 and choose **A passer-by films me now** to try it without annoying anyone.

**Please test:** annoy a citizen, then hold protein where they can see you. Do you notice the phone in time? Is two and a half seconds fair? Can you tell who is in the pictures? Can you catch them in time? Did a block warden ever catch you? Did you work out why? Is the bribe worth it?

## Snitching on your friends (co-op)

First catch a crew member at something illegal: press **V** (or **D-pad down**, or the phone's Camera app), get them in the frame and **click** (or **RT**). Being out after curfew counts too. The photo stays on your phone for one day, the newest one of each friend. Everyone nearby sees the flash and hears the click.

Then press **Q** (or **Y / Triangle**) at any snitch box and pick the photo on Ministry Form 7B. The picture itself goes in the box. **E** still smashes the box.

- **What it does:** once the Ministry sees the photo, your heat drops by 20 and your friend's goes up by 35. Officers then get suspicious of them faster and stop them more often at the checkpoint, for one day.
- **The warning:** your friend gets a text, "Someone has been talking about you…", and a marker on the box. It doesn't say who did it. They have about a minute to smash the box.
- **In time:** the tip is lost, you gain nothing, and they find the photo and recognise your handwriting on the back. If someone else smashes the box, the tip is lost too, but nobody reads the back.
- **Too late:** they see the photo, but nobody is told who took it. The end-of-day summary only says "1 crew member was a model citizen today".
- **Limits:** one tip a day each, used up even if the tip is lost. You can't report someone in a cell. If your friend leaves or is jailed before the time is up, the tip waits and they get a new warning later. Going to bed doesn't stop a tip.
- **Turning it off:** the host has a **Friends can snitch** button in the pause menu. Everyone sees how it's set, it's kept in the save, and your next new game starts with your last choice.

To try the race alone in a development build, press F9 while a decree is in force and choose **Someone reports me now**.

**Please test:** in co-op with a decree in force, report each other. Is a minute enough to reach the box from the other side of town? Is −20 tempting enough, and does +35 feel mean in a funny way? With only two players it's obvious who did it. Is it still fun?

## Fight back

Every decree can now be forced out early. In the phone's Decrees app, each decree has a gold "Fight back" line that says what to do and how far you've got:

- **Paste posters:** put crew posters over Ministry billboards (Curfew, Smile Mondays, Egg-Shaped Objects, Powder Registry, Assembly Limit).
- **Win the street over:** fair deals with locals, on the street or delivered on time. Greedy prices don't count (Hen Registration, Kale Watch, Lentil Levy, Walk, Don't Run).
- **Pay off an official:** one envelope from the phone (Dairy Danger, Blender Licensing, Sleeve Mandate).
- **Smash snitch boxes** (Informant Bounty).

When you finish a task, Minister Thyme repeals the decree and everyone gets a text. Repeals, posters and smashed boxes build up resistance, and the regime's grip (shown in the Decrees app) loosens. A weak Ministry sometimes can't agree on a new decree at all. Clerk Parsnip's envelope still works for decrees that aren't a bribe.

**Please test:** did you go out of your way to fight a decree? Which task felt best? Did forcing one out feel like a win?

## Passers-by live in the town

Each passer-by has a home: a house, a villa or a flat above the shops. Now and then they walk to their own front door, or into a shop or workshop nearby. They step through the door and are gone. A little later they come back out of the same door. When curfew starts, everyone heads home and stays in until morning.

Watch a few doors for a while. Check that people walk right up to the door before they disappear and that nobody vanishes in the middle of the pavement. Check that they come out again and that nobody gets stuck in a doorway. Nobody should walk into the Minister's residence. While someone is inside, you can't offer them goods or wave at them, but you can aim at their door and choose **Knock on the door**. Everyone nearby hears three knocks, and a moment later the person comes out and stands on the doorstep facing you for a few seconds, so you can offer them something. After curfew nobody answers and you get a "No answer" message. In co-op, check that both players see the same person go in and come out. Tell us if a door looks wrong, for example on a side wall, behind a fence or around the back of a shop.

## Civilian emote replies

Face a passer-by or customer within seven metres who can see you. Hold C, hover over Wave and release. Watch for a pause, a wave back and a return to their route. Try Flip Off and check for a scowl and a matching hand gesture. Check that the view stays in first person and you can look around normally once you release C, including during the reply.

Try waving through a wall and flexing in front of a civilian. Neither should cause a reply. In co-op, check that both players see the same civilian respond. Officers keep their search response to Flip Off.

## Edda's rusty bicycle

Buy from Edda and finish three customer orders as a crew. Each player gets a bicycle just inside her farm gate. Previous orders count.

- Press **B** or **D-pad down** nearby to ride or park. From farther away this reports the distance and direction. Use it at the farm gate to recover a misplaced bicycle.
- **W** pedals, **A/D** steer and **S** or **Space** brakes. On a controller use the left stick and the south button. **H** or pressing the right stick rings the bell.
- Try the ride to town after a workout and again when rested. Strength raises top speed and fatigue reduces it.
- The basket adds two carrying slots while mounted. Parking keeps the goods in your inventory. Park before talking to customers or shopping.
- In co-op, check that each rider can park separately and see the other rider lean and pedal. Save and continue, then locate both bikes again.

## What to try

In a new game, the first day is Big Ron's first job for you, **The Kevin Job** (see below). After that, Ron texts tips when they're useful. Please play at least **two in-game days** (about 25 to 35 minutes). Every third day Minister Thyme issues a new decree, so if you're having fun, keep going to day 3 or 4.

## New: undercover officers

From day 2, strangers walk up to you in the street and ask to buy something you're carrying. They pay about a third more than the street price. Some are real customers. The others are officers in disguise, and the hotter you are, the more of them there are.

Press **E** to talk. The panel sits on the left so you can look them over: a moustache that's coming off, police boots, a radio on the chest that crackles, or a badge they forgot. Then ask two of the three questions and listen to the answers.

**One odd thing means nothing. Two odd things is a cop.** That rule always holds: a real customer never has more than one, and an officer always gives you at least two if you look and ask both questions. Until day 4 they are very bad at it. After that they get better.

| | A real customer | An officer |
|---|---|---|
| **Sell** | good money, and maybe a new contact | he keeps the goods, you get 15 heat, and two seconds later he's after you. If he catches you, you go to jail |
| **"You're a cop!"** | they're insulted and make a scene: no sale, 4 heat | he runs, drops half the price in cash, your heat goes down by 10 and your reputation goes up |
| **Not today** | they leave | he leaves |

![Talking to a stranger whose moustache is coming off](images/undercover-talk.png)
![A fake moustache, a police radio and police boots](images/undercover-clues.png)
![The trap closes: two seconds to run](images/undercover-gotcha.png)
![The same face, now in uniform](images/undercover-chase.png)

In co-op a friend can talk to the stranger too, and gets two questions of their own.

Nobody follows you home: strangers who are still looking for you give up when you go inside. Quitting the game while an officer is shouting GOTCHA counts as being caught.

To try it straight away in the editor or a development build: carry something banned, stand in the street, press **F9** and choose **Undercover cop** or **Real stranger**.

**Please test:** could you tell who was a cop? Did it ever feel unfair? Is it still tense after five of them? Are two seconds enough to run? Which line made you laugh?

## New: police chases with places to hide

Running in a straight line isn't your only plan anymore. When an officer is after you:

- **Compost bins** stand in the alleys behind the houses. Press **E** to climb in and **E** to climb out. It only works if the officer after you didn't see you do it. If they did, they walk over and pull you out. Officers who lost you sometimes open the nearest bin, more often when you're hot.
- **The duck pond** on Willow Green: crouch in the water and you hide under a duck. You have about nine seconds of air. Officers wade in and can bump into you, so swim away from where you went under.
- **Mandatory Mindfulness**, the yoga class on Willow Green. It's only there at certain hours, and the sign on the green shows the times for the whole week, such as "Tuesday 12-13 and 18-19". The clock on screen shows the weekday. When it rains, the class is cancelled and the sign says so. People walk in with a rolled-up mat and carry it home afterwards, and the instructor brings three spare mats. While the class is on, press **E** on a spare mat. The class changes pose every seven seconds. Press **Space** when it does. If you're late you wobble, and an officer who sees it comes for you.
- **Throw your food**: hold banned food that isn't disguised and press **G**. Officers who see it land have to stop and write it up. You lose what you throw, and the same officer won't fall for it again for a while.

![An officer looking around next to a compost bin](images/chase-bin.png)
![The view from inside the bin](images/chase-bin-inside.png)
![One of these ducks is a player](images/chase-pond.png)
![Mandatory Mindfulness, with a player in black on a mat](images/chase-yoga.png)
![People walking to the class with their mats](images/chase-yoga-arriving.png)
![The sign with the times for the week](images/chase-yoga-sign.png)
![An officer writing up thrown food](images/chase-lure.png)

**Officers learned something too.** A second officer runs ahead to cut you off. An officer who loses you follows a colleague who can still see you. After ten seconds of running in plain sight, a hot player gets another officer sent after them. If they give up while you're hidden, you only get half the usual heat for running.

To try it straight away in the editor or a development build: **F9**, then **Heat 60** and **Chase me now**. **Next yoga class** skips to just before people walk in for the next class that is not rained off. On day 1 it always rains at four, so Monday's class is cancelled.

**Please test:** do you find the bins in time? Is nine seconds under water enough? Is the yoga class tense or just funny? Is throwing food worth what it costs? Try it with two players and two officers.

## New: police dogs

The Ministry has sniffer dogs now: Sergeant Sprout, Corporal Courgette and Constable Chickpea, in green vests and very small caps. They walk on a lead next to an officer and smell banned goods **through any packaging**. A perfect tofu box doesn't fool them.

- **When they're out:** when anybody in the crew has 60 heat or more, or the district has 45 or more. 25 more brings a second dog. They stay until the heat is 10 below that. Two decrees send them out too: the new **Canine Nutrition Act** (two dogs, for three days) and the **Powder Registry** (one dog). There are never more than three. A message tells you when the first dog comes out. During the Kevin Job on day one there are none.
- **How they smell you:** within 7 metres, in every direction and round corners, but not through walls. The dog pulls towards you with its nose down and a message warns you. You have a few seconds to get away: fewer when you're close or carry a lot. The officer slows down and then waits for his dog, so standing still won't save you. Once it's sure, it barks and the officer comes after you.
- **The search:** with a dog there, the officer opens every box. Everything banned is taken, you're fined, and at 70 heat or more you go to jail, as with any failed search.
- **What helps:** keep your distance, eat the evidence, or hide in a **compost bin** or under water in the **duck pond**, where a dog can't smell you. A yoga mat doesn't help. Or **throw some food (G)**: while the officer writes it up, the dog eats it, and smells nothing for 30 seconds.
- The checkpoint has no dog, so packing still gets your goods into town.

![An officer with his dog at heel](images/dog-heel.png)
![The dog smells what is in the tofu box, and the officer waits](images/dog-sniff.png)
![The search: the dog knows](images/dog-search.png)
![Sergeant Sprout](images/dog-closeup.png)

To try it straight away in the editor or a development build: carry something packed, press **F9** and choose **Police dogs**. It puts a dog next to every patrolling officer, up to three.

**Please test:** do you see the dog in time to turn around? Does packing still feel worth it? In co-op, does everybody see the dog go for the same person?

## New: the Ministry Quarter, Thyme's headquarters

At **Liberator**, the last rank, the gate in Maple Square's west hedge opens. Behind it are a square with a very modest statue of Minister Thyme, his headquarters and Ministry Television.

By day you can only look around. **After curfew** there are three jobs, and three ways in:

- **Clerk Parsnip's key.** By day, slide $400 under the blind in the lobby. The key opens the back door in the yard, the studio and the Minister's office quietly, until the locks are changed in the morning. It works for the whole crew.
- **A shoulder.** With 60 muscle you can break those doors open. Every guard nearby hears it.
- **The compost bin in the lobby.** Climb in before curfew and let them lock up around you. The Minister's office still needs the key or a shoulder. Doors always open from the inside.

What there is to do:

- **Go on air.** Stand at the microphone in the studio for 15 seconds. **Tell the truth** (E) for reputation, resistance and a big step towards repealing the decrees, or **run an advert** (Q) for more orders for a day. Your message replaces the Ministry's on every screen in town. After 5 seconds the guards come to look, so know where the fire exit is. You can do it again after three days.
- **The Minister's office.** Stamp REPEALED on his newest decree, and shred the crew's file: no more district heat, and no case for a raid.
- **"1001 Salads".** It's the only book on his shelf that has been read. Take it out.
- **Steak.** You can't buy it anywhere. It comes in crates, light and heavy ones, and sells for about $65 each. Once a crate gets home, Reginald, Viktor, the Contessa and Barnaby start asking for it. The truth on television is also worth more once you've seen where it comes from.

Captain Chicory walks the square day and night. Guard Rutabaga walks the headquarters after curfew and Guard Celery goes round the studio. Older saves work: if you're already Liberator, the gate is open when you load.

To test it quickly: F9, then **Open, all jobs ready**, **Have the key** and **Go there** under MINISTRY. **Skip to curfew** for the jobs.

![The gate in Maple Square, open for Liberators](images/ministry-gate.png)
![The square: the very modest statue and the headquarters](images/ministry-square.png)
![The lobby, with Clerk Parsnip behind the blind and the paintings of the Minister](images/ministry-lobby.png)
![The Minister, painted doing things he has never done](images/ministry-paintings.png)
![The Minister's office: the desk with the stamps, and the bookcase slid open](images/ministry-office.png)
![What "1001 Salads" was hiding](images/ministry-freezer.png)
![The studio while you are on air](images/ministry-studio.png)
![Your message on the front of Ministry Television](images/ministry-screen.png)

**Please tell us:** which way in did you use, and did you find the freezer by yourself? Was 15 seconds on air exciting or too long? Did you get out through the fire exit? Is the square a good place for a big ending?

**Looking across town is faster.** The game no longer draws people who are completely behind a wall or a house, or details on people far away that are too small to see. You shouldn't notice anything except a smoother picture.

**Please tell us** if somebody pops in or out of view, misses a part, or has a shadow without a body, and where you stood and looked. Gates, street corners and roofs are the best places to try.

## New: Dot's Diner and Ration Depot No. 4

Two of the closed blocks on Main Street are open now. Both are on the phone's map.

**Dot's Diner**, across from the garage:

- **Eggs under the counter.** Walk up to Dot with Granny Edda's eggs and press **E**. She keeps up to 6 dozen and sells one about every hour and a half, from 08:00 to 20:00, for around $10 a dozen. That's less than you get on the street, but you don't have to do anything.
- **The napkin tin.** The money waits in the tin on the counter. Empty it with the second key (**Q**).
- **Table four.** From day 3 an inspector sometimes has lunch there at 13:00, more often when the district is hot. Dot texts you at 11:00. Get the eggs out before he sits down, or he takes them, everybody's heat goes up and Dot is shut until tomorrow.
- Neighbours have their lunch in the booths, also when it rains.

**Ration Depot No. 4**, further up the same side:

- **Stand in line and listen.** From 08:00 to 19:00 there are usually neighbours queueing for window one. Stay with them and they start talking. What they say is true: whether an inspector is coming to Dot's, how full Nosy Nigel's notebook is, what everybody will want tomorrow, who buys and who tells. The crew hears up to three of these a day, and everybody gets them as a note on the phone.
- **The ration.** After 20 seconds in line you can press **E** at window one for the crew's ration, once a day: three of something from the co-op.

To test it quickly: F9, then **Inspector books a table at Dot's** under MAIN STREET. Press it again and he sits down.

![Dot's Diner, across from the garage](images/main-street-diner.png)
![Lunch at Dot's, with Edda's eggs under the counter](images/main-street-diner-inside.png)
![Ration Depot No. 4](images/main-street-depot.png)
![The line for window one, where you hear things](images/main-street-depot-inside.png)
![Main Street at night](images/main-street-night.png)

**Please tell us:** is $10 a dozen worth the walk? Did you get the eggs out in time? Did you use anything you heard in the queue, or did it take too long to hear it?

## New: a big delivery at the Ration Depot

Every four to six days (the first time on day 3) the ration depot gets a truckload of tofu, oat milk and kale smoothies. Nobody wants to eat it, but it's perfect to pack with, and it's free if you take it at night.

- **How you know.** Big Ron texts at 14:00. If you stand in the ration line that day, you can hear it there earlier.
- **The shutter.** From curfew until 08:00 the depot is shut, every night. On a delivery night you can force the shutter with **E**. It takes five seconds and it's **loud**: officers nearby come and look. Hide around the corner until they've gone, then go in. On other nights there's nothing in there and the shutter stays shut. From the inside you can always open it.
- **Clerk Turnip sleeps at window one.** Walk, don't run. If you run, or groan under a crate that's too heavy for you, he stirs. If you do it again within 20 seconds, he wakes up and rings his bell for officers, and he keeps ringing while anybody is inside.
- **The crates.** Three for one player and two more for every friend, up to eight, with one kind of grocery in each. Every other one is light (12 kg, 24 pieces), the rest are heavy (20 kg, 40 pieces). With no muscle you can carry a heavy one, but you groan. A light crate would cost $48 to $72 at the co-op, a heavy one $80 to $120.
- Carry them home and unpack them there (**Q**), like other crates. Each one gives 3 rep and a little heat in the district. If an officer stops you with one, it's the same as with any Ministry crate: goods gone, a fine and a cell.
- What's left at the end of the day is gone.

To test it quickly: F9, then **Delivery at the depot tonight** under MAIN STREET. Ron texts right away and the crates come at curfew.

![The depot is shut at night](images/main-street-depot-heist-outside.png)
![The delivery, and the clerk who guards it](images/main-street-depot-heist-inside.png)
![Out with the first crate](images/main-street-depot-heist-crate.png)

**Please tell us:** was free packaging worth a trip at night? Did you understand why the clerk woke up? Did you hide from the officers first, or did you run for it?

## New: the Sewers, a way past the checkpoint

At **Hustler** Big Ron texts you about a loose grate in the alley behind the lock-up. Under it are tunnels that run below the Burrows, the wall and the rail yard. Nobody in the street can see you down there, and there's no checkpoint.

- **Five grates:** the alley behind the lock-up, Bin Alley, the old rail yard, outside the wall by the road to Edda's, and behind the Detention Wing. Only the first is open. Push the others open **from below**, one by one. An open grate stays open for the whole crew and shows on the phone's map. The signs over the tunnels say where they lead.
- **It's dark, and wading is slow.** Everybody carries a torch. Walk on the dry sides: you can't sprint in the water, and splashing brings the inspector. Crouching makes no noise. If he still sees you when he gets there, he won't look away again.
- **Inspector Drayne** walks the tunnels from 08:00 to 22:00. To him, everybody down there is suspicious. His green torch gives him away before he sees you. After a search he leaves you alone for a while.
- **It floods.** Rain makes the water knee-deep. A thunderstorm fills the tunnels: it flushes you out by the road to Edda's and takes a quarter of your backpack. You get a warning when the water rises. Climb out, or wait in the pump room, where the floor is higher.
- **The pump room** is in the middle. Every day there's flushed whey in the strainer, and the Great Ratsby knows when the next flood is.
- You can't climb a ladder with a crate in your arms.

To test it quickly: F9, then **Go down**, **Open every grate** or **Flood now** under SEWERS.

![The open grate in the alley behind the lock-up](images/sewers-grate.png)
![A tunnel, with the dry sides and the channel in the middle](images/sewers-tunnel.png)
![Signs over the tunnels, and daylight at a ladder](images/sewers-junction.png)
![Inspector Drayne and his green torch](images/sewers-inspector.png)
![The pump room: the strainer, the Great Ratsby and the pumps](images/sewers-pump-room.png)
![The same tunnel just before a flood takes you](images/sewers-flood.png)

**Please tell us:** did you use the sewers to get eggs past the checkpoint, or was the checkpoint easier? Could you find your way with the signs? Was the inspector scary or annoying? Did a flood ever catch you, and did it feel fair?

## New: the Harbour, and a boat that comes at night

At **Distributor** (500 rep) Dmitri clears the bricked-up 1908 tunnel at the north end of the old rail yard. Walk through it and you come out by the sea.

- **Captain Brine** has a stall on the quay and sells **fish**, the first in the game. A fillet costs $10 and sells for about $28, but it spoils in a day and a half outside a fridge. Dogs smell it twice as well as anything else. Otis, Bernard, Mildred and the Contessa will order it.
- **The night boat.** Every three to five days the captain texts in the afternoon. At 19:00 his cousin's boat puts crates on the quay: fish, whey, eggs and milk at 30% off. There are three crates for one player and two more for every friend, up to eight. Press E to pay for a crate and pick it up.
- **Every other crate is heavy.** With no muscle you can lift the light ones (about 21 kg). The heavy ones (about 34 kg) need some gym. Carry them home and unpack them there, like crates from the Evidence Room.
- **Customs starts at curfew.** Officer Anchovy goes from crate to crate and takes whatever still stands on the quay, paid for or not. Crates you move to the tunnel mouth are safe from customs, but not from other officers.
- The map now reaches the Harbour, and customers can ask to meet **under the harbour crane**. Two dockers work there.
- Older saves work. If you're already Distributor, the tunnel is open when you load.

To test it quickly, press F9 on the host: **Captain texts, or boat docks** sends the text on the first press and brings the boat in on the second. **Skip to curfew** wakes up customs.

## New: the Evidence Room, your first heist

From the Supplier rank on, Big Ron texts every six to nine days that the Ministry's **Evidence Room** is full. It's the back room of the Detention Wing on the west side of town. The job stays open until you use it. You can only go in **after curfew**, and the job ends with the day you broke in.

**Three ways in**

| Way | What it takes | The catch |
|---|---|---|
| The quiet door, from the lobby | Officer Gary's key: he has to know you and like you (loyalty 25) | the night guard walks through that lobby |
| The back door, in the west wall | 40 muscle | every officer nearby comes to look at the noise |
| The vent in the cell | get arrested on purpose, then press **E** at the grate | you lose what's in your backpack, you get hotter, and it works once a night |

From the inside both doors just open, so one person can let the others in. A friend in the room can also pull you out of the cell through the vent.

**Crates.** Take an empty crate, press **E** at a shelf to put goods in it, and **Q** to put the crate down. There are two crates for every player. What you can carry depends on your muscle:

| Muscle | Most you can carry | That means |
|---|---|---|
| 0 | 24 kg | one crate, a bit over half full |
| 50 | 52 kg | one full crate and some in a second |
| 100 | 80 kg | two full crates, at a crawl |
| 150 (steroids) | 108 kg | two full crates at about half speed |

You need 50 muscle to hold two crates at all. The closer you are to your limit, the slower you walk. Close to it you also groan every few steps, and officers nearby come and look. Stand still to be quiet. With a crate in your arms you can't sprint, jump, cycle or hold anything else, and anyone who sees you knows where it came from. If an officer catches you with a crate, you lose the crate and everything in it, everything in your backpack and part of the crew's cash as a fine, and you go to the cell. A crate you put down in the last ten seconds still counts, unless a friend picked it up.

**What's on the shelves:** things the law really took from your crew, things from townspeople, and always a rack of Big Ron's. Read the labels.

**At home**, put the crate down and press **Q** to unpack it into your backpack. It keeps what doesn't fit. Every crate that gets home heats up the district and speeds up the next raid, and a raid takes any crate it finds.

To try it straight away in the editor or a development build: **F9**, then **Full shelves now** and **Skip to curfew**. The same menu sets your muscle.

**Please test:** is it obvious what to do from Ron's text? Is each way in worth using? Fill up to your limit once and try to get home. Is it tense or just slow? Can you do it alone? Which labels are funny?

## New: a real duck pond, and hens that lay

**The pond in Willow Green** has real water now. You can't walk on it any more: climb over the bank and you're in up to your knees. You wade at half speed, you can't sprint, a bicycle nearly stops, and every step splashes and leaves rings. Officers who chase you in are slowed down too. Everyone else walks around it. There's a jetty on the south side if you want to stay dry.

**The birds** are alive. Ducks swim, dive for food and lead their ducklings around. Edda's hens scratch and peck in front of the henhouse, and her rooster crows until 11:00. Run at them and they scatter. The hens go into the henhouse at dusk and the ducks sleep on the water.

**Free eggs**, shared by the whole crew:

| Where | How much | How often | The catch |
|---|---|---|---|
| The nest boxes on the side of Edda's henhouse | 1 dozen | every day | none, apart from the walk home |
| The ducks' nest on the islet in the pond | 1 dozen | every second day | you have to wade in, the ducks raise the alarm, and it counts as illegal: anyone who would report you can take your photo |

They are ordinary eggs. They need packing and go off like Edda's, and they don't count towards what she sells you in a day.

**Please test:** does the water feel like water? Is wading too slow? Walk around the bank, jump in from the jetty and ride the bicycle through. Lead an officer into the pond. Is a dozen free eggs worth getting wet for, and did anyone photograph you? Are the birds funny or annoying, especially the rooster?

## New: dirty cash, clean NutriPay money and the laundrette

The Ministry has banned paper cash as "unhygienic" (the **Cashless Wellness Act**). Legal shops now want NutriPay, the state card. Your HUD shows two balances: **dirty cash** in green and **clean NutriPay** in blue.

- **Dirty cash** is what deals, dealers, runners and story gifts pay. Granny Edda, Dmitri, the Professor, Big Ron, bribes, posters, envelopes, the forged permit and Lookout Lenny still take it.
- **Clean NutriPay** pays for the Green Leaf Co-op, everything at Bolt & Brick (furniture, decor, properties and gym conversions) and the Ministry: fines, bail and licence fees. Fines and bail take NutriPay first and then cash. Your gyms' membership dues come in clean.
- **You can still pay a legal shop in cash, if they'll take it.** Cash costs **double** and adds some heat to whoever pays (3, plus 1 for every $50 of cash). The co-op receipt tells you when that will happen. Bolt & Brick marks the black-market items "cash only".
- **Shopkeepers won't take cash from you at 50 heat or more:** "I can't take the chance. You've got the cops on your back." Your NutriPay card still works. This goes by the heat of the player who pays, so a cooler friend can pay instead.
- **Suds & Duds**, on the corner of Main Street and South Street (it's on the map), is Wanda's laundrette. Press E on one of the 4 washing machines to put in up to $250 of dirty cash. Two game hours later, press E again to take it out as clean NutriPay money, less Wanda's 15%. The drum spins while it washes. Anyone in the crew can collect.
- **The laundrette can only take so much.** After $600 in one day, every extra $20 washed adds a point of district heat. The prompt warns you first.
- **Raids bag dirty cash.** A raid that finds some goods takes 15% of the crew's dirty cash, and one that finds a lot takes 30%. NutriPay money is on the record, so it's safe.
- **Big Ron's loan** now comes half in cash and half on NutriPay, so the co-op is open on day 1. In an older save, all your money is dirty cash and the machines are empty.
- The "Behind the Laundrette" meeting spot has moved to the alley behind Suds & Duds.

Tell us: did you bother laundering, or just pay the surcharge? Is $250 a load and $600 a day too tight or too loose? Did you ever get stuck without clean money?

## New: your gyms come to life

Members of the Westside Gym and the Eastside Club now actually go there.

- **Workouts:** each member walks to their gym once a day, some time between 9:00 and 19:00, and does one set on the bench and one with the dumbbells, with the same animations as yours. Stronger members lift more weight. If both stations are taken they warm up and wait for about a minute, then go home and try again later. Members don't set off when they have an order with you coming up, and they leave for one.
- **Your turn:** you can take any station nobody is lifting on, even if a member is walking towards it. A member in the middle of a set finishes it first.
- **Growth:** each finished set brings 3 hours of growth from protein they already bought forward. It doesn't add extra muscle, so members still need you to sell to them.
- **Membership fees:** Westside is now **$105** a day per member and Eastside **$135**. A full gym pays for itself in about four days.
- **Wellness inspections:** every few days Big Ron warns you that an inspector will reach one of your gyms in one minute. Every noticeably big member inside costs a $60 fine and heat. Protein in plain sight, on you or in open storage, costs $100 and more heat. A clean gym lowers your heat. Press **E** at reception to send everyone home before the inspector looks around.
- **Testing:** the host can press **F9** (editor and development builds only) for **Members train now** and **Inspect gym now**. You need an open gym with at least one member.

Please check: do members get through the front door, do their hands stay on the bar and dumbbells for tall and short members, and does it look the same for a friend who joined? Is one minute enough warning?

Saves are version 28. Older saves still load.

## New: steroids, an old book and the Professor

- **Finish THE LOCK-UP and THE GARAGE first.** Once Ron's loan is paid, the garage, blender and brand are yours, and you're a Supplier (which opens Maple Heights), an **old book** turns up in the little free library by the Maple Heights fountain. Press E to read it. It's about strongmen from the days before the Wellness Acts, and something called "the juice". The text stays on your phone.
- **Ask Big Ron about it.** His prompt changes to "Ask about steroids". He explains what steroids were, reckons a smart guy like you could cook them, and sends you to **the Professor**, who sells lab tables and syringes behind the old rail yard, past Dmitri's truck. Until Ron has sent you, the Professor only sells "ferns".
- **The lab isn't in your place from the start.** Buy the **lab table** ($450) from the Professor. It arrives as a flat-pack box at your door, like Bolt & Brick furniture: carry it in and put it up anywhere in your place (hold E on it later to move it).
- **Cook at the lab table.** Press E with 1 fresh whey and 2 syringes in your bag to make 3 doses of steroids (syringes come in twos, $12). Cooking adds a little personal heat.
- **Sell them.** List steroids on Flexlist and Brock, Gary and Priya will order them. Each dose sells for about $90 and grows a customer more than anything else. Steroids are contraband, so the usual rules apply.
- **Past the max.** Steroids are the only thing that takes anyone past full strength. Customers who buy them can grow up to 150 (protein still stops at 100), and the biggest of Brock, Gary and Priya send a new size text at 115. Juiced customers draw more heat. For you, F takes a dose once you're an Absolute Unit who has had today's protein (before that it eats normal product first). Each dose is +12 straight away, up to 150. Your HUD shows **JUICED**, the juice wears off twelve times faster than normal muscle, and officers come for you even sooner (up to 3.5× suspicion). The look past full size is a stand-in for now: the body keeps stretching up to 30% further.
- **Hidden anger.** Only the aggressive stuff fills a hidden anger meter (0 to 100), for you and for customers alike: a steroid dose +30, a peptide vial +8, a unit with Ancient Creatine Crystals +8 or Beetroot Powder (it's a pre-workout) +4, and +5 per step of Pump Dust (a scoop counts twice). Plain protein, eggs and milk never make anyone angry, so nobody rages until you start selling the hard stuff. It drains by 1 an hour. Nothing happens when someone is angry yet, and you can't see the meter. That comes later.
- **What anger does to you.** Over 50 your hands shake too much for delicate work: no packing, blending, pouring at the sink or cooking at the lab. Over 60 you can only deal with someone who is also over 60. Everyone else backs away. Over 75 you visibly shake (the camera wobbles), and officers notice you 1.75× faster, even with nothing on you. At 100 you **lose control** for 40 seconds. You sprint 35% faster, and any officer who tries to search you is flattened for 6 seconds instead (+5 district heat each, and he remembers you). You can't deal or do anything fiddly. Afterwards you crash down to 40 anger.
- **Testing anger:** press **F9** (editor and development builds only) to open the development menu. It shows your anger, and has buttons to add 10, 25 or 50, set it to 55, 65 or 80, calm down to 0, or jump to 100 and lose control.
- **Raging customers kick off.** An Angry customer sometimes loses it (5% per game hour), and a Raging one often does (30%). They storm off to the nearest Ministry billboard or officer within 30 m, their name tag turns red and shouts RAAAGH, and they text you about it. It adds district heat (double for going after an officer). The fun part: up to 2 patrolling officers within 40 m drop everything to break it up, **even mid-chase**. They don't watch anyone on the way, and they stay about 12 seconds taking statements. If an officer reaches the fight, the customer is questioned and loses half their gains. Either way they calm down a bit. Each customer can do this at most once every 6 game hours.
- The book's spot (5.5, 113.5) and the Professor's spot (71, 47) are set in ProgressSettings. Tell us if either is inside something.

## New: heat and muscle change how officers see you

- **The hotter you are, the further officers notice you.** At 0 heat they spot you at 14 m, as before. At 50 heat it's 21 m, and at 100 heat it's 28 m. They still need a clear line of sight, so buildings and walls block them as before.
- **The bigger you are, the sooner they come for you.** Suspicion builds faster the more muscle you have: 1.75× at half muscle and 2.5× at full. (Toned players keep at least the old 1.35×.)

## Movement and footsteps

- Walk from Main Street to the pavement, across Willow Green, through the rail yard and into Edda's kitchen. Listen for asphalt, concrete, grass, gravel and wood. Try crouching, sprinting, walking into a wall, and standing still.
- Sprint through puddles during or after rain. Look down for expanding ripples. The sound should change on wet patches and stay dry indoors.
- Jump while running. Check that steps pause in the air and the knees bend on landing. Keep sprinting to hear breathing build, then let it recover. Compare the weight of a starter character's footsteps with a strong character's.
- Under **Settings** > **Picture**, move Camera bob from 45% to zero. Check that bob and landing dip stop, including after relaunching. Effects controls movement sounds. Check the camera during emotes, workouts and bike rides.
- In co-op, listen for the direction of the other player's steps as they pass you.

## Weather

- Check the phone home screen for the current conditions and the next change. On day one, expect a clear morning, cloud building from noon and a shower from 16:00. Weather changes gradually over about half a game hour. The streets take longer to dry.
- Walk down Main Street in the rain and go indoors. Check that puddles stay outside and the sound softens. During thunderstorms, look for a brief glow in the clouds followed by distant thunder. The Ambience slider in the settings controls weather sounds too.
- In Unity Play Mode, select DayNightLighting, enable Preview and change Preview Weather and Preview Hour. Turn Preview off to return to the shared clock. The phone always reports the game forecast.
- In co-op, compare conditions and the phone forecast after joining in the middle of a shower. Save and continue to check the same time and weather.
- Fixed: the version you download had no fog at all. Foggy mornings, rain, the sewers and the start screen now have the haze they were made with, and the letters on far-off signs fade with their boards.

![A foggy street, before and after](images/fog-street.png) ![The sewers, before and after](images/fog-sewers.png) ![The start screen, before and after](images/fog-start.png)

## Music that follows the action

- **Day and night.** By day you hear the usual tune. Around sunset it changes to finger snaps, plucked notes and a lonely vibraphone, and back again after sunrise. To hear it quickly: **F9**, then **Skip to curfew**.
- **Drums mean trouble.** Soft drums start when an officer near you gets suspicious. In a chase the tune gives way to drums and strings, and the closer he gets the louder and busier they are. They ease off when he loses sight of you.
- **Hiding.** In a bin, on a yoga mat or under water only a heartbeat is left. It beats twice as fast while an officer is close.
- **Getting away.** Lose them, or make it home, and you hear a short victory tune. Then the music starts from the top. No victory tune if you're searched or arrested, or if the chase lasted less than two seconds.
- An undercover officer gives himself away by his clues, never by the music. The drums start when the moustache comes off.
- In co-op everyone hears their own chase. The Music slider controls all of it.

## Neighbourhood audio

- Under **Settings** > **Sound**, turn Music down and listen near Willow Green and Edda's farm. Listen for occasional birds in daylight and crickets after dark. Step inside the farmhouse and back out to check the fade.
- Walk past the Maple Heights fountain and turn around. The water should pan with the view. The rail yard has a low machinery sound. Check that phone messages and police cues remain clear.
- Set Ambience to zero. Music, UI and effects should still play. Check that the slider stays at zero after relaunching, then restore it to 50%.

## First-person hands

- Walk, sprint and look down. Check the arm swing, shirt, trousers and shoes. Compare a starter character with a muscular one and try long sleeves.
- Use the wheel to cycle occupied backpack slots and empty hands. Keys 1–9 toggle slots and 0 clears the selection. The highlight controls the held visual only. F still uses the game's automatic food selection.
- Hold C and release over a wave, middle finger or flex. The item should disappear, the gesture should play in first person and the item should return without moving the camera.
- Eat with F or D-pad up. Eggs, bars and powder crunch as they reach your mouth, milk, shakes and vials go down with a gulp, and a controller gives a light tap for every bite. It should stay pleasant when you eat ten in a row.
- Complete a handover. Check that the product goes out before cash comes back. A rejected sale should never show payment.
- Look down with empty hands and compare the relaxed arms with the garage mirror. Looking forward should leave the view clear, including during a standing search or ordinary interaction.
- Select an item in front of the mirror. Only the carrying arm should rise. Check that another player sees the same item, including the outer packaging of disguised items. Press 0 and check that both hands return to the sides.
- Try a bench set and cycling. Look for duplicate arms or a missing head in the full-body views.

## Police chases

Get a patrolling officer's attention with the middle finger emote, a witnessed sale, or a curfew violation. The red **POLICE CHASE** panel shows the number of officers after you and the distance to the nearest one who can see you. They run straight at you and leap as soon as they are close enough. Keep sprinting or change direction. Other patrols who spot you can join in.

- Round a corner and keep moving away from the last place they saw you. Officers check that spot and look around. The amber **OUT OF SIGHT** bar fills only while all pursuers have lost sight of you.
- Step back into view. The officer should give chase again. Staying visible for 25 seconds no longer ends a player chase.
- Hide for 7 seconds at zero heat or up to 12 seconds at maximum heat. A successful escape adds 10 heat once, even with several officers. Reaching a safe zone still ends pursuit without a fleeing penalty.
- Get chased just before 02:00. The day waits until you escape or are caught, and the end-of-day summary opens about three seconds later. A chase that lasts past 05:00 is called off. After 02:00 you are searched at most once: the officers leave you alone after that, so the day can end. Minister Thyme's broadcasts wait until nobody is after you, too.
- Officers don't stop to wind up. From about 3.5 metres they leap at a full run, and **DODGE!** appears as they take off. Step sideways within about a quarter of a second and they fly past, land on their stomach and need 1.65 seconds to get up. They can't steer in the air, but they do aim a little ahead of someone who is already moving. Other officers can still pursue you. If they fly into a wall they bounce off it instead of sliding. After getting up, an officer waits half a second before leaping again.
- Let a tackle connect. Strength gives you a chance to shrug it off, up to 75% at maximum regular strength. Otherwise you fall and the normal search and contraband rules apply. In co-op, check that only the pursued player's HUD shows the warning. A player who joined should have as much time to sidestep as the host.
- Look at a tackled player from outside, scrawny and at full muscle, on the road and next to a kerb. The body should lie on the ground, without floating or sinking in: on the back when hit from the front, on the stomach when hit from behind, and clear of a wall behind them. In first person you should see the officer climb off you, without your own shirt filling the view.

- Listen to a tackle: a dull blow when he hits you, and a heavier thud about a third of a second later when you hit the road. A controller shakes on both. A shove sounds softer, and a tackle you shrug off is one blow without the thud.

![An officer leaping at a player](images/tackle-leap.png)
![The player on their back, the officer getting up](images/tackle-down.png)

## Relationships and memory

The crew shares a reputation with each customer and passer-by. Look at someone up close to see their standing. Check the offer panel or a known customer's Contacts card for what they remember. Loyalty still tracks order frequency, referrals and story progress.

- Use **C** to wave at a civilian who can see you. Waves can improve the relationship once every 24 game hours. A wall should block recognition.
- Complete a home delivery on time, leave the area, and walk back into the customer's view. Friendly buyers can wave first. Keep showing up to become trusted.
- Flip someone off, leave and come back. They can scowl on sight. Even a trusted buyer takes four game hours to cool down. A wave cannot cancel that reaction.
- Miss an accepted order or charge greedy prices. Look for a change in their next greeting. Fair sales, prompt orders and time help repair a bad relationship.
- Compare street offers. Friendly buyers are more likely to buy and less likely to report the crew. A neighbour who dislikes you is more likely to report a handover they witness.
- Save, reload and check the same people. Starting a new game clears memories. Older saves retain loyalty and start with blank memories.

## Day and night

In Unity Play Mode, select **DayNightLighting** in the Hierarchy. In the Inspector, enable **Preview** and drag **Preview Hour** from 0 to 24. This changes the local lighting only. Orders, curfew and NPC schedules continue on the game clock. Turn Preview off to follow the clock again.

Check Willow Lane at 07:00 for warm morning light and at 19:30 for sunset and the streetlights. Look again at 22:00 and after midnight. Windows should go dark at different times, while the road stays lit until 06:30. Check that the moon and clouds move smoothly across midnight.

## Home deliveries

After Kevin's introductory job, look for a text asking you to ring the bell. Accept it and choose **Show on map**. Follow the waypoint to the porch, get off your bicycle and look at the front door. Before the window opens the prompt shows the return time. When the green light comes on, press **E** or the west gamepad button. Wait for the customer, then interact with them to hand over the order.

On-time deliveries add 10% on Willow Lane, 15% in Maple Heights and 25% in Crown Park, rounded to the nearest dollar. The later addresses appear as their districts open. The grace period still allows a sale but costs you the delivery tip. Watch for regime loyalists facing the handover. They can report you if they have a clear view.

## New: hand the goods over yourself

- **Every sale is now a handover.** That includes meeting a regular for their order and selling on the street. Press E on the buyer, and a screen opens with your bag on the left and theirs on the right.
- **Drag a stack across** to pass as much of it as they're getting, or **click a stack to pass one unit** (on a gamepad, select it). Click something in their bag to take it back. Give the wrong thing and they'll say so. Once they have everything agreed, the sale goes through.
- On the street you pick what, how many and the price first, then hand it over. They decide once it's in their hands, and if they say no, it all stays in your bag.
- **Watch your back.** While the handover screen is open you count as dealing. An officer who sees it gets suspicious four times faster than for carrying, and you gain heat while he watches. When he reaches you, **anything illegal on you, packed or not, means jail** (and a fine). If you're clean by then, you're fine. Day one's story keeps its gentler rules.
- Esc, or walking more than 5 m away, calls it off.

## New: stories that grow with your customers, and crew posters

**The regulars' stories now follow their muscle.** The first text of each story still comes at 30 loyalty. The second also needs them to have put on **15 muscle** from your stuff, and the third **35**. Keep them supplied or the story waits. Contacts says `(needs to grow)` when that's what's holding it up.

**Size texts.** As a regular grows on your product (20, 45 and 75 muscle), they text you about how life is reacting: Brock can't fit through his door, Mildred puts an officer on a bus shelter, Gary's uniform comes in size HONESTLY. Saves keep how many they've sent.

**Crew posters.** Walk up to one of the regime's street billboards and press E: **$10** from the crew pot pastes a crew slogan over it, in orange ("PROTEIN BUILDS REBELLION!", "DO YOU EVEN LIFT, MINISTER?").
- Each poster up makes people on the street less loyal to the regime, so they report you less (12% per poster, down to 40% of normal).
- Each one also warms the district by 0.4 heat per game hour, and pasting one costs 8 heat. An officer who sees you do it comes straight over. You get +3 rep per poster.
- The Ministry's painters cover each poster after 10 to 30 game hours (sooner when the district is hot), and text the crew about it.

## New: peptides

- At **Supplier** rank Dmitri texts you about his cold box: **peptides**, $32 a vial, two a day to start. They keep 4 days, so put them in the fridge.
- **Nobody buys peptides on their own.** List them on Flexlist and customers who can afford it (not Kevin) add one or two vials to a protein order: "Oh, and 2 vials of peptides. $150 extra for those." Regulars ask more often; a steep Flexlist price puts them off.
- Bring **both** to the meeting: without the vials there's no deal at all. Runners take both from the fridge or neither.
- On the street, pick your protein and tap **+ PEPTIDES?** to put vials on top. Offering peptides alone gets you "Nobody buys those alone".
- They're extra effective: a vial builds more muscle than anything else and lasts three days, and the protein bought with it builds 50% more. They also draw the heat of a tub of whey and then some, and big buyers get questioned.
## New in 0.1.34: the regulars' stories

Each of the eight regulars now has a story, told in three texts as they come to trust you: one at **30 loyalty**, one at **60** and one at **90**. The last text comes with a thank-you:

| Regular | Their story | The thank-you |
|---|---|---|
| Kevin | Bulking for a beach in November, and a philosophy society vote on whether gains are real | $60 |
| Officer Gary | A secret bodybuilding show at the old ice rink | Some reports get lost: district heat -25 |
| Granny Mildred | Water polo against the Ministry's Over-80s Kale Squad | Word gets round the pool: +30 rep |
| Brock | His first leg day, and the old gym | The underground gym opens: +40 rep |
| Priya | The library, and someone who knows she runs | $70 |
| Serenity | Mindful Lentil Flow becomes Mindful Gains Flow | $90 |
| Terry | The under-9s against the vegan academy | The other parents want in: +35 rep |
| Dolores | The kale plant's night shift | $60 |

**Contacts** shows how far into each story you are, for example `story 1/3`. Saves keep it. In an older save, a loyal regular catches up one text per deal.

**Please tell us:** did you want to raise someone's loyalty to see what happens next? Which story was the funniest, and which fell flat?

## New in 0.1.33: street events and five new decrees

**Street events.** From day 2, on about half the days something is going on in the Burrows. The **Burrows Residents** group chat texts you about it in the morning, with what it means in brackets. It lasts the day.

| Event | What it does |
|---|---|
| Kale Pride Parade | 2 more officers out, but they're friendlier (busy waving flags) |
| Drizzle | Officers are friendlier (they're under the bakery awning) |
| Quota Day | Fines +75%, officers jumpier |
| Rookie Training | 1 more officer out, officers jumpier |
| Kale Sale | Co-op packaging 40% off: a good day to stock up |
| Hen Strike | Eggs cost 40% more at Edda's, and she sells fewer |
| Minister's Birthday | Curfew at 20:00 |
| Power Cut | The blender is much harder to hear, and officers are a bit friendlier (their radios are down) |
| Rival Crew | A van sells "Muscle Milk" by the school: 40% fewer orders today |

**New decrees** Minister Thyme can pick:

| Decree | Effect | More likely after |
|---|---|---|
| Egg-Shaped Objects Ordinance | Officers search harder for eggs | Selling eggs |
| Lentil Levy | Co-op packaging costs 50% more | Packing a lot |
| Citizen Informant Bounty | Officers are jumpier | Doing many deals |
| Sleeve Mandate | Fines +50% | Arrests |
| Powder Registry | Officers search harder for whey | Selling whey |

**Fight a decree.** From Supplier, the Decrees app has an **Envelope for Clerk Parsnip** button on every active decree: $300 of crew cash and he "misplaces" its paperwork, so the decree is gone. He takes one envelope per decree: after that, not until Minister Thyme issues the next one.

Saves don't change. A loaded game gets the same event for that day.

**Please tell us:** did an event ever change your plan for the day? Is any of them never worth noticing?

## New in 0.1.32: the story, in chapters

After your first sale, Big Ron's chat no longer shows his plan but the **chapter** you're in, with Ron's goals for it. Finish them all and Ron says so, **Minister Basil Thyme** goes on TV about you, and a little later Ron starts the next chapter.

| Chapter | Ron's goals |
|---|---|
| 1. The Lock-Up | Pay back his $500, paste a crew poster, become a Hustler, buy the big garage |
| 2. The Garage | Get the blender, name your own brand on Flexlist, become a Supplier |
| 3. The Network | Have two runners, become a Distributor, bring home a crate, become a Kingpin |
| 4. The Resistance | Get the Ministry's grip down to half, become a Liberator |
| 5. Protein Liberation Day | Tell the town the truth on air, get a crate from the Minister's freezer home, put 20 portions on the long table, get every customer jacked |

**Three new ranks:** **Distributor** at 500 reputation (a third runner), **Kingpin** at 1,000 (a fourth runner) and **Liberator** at 2,000. Each has its own Ministry slogan on the rank-up banner.

Saves don't change. When you load a game, the chapters you already finished pass quietly, without Ron's texts or the TV.

**Please tell us:** did the chapter goals give you something to aim for after paying Ron? Did Thyme's broadcasts come at good moments?

## New in 0.1.31: The Kevin Job

The first day is now a story mission instead of a list of tips. Big Ron has a job for you: Kevin, a philosophy student bulking for the beach (it's November), needs eggs by tonight. Every step of the job teaches one part of the business, and Ron tells you what to do next in his texts.

- **The morning.** The Ministry wishes everyone a happy Protein Ban Day. Then Ron texts: come to the yard.
- **The job.** Meet Ron for the loan, get eggs from Granny Edda, get silken tofu from Fern at the Co-op, hide the eggs in the tofu at the workbench, put eggs on Flexlist, and get Kevin his eggs. Each time, Ron texts about the next step a few minutes later, and the marker on your screen shows the way.
- **Kevin texts first.** While the job is on, nobody else orders until Kevin has.
- **Ron's asides.** On the way to Edda, Ron dares you to do a set on his bench in the yard. Once you have eggs, he tells you to eat one (F). Do it and he answers.
- **Ron watches your back.** Walk near an officer with eggs in the open and Ron calls you to hide.
- **The checkpoint.** The first time you walk through the checkpoint with packed goods and nothing in the open, the officer always checks you, and the packing always holds.
- **The first day is forgiving.** Until your first sale, packed goods always get through a search, and goods in the open are taken without a fine, heat or a cell.
- **The ending.** Once the job is done, Ron welcomes you to the business, and a little later points out someone by the lock-up with binoculars.
- **Ron's chat** shows the job's steps in Ron's words instead of Ron's Plan. Paying back his $500 is still the last step.
- **Skip it.** On the character screen, the **DAY ONE** button switches between **Big Ron's job** and **I know the drill**. With "I know the drill" you get the old welcome texts and tips. Your PC remembers your choice. In co-op, the host's choice decides whether Kevin goes first and whether searches are forgiving.

Saves don't change. A save from before your first sale picks the job up where you are.

**Please tell us:**

- Did you always know what to do next without opening the phone?
- Did anything feel like a tutorial rather than a job for Ron?
- Was the walk-by call too late, too early, or did you never get it?

## New in 0.1.30: raids

Minister Basil Thyme, who runs the town, now comes to your home in person. He has a tall hat, two officers and no sense of humour.

**When he comes.** From day 3, between 8:00 and 20:00. While the heat of anyone in the crew, or of the Burrows, is 45 or more, the Ministry builds a case. After about three hours of that, a raid follows. The case shrinks slowly when you keep quiet, and after a raid you get at least a day off.

**Nosy Nigel.** He sits next to the lock-up with binoculars and a notebook. He writes down what he hears and sees: a running blender (worse after curfew), and goods in plain sight in your backpack. Talk to him to see how full his notebook is. For a little cash he eats a page. His price goes up every time.

**The warning.** Big Ron texts you and a countdown starts: one minute. The bar at the top shows what's still in the open. What you can do:

- **Hide it.** There's a loose floorboard inside the door of the lock-up, and one in the garage. It holds four stacks. Nobody looks there during the first raid, but every raid it survives makes the next one riskier.
- **Pack it.** Packed goods may get past the officers, just like in a street search.
- **Carry it out.** They only search people who are home. Officers on the street still check you.
- **Wipe the blender.** A dirty or running blender is evidence. It gets dirty every time you use it.

**The search.** Thyme's squad walks in and goes through the fridge, the blender and everyone who is home. Storage is shut while they search. If you leave during the search, it counts as running away.

**The verdict.** Nothing found: your heat drops a lot, and the Burrows' too. Something found: they take it, you pay a fine and your heat goes up. A big find (9 or more) means a bigger fine, and the person carrying the most goes to jail.

Going to bed doesn't stop a raid: they search before the day ends.

![The warning](images/raid-warning.png)
![The search](images/raid-search.png)
![The verdict](images/raid-verdict.png)

Please tell us:

- Was one minute exciting, too short, or too long?
- Did raids come too often, or not often enough?
- Did you use the floorboard, and did you pay Nigel?

## New in 0.1.29: a real shop screen

The tables at the Green Leaf Co-op are gone. **Cashier Fern** now stands behind a counter in the middle: press E and buy everything the co-op sells from one screen. **Granny Edda** and **Dmitri** use the same screen, each with their own look.

- Every product has a card with its price, what it's for, how many you carry and how many are left today.
- Use the buttons on a card to fill your basket. The receipt shows the total, your cash afterwards and whether it fits in your backpack. **PAY** buys the whole basket at once, or nothing if something's wrong.
- At the co-op, the receipt warns you before you buy so much packaging that Fern gets suspicious (more than 20 a day).
- Dmitri shows his goods from the start, but they're locked until your street rep is high enough.
- Gamepad: d-pad to move, A to press, Y to pay, B to leave.

**Please try:** shopping at all three, buying more than fits, and shopping with a gamepad. Is anything hard to read or find?

## New in 0.1.28: more additives

Besides Pump Dust there are now six other things to put in a batch. The blender asks **Anything extra?** when you carry any: one additive per batch, or nothing. Each one helps and most have a catch.

| Additive | Where | Good | Bad |
|---|---|---|---|
| Beetroot Powder | Green Leaf Co-op, $3 | 30% less heat per deal | -8 grade |
| Cinnamon | Green Leaf Co-op, $3 | customers pay 10% more | only the price |
| Oat Fibre | Green Leaf Co-op, $2 | one more unit per batch | -20 grade |
| Bee Pollen | the two beehives at Granny Edda's farm | +25 grade | rare |
| Ancient Creatine Crystals | old gym lockers: the rail yard and the west alley | always at least Smooth, +6 loyalty for a good deal | rare |
| Glow Moss | drains: behind the co-op and in the south-west alley | half the heat per deal | packed goods glow, so searches find them more often |

- Cashier Fern sells the co-op's three under **Baking aisle**. You can buy as many as you like.
- The others glint when there's something to take: press E for one, sometimes two. A place you've emptied fills up again after three days.
- The additive stays in the goods, also when you blend that powder into shakes or bars. Your backpack shows what's in each stack.
- Officers don't mind any of them. Saves from 0.1.27 still load.

**Please try:** finding one of the hidden spots without looking at the table, a batch with Oat Fibre, and walking through the checkpoint with Glow Moss goods. Is one of them always the best choice, or never worth it?

## New in 0.1.27: Pump Dust

Dmitri, at the old rail yard, now also sells **Pump Dust**: a glowing pink powder, $10 a pinch. Officers don't know what it is yet, so you can carry it openly. With some in your backpack, the blender asks how much goes into the batch: **none, a pinch (1) or a scoop (2)**. Any batch can have it: powder, shakes or bars. Pink goods still need packing like the clean ones, and your backpack says which are pink.

**One scoop or two pinches and a customer is hooked.** Hooked customers order more often, mind high prices less (double the normal price still never sells), and ask for **the pink one** by name. Contacts and the order show the dose they want. A deal takes the right dose from your backpack by itself, and customers who aren't hooked get your clean goods first. So to hook someone, carry only pink.

**The catch:** after about four pinches, or three scoops, only **a scoop** will do. Deals build half the loyalty, and the wrong dose builds none. If a hooked customer goes **two days** without it, or you don't show up for a pink order, they panic: you lose loyalty and the district heats up. Give them a dose to calm them down, or wait until they're over it.

Saves are version 16, and older saves still load with nobody hooked.

## New in 0.1.26: set your own prices

**On Flexlist** every listing has a price you can change: **-5, -1, +1, +5**, or type a number. **Normal** puts it back, and a normal price follows the day's trend. Customers then order at your price. The more you ask above normal, the fewer of them text: at 25% more about two in three still do, at 50% more about one in three, and at **double the normal price or more nobody ever does**. Below normal they come back sooner. The card tells you how buyers feel about it.

**In a text**, set any price before you press **ASK** (this replaces +10% and +25%). The phone says how they'll probably take it: a good chance, could go either way, a long shot, or way too much. Loyal customers and hagglers mind less. You can ask once per order. If they say no, their own offer still stands, but ask for **way too much and they walk away**. It counts from the normal price, so a high price on Flexlist leaves less room to ask for more.

Special orders keep their fixed price, and street offers keep their three prices. Saves are version 15, and older saves still load with normal prices.

## New in 0.1.25: special orders

Customers who trust you (about two on-time deals) sometimes text a **special order**: 1 to 3 more than they usually buy, for **tomorrow**, in a 3-hour window. You have 4 in-game hours to say yes or no, and there's no haggling. On time pays the price **plus 40%** and a big loyalty boost. Late means no bonus. Not showing up costs a lot of loyalty. If they like something from the blender and it's on Flexlist, that's what they ask for, so plan tomorrow's batch. The special price is agreed the day before, so today's trend doesn't change it.

## New in 0.1.25: what's hot today

Every morning **Flexlist Trends** texts you what the market wants. Most days one product is hot: it sells for more and customers who like it order it more often. Some days are risky (sniffer dogs: more money, double heat) or flooded (eggs everywhere: 25% less). About one day in five is quiet. Flexlist shows today's trend at the top and the day's price on each listing, and the street offer shows it too. Use it to decide what to make at the blender in the morning. Saves are version 14.

## New in 0.1.24: shakes and protein bars

The blender makes more than powder now. Press **E** on it and pick what to make with **left / right** (A/D, arrows or the d-pad), then click to start.

- **Protein shakes:** 2 milk and 1 dozen eggs make **3 bottles**. Only two steps: fill and blend, no drying. They **spoil in a day**, so make them in the morning and sell them the same day. Pack them in oat-milk cartons, like milk.
- **Protein bars:** 1 tub of whey (or your own homemade powder) and 1 dozen eggs make **4 packs**. Fill, blend, then bake under the lamp. They keep for two weeks and come out **already wrapped as Kale Krunch bars**, so there's nothing to pack. Make lots of them and the Ministry starts reading wrappers too.

A really good batch (85 or more) makes one extra. The quality sets the price, as with powder. Serenity, Kevin, Brock and Mildred order shakes; Priya, Dolores, Terry and Gary order bars. List them on **Flexlist** first, once the crew owns the blender. Saves are version 13, and older saves still load.

## New in 0.1.23: make your own protein powder

**Buy it.** Bolt & Brick sells a **blender setup** for **$250**, once the crew owns the big garage. It comes flat-packed like other furniture and only goes up **in the garage**.

**Make it.** Bring **4 fresh milk** and press **E** on it. Three steps, all with one button (click, Space or A):

1. **Fill:** hold to pour and let go at the green line. It pours faster the longer you hold.
2. **Blend:** hold for speed, let go to slow down, and stay in the green zone, which wanders. Too fast cooks the mix.
3. **Dry:** take it out when it's golden, not before and not after.

You get **2 tubs**, or **3** for a really good batch (85 or more out of 100). The quality sticks to the tub: gritty sells for 25% less, smooth for 15% more and legendary for 30% more.

**It's loud.** An officer in earshot gets suspicious and comes for you if you keep going: let go of the button until they've walked on. After curfew it carries much further and the whole street complains. One of you can blend while another keeps watch or sells. Leaving halfway wastes the milk. The Blender Licensing Law makes each batch cost a fee.

**Your brand.** With the blender bought, **Flexlist** has a **Your brand** card: type a name and pick a flavour. Double chocolate sells best but smells (more heat), kale sells worst but hardly anyone notices. Customers ask for it by your name. Remember to press **List it**. Pack it in rinsed kale smoothie bags, like whey.

Older saves load as before. Saves are version 12.

## New in 0.1.22: M for map

Press **M** to open the phone directly on the **Map**. M again puts the phone away; from another app it switches to the map. The back arrow or Esc goes to the home screen as usual.

## New in 0.1.21: zooming the map

The **Map** app can zoom: use **+** and **-** under the map (1x, 1.5x, 2x, 3x, 4x) or the **mouse wheel** over it (it zooms towards the cursor), and **drag** to move around when zoomed in. **ME** zooms to where you are, **WHOLE MAP** goes back to the full view.

Customers with **accepted orders** now stand on the map **where you meet them**: a little figure in their colour with their name and the time. Picking a deal under the map (or SHOW ON MAP in a conversation) sets the waypoint and zooms in on that meetup.

## New in 0.1.20: phone apps

The phone opens on a **home screen** with the clock and a grid of **apps** instead of a row of tabs: Texts (with a red badge for unread texts and orders to answer), Map, Contacts, Decrees, Rank, Crew, Bolt & Brick (the catalogue) and the **Onion Browser**. Tap an app to open it. To leave an app, use the **back arrow in the top left** (or Esc): in Texts it first goes back from a conversation to the list, then to the home screen. Esc on the home screen puts the phone away.

**Flexlist** now looks like a real (dodgy) website in the Onion Browser: an address bar, a green banner, links, and a listing card for each product with a picture, the price, how many buyers you know, whether it's LIVE, and a List it / Take down button.

## New in 0.1.19: Flexlist, the website on your phone

Customers only text about what you've **put up for sale**. Open the phone (Tab), go to the new **WEB** tab, and you're on **Flexlist** ("definitely a gardening forum"). Each product shows roughly what it sells for and how many customers you know want it. Press **LIST IT** to put it up: customers who want it start texting. Press **TAKE DOWN** to stop new texts about it (orders already agreed still stand).

A new crew has nothing listed, so nobody texts until you list something: list **Eggs** and only egg customers text, asking for eggs. Whey stays locked until Dmitri trusts you. Ron's Plan has a new step, "Put it up for sale on Flexlist", and Ron mentions it on the first morning. Anyone in the crew can change the listings.

Older saves start with everything listed, so nothing changes for them. Saves are version 11.

## New in 0.1.18: start broke, meet Big Ron

**You start with $0.** Big Ron texts on the first morning: come and see him. He holds court in the **yard behind the lock-up**, in off Cross Street (on the phone's MAP as **BIG RON**): a big man in a purple tracksuit with a gold chain and shades, by the bins, with a cooler and a plastic chair. Walk up and press **E** to ask for the loan. He hands over **$200** and wants **$500** back by the end of day 7 (a week counting the day you meet him). The rest is "for his trouble". Anyone in the crew can do it, once; Ron texts the whole crew when it's done.

Ron's Plan now starts with **Come and see me for a loan**. You still pay him back at his envelope in the lock-up; press E on Ron afterwards and he just reminds you. Until you've met him there's nothing owed, so no deadline can pass.

Older saves keep their loan as it was. Saves are version 10.

## New in 0.1.17: a lock-up to start, a garage to buy

**You start small.** The crew now begins in **Lock-Up 7**, a cramped corrugated shed on the main street just south of the big garage (look for the orange door frame and the sign). Everything you need for day 1 is inside: Ron's rickety workbench with its shelf, the fridge, the sink, the bed, the crate gym, Big Ron's envelope, the wage tin and the cash drop. It's tight. That's the point.

**The big garage is for sale.** Its roller door is down with a red FOR SALE sign. Press **E** at the sign (or buy it on the phone) for **$500** of crew cash, once Big Ron is paid off and you're a Hustler. The door goes up and the garage counts as home: you can sleep there, it's safe at curfew, and you can carry your furniture over (hold **E** on a piece) or fill it with new things.

**No more upgrade board.** The phone has a new **SHOP** tab: the **Bolt & Brick Hardware** catalogue, paid from crew cash. Gear works at once (fridge seal kit, hiking rucksacks, Lookout Lenny, the forged permit). **Furniture comes flat-packed**: it's left in a cardboard box outside the lock-up door. Press **E** on the box and you carry the piece, like moving furniture: put it up anywhere at home where it fits. The first one is the **folding packing table** (the old third packing spot), with its own packing spot C.

**More things move.** The bed and the crate gym can now be moved too (hold **E**).

**Older saves.** If your crew had any progress (reputation, Ron's money, plan steps or upgrades), you keep the garage for free and everything stands where it stood; a bought third packing spot becomes the folding table, already put up. A save with no progress starts in the lock-up. Saves are version 9.

## New in 0.1.16: move your furniture

The garage workbench (with its packing spots and the shelf under it) and the fridge can now be moved. Look at one and **hold E**: a see-through copy follows your look across the floor, green where it fits and red where it doesn't. **R** or the mouse wheel turns it, **E** or a click puts it down, right-click or Esc cancels. You can walk around while you carry it. It has to stay inside the garage, keep the doorway clear and not overlap anything, and nobody can be packing at it. Goods stay on the shelf and in the fridge while you move them. Where you put things is saved. Tap E still uses the bench or fridge as before.

This is the first step towards buying furniture and bigger places: please tell us how moving things feels.

## New in 0.1.15: pour it out by hand

At the sink, oat milk and kale smoothies are no longer poured out with one press. Press E and you're looking down into the sink with a carton in your hand: **hold the mouse button and move up** to tip it (or squeeze RT). A full carton pours at a small tilt; the last of it only comes out when you tip it right over. Tip it too hard and it splashes all over the counter (just a mess). When it's empty it gets a quick rinse and goes into your backpack as a rinsed carton, and the next one comes up. Esc stops; the rest stay full.

## New in 0.1.14: a cartoon street

The street got a chunky cartoon look: warm asphalt with patches and manholes, bold yellow and white lines, zebra crossings at the junctions, chunky kerbs, and fat teal-and-gold street lamps that glow at night.

**No more floating text.** Names, places and prices no longer hover in the air. Walk up to something and look at it: its name shows under the crosshair (a customer, Granny Edda, a sink, a deal spot when you look at the ground there). Officers show a chunky **!** over their heads instead of "?" and "!" text: small and yellow while they wonder, big and red when they've seen you, orange and spinning while they search. Tell us if anything you needed to read is now missing.

## New in 0.1.13: Big Ron shows you the ropes

Big Ron is now your guide. On the first morning he sends three short texts. After that he texts a tip **when it becomes useful**: the first time you carry unpacked goods, buy oat milk that needs pouring, have packaging to stock, pack your first unit, get an order you can fill, make your first sale, see your heat climb, near curfew, land in a cell. Each tip comes once (your PC remembers, even across games), and only one unread text at a time, so they don't pile up.

**Ron's Plan.** Open Big Ron's chat on the phone (Tab, TEXTS): at the bottom is the crew's checklist. Buy from Edda, get packaging at the co-op, pack a unit, sell to a customer, pay back his $500. Steps tick off for the whole crew as anyone does them, and the next one is highlighted.

Once the plan is done, Ron stops teaching and starts commenting: new decrees, rank-ups, a district crawling with officers.

## New in 0.1.12: the crates are gone

The crates of empty wrappers (in the garage, in Edda's kitchen and at Dmitri's truck) have been removed. All packaging now comes from the **Green Leaf Co-op**: silken tofu for eggs, oat milk (poured out) for milk, kale smoothies (poured out) for whey. Empty tofu boxes, cartons or bags you had in an older save turn into silken tofu, rinsed cartons and rinsed kale bags when it loads, one for one. Decrees that raised wrapper prices now raise the co-op's prices.

## New in 0.1.11: real groceries as packaging

**The Green Leaf Co-op.** A health-food shop on Main Street (east side, just south of the billboard; **CO-OP** on the phone map) sells **silken tofu**, **oat milk** and **kale smoothies**, 5 at a time. It's legal, but dearer than the crates' empty wrappers. Buying more than 20 items in one day gets you noticed: Cashier Fern talks, and every extra item adds a little heat.

**Pour it out.** Oat milk and kale smoothies are full. Take them to a **sink** (the one by the garage door, or Edda's kitchen) and press **E**: you pour 5 out at a time (*glug glug*) and keep the rinsed cartons and bags. Silken tofu needs no pouring.

**Packing with real food.** Put rinsed cartons, rinsed kale bags or silken tofu on the bench shelf. The bench uses store-bought packaging first, and it fools officers better: **+20 packing quality**. Eggs packed in silken tofu get a new first step: **scoop** 12 holes in the tofu with the spoon (hold and sweep over each spot), then nest the eggs in the holes. Scoop too long and you go through the bottom, which costs points.

*(0.1.12: the crates of empty wrappers are gone, so the co-op is the only place to get packaging.)*

## New in 0.1.10: a real workbench with a shelf

The grey block in the garage is now a proper wooden workbench on an iron frame (one bench; packing spots A and B are both on its top, so two people can still pack side by side).

**The bench shelf.** Look at the shelves under the bench and press **E** to open the **bench shelf**: 12 slots shared by the whole crew, for **packaging only** (silken tofu and rinsed cartons and kale bags from the co-op). No raw or packed goods. The shelves start bare and fill up with boxes, cartons and bags as you stock them.

**The garage bench packs from the shelf.** At spots A and B, packing uses the empty packaging stored on the bench shelf, not the wrappers in your backpack. With nothing on the shelf the bench can't be used, so buy packaging at the co-op and put it on the shelf first. Finished packs go into your backpack as before. Edda's kitchen and spot X still use the wrappers you carry.

## New in 0.1.9: hired help

Your best customers can now work for you as **runners** who deliver orders while you pack, shop or hide.

**Getting runners.** Once the crew is a **Hustler**, any customer whose loyalty reaches 60 texts you an offer to run for you. Open their text and press **HIRE**; a few ask a small signing fee. A Hustler crew can have one runner and a Supplier crew two. While a customer works for you they stop ordering. Fire them from the phone (no refund) and they go back to being a customer, a little less loyal.

**Every runner is different.** Each one has speed, stealth and honesty, shown as dots. Priya is the fastest. Officer Gary (off duty) is almost never stopped, but if he is caught, the scandal brings a lot of heat. Granny Mildred is slow, but nobody searches a granny. Kevin is cheap and sometimes keeps some of the cash. Find out about the rest yourself.

**Paying them.** There's a **wage tin** on the shelf on the garage's north wall (press **E**). Put money in or take it out; it shows what's inside and tomorrow's wages. Each morning every runner takes their wage from the tin. If the tin can't pay, that runner stays home and texts you a complaint, and after **3 unpaid days in a row** they quit.

**Sending them out.** On the phone's new **CREW** tab you see each runner and what they're doing, and you can switch **AUTO** on or off, **CALL BACK** a runner or **FIRE** them. An accepted order has a **SEND RUNNER** button. On auto, a runner takes accepted orders nobody else is doing, about an hour and a half before the window opens. The runner walks to the garage fridge, takes the goods, meets the customer and brings the cash to the **CASH DROP** crate by the fridge. The money only counts once it's in the crate. By default runners take **packed goods only**; the CREW tab can let them take unpacked goods too, which is riskier.

**Risk.** Runners show on the phone map and text you as they go. They steer away from officers a little, the stealthy ones more. Officers can still stop and search them: unpacked goods are spotted fastest, packed goods less, and cash hardly at all. A caught runner loses the goods and cash, sits in a cell for a day and raises the district's heat. You can bail them out for $60 at the jail desk.

A recruiter for packers and chemists comes in a later update. For now, runners only deliver.

## New in 0.1.8: street rank, Big Ron's loan, whey and upgrades

This update gives you goals beyond tomorrow's orders.

**Street rank.** Every deal makes your name, with extra for being on time, packing neatly (85+) and happy customers. Street sales count too; an arrest costs you. The box above your muscle bar shows your rank and how far it is to the next one: **Scrawny**, then **Hustler** at 60 reputation, then **Supplier** at 200. Each rank-up gets a banner and a word from the Ministry. The phone has a new **RANK** tab with what each rank unlocks and a short goals list. The end-of-day summary shows your rank too.

**Big Ron's loan.** Big Ron fronted you $500 to get started, and he'd like it back by the end of **day 7**. Pay at the envelope pinned next to the upgrade board in the garage (press **E**). Part payments are fine, and the whole crew's cash counts. Miss the deadline and he adds 10%, sends a guilt trip and gives you three more days. It's never game over. Paying it off earns reputation and opens the first upgrades.

**Whey from Dmitri.** Reach Hustler and a trucker called Dmitri texts you. His truck is at the **old rail yard east of the wall** (DMITRI'S TRUCK on the map). Whey tubs cost $18 and sell for about $40 on the street. They never spoil, but carrying whey draws more heat. Gym types (Brock, Priya, Gary, and some citizens) want it.

**Kale smoothie bags.** Whey goes into kale smoothie bags: buy them at the garage crates or at Dmitri's truck. Packing is new: grab the scoop, dip it into the tub, and hold it over the scale to pour (let go to stop). Aim for 500 g, then click the pan (or **Space** / **Y**) to tip it into the bag. Drag along the top to heat-seal it, then click the label while it's straight. **Move a full scoop gently.** Swing it and powder goes everywhere: the bag scores lower, and a big spill leaves you **dusty**. Officers notice dusty people much faster, even with nothing on them. Wash it off at the sink in the garage or in Edda's kitchen, or wait a few hours.

**The garage upgrade board.** Next to Big Ron's envelope. Upgrades are shared by the whole crew, saved, and paid from crew cash:

- **Second-hand fridge** ($150, after the loan): the garage fridge keeps goods fresh twice as long.
- **Bigger backpack** ($200, after the loan): two more slots for everyone.
- **Lookout Lenny** ($180, Hustler): he texts when an officer comes near the garage.
- **Third packing spot** ($220, Hustler): a new spot X at the side table in the garage.
- **Forged permit** ($350, Supplier): once a day at the checkpoint, the guard treats you as a model citizen (as if your heat were zero), so you are searched less often and more gently.

## New in 0.1.7: Edda's kitchen

Edda's packing table has moved from the barn wall into her farmhouse. Walk in through the open front door (it faces the farm gate): the table with spots C and D stands against the far wall, and her crates of empty wrappers are by the south wall. Inside, officers can't see you packing, so it's the safest place to pack before the checkpoint. The phone map calls it EDDA'S KITCHEN. As Edda puts it: "Not in the barn, dear. The hens talk."

## New in 0.1.6: sell to anyone, a map, and texts by person

**Fixed: "I can't sell to customers who want to buy."** Two things got in the way. An unanswered order lapsed after two in-game hours (under two real minutes) and the pop-up only showed for 5 seconds, so orders disappeared while you were busy at Edda's. And a customer walking to the meeting spot turned back if an officer was anywhere within about 30 m of *them*, even a street away, and their text ("Abort. ABORT.") read as if the deal was off. It wasn't: they came back later, but nothing said so. Now you have three in-game hours to answer, with one reminder half-way; customers only check for officers once they are within 12 m of the spot (and "paranoid" ones look 20 m, not 30); and a spooked customer's text says when they'll be back and that the deal is still on.

**Sell to anyone.** About ten citizens now wander the town. Their name shows when you're close. Walk up to anyone, a citizen or one of your customers, and press **E** to offer them something: pick what, how many, and the price (**cheap**, **fair** or **greedy**). The host decides what happens:

- They **buy**: dirty cash on the spot. A stranger who buys may keep your number and start texting you orders, or pass it to a friend.
- They **say no politely**, or **get annoyed** and make a scene (your heat goes up a little).
- They **report you**: heat goes up and the nearest patrolling officer comes straight for you. Run, or hope you packed well.
- Everyone has secret tastes, a budget and an opinion of the regime. Offering something they don't like, or a greedy price, makes a no (or worse) more likely, and so does an officer watching. Each person needs a couple of hours before they'll hear another offer.
- Offering to an **officer** gets you searched on the spot. Please try it once.

**The phone's new MAP tab** shows the town and Edda's farm from above, with you, your friends, the garage, Edda's farm and her kitchen, the checkpoint, the fence gap and the jail. Officers are not on it. Accepted orders show as yellow dots with the customer's name and time. Pick one (on the map tab, or **SHOW ON MAP** in the conversation) to set a waypoint: a yellow beacon at the spot and a marker on your screen that points the way.

**Texts are grouped by person**, like a real phone. TEXTS lists your conversations, newest first, with unread badges. Open one to see the chat and answer orders right in it (accept, ask for 10% or 25% more, or decline). Big Ron has his own conversation. Esc (or **B**) goes back to the list.

## Packing goods (new in 0.1.4, at Edda's since 0.1.5, in her kitchen since 0.1.7)

Carrying empty packaging fools nobody: an officer takes any protein that isn't packed. And now you pack it yourself, by hand.

- Buy **silken tofu** (for eggs) and **oat milk** (for milk) at the Green Leaf Co-op on Main Street (since 0.1.12; the old wrapper crates are gone). Pour the oat milk out at a sink to get the cartons. Each unit needs one: a dozen eggs per block of tofu, a litre of milk per carton.
- **Where to pack:** at the garage workbench (spots A and B, which pack with the empty packaging stored on the bench shelf below them), or in **Granny Edda's kitchen**: walk in through the open door of her farmhouse (spots C and D at the table by the far wall), so you can pack *before* the checkpoint. A good run: buy and pour your packaging, walk out through the checkpoint (groceries are legal), buy eggs and milk from Edda, pack them in her kitchen, and walk back in with everything packed. Or skip the packing and sneak the raw goods in through the fence gap, then pack in the garage.
- At a packing spot, press **E**. Two friends can pack side by side. The view drops onto the bench and you get a hand: the mouse, or the left stick with **A** to grab.
- **Milk:** grab the bottle and drag up to tilt it (or squeeze **RT**). Fill the carton to the line. Pour too hard and you spill; stop short and the carton crumples. Then fold the two side flaps in, then the top (top first and it's crooked), drag along the top to seal it, and, if you like, stamp it BEST BEFORE: NEVER while the stamp is straight (**Space** / **Y** skips).
- **Eggs:** drag the 12 eggs one by one into the foam tray inside the tofu box. Move slowly: dropping an egg fast, or swinging it around, cracks it. Wipe up yolk with the blue cloth. Six cracks and the dozen is ruined (the box is kept). Then slide the silken tofu over the eggs, circle the box to wrap it in cling film, and press the SILKEN TOFU label on while it's straight.
- Every unit gets a grade out of 100. **Sloppy packing (under 40) gets found much more often; neat packing (85+) slips through a little more.** Your backpack shows the grade on packed stacks.
- **Esc** (**B**) stops packing; a unit you were in the middle of just stays unpacked. You can't rush it: the host refuses units done impossibly fast.
- After 10 units of one kind you've had practice, and it gets a little more forgiving.
- Your backpack shows a packed stack as its cover with the real goods in small print, for example **Tofu (eggs)**. Unpacked goods have a red border and say **RISKY**. Officers don't take empty wrappers, but if you carry 8 or more, they make a remark and your heat goes up a little. Officers who see you packing get suspicious fast, so keep the garage door in mind.

## New: a dealer who sells for you

- **Trust:** at loyalty 80, once you're a Supplier, a customer texts that they want to sell for you. Accept from the text or in the phone's **CREW** app. You can have one dealer. Runners gain 1 loyalty per delivery, so a runner can work their way up.
- **Who they sell to:** in CREW, tap names to put up to 8 customers on the dealer's list, and tap again to take one back. People on the list stop texting you. An order you had already agreed on stays yours.
- **Goods:** walk up to the dealer (they wait at your place) and press **E** to open their bag. It has 8 slots, goods spoil in it as in your backpack, and packed goods are safer.
- **Money:** they keep 20% of every sale, no wage, and hold the rest until you press **E** on them. A dishonest dealer may hold a little less than you'd expect.
- **Risk:** they walk to every customer with the whole bag and your cash. If officers catch them, all of it is gone and they go to jail (bail as for runners). Meanwhile their customers text you again.
- They text when the bag is nearly empty, when somebody wants something they don't have, and when they hold a lot of cash.
- **To try it quickly (development builds, host):** F9, **A customer offers now**, then **Their customers buy now**.

Is the dealer worth 20%? Is it fun to keep the bag full, or a chore?

![The dealer on the phone](images/dealer-phone.png)

## New: eight more customers

There were 16 customers after this update. You still start with Kevin, Brock and Mildred; the new ones are introduced by people you already sell to, once those like you enough:

| New customer | Introduced by | Loyalty | Lives at |
| --- | --- | --- | --- |
| Chef Bernard | Dolores | 40 | 1 Maple Avenue |
| Iron Ingrid | Priya | 35 | 3 Maple Avenue |
| Otis | Terry | 35 | 8 Maple Square |
| Bibi | Serenity | 35 | 4 Maple Avenue |
| Viktor | Officer Gary | 40 | 3 Crown Avenue |
| Little Mo | Kevin | 60 | 5 Maple Avenue |
| Lady Beatrix | Bibi | 40 | 2 Crown Avenue |
| Norman from Audit | Chef Bernard | 45 | 6 Maple Avenue |

- An older save works: the new people start as strangers. If somebody is already loyal enough, the introduction comes with your next deal with them.
- With more than eight customers known, one more order can be open for every four extra (4 at first, 7 with all 20). Whoever has waited longest texts first. Is the phone too busy, or still too quiet?
- Can you tell everybody apart from across the street, without the name tags?

![The first 16 customers: the original eight on top, the second wave below](images/customers-lineup.png)

## New: fancy people in the later areas

Six customers now live and hang out in Maple Heights (Bernard, Ingrid, Otis, Bibi, Mo and Norman) and six in Crown Park. Viktor and Beatrix moved there, and four are new:

| New customer | Introduced by | Loyalty | Lives at |
| --- | --- | --- | --- |
| Sir Reginald | Officer Gary | 60 | 1 Crown Avenue |
| Madame Odette | Priya | 60 | 4 Crown Avenue |
| Barnaby Goldsworth III | Viktor | 45 | 3 Crown Avenue |
| The Contessa | Lady Beatrix | 45 | 2 Crown Avenue |

- Nobody from a closed area is introduced. Open Maple Heights (Supplier) and Crown Park (Kingpin): introductions that were waiting arrive one at a time, about an hour apart.
- In an older save you may already know some of them. They wait in the Burrows and walk home when their gate opens.
- They mostly want to meet in their own area, or at home. There are two new meeting spots in each. Is the walk up there worth the money?
- The four new ones share a house with somebody. Take two orders to one address: two bells, two people at the door.
- Two strollers in each area buy on the street, with deeper pockets than people in the Burrows.
- Look for clothes that clip: skirts and long coats when walking, sitting and on the bench press, and jackets on very big people.

![Maple Heights](images/residents-maple-heights.png)
![Crown Park](images/residents-crown-park.png)

## New: the Ministry's films on the street screens

The Ministry TV on the square and the four billboards now show short films, with slogans in between. There are thirteen. Minister Thyme presents nine of them, among them Gary and his one scoop, the interrogation of an egg, the weather, and why porridge in a duvet does not go in the oven. The other four sell oat milk, tofu, lentil loaf and Captain Chickpea.

- All the screens show the same film at the same time, for every player. Every film is shown once before any comes back, in a new order each round and each game. The sound comes from the nearest screen and follows the **Voices** slider.
- Paste a crew poster over a billboard and its film is gone until the painters come.

![Ministry TV](images/propaganda-tv.png)
![A billboard with a film](images/propaganda-billboard.png)
![The egg interrogation on a billboard](images/propaganda-egg.png)
![The weather on Ministry TV](images/propaganda-weather.png)
![The porridge film on Ministry TV](images/propaganda-porridge.png)

**Please tell us:** which film made you stop and watch? After an hour, were they still funny, or did you want them quieter or less often?

## New: an intro film

The first time you open the game, a film of about a minute and a half shows how the Burrows ended up under Minister Thyme. It plays once per PC. Hold **Space**, **Esc**, the left mouse button, or **A** or **Start** on a gamepad to skip it. To see it again, press **Watch intro** in the main menu. It follows the **Voices** slider.

The Ministry's films also have a new voice: Minister Thyme, the same as in the intro, now reads all thirteen.

Thyme is also in charge in the game itself now, as at the end of the intro. He replaces Chancellor Kale: he announces, explains and withdraws the decrees on TV and by text, with his own portrait, and still leads the raids.

![Minister Thyme announces a decree](images/thyme-decree.png)
![His texts on the phone](images/thyme-texts.png)

![The intro film](images/intro-playing.png)
![Watch intro in the main menu](images/intro-menu.png)

**Please tell us:** did you watch it to the end? Was it clear who cheated, and what happened to the town afterwards?

## New: settings with pages, your own keys, and a tidier pause menu

![The pause menu](images/pause-menu.png)

- **Settings** are now in the main menu too, not only while you play. They have four pages: Picture, Sound, Controls and Keys. The line at the bottom explains what you're pointing at, and **Reset** puts back one page at a time.
- **Your own keys:** under **Keys**, click a key and press the new one. If it was already in use, the two swap. Hints in the game, such as "[E] Talk to Granny Edda", show your own key. Gamepad buttons can't be changed yet.
- **New settings:** sprint and crouch by pressing once instead of holding, inverted looking up and down, stick speed, and silence while you're in another window.
- **The pause menu** shows the day, your money, who is in the crew and a button that copies the join code. The town keeps going while it's open, and it now says so.
- **Leaving asks first,** and tells you whether the game gets saved. You can also quit straight to the desktop.
- **Saving:** if Windows holds the save file for a moment, the game now tries again. If it still can't save, a message says so and it keeps trying. When you leave or close the window, it asks before you lose anything.
- **Coming back:** a friend who quits, or whose game crashes, can join again straight away with the same code. They used to be refused for over two minutes. Closing the game can take a few seconds longer while it says goodbye to the online service.
- Fixed: the phone could open over the pause menu, and putting it away let you walk around behind the menu.

![The key settings](images/settings-keys.png)
![The sound settings](images/settings-sound.png)
![Leaving the game](images/pause-leave.png)
![When the game can't be saved](images/pause-unsaved.png)

**Please test:** change a few keys halfway through a game and play on. Does every hint show the right key? If you use a gamepad, can you reach everything? LB and RB turn the pages. In co-op, have a friend quit to the desktop and join again at once. Do they get their backpack and their spot back? Give everybody a different name.

## New: a start screen

![The start screen at sunset](images/title-sunset.png)

- **The town itself** is now the start screen. You look down Main Street from above the south gate, with the Ministry, the harbour and the sea behind it. The camera drifts slowly, people stroll about and gulls circle.
- **It opens at sunset.** Then the lamps and windows come on, night falls and a new day starts. A whole day takes seven and a half minutes.
- **The menu is written straight on the picture,** without a box. **Join a friend** opens a line for the code: type it and press **Enter**, or press **Esc** to close it again.
- **A tune of its own** plays on the start screen and fades out when your game starts. It follows the **Music** slider.

![The start screen at night](images/title-night.png)
![The start screen in the morning](images/title-morning.png)
![Joining a friend from the start screen](images/title-join.png)

**Please tell us:** can you read everything at every time of day? Did you stay to look at the town for a while? Is the tune still nice after a few minutes?

## New: the garage and the lock-up, properly built

![The garage](images/garage-refined.png)
![Lock-up 7](images/lockup-refined.png)

- **The garage** has brick and plaster walls, a concrete floor with a parking bay, steel beams, strip lights and a shutter that rolls up. **Lock-up 7** is all odd boards, one sheet of tin and a roof with a hole in it.
- **Everything in them is new too:** the bed, the rinsing sink, the fridge, the blender, the crate gym, the lab table, Big Ron's envelope, the wage tin, the cash drop, the crates and the for-sale door. Flat-pack boxes now say what's inside.
- **Only the looks changed.** Everything stands where it stood, takes up the same room and works the same way, also in games you have already saved.

![Before and after](images/garage-lockup-before-after.png)

**Please test:** play a normal day from the lock-up, then buy the garage and move a few things around. Does anything float, flicker or stick through a wall? Hang pictures on the brick, the plaster and the boards. Is it light enough to work at night, and does the lock-up still feel like the poor beginning?

## New: the jail, the finds and everything in your hands, properly built

![The jail](images/jail-refined.png)

- **The jail** is a real police station now: tiles, ceiling lights, posters, a front desk with a lamp and a bell, a cell with a bunk, a bucket and other people's tally marks. The Evidence Room door and the loose vent work as before.
- **Around town:** the broken vending machine, the spot behind the laundrette, Bin Alley, the checkpoint roof and barrier, the Green Leaf counter, Dmitri's tubs, the chemist's crate, the little library and the minister's car.
- **Things to find** (creatine, bee pollen, glow moss) have a small twinkling star above them instead of a cube. The star and the goods go when you take them.
- **Everything you hold** now looks like what it is. Covers still pass for ordinary groceries.
- **Packing whey, rinsing and blending** have new props. How they play has not changed.
- **Your own wrists** no longer show a seam, thin or strong.

![Before and after](images/rest-before-after.png)
![Everything you can hold](images/held-items-before-after.png)

**Please test:** get arrested and look around the cell. Can you still spot the finds from a few steps away, and tell an empty carton from a full one at a glance? Does anything float, flicker or stick through a wall?

## Questions for playtesters

Answer as many as you like. Short answers are fine.

1. Would you play another day right now? Why or why not?
2. What was the funniest moment, sign or text?
3. When were you confused? What did you try that didn't work?
4. When were you bored or waiting with nothing to do?
5. How did the checkpoint feel the first time you walked through it with protein? Tense, unfair, or didn't you notice?
6. Was packing fun, or a chore after a while? Which was best: the milk, the eggs or the whey powder? Did the grades change how careful you were?
7. Did you ever feel short of money or short of stock? Which one, and when?
8. (Co-op) Did playing together lead to stories, like a rescue, a blame game or a perfect handoff? Tell us one.
9. (Co-op) Did anyone end up with nothing to do?
10. Did the end-of-day summary make you want to beat your score the next day?
11. Which sound or effect (cash pop-up, checkpoint drumroll, sad trombone, siren) did you notice most? Was any of them annoying?
12. Did you try selling to strangers? Did the cheap, fair and greedy prices feel like a real choice, and did getting reported feel fair?
13. Did the map and the waypoint help you find meeting spots? Did you ever miss an order or a customer, and why?
14. Did you find Edda's kitchen on your own? Did packing there feel safer than the garage?
15. Did your street rank and Big Ron's loan give you something to aim for? Did you pay him back by day 7, and what did you buy first on the upgrade board?
16. Was whey worth the trip to Dmitri and the extra heat? Did you ever get dusty, and did the officers seem to notice?
17. Did you hire a runner? Who, and was it worth the wage? Did a runner ever get caught, skim your cash or quit, and did it feel fair? Did you trust auto mode or send them yourself?
18. Did stocking the bench shelf with packaging before packing feel natural or like a chore? Did the shelves filling up feel rewarding?
19. Did peptides feel worth the rank, the fridge space and the heat? Did you ever turn up with the protein but forget the vials?
20. Did the size texts make you want to keep certain customers supplied? Did you put posters up, and did the painters feel like a fair fight?
21. Did dragging goods across make deals feel tense in a good way, or slow? Did an officer ever catch you mid-handover?
22. If you could add or change one thing, what would it be?

Please also tell us how many players you had, how many days you played, and the version from the main menu.
