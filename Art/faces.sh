#!/bin/bash
# faces.sh [--small]: all portraits, four Blenders side by side
B="/c/Program Files/Blender Foundation/Blender 5.2/blender.exe"; cd "$(dirname "$0")"; go(){ "$B" -b --factory-startup -P make_faces.py -- "$@" 2>&1 | grep -E "FAILED|Error:|line [0-9]"; }
( go tamarin hurrim brass ulumi zefir $1 & go rustkin kithrik aum tikankar vaskar ghorl $1 & go oolan sehrin volkar meridian ommi $1 & go lumen drovane sarrakh agent trader nommari $1 & wait ); python sheet_faces.py 256
