#!/bin/sh
# Rebuilds the intro: voices, soundtrack, frames (four parts side by side), then out/intro.mp4. SCALE=1.5 gives 1080p, ROUGH=0 drops the label.
set -e
cd "$(dirname "$0")"; mkdir -p out seg
python3 narrate.py; python3 mix.py
N=$(python3 -c "import json;s=json.load(open('timeline.json'))[-1];print(round((s['start']+s['dur'])*24))"); Q=$((N/4+1)); pids=
for i in 0 1 2 3; do z=$(((i+1)*Q)); [ $z -gt $N ] && z=$N; node render.js clip $((i*Q)) $z seg/$i.mjpeg & pids="$pids $!"; done
for p in $pids; do wait $p; done
cat seg/0.mjpeg seg/1.mjpeg seg/2.mjpeg seg/3.mjpeg | ffmpeg -v error -y -f mjpeg -framerate 24 -i - -i intro.wav -vf scale=out_color_matrix=bt709:out_range=tv,format=yuv420p -c:v libx264 -preset medium -crf 19 \
  -colorspace bt709 -color_primaries bt709 -color_trc bt709 -c:a aac -b:a 160k -movflags +faststart out/intro.mp4
