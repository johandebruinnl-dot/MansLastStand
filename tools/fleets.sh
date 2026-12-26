#!/bin/bash
# fleets.sh name [save]   only the list of ships and the orders for fleets, clicked with the virtual mouse in a saved game, without a window
R=D:/ClaudeCode/MansLastStand; N=$1; mkdir -p $R/Logs/$N; [ -z "$(ls $R/Logs/$N/*.png 2>/dev/null)" ] || { echo "Logs/$N has pictures already, take another name"; exit 1; }
nice -n 19 timeout 100 "$R/Game/Builds/Test/MansLastStand.exe" -batchmode -screen-fullscreen 0 -screen-width 1600 -screen-height 900 -uitest "$R/Logs/$N" -fleets "${2:-$R/tools/SimBench/saves/fleets-far-away.json}" -saves $N -logFile "$R/Logs/$N/player.log" >/dev/null 2>&1; echo "$N exit $?"; grep -v "^shot" $R/Logs/$N/log.txt | cut -c1-300 | head -50
