#!/bin/bash
# build_all.sh ground|space|all    builds all models, several Blenders side by side
B="/c/Program Files/Blender Foundation/Blender 5.2/blender.exe"; cd "$(dirname "$0")"; go() { f=$1; shift; "$B" -b --factory-startup -P $f -- "$@" & }
if [ "$1" != space ]; then go models_ground.py hq power_coal mine habitat lab works; go models_ground.py factory turret sam laser exchange power_fission power_fusion shield; go models_ground.py spaceport tank heavy launcher scout gunship strider skimmer; go models_ground.py fir0 fir1 oak0 oak1 rock0 rock1 rock2 deposit rocks quarry mine_l2 mine_l3 quarry_l2 quarry_l3 factory_l2 factory_l3; fi
if [ "$1" != ground ]; then go models_space.py interceptor pathfinder barge asteroids corvette frigate platform 'c_*' rocketmissile; go models_space.py cruiser battleship shipyard colonybase hivestation tradestation ancientring; fi; go models_ages.py; go models_rings.py; wait
if [ "$1" != ground ]; then bash peoples.sh; python peoples_names.py; fi   # everything the 23 peoples built, and its names
