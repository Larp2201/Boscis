#!/usr/bin/env bash
# Are there gaps in the rock of the caves? Digs all of them the way the game does and shoots rays out of every tunnel: "miss" = a ray got out, there's a hole.
# (The mine's way in and the end of its rails are open on purpose. "back" with a direction near 0,0,0 is only a probe that started inside a spike.)
# tools/mapview/holes/holes.sh folder   PY = the python that has bpy
set -euo pipefail
H=$(realpath -m "$1"); mkdir -p "$H"; cd "$(dirname "$0")/../../.."; W=Assets/Boscis/Runtime/World
sed 's/static CaveMesh Plan()/public static readonly Vector3 MinX = V(-45.4f, -12.2f, -47f), MaxX = V(44.6f, 14.8f, 46f); public const float CellX = 0.9f; public static CaveMesh PlanX() => Plan(); static void Foo(params object[] a) { }\n        static CaveMesh Plan()/; s/ Lantern(cave/ Foo(cave/; s/ Crystals(/ Foo(/; /OreRock/d; /MineCart/d' $W/MineshaftMap.cs > "$H/MineshaftMap.cs"
sed -e "s#-main:Boscis.View#-main:Boscis.Holes tools/mapview/holes/Holes.cs#; s#cd \"\$(dirname \"\$0\")/../..\"#cd $PWD#; s#^LC_ALL=C mono .*#exit#" tools/mapview/view.sh > "$H/build.sh"
MAPVIEW_EXTRA="$W/CaveMesh.cs $W/MineCave.cs $W/DeepCave.cs" MAPVIEW_TMP=$H MAPVIEW_FILE=$H/MineshaftMap.cs bash "$H/build.sh" MineshaftMap x
LC_ALL=C mono "$H/MineshaftMap/view.exe" "$H"
ALL=mine,zone1,zone2,zone3,zone4
for g in "shaft shaft" "$ALL mine,zone1" "$ALL zone2,zone3" "$ALL zone4"; do ${PY:-python3} tools/mapview/holes/rays.py "$H" $g & done; wait
