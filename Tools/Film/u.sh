#!/bin/sh
# u.sh Method '[json args]' [timeout]: run a Film method in the open film editor.
cd "$(dirname "$0")/../.." && exec unity command --project-path . script run --file Tools/Film/Film.cs --entry "Film.$1" --args "${2:-[]}" --timeout "${3:-60}"
