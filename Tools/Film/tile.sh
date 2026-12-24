#!/bin/sh
cd "$(dirname "$0")/../.."; powershell -NoProfile -ExecutionPolicy Bypass -File Tools/Film/tile.ps1 "$@"
