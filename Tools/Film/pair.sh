#!/bin/sh
# pair.sh join                                     : the host starts a game and the virtual player joins it
# pair.sh name muscle rage at camX camZ after      : one bystander take. The virtual player performs, the host films.
cd "$(dirname "$0")/../.."
N=$(date +%s)
answer() { for i in $(seq 1 45); do grep -q "^$N " Library/film-answer.txt 2>/dev/null && break; sleep 1; done; cat Library/film-answer.txt; echo; }
show() { grep -oE '"result":"[^}]*|rror.*' | sed 's/\\r\\n/\n/g; s/","diag.*//; s/"result":"//'; }
if [ "$1" = join ]; then
  sh Tools/Film/u.sh Host '[]' 50 2>&1 | show
  CODE=$(sh Tools/Film/u.sh Code 2>&1 | show)
  echo "$N|join|$CODE" > Library/film-command.txt; answer; exit
fi
( [ "$3" = true ] || sleep 2; echo "$N|perform|Officer Kale|$4|$3" > Library/film-command.txt ) & # not before the host has sent the last take's officer away
sh Tools/Film/u.sh TakeOutside "[\"$1\",\"Officer Kale\",-2,-5,$5,$6,$4,$2,$7,60]" 55 2>&1 | show
answer
powershell -NoProfile -ExecutionPolicy Bypass -File Tools/Film/Sheet.ps1 "Recordings/$1.mp4"
