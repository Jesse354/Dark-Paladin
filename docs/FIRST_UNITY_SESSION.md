# Dark Paladin: first Unity session

For Jesse. Nothing here has been run in Unity yet; this session is the first real test.
Branch: `engy/integrate-unity-project` (all team code in one Unity project).

## Setup

1. Install Git and Git LFS (Git Large File Storage, which downloads the big art files). In a terminal run `git lfs install` once.
2. Clone the repository: `git clone https://github.com/Jesse354/Dark-Paladin`, then `cd` into it. In the repo run `git checkout engy/integrate-unity-project`.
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

## Paladin model (optional for now)

14. The final paladin mesh arrives on Epsilon's art branch, so you can skip this step if it is not in the project yet.
15. Find the paladin FBX in the Project window and select it. In the Inspector open **Rig**, set **Animation Type** to **Humanoid**, click **Apply**, then **Configure...**.
16. Check the mapping: the body bones should be filled in and shown in green. The 66-bone rig's `Root` bone stays unmapped. Click **Done**.

## What to send back

- A screenshot of the Console after import, and after each Play test.
- Notes on anything that felt wrong, failed, or looked off, with the step number.
