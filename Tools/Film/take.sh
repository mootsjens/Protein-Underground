#!/bin/sh
# take.sh name muscle rage fps at aside after: stage Main Street, film one take, print its log and make the contact sheet.
cd "$(dirname "$0")/../.."
U="sh Tools/Film/u.sh"
$U Stage "[11,-2,-5,180,\"Officer Kale\",-2,${OZ:--22},1,$2]" 30 >/dev/null 2>&1; sleep 1
$U Take "[\"$1\",\"Officer Kale\",$5,$7,$3,$4,$6]" 70 2>&1 | grep -oE '"result":"[^}]*|rror.*' | sed 's/\\r\\n/\n/g; s/","diag.*//; s/"result":"//'
powershell -NoProfile -ExecutionPolicy Bypass -File Tools/Film/Sheet.ps1 "Recordings/$1.mp4"
