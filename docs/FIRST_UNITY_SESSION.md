# Dark Paladin: first Unity session

For Jesse. Nothing here has been run in Unity yet; this session is the first real test.
Branch: `main` (all team code in one Unity project).

## Setup

1. Install Git and Git LFS (Git Large File Storage, which downloads the big art files). In a terminal run `git lfs install` once.
2. Clone the repository: `git clone https://github.com/Jesse354/Dark-Paladin`, then `cd` into it. You start on `main`, which has everything.
3. Open **Unity Hub**, click **Add > Add project from disk**, and pick the `engy-unity` folder. Use Unity **6000.2.10f1**.
4. Wait for the import to finish (the progress bar at the bottom right). The first import can take several minutes.

## First checks

5. Open **Window > General > Console**. Click the red error icon at the top right of the Console to show errors. It should show **0**. If not, screenshot the Console with the first errors visible, and double-click one error to see the file and line.
6. If everything looks pink or unlit, the URP asset (Universal Render Pipeline, the graphics setup) is not assigned. Go to **Edit > Project Settings > Graphics** and set **Scriptable Render Pipeline Settings**. If no pipeline asset exists, create one with **Assets > Create > Rendering > URP Asset (with Universal Renderer)** and assign it there. URP 17.2.0 is already in the project.
7. Check **Edit > Project Settings > Player > Other Settings > Active Input Handling**. It should be **Input System Package (New)** or **Both**.

## Movement test (gray arena)

8. Open any empty scene (for example the default untitled scene) and press **Play**. The game builds a gray test arena automatically: floor, ramps, steps, a wall, a capsule player and two dummy targets.
9. Click inside the Game window so it receives keys. Controls:
   - **WASD** or arrow keys: move. Mouse: look. **Left Shift**: sprint. **Space**: jump.
   - **Left Ctrl** (gamepad B / East button): dash.
   - **Q** or middle mouse button (gamepad right stick press): lock on or off.
   - **Tab** (gamepad right bumper): switch target.
10. Check:
    - Walking and running feel right, and the camera follows smoothly.
    - The dash covers about **3.0 m** and is a quick straight burst, not a roll.
    - Lock-on picks the target nearest the center of the screen, and Tab switches between the two dummies.

## Combat: sword and axe

11. Choose **Clanker Studios > Combat > Build Melee Test Arena**. This opens **Assets/_Project/Combat/Scenes/MeleeTestArena.unity**.
12. Press **Play** and click the Game window. The test player, camera and lock-on spawn automatically at the **PlayerSpawnPoint**. Only if that fails: stop Play mode, drag the **Humanoid** paladin into the Hierarchy, select him, and choose **Clanker Studios > Combat > Set Up Selected Humanoid for Melee Test**, then save and press Play. Manual setup: `combat/README.md`.
13. **F1** shows or hides the debug display. **F2** restores the dummies and your health.

**Controls:** WASD moves; left mouse is light attack; right mouse is heavy; **1** sword; **2** axe; **F** parry; **Left Ctrl** dash. Release movement keys before attacking. Your first attack locks on; **Q** toggles lock-on and **Tab** switches targets.

**Walk up to the 3 m dummy and face it.** The 6 m and 9 m dummies are for testing lock-on and Tab.

- **Sword (1):** Left-click three times, clicking again just after each hit. Hits should begin after **10, 8 and 9 frames** and deal **12, 12 and 16 damage**. Right-click for heavy: **26 damage**.
- **Switch:** While Idle, press **2**. The switch should take **24 frames** (0.4 seconds).
- **Axe (2):** Three light attacks should deal **18, 18 and 22 damage**. Press F2, then right-click: **40 damage**.
- **Stagger:** Dummies have **40 poise**. The axe heavy should stagger one for **45 frames** (0.75 seconds).
- **Guard:** Face the blue dummy on the left from its front. A sword light should be blocked (0 damage). Press F2 and use the axe heavy: the guard breaks for **90 frames**. Hit it again with a sword light: **15 damage**, up from 12 (+25%). The breaking hit itself deals **20** (half of 40), without the extra 25%.
- **Parry:** Return to the sword and stand in front of the blue dummy. When **ATTACK INCOMING** counts nearly to zero, press **F**. The display should say perfect (sword frames 3–8) or normal (9–14). Press F away from enemies to check that it reports a missed parry.

**If something is off:** Send a screenshot of the debug display, the keys you pressed, the dummy you hit, and the first red errors from **Window > General > Console**. Mention any missed hits, hits from too far away, sliding, or weapons pointing the wrong way.

## Enemies

14. Stop Play mode if it is running. Choose **Clanker Studios > AI > Build Enemy Test Arena**. This opens **Assets/_Project/AI/Scenes/EnemyTestArena.unity**. Check **Window > General > Console** for red errors. The enemy arena creates or reuses the full sword and axe weapons from the melee test arena, so you can build either arena first. If you built the enemy arena with an earlier version, run this menu again to update its weapons.
15. Optional: drag a player into the Hierarchy and save. Run the same menu again. There should still be only one arena, and your player should stay where you left it.
16. Press **Play** and click the Game window. You should see two red swordsmen, one blue shield cultist, and one green archer on the raised ledge about 20 m away. The display in the upper-right corner should say **NavMesh**. **F2** hides or shows this enemy display in this arena. The controls are the same as in the combat test above.
17. Without pressing Q, wait for an enemy to notice you. The camera should lock on to an enemy by itself. The display should say **Lock-on notified of combat start: yes**.
18. Record a short clip of the fight and check it against the visual review checklist (`qa/visual-review-checklist.md`):
    - [ ] Each enemy flashes clearly before attacking, including the distant archer, when viewed from the normal gameplay camera.
    - [ ] The pale marker on each enemy points toward your character when the enemy strikes.
    - [ ] Arrows start at the bow on the archer's left side and fly point-first toward you. An arrow you don't dodge hurts you. Dodging with **Left Ctrl** at the right time avoids it.
    - [ ] Lead the enemies near the walls and the ledge. Enemies and arrows don't pass through walls, and the archer stays on its ledge.
    - [ ] Only one melee enemy and one ranged enemy attack at the same time. The F2 display shows who is attacking.
    - [ ] Sword (**1**) and axe (**2**) each perform three-hit light combos with left mouse, with the same damage as in the combat test.
    - [ ] After a perfect parry with the sword (**F**), left-click right away to perform the sword riposte.
    - [ ] Parry an attack with **F**, or stagger an enemy with the axe (**2**, right mouse). The enemy stops attacking and you get a chance to hit back. Hit the archer while it is flashing; it should stop its shot.
19. While an enemy is flashing or an arrow is flying, press **F3**. Flashes and arrows should disappear, and all four enemies should return to their starting positions with full health. Kill one enemy and press **F3** again; it should reappear.
20. Write down your name, the date and time (MT), and the name of the clip you checked, along with anything that looked wrong.

Sign-off: Reviewer / date (MT) / commit / clip checked / any failed item and notes.

## Paladin model (optional for now)

21. The final paladin mesh arrives on Epsilon's art branch, so you can skip this step if it is not in the project yet.
22. Find the paladin FBX in the Project window and select it. In the Inspector open **Rig**, set **Animation Type** to **Humanoid**, click **Apply**, then **Configure...**.
23. Check the mapping: the body bones should be filled in and shown in green. The 66-bone rig's `Root` bone stays unmapped. Click **Done**.

## What to send back

- A screenshot of the Console after import, and after each Play test.
- Notes on anything that felt wrong, failed, or looked off, with the step number.
