#!/bin/bash
# release_later.sh   puts the tested build aside in Builds/Ready, waits until the owner has closed the game, then gives it to them. Building and testing can go on meanwhile.
cd /d/ClaudeCode/MansLastStand; B=Game/Builds; robocopy.exe "$(cygpath -w "$PWD/$B/Test")" "$(cygpath -w "$PWD/$B/Ready")" //MIR //NFL //NDL //NJH //NJS //NP > /dev/null; [ $? -lt 8 ] || { echo "could not put the build aside"; exit 1; }
while :; do O=$(tools/release.sh Ready 2>&1); case "$O" in released*) echo "$(date +%H:%M) $O"; exit 0;; *running*) sleep 10;; *) echo "$O"; exit 1;; esac; done
