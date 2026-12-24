# First-launch intro, rough version

A 99-second drawn version of the intro, made to judge the story, jokes and timing. The game does not play it yet.

- `narrate.py`: the script. Every line, its voice and its timing. Needs `flite`.
- `mix.py`: music and effects, all synthesised.
- `scenes.js`: the pictures, one function per scene. Reuses the helpers and Minister Thyme in `../Propaganda/draw.js`.
- `storyboard.jpg`: stills with their times, for filming it in 3D.
- `render.js`: draws frames in Chromium (needs `playwright`). `node render.js sheet out.jpg 5 30 60` makes a contact sheet.
- `build.sh`: all of it, into `out/intro.mp4`. `SCALE=1.5` gives 1080p and `ROUGH=0` drops the "rough version" label.
