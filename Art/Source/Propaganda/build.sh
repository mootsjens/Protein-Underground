#!/bin/sh
# Rebuilds every film: narration, soundtrack, frames, then one mp4 each into ./out
set -e
cd "$(dirname "$0")"; mkdir -p out
[ "$1" = pictures ] || { python3 narrate.py; python3 mix.py; }
film() { rm -rf "frames/$1"; node render.js clip "$1" "frames/$1"
  ffmpeg -v error -y -framerate 24 -i "frames/$1/%05d.jpg" -i "$1.wav" -vf scale=out_color_matrix=bt709:out_range=tv,format=yuv420p \
    -c:v libx264 -preset slow -crf 20 -g 24 -threads 2 -colorspace bt709 -color_primaries bt709 -color_trc bt709 -c:a aac -b:a 96k -ac 1 -movflags +faststart "out/$2.mp4"; }
film gary 1_gary & film oat 2_oat_milk & film gym 3_exercise & wait
film tofu 4_tofu & film neighbour 5_neighbour & film test 6_taste_test & wait
film egg 7_egg & film lentil 8_lentil_loaf & film mirror 9_mirror & wait
film chickpea 10_captain_chickpea & film dumbbell 11_dumbbells & film weather 12_weather & wait
film porridge 13_porridge
