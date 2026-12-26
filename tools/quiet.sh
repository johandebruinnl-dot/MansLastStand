#!/bin/bash
# quiet.sh <scenes> <name> [more options]   pictures without a window, so nobody who plays or works here is disturbed. Pictures in Logs/<name>.
R=D:/ClaudeCode/MansLastStand; N=$2; mkdir -p $R/Logs/$N; A=$1; shift 2; nice -n 19 timeout ${T:-280} "$R/Game/Builds/Test/MansLastStand.exe" -batchmode -shots "$R/Logs/$N" -only $A "$@" -logFile "$R/Logs/$N/player.log" >/dev/null 2>&1; echo "$N exit $?"; cut -c1-300 $R/Logs/$N/log.txt | grep -v "^shot\|No sound" | awk '!s[$0]++' | head -${H:-30}
