# Gameplay video

The 76-second gameplay video, first cut. `python3 edit.py clips out.mp4` makes it again (needs ffmpeg, numpy, and node with playwright).

- `edit.py`: the cut list, captions, music and mix. Music comes from the synths in `../Intro/mix.py`.
- `cards.js`: draws the captions, title and end card.
- `clips/`: the chosen takes, filmed in the running game with `Tools/Film` (1920x1080, 30 fps, with the game's sound).
- `voice/`: Big Ron's lines, spoken by Kokoro (Apache 2.0), voice `am_michael`, slowed to 0.92 like in the intro.

Still open: a knocked-down player floats slightly above the street (seen from outside at 0:03). Fix that in the game, film `shot01c` again, then cut a vertical version.
