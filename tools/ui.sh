#!/bin/bash
# ui.sh [name]   plays the first steps with a virtual mouse and keyboard, every step is checked
R=D:/ClaudeCode/MansLastStand; N=${1:-ui}; mkdir -p $R/Logs/$N; rm -f $R/Logs/$N/*.png; timeout 170 "$R/Game/Builds/Test/MansLastStand.exe" -screen-fullscreen 0 -screen-width 1600 -screen-height 900 -uitest "$R/Logs/$N" -saves $N -logFile "$R/Logs/$N/player.log" >/dev/null 2>&1; echo "$N exit $?"; grep -v "^shot\|^ok" $R/Logs/$N/log.txt | cut -c1-500 | awk '!s[$0]++' | head -40
cd $R/Logs/$N; python $R/tools/sheet.py ../$N.jpg 1000 *.png
