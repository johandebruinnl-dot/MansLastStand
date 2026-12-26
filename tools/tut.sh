#!/bin/bash
# tut.sh   a pupil with a virtual mouse follows the guide of the tutorial, in four runs side by side;  tut.sh 3 2 3 = only run 3, phases 2 to 3 (counted from 0)
R=D:/ClaudeCode/MansLastStand; one() { mkdir -p $R/Logs/tut$1; rm -f $R/Logs/tut$1/*.png; timeout 280 "$R/Game/Builds/Windows/MansLastStand.exe" -screen-fullscreen 0 -screen-width ${W:-1600} -screen-height ${H:-900} -uitest "$R/Logs/tut$1" -tutorial $2 -until $3 -saves tut$1 -logFile "$R/Logs/tut$1/player.log" >/dev/null 2>&1; echo "== tut$1 exit $?"; grep -v "^shot\|No sound" $R/Logs/tut$1/log.txt | cut -c1-300; cd $R/Logs/tut$1; python $R/tools/sheet.py ../tut$1.jpg 800 *.png; }
if [ -n "$1" ]; then while [ -n "$1" ]; do one $1 $2 $3 & shift 3; done; else one 1 0 1 & one 2 2 3 & one 3 4 4 & one 4 5 9 & fi; wait
