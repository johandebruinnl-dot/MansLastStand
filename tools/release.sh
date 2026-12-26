#!/bin/bash
# release.sh [folder]   gives a tested build to the owner: Builds/Test (or Builds/<folder>) -> Builds/Windows, the one they start. Never while they are playing.
B=D:/ClaudeCode/MansLastStand/Game/Builds; F=${1:-Test}; W=$(powershell.exe -NoProfile -Command "@(Get-Process MansLastStand -ErrorAction SilentlyContinue | Where-Object { \$_.Path -like '*Builds\\Windows*' }).Count" | tr -d '\r')
[ "$W" = 0 ] || { echo "the owner's game is running, nothing copied"; exit 1; }
[ -f "$B/$F/MansLastStand.exe" ] || { echo "no build in $F"; exit 1; }
robocopy.exe "$(cygpath -w "$B/$F")" "$(cygpath -w "$B/Windows")" //MIR //NFL //NDL //NJH //NJS //NP > /dev/null; [ $? -lt 8 ] && echo "released $F"
