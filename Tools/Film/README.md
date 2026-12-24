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
