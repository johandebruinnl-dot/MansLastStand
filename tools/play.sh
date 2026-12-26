#!/bin/bash
# play.sh [name] [difficulty] [seed] [rate]   one whole game, played by the scripted player inside the real game.  QUIET=1: without a window
R=D:/ClaudeCode/MansLastStand; N=${1:-play}; mkdir -p $R/Logs/$N; [ -z "$(ls $R/Logs/$N/*.png 2>/dev/null)" ] || { echo "Logs/$N has pictures already, take another name"; exit 1; }
timeout 580 "$R/Game/Builds/Test/MansLastStand.exe" ${QUIET:+-batchmode} -screen-fullscreen 0 -screen-width 1600 -screen-height 900 -autotest "$R/Logs/$N" -difficulty ${2:-Normal} -seed ${3:-7} -rate ${4:-40} -logFile "$R/Logs/$N/player.log" >/dev/null 2>&1; echo "$N exit $?"; grep -v "^shot" $R/Logs/$N/log.txt | cut -c1-500 | awk '!s[$0]++' | head -30
