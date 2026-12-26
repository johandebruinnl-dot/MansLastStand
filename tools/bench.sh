#!/bin/bash
# bench.sh build            compile the simulator
# bench.sh [games] [difficulty] [extra options]   play games (several of these can run at the same time)
cd /d/ClaudeCode/MansLastStand/tools/SimBench || exit 1
if [ "$1" = build ]; then dotnet build -c Release -v q 2>&1 | grep -E 'error' | sort -u | head -20; exit; fi
dotnet bin/Release/net8.0/SimBench.dll ../../Game/Assets/Game/Resources/Data "$@"
