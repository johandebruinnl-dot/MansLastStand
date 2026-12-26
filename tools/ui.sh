#!/bin/bash
# ui.sh   plays the first steps with a virtual mouse and keyboard, every step is checked
R=D:/ClaudeCode/MansLastStand; mkdir -p $R/Logs/ui; rm -f $R/Logs/ui/*.png; timeout 170 "$R/Game/Builds/Windows/MansLastStand.exe" -screen-fullscreen 0 -screen-width 1600 -screen-height 900 -uitest "$R/Logs/ui" -logFile "$R/Logs/ui/player.log" >/dev/null 2>&1; echo "ui exit $?"; grep -v "^shot\|^ok" $R/Logs/ui/log.txt | cut -c1-500 | awk '!s[$0]++' | head -40
cd $R/Logs/ui; python $R/tools/sheet.py ../ui.jpg 1000 *.png
