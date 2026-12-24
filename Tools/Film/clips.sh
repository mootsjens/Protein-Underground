#!/bin/sh
# clips.sh take=clip take=clip ...: editing copies of the best takes, two at a time, then checks each against its original.
cd "$(dirname "$0")/../.."
n=0; for p in "$@"; do
  powershell -NoProfile -ExecutionPolicy Bypass -File Tools/Film/Clip.ps1 "Recordings/${p%%=*}.mp4" -Name "${p##*=}" & n=$((n+1)); [ $((n%2)) = 0 ] && wait
done; wait
f=; for p in "$@"; do f="$f Art/Source/Gameplay/clips/${p##*=}.mp4"; done
powershell -NoProfile -ExecutionPolicy Bypass -File Tools/Film/Timing.ps1 $f
