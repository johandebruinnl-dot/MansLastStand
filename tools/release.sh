#!/bin/bash
# release.sh   gives the tested build to the owner: Builds/Test -> Builds/Windows, the one they start. Never while they are playing.
B=D:/ClaudeCode/MansLastStand/Game/Builds; W=$(powershell.exe -NoProfile -Command "@(Get-Process MansLastStand -ErrorAction SilentlyContinue | Where-Object { \$_.Path -like '*Builds\\Windows*' }).Count" | tr -d '\r')
[ "$W" = 0 ] || { echo "the owner's game is running, nothing copied"; exit 1; }
[ -f "$B/Test/MansLastStand.exe" ] || { echo "no test build"; exit 1; }
robocopy.exe "$(cygpath -w "$B/Test")" "$(cygpath -w "$B/Windows")" //MIR //NFL //NDL //NJH //NJS //NP > /dev/null; [ $? -lt 8 ] && echo "released $(grep -o 'Version = "[^"]*"' $B/../Assets/Game/Sim/Defs.cs)"
