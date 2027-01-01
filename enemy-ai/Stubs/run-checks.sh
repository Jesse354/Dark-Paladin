#!/usr/bin/env bash
# LOCAL compile check only. Uses the single stub set in enemy-ai/Stubs plus narrative/Stubs.
set -u
cd /workspace/dark-paladin || exit 1
B=/tmp/dpbuild
mkdir -p "$B"
AI=$(find enemy-ai/Assets -name '*.cs')
NARR=$(find narrative/Assets -name '*.cs')
REAL="$(find combat/Scripts level-systems/Scripts -name '*.cs') $(find engy-unity/Assets/_Project/Scripts -name '*.cs' ! -path '*/Editor/*')"
STUBS="enemy-ai/Stubs/UnityEngineStubs.cs enemy-ai/Stubs/InputSystemStubs.cs narrative/Stubs/NarrativeUnityStubs.cs"
rm -f "$B/full.dll" "$B/tests.exe"
echo "AI: $(echo $AI | wc -w)  Narrative: $(echo $NARR | wc -w)  Team: $(echo $REAL | wc -w)"
mcs -langversion:Latest -define:ENABLE_INPUT_SYSTEM,ENABLE_LEGACY_INPUT_MANAGER -target:library -out:$B/full.dll $AI $NARR $REAL $STUBS
rc=$?
echo "compile exit: $rc"
[ $rc -eq 0 ] || exit $rc
mcs -langversion:Latest -define:ENABLE_INPUT_SYSTEM,ENABLE_LEGACY_INPUT_MANAGER,UNITY_EDITOR -out:$B/tests.exe $AI $NARR enemy-ai/Tests/EditMode/*.cs narrative/Tests/EditMode/*.cs $REAL $STUBS enemy-ai/Stubs/NUnitStubs.cs enemy-ai/Stubs/TestRunner.cs
rc=$?
echo "test compile exit: $rc"
[ $rc -eq 0 ] || exit $rc
mono $B/tests.exe
