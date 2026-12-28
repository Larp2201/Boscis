#!/usr/bin/env bash
# Pictures of a map without Unity: tools/mapview/view.sh GlasgowMap out.jpg "x,y,z,yaw,pitch" ["x,y,z,yaw,pitch" ...]
# view.sh TempleMap out.ppm walk: can everybody get everywhere (Walk.cs)? Green: joined up with the start, red: not.
# The walk check knows furniture only after tools/mapview/shells.py has run (again after every new model).
# Runs the map's own code on a tiny stand-in for Unity (MiniUnity.cs, Shell.cs) and draws the result with Blender (bpy; PY = the python that has it).
# Colours, places and shapes are right; the game's own shaders and shadows aren't in it.
set -euo pipefail
cd "$(dirname "$0")/../.."
MAP=$1; OUT=$2; shift 2
D=${MAPVIEW_TMP:-tools/.out/mapview}/$MAP; mkdir -p "$D"
W=Assets/Boscis/Runtime/World
python3 - "$W/GameMap.cs" "$D/GameMap.cs" <<'P'
import sys, re
s = open(sys.argv[1]).read().replace('Rides.Get(boat).Model', 'boat.ToString()')
a = s.index('        // ------------------------------------------------------------ building helpers'); b = s.index('        /// <summary>A lantern on a rope from the roof of a cave.')
c = s.index('        public string Id { get; protected set; }'); d = s.index('        void Measure()')
e = s.index('        protected Bounds? Roam'); f = s.index('        public void Build()')
enum = re.search(r'public enum SpawnItem[^}]*\}', open(sys.argv[1].replace('World/GameMap', 'Things/Props')).read())[0]
head = s[e:f].replace('public MapLights Lights { get; private set; }', 'public MapLights Lights;')
open(sys.argv[2], 'w').write('''using System.Collections.Generic; using System.Linq; using Unity.AI.Navigation; using UnityEngine; using Boscis.Core;
namespace Boscis { ''' + enum + ''' public abstract partial class GameMap : MonoBehaviour {
''' + s[c:d] + head + '''
        protected abstract void BuildGeometry(); protected virtual bool Swum => false; protected virtual void AfterBuild() { }
        public void Start0() { Lights = gameObject.AddComponent<MapLights>(); Geo = new GameObject("Geo").transform; Geo.SetParent(transform, false); Dynamic = new GameObject("Dynamic").transform; Dynamic.SetParent(transform, false); BuildGeometry(); AfterBuild(); }
        static string K(Color c) => c.r + " " + c.g + " " + c.b;
        public string Mood() => K(Sky) + " " + K(Horizon ?? Color.Lerp(Sky, Color.white, 0.4f)) + " " + K(Ambient) + " " + K(SunColor) + " " + SunIntensity + " " + SunAngles.x + " " + SunAngles.y + " " + (Fog ? 1 : 0) + " " + K(FogColor) + " " + FogStart + " " + FogEnd;
''' + s[a:b] + '\n    public static Transform Loose => null; } }')
P
EXTRA=${MAPVIEW_EXTRA:-}
FILE=${MAPVIEW_FILE:-$(grep -l "class $MAP " $W/*.cs )}
# Of the lab: the hall, the west wing and the shopping centre (that stands round (230, 0, 0)).
[ "$MAP" = HubMap ] && FILE="tools/mapview/Hub.cs $W/HubHall.cs $W/HubWing.cs $W/CentreMap.cs $W/HubNowhere.cs"
case "$FILE" in *WarMaps2.cs) FILE="$FILE $W/WarMaps.cs";; esac
CORE=$(ls Assets/Boscis/Core/*.cs)
mcs -nologo -langversion:7.2 -nowarn:0649,0067,0169,0414,0436,1591,0660,0661,0659 -out:"$D/view.exe" -main:Boscis.View tools/mapview/MiniUnity.cs tools/mapview/Shell.cs tools/mapview/Walk.cs "$D/GameMap.cs" $W/Mason.cs $W/TubeSpec.cs $W/CityKit.cs $W/Track.cs $W/Bulk.cs $W/RoomKit.cs $W/LevelMap.cs $FILE $EXTRA $CORE -r:System.Numerics.dll -r:System.Numerics.Vectors.dll
[ "${1:-}" = walk ] && { LC_ALL=C mono "$D/view.exe" "$MAP" "$D/map.txt" "$OUT"; exit; }
LC_ALL=C mono "$D/view.exe" "$MAP" "$D/map.txt"
${PY:-python3} tools/mapview/draw.py "$D/map.txt" "$OUT" "$@"
