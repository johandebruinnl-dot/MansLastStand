#!/bin/bash
# round.sh   build, then all scenes in three runs side by side
cd /d/ClaudeCode/MansLastStand && bash tools/unity.sh build | grep -v VBCS || exit 1
bash tools/shots.sh menu,start,early,base,war,last a & bash tools/shots.sh panels,system,galaxy b & bash tools/shots.sh design,battle c & wait
