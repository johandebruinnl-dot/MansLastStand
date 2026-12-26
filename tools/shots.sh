#!/bin/bash
# W=2560 H=1600 F=1 before it gives another screen size.
# shots.sh <scenes,comma> [name]   fixed scenes to look at, pictures in Logs/<name>. Several can run side by side with their own name.
R=D:/ClaudeCode/MansLastStand; N=${2:-shots}; mkdir -p $R/Logs/$N; rm -f $R/Logs/$N/*.png; timeout 200 "$R/Game/Builds/Windows/MansLastStand.exe" -screen-fullscreen ${F:-0} -screen-width ${W:-1600} -screen-height ${H:-900} -shots "$R/Logs/$N" ${1:+-only $1} -logFile "$R/Logs/$N/player.log" >/dev/null 2>&1; echo "$N exit $?"; cut -c1-400 $R/Logs/$N/log.txt | grep -v "^shot\|No sound" | awk '!s[$0]++' | head -40
cd $R/Logs/$N; python $R/tools/sheet.py ../$N.jpg 1000 *.png
