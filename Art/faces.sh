#!/bin/bash
# faces.sh [--small]: all portraits, four Blenders side by side
B="/c/Program Files/Blender Foundation/Blender 5.2/blender.exe"; cd "$(dirname "$0")"; go(){ "$B" -b --factory-startup -P make_faces.py -- "$@" 2>&1 | grep -E "FAILED|Error:|line [0-9]"; }
( go pell corvane rootmind $1 & go tamarin hurrim brass ulumi zefir $1 & go rustkin aum tikankar vaskar ghorl $1 & go oolan sehrin volkar meridian ommi $1 & go sarrakh agent trader $1 & wait ); python sheet_faces.py 256
python owner_art.py   # the peoples the owner drew
