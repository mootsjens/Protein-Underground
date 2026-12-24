#!/bin/sh
# shot.sh Method name '[other json args]': film a take with any method whose first argument is the file name, print its log, make the sheet.
cd "$(dirname "$0")/../.."
a=$(printf '%s' "$3" | sed 's/^\[//; s/\]$//')
sh Tools/Film/u.sh "$1" "[\"$2\"${a:+,$a}]" 120 2>&1 | grep -oE '"result":"[^}]*|rror.*' | sed 's/\\r\\n/\n/g; s/","diag.*//; s/"result":"//' | head -40
[ -f "Recordings/$2.mp4" ] && powershell -NoProfile -ExecutionPolicy Bypass -File Tools/Film/Sheet.ps1 "Recordings/$2.mp4" $SHEET
