#!/bin/bash
# release_later.sh   waits until the owner has closed the game, then gives them the tested build
cd /d/ClaudeCode/MansLastStand; while :; do O=$(tools/release.sh 2>&1); case "$O" in released*) echo "$(date +%H:%M) $O"; exit 0;; *running*) sleep 15;; *) echo "$O"; exit 1;; esac; done
