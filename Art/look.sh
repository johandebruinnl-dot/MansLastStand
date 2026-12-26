#!/bin/bash
# look.sh race...   preview sheets of peoples, three Blenders at a time, at low priority and without a window
B="/c/Program Files/Blender Foundation/Blender 5.2/blender.exe"; cd /d/ClaudeCode/MansLastStand; a=(); b=(); c=(); i=0; for r in "$@"; do case $((i%3)) in 0) a+=($r);; 1) b+=($r);; 2) c+=($r);; esac; i=$((i+1)); done
go() { n=$1; shift; [ -n "$1" ] && nice -n 19 "$B" -b --factory-startup -P Art/peoples_look.py -- "$@" > Logs/look$n.txt 2>&1; }; go 1 "${a[@]}" & go 2 "${b[@]}" & go 3 "${c[@]}" & wait; for n in 1 2 3; do grep -h "^LOOK\|Error:\|^  File.*peoples_[abcd]\|^  File.*kit" Logs/look$n.txt; done | cut -c1-330
