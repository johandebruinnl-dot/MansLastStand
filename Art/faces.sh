#!/bin/bash
# faces.sh [--small]: all portraits, four Blenders side by side
B="/c/Program Files/Blender Foundation/Blender 5.2/blender.exe"; cd "$(dirname "$0")"; go(){ "$B" -b --factory-startup -P make_faces.py -- "$@" 2>&1 | grep -E "FAILED|Error:|line [0-9]"; }
( go pell brass rustkin volkar meridian $1 & go agent trader $1 & wait )
python owner_art.py   # the twenty peoples of the owner
