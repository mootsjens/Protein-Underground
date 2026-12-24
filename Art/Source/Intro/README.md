# First-launch intro, rough version

A 99-second drawn version of the intro, made to judge the story, jokes and timing..

- `narrate.py`: the script. Every line, its voice and its timing. Needs `kokoro-onnx` and its model files (see the top of the script).
- `mix.py`: music and effects, all synthesised.
- `scenes.js`: the pictures, one function per scene. Reuses the helpers and Minister Thyme in `../Propaganda/draw.js`.
- `storyboard.jpg`: stills with their times, for filming it in 3D.
- `render.js`: draws frames in Chromium (needs `playwright`). `node render.js sheet out.jpg 5 30 60` makes a contact sheet.
- `build.sh`: all of it, into `out/intro.mp4`. `SCALE=1.5` gives 1080p and `ROUGH=0` drops the "rough version" label.

## The 3D version

`film3d/intro-3d-silent.mp4` is the same film with the game's own characters: silent, no captions, 1920x1080, 24 fps, 2379 frames, on the timing in `timeline.json`. `film3d/sheet.jpg` has a still every two seconds.

It is made in the Unity editor by `Assets/_Project/Scripts/Editor/Intro`. Menu **Protein Underground > Intro**, or in batch mode with graphics: `-executeMethod ProteinUnderground.Editor.Intro.IntroFilm.RenderBatch`. It opens Burrows in memory only and never saves it.
- `captions.js` and `build3d.sh`: put the captions and soundtrack on the film shot in Unity, into `out/intro-3d.mp4`, and make the smaller copy that the game plays (`Assets/_Project/Resources/Intro/intro.mp4`, shown by `IntroPlayer.cs`).
