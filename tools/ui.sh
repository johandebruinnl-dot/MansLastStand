#!/bin/bash
# ui.sh [name]   plays the first steps with a virtual mouse and keyboard, every step is checked.  QUIET=1: without a window, for when somebody plays or works here
R=D:/ClaudeCode/MansLastStand; N=${1:-ui}; mkdir -p $R/Logs/$N; [ -z "$(ls $R/Logs/$N/*.png 2>/dev/null)" ] || { echo "Logs/$N has pictures already, take another name"; exit 1; }
timeout ${T:-220} "$R/Game/Builds/Test/MansLastStand.exe" ${QUIET:+-batchmode} -screen-fullscreen 0 -screen-width 1600 -screen-height 900 -uitest "$R/Logs/$N" -saves $N -logFile "$R/Logs/$N/player.log" >/dev/null 2>&1; echo "$N exit $?"; grep -v "^shot\|^ok" $R/Logs/$N/log.txt | cut -c1-500 | awk '!s[$0]++' | head -40; echo "$(grep -c '^ok' $R/Logs/$N/log.txt) checks good"
cd $R/Logs/$N; python $R/tools/sheet.py ../$N.jpg 1000 *.png
