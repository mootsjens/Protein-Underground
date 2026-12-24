# Gameplay video

The 81-second gameplay video, version 2. `python3 edit.py clips out.mp4` makes it again (needs ffmpeg, numpy, and node with playwright).

- `edit.py`: the cut list, captions, music and mix. Music comes from the synths in `../Intro/mix.py`.
- `cards.js`: draws the captions, title and end card.
- `clips/`: the chosen takes, filmed in the running game with `Tools/Film` (1920x1080, 30 fps, with the game's sound).
- `voice/`: Big Ron's lines, spoken by Kokoro (Apache 2.0), voice `am_michael`, slowed to 0.92 like in the intro.

The `v2_` clips are the second shoot, with the new tackles, hands and muscles. Two scenes still use first-shoot clips: the Gary billboard (`shot02_take3`) and the compost bin (`shot06b_take3`). The first cut and its clips are in the git history.

Still open: a short vertical version from the tackle scenes (`v2_01`, `v2_01c`, `v2_10`, `v2_10c`).
