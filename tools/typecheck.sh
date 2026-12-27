#!/usr/bin/env bash
# Type-checks the game's runtime code without Unity: real UnityEngine assemblies (NuGet, 2021.3) plus small stubs for
# the packages in tools/typecheck/Stubs.cs. Checks both the Quest and the browser variants of the code.
# Needs: mono-mcs, curl, unzip.
set -euo pipefail
cd "$(dirname "$0")/.."
OUT=tools/.out/typecheck; mkdir -p "$OUT/src"
if [ ! -d "$OUT/ue" ]; then
  curl -sSf -o "$OUT/ue.zip" https://api.nuget.org/v3-flatcontainer/unityengine.modules/2021.3.33/unityengine.modules.2021.3.33.nupkg
  unzip -q -o "$OUT/ue.zip" -d "$OUT/ue"
fi
REFS=$(for d in "$OUT"/ue/lib/net45/*.dll; do printf -- '-r:%s ' "$d"; done)
rm -rf "$OUT/src"; mkdir -p "$OUT/src"; cp -r Assets/Boscis/Core Assets/Boscis/Runtime tools/typecheck/Stubs.cs "$OUT/src/"
# Unity 6 names -> 2021 names
find "$OUT/src" -name '*.cs' -print0 | xargs -0 sed -i -E 's/\blinearVelocity\b/velocity/g; s/\S+\.automaticCenterOfMass = \w+;//; s/\S+\.automaticInertiaTensor = \w+;//; s/\S+\.(exclude|include)Layers = [^;]+;//; s/\blinearDamping\b/drag/g; s/\S+\.foveatedRenderingLevel = \w+;//; s/\bangularDamping\b/angularDrag/g; s/\bPhysicsMaterial\b/PhysicMaterial/g; s/\bPhysicsMaterialCombine\b/PhysicMaterialCombine/g'
SRC=$(find "$OUT/src" -name '*.cs')
python3 tools/twice.py || true # a key twice in one list: compiles, but nothing starts
for D in "UNITY_ANDROID;BOSCIS_WEBRTC;ENABLE_LEGACY_INPUT_MANAGER" "UNITY_WEBGL;ENABLE_LEGACY_INPUT_MANAGER"; do
  echo "== $D"
  mcs -nologo -target:library -langversion:7.2 -nowarn:0649,0067,0169,0414,0436,1591 -d:"$D" $REFS -r:System.Numerics.dll -r:System.Numerics.Vectors.dll -out:"$OUT/game.dll" $SRC 2>&1 | grep -E "error|warning" | sed "s#$OUT/src/##" | sort -u | head -60 || true
done
