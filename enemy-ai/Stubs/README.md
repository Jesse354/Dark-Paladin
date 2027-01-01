# Stubs (compile-check only, NOT for import into Unity)

Nothing in this folder belongs in the Unity project. It exists only so the enemy AI can be compiled
and engine-free logic tested with mono outside Unity.

- UnityEngineStubs.cs: the single UnityEngine stub set used for compiling the AI together with combat/, level-systems/ and engy-unity/.
- InputSystemStubs.cs: minimal Input System stubs.
- NUnitStubs.cs: minimal NUnit.Framework attributes/asserts.
- TestRunner.cs: reflection runner for the EditMode tests.
- run-checks.sh: compiles everything together and runs all tests.

Additional stubs for the opening card are in narrative/Stubs/.

- EditorUnityStubs.cs: editor compile stubs reused from Gamma's combat/.verify/ (MeleeEditorStubs.cs and EditorStubs.cs), extended for the enemy arena.
- EnemyArenaStubs.cs: additional stubs for the enemy arena.
