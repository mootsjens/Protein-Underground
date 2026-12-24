#!/bin/sh
# pics.sh clip "0.5,1.2" [cols] [width]: larger stills at the given times, to Recordings/z_<clip>.jpg
cd "$(dirname "$0")/../.."
powershell -NoProfile -ExecutionPolicy Bypass -Command "[Threading.Thread]::CurrentThread.CurrentCulture='en-US'; & Tools/Film/Sheet.ps1 Recordings/$1.mp4 -Times $2 -Cols ${3:-2} -W ${4:-960} -Out (Join-Path (Get-Location) 'Recordings/z_$1.jpg')" | tail -1
