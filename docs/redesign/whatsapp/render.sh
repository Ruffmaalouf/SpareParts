#!/usr/bin/env bash
# Renders the mockup pages to PNG with Edge. Usage: bash render.sh [scale]
cd "$(dirname "$0")"; W=$(pwd -W); K=${1:-2}; T=$(mktemp -d); T=$(cd "$T" && pwd -W)
shot() { "/c/Program Files (x86)/Microsoft/Edge/Application/msedge.exe" --headless=new --disable-gpu --hide-scrollbars --allow-file-access-from-files --user-data-dir="$T" --force-device-scale-factor="$K" --virtual-time-budget=12000 --window-size="$2" --screenshot="$W/$1.png" "file:///$W/$1.html" 2>&1 | grep -i "written"; }
shot 01-web 1600,1000; shot 02-web-photo 1600,1000; shot 03-desktop 1600,1034; K=3; shot 04-phone 1340,920; shot 05-closeup-chat 780,560
