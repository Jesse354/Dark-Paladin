#!/usr/bin/env bash
# LOCAL compile check only. Uses the single stub set in enemy-ai/Stubs plus narrative/Stubs.
# Integration layout: all runtime game code lives in engy-unity/Assets/_Project/Scripts
# (Combat/, Level/, AI/, Narrative/ moved there with git mv). EditMode tests live in
# engy-unity/Assets/_Project/Tests/EditMode. Runs from any checkout location.
set -u
cd "$(dirname "$0")/../.." || exit 1
B=/tmp/dpbuild
mkdir -p "$B"
SRC=engy-unity/Assets/_Project/Scripts
TESTS=engy-unity/Assets/_Project/Tests/EditMode
REAL=$(find $SRC -name '*.cs' ! -path '*/Editor/*' | sort)
AITESTS=$(find $TESTS/AI -name '*.cs' | sort)
NARRTESTS=$(find $TESTS/Narrative -name '*.cs' | sort)
EDITOR="$(find $SRC/Editor/AI $SRC/Editor/Combat -name '*.cs' | sort)"
STUBS="enemy-ai/Stubs/UnityEngineStubs.cs enemy-ai/Stubs/InputSystemStubs.cs narrative/Stubs/NarrativeUnityStubs.cs enemy-ai/Stubs/EditorUnityStubs.cs enemy-ai/Stubs/EnemyArenaStubs.cs"
DEFINES=ENABLE_INPUT_SYSTEM,ENABLE_LEGACY_INPUT_MANAGER,DP_CORE_HEALTH
rm -f "$B/full.dll" "$B/editor.dll" "$B/dev.dll" "$B/legacy.dll" "$B/tests.exe"
echo "Runtime: $(echo $REAL | wc -w)  AI tests: $(echo $AITESTS | wc -w)  Narrative tests: $(echo $NARRTESTS | wc -w)  Editor: $(echo $EDITOR | wc -w)"
mcs -langversion:Latest -define:$DEFINES -target:library -out:$B/full.dll $REAL $STUBS
rc=$?
echo "compile exit: $rc"
[ $rc -eq 0 ] || exit $rc
mcs -langversion:Latest -define:$DEFINES,UNITY_EDITOR -target:library -out:$B/editor.dll $REAL $EDITOR $STUBS
rc=$?
echo "editor compile exit: $rc"
[ $rc -eq 0 ] || exit $rc
mcs -langversion:Latest -define:ENABLE_INPUT_SYSTEM,DEVELOPMENT_BUILD,DP_CORE_HEALTH -target:library -out:$B/dev.dll $REAL $STUBS
rc=$?
echo "development Input System compile exit: $rc"
[ $rc -eq 0 ] || exit $rc
mcs -langversion:Latest -define:ENABLE_LEGACY_INPUT_MANAGER,DEVELOPMENT_BUILD,DP_CORE_HEALTH -target:library -out:$B/legacy.dll $REAL $STUBS
rc=$?
echo "development legacy-input compile exit: $rc"
[ $rc -eq 0 ] || exit $rc
mcs -langversion:Latest -define:$DEFINES,UNITY_EDITOR -out:$B/tests.exe $AITESTS $NARRTESTS $REAL $EDITOR $STUBS enemy-ai/Stubs/NUnitStubs.cs enemy-ai/Stubs/TestRunner.cs
rc=$?
echo "test compile exit: $rc"
[ $rc -eq 0 ] || exit $rc
mono $B/tests.exe
