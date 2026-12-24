#!/bin/sh
# The copy in the game (Assets/_Project/Resources/Intro/intro.mp4) is a smaller encode of the result.
# Puts captions and the soundtrack on the film shot in Unity: film3d/intro-3d-silent.mp4 -> out/intro-3d.mp4. Run build.sh first for intro.wav.
set -e
cd "$(dirname "$0")"; node captions.js seg/captions; in=; for f in seg/captions/*.png; do in="$in -i $f"; done
ffmpeg -v error -y -i film3d/intro-3d-silent.mp4 $in -i intro.wav -filter_complex "[0:v]colorlevels=rimax=.9:gimax=.9:bimax=.9[v];$(cat seg/captions/overlay.txt)" \
  -map '[out]' -map $(ls seg/captions/*.png | wc -l | awk '{print $1+1}'):a -c:v libx264 -preset medium -crf 20 -c:a aac -b:a 160k -movflags +faststart out/intro-3d.mp4
mkdir -p ../../../Assets/_Project/Resources/Intro
ffmpeg -v error -y -i out/intro-3d.mp4 -c:v libx264 -preset medium -crf 25 -pix_fmt yuv420p -profile:v high -c:a copy -movflags +faststart ../../../Assets/_Project/Resources/Intro/intro.mp4
