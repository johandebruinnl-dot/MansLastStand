#!/bin/bash
# unity.sh setup | build [path]   runs Unity without a window; the log goes to Logs/  (a build lands in Builds/Test; tools/release.sh gives it to the owner)
U="C:/Program Files/Unity/Hub/Editor/6000.6.5f1/Editor/Unity.exe"; P="D:/ClaudeCode/MansLastStand/Game"; L="D:/ClaudeCode/MansLastStand/Logs"
case "$1" in
 setup) "$U" -batchmode -quit -projectPath "$P" -executeMethod MLS.EditorTools.ProjectSetup.Run -logFile "$L/setup.log";;
 build) "$U" -batchmode -projectPath "$P" -executeMethod MLS.EditorTools.ProjectSetup.BuildWindows -buildPath "${2:-Builds/Test/MansLastStand.exe}" -logFile "$L/build.log";;
esac
r=$?; echo "exit $r"; grep -hE "error CS|Shader error|\[Build\]|\[Setup\]|Exception:|Aborting batchmode" "$L/$([ "$1" = setup ] && echo setup || echo build).log" | sort -u | head -40; exit $r
