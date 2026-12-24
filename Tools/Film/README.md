# Filming real gameplay

Editor-only scripts that stage a scene, press the player's emote, turn the camera and record the Game view with sound.
Chase, tackle, fall and knockdown always come from the game. Clips go to `Recordings/` (git-ignored).

## Set up (in a worktree of its own; commit none of this)
1. In `ProjectSettings/ProjectSettings.asset` set `productName: Protein Underground Film`. The film copy then has its own
   save files and settings. `Film.cs` refuses to run without it.
2. Add `"com.unity.recorder": "5.1.8"` to `Packages/manifest.json`.
3. For bystander shots, copy `Culprit.cs` to `Assets/_Project/Scripts/Editor/FilmCulprit.cs` and make a Multiplayer Play Mode
   scenario called `FilmTwoPlayers`: the main editor plus one virtual player. The `unity` CLI cannot reach the virtual player,
   so that script takes its orders from `Library/film-command.txt` and answers in `Library/film-answer.txt`.
4. Open the editor on the Burrows scene, Game view at 1920x1080, and enter Play Mode.

## Film
- `take.sh name muscle rage fps at aside after`: first person, one player.
- `pair.sh join` once, then `pair.sh name muscle rage at camX camZ after`: seen by a second player.
- `Sheet.ps1 clip.mp4 [-Times 3.4,3.5]`: contact sheet, stream facts and loudness. No ffmpeg needed.

Each take writes `name.mp4`, a contact sheet `name.jpg` and `name.txt` with the time of every event and a clock check.

## Good to know
- The officer's suspicion is held at zero until the finger goes up, so that he does not charge early.
- For a raging player he is kept far away until the rage message has gone, and is then placed near.
- Look at the first line of the log: if the officer is not on `Patrol` at 0 s, the finger came too early. Film it again.

## The other shots (no second player needed)
`shot.sh Method name '[arguments]'` films one take with any method in `Film.cs` and makes its sheet. `pics.sh` gives larger stills,
`tile.sh` puts pictures side by side, `Review.ps1` makes the small copies in `Art/Source/Gameplay/review`.
- `Side` tackle and knockdown from the side, `Television` the Ministry TV, `Poster` the billboard, `Sale` an egg deal (`find.sh` looks
  for a seed that gives the wanted reaction), `Snitch`, `Undercover`.
- `Eggs`, `Bin`, `BecomeDuck`, `Yoga`, `Run`: all during a real chase. `Raid`, `Heist`, `Mirror`.
- `Outside` is an extra camera in the host's own game. It hides the HUD and draws the player's own body, as others see it.
- `Settle` runs before and after every take: ends chases, searches, jail and hiding, and clears crates.
- Officers who would notice the player are moved out of earshot. `Heist` also holds their suspicion at zero for the whole take.
- `Grow` the double biceps close up in the street, same frame at any muscle size.

`Clip.ps1` makes the full HD editing copies in `Art/Source/Gameplay/clips`; `Timing.ps1` and `Sync.ps1` check them against the originals.
`clips.sh take=clip take=clip ...` makes those copies two at a time and prints their timing.

## After the new tackle, finger and muscles (the `v2_` clips)
- `Take` holds suspicion at zero until the finger goes up, at least 1 s into the clip, with an empty bag, and first waits until text messages have gone.
  The officer starts about 9.5 m away: he leaps from 3.4 m, half a second before he lands. The eyes follow him down.
- `Dodge` films the sidestep, seen by the player or from outside (`seen`).
- `Quiet(seconds)` picks a programme without a Ministry film, so the billboards keep their slogans. Films already on are waited for.
- `Undercover` gives the visitor a seed with the wanted lines, a moustache and round glasses. Do not redraw visits in a loop until
  one fits: thousands of visits hang the editor. He tackles after GOTCHA, so give it 5 s after the line.
- `Run` starts two officers side by side. The player outruns them.
- In the first minutes after the editor starts, Big Ron sends messages that cover the picture. Film those takes again.

Arguments of the takes used:
- `Undercover [4.6,-6,0,"I would like to do a crime","WHOLE TIME",2.6,5]`
- `Eggs [4.5,-22,0,14,9.5,6.0,7]`, `Bin [2,28,-14,7]`
- `Yoga [42,1,-78.5,7,-82.1,4.6,1.5,-85.8,1.45,1.6,-81.8,1.05,3.4,44,6]`
- `Raid [false,12.2,-15.2,0,0,0,0,0,0,60,100,1.5,8.5]`
- `Heist [true,-54,40.6,-50.4,38,-46,38,-51.9,1.5,36.2,-52.9,2.0,40.5,58,60,0.95,8]`
- `Poster [true,-4.4,-11.4,-1.9,1.5,-8.6,56]`
- `Television ["1_gary",6.9,13.2,-1.8,1.9,13,-0.4,3.6,18.6,44]`
