#!/bin/sh
# find.sh name mood citizen seed seed ...: films sales until the buyer reacts with this mood.
cd "$(dirname "$0")/../.."; n=$1; m=$2; c=$3; shift 3
for s in "$@"; do # any first seed will do: the script moves on to one that gives a reaction
  sh Tools/Film/u.sh Sale "[\"$n\",$c,\"$m\",4.6,-6,0,7.5,$s]" 60 > /dev/null 2>&1
  echo "$s: $(grep -h 'reaction [A-Z]' Recordings/$n.txt | grep -v None | head -1)"
  grep -q "reaction $m" Recordings/$n.txt && break
done
