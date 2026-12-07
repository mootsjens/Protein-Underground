# Protein Underground playtest (0.1.3-greybox)

This is an early greybox build: there's no art yet, just blocks, signs and placeholder UI. We want to know whether the loop is fun: buy protein, wrap it in vegan packaging, smuggle it past the regime, sell it, and make it home before curfew. It plays solo or in co-op for 2 to 4 friends.

## Install and run

1. Unzip `ProteinUnderground-0.1.3-greybox-win64.zip` anywhere, for example to your Desktop. Keep all the files together.
2. Run `ProteinUnderground.exe`. It opens in a 1280×720 window that you can resize.
3. The build isn't signed, so Windows SmartScreen may warn you about it. Choose **More info**, then **Run anyway**.
4. You need Windows 10 or 11 (64-bit) and an internet connection. Even a solo game signs in to Unity's online services so it can host.

The version shows at the bottom of the main menu, for example `v0.1.3-greybox (abc1234)`. Please include it in your feedback.

Your save is kept at `%USERPROFILE%\AppData\LocalLow\DefaultCompany\Protein Underground\`. The game saves at the end of every day, and **Continue** loads that save.

**Please send us your playtest log with your answers.** It's `playtest_log.txt` in the same folder; paste `%USERPROFILE%\AppData\LocalLow\DefaultCompany\Protein Underground` into the File Explorer address bar to open it. Every player gets one, host or not. It records each session, day summary, search, deal, missed order, decree and cash change with the time, which helps us match your answers to what happened. If something went wrong, also send `Player.log` from the same folder.

## Host and join

- **Solo or host:** type a name and press **New Game**. A join code appears in the top right.
- **Join a friend:** type a name and the host's code, then press **Join**. Relay connects you across home networks, so nobody needs to forward ports.
- The game holds up to 4 players. Everyone must run the same build; the version label shows if you don't.
- Esc opens the pause menu (**Resume**, **Controls**, **Leave Game**). When the host leaves, the game ends for everyone.

**Two copies on one PC (for testing):** each copy needs its own sign-in profile, or the second one can't join the first. Start them from a command prompt in the game folder:

```
ProteinUnderground.exe -name Host -host
ProteinUnderground.exe -name Guest -profile guest -join ABC123
```

`-host` starts a new game straight away. `-join CODE` joins with the code the host shows. `-name` sets your name and `-profile` picks a separate sign-in. To keep separate logs, add `-logFile host.log` to one copy and `-logFile guest.log` to the other.

## Controls

The full list is under **Controls** in the main menu and the pause menu. The essentials:

| Action | Keyboard and mouse | Gamepad |
|---|---|---|
| Move or look | WASD and the mouse | Both sticks |
| Sprint, jump, crouch | Shift, Space, Ctrl/C | Left stick press, A, B |
| Use, talk, buy, deal, train, sleep | E | X / Square |
| Eat or drink one of your own goods | F | D-pad up |
| Wrap goods by hand (hold) | R | Y / Triangle |
| Burner phone | Tab | View / Select |
| Pause | Esc | Start / Menu |

With a gamepad you can use every menu, the phone, the shop and the summary: the d-pad or left stick moves between buttons, A presses, B backs out, and d-pad left/right moves a volume slider.

## Sound

The pause menu has volume sliders for Master, Music, Effects, Phone + UI and Voices. They are saved on your PC. Every sound in this build is a placeholder we made ourselves. Tell us if one gets annoying, or if you missed a sound somewhere.

## What to try

On the first morning, Big Ron texts you tips: buy from Granny Edda, wrap the goods, answer orders on your phone, watch out for officers, and get home before the 21:00 curfew. Please play at least **two in-game days** (about 25 to 35 minutes). Every third day the Chancellor issues a new decree, so if you're having fun, keep going to day 3 or 4.

## Wrapping goods (new in 0.1.3)

Carrying empty packaging fools nobody: an officer takes any protein that isn't wrapped.

- Buy **empty tofu boxes** (for eggs) and **empty oat milk cartons** (for milk) at the crates in the garage. A bundle of 10 costs $10 and goes into your backpack.
- Each unit needs one wrapper, so 4 dozen eggs need 4 tofu boxes. Milk doesn't fit in tofu boxes.
- **At the garage workbench**, press E to wrap everything in your backpack at once.
- **Anywhere else**, hold **R** (**Y** on a gamepad) to wrap one stack by hand. It takes about a second per unit, you can't walk while you do it, and letting go cancels. Don't do it where an officer can see you: watching someone wrap eggs in tofu boxes makes them very suspicious, very fast.
- Your backpack shows a wrapped stack as its cover with the real goods in small print, for example **Tofu (eggs)**. Unwrapped goods have a red border and say **RISKY**. You can't unwrap a stack again.
- A search finds unwrapped goods every time, but usually misses wrapped ones (less often once the Ministry starts noticing a cover). Officers don't take empty wrappers, but if you carry 8 or more, they make a remark and your heat goes up a little.

## Questions for playtesters

Answer as many as you like. Short answers are fine.

1. Would you play another day right now? Why or why not?
2. What was the funniest moment, sign or text?
3. When were you confused? What did you try that didn't work?
4. When were you bored or waiting with nothing to do?
5. How did the checkpoint feel the first time you walked through it with protein? Tense, unfair, or didn't you notice?
6. Was wrapping your goods clear? Did you ever wrap by hand out in town, and was it worth the risk?
7. Did you ever feel short of money or short of stock? Which one, and when?
8. (Co-op) Did playing together lead to stories, like a rescue, a blame game or a perfect handoff? Tell us one.
9. (Co-op) Did anyone end up with nothing to do?
10. Did the end-of-day summary make you want to beat your score the next day?
11. Which sound or effect (cash pop-up, checkpoint drumroll, sad trombone, siren) did you notice most? Was any of them annoying?
12. If you could add or change one thing, what would it be?

Please also tell us how many players you had, how many days you played, and the version from the main menu.
