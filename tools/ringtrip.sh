#!/bin/bash
# ringtrip.sh name [save]   the Great Ring in a saved game: from the goal to the ring, through it and home, clicked with the virtual mouse, without a window
R=D:/ClaudeCode/MansLastStand; N=$1; mkdir -p $R/Logs/$N; [ -z "$(ls $R/Logs/$N/*.png 2>/dev/null)" ] || { echo "Logs/$N has pictures already, take another name"; exit 1; }
nice -n 19 timeout 100 "$R/Game/Builds/Test/MansLastStand.exe" -batchmode -screen-fullscreen 0 -screen-width 1600 -screen-height 900 -uitest "$R/Logs/$N" -ringtrip "${2:-$R/tools/SimBench/saves/ring-open.json}" -saves $N -logFile "$R/Logs/$N/player.log" >/dev/null 2>&1; echo "$N exit $?"; grep -v "^shot" $R/Logs/$N/log.txt | cut -c1-300 | head -50
