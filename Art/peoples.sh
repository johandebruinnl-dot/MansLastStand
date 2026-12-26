#!/bin/bash
# peoples.sh [race...]    writes the models of the peoples (all of them without a name), four Blenders at low priority
B="/c/Program Files/Blender Foundation/Blender 5.2/blender.exe"; cd /d/ClaudeCode/MansLastStand; go() { nice -n 19 "$B" -b --factory-startup -P Art/peoples_all.py -- "$@"; }
if [ -n "$1" ]; then go "$@"; exit; fi
go lumen drovane kithrik ishari nommari tamarin & go ulumi sehrin ghorl rootmind oolan ommi & go sarrakh aum tikankar vaskar corvane & go ilyxi hurrim zefir brass rustkin pell & wait
