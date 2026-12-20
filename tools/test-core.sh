#!/usr/bin/env bash
# Compiles Boscis.Core and its tests with mono and runs them with NUnit (no Unity needed).
# Needs: apt-get install mono-devel libnunit-cil-dev nunit-console
set -euo pipefail
cd "$(dirname "$0")/.."
OUT=tools/.out
mkdir -p "$OUT"
NUNIT=$(ls /usr/lib/cli/nunit.framework-*/nunit.framework.dll | head -1)
mcs -nologo -target:library -langversion:7.2 -r:System.Numerics.dll -r:System.Numerics.Vectors.dll \
  -out:"$OUT/Boscis.Core.dll" $(find Assets/Boscis/Core -name '*.cs')
mcs -nologo -target:library -langversion:7.2 -r:System.Numerics.dll -r:System.Numerics.Vectors.dll \
  -r:"$OUT/Boscis.Core.dll" -r:"$NUNIT" -out:"$OUT/Boscis.Core.Tests.dll" $(find Assets/Boscis/Tests/Core -name '*.cs')
cp "$NUNIT" "$OUT/"
nunit-console -nologo "$OUT/Boscis.Core.Tests.dll" -xml="$OUT/results.xml"
