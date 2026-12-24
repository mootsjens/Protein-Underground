# Ministry TV films

The thirteen films in `Assets/_Project/Resources/Propaganda` are made by the scripts here, so a line or a joke can be changed and
the film built again.

- `narrate.py`: the script. Every spoken line and its caption, read in Minister Thyme's voice by [Kokoro](https://github.com/hexgrad/kokoro) (`pip install kokoro-onnx`).
- `mix.py`: music and effects, all synthesised, mixed with the narration into a street loudspeaker.
- `draw.js`: the pictures, one function per film, plus the end cards (`ENDS`). Minister Thyme has the game model's proportions.
- `render.js`: draws frames in Chromium (needs `playwright`). `node render.js sheet out.jpg gary:3 oat:9` makes a contact sheet.
- `build.sh`: all of it, then ffmpeg. Copy `out/*.mp4` over the ones in `Resources/Propaganda`.

The game plays whatever is in that folder, in a new order every round. Keep films at 2:1 (1024×512), H.264 and mono AAC.
