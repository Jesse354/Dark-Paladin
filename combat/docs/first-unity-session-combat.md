## Combat: sword and axe

1. Choose **Clanker Studios > Combat > Build Melee Test Arena**. This opens **Assets/_Project/Combat/Scenes/MeleeTestArena.unity**.
2. Press **Play** and click the Game window. The test player, camera and lock-on spawn automatically at the **PlayerSpawnPoint**. Only if that fails: stop Play mode, drag the **Humanoid** paladin into the Hierarchy, select him, and choose **Clanker Studios > Combat > Set Up Selected Humanoid for Melee Test**, then save and press Play. Manual setup: `combat/README.md`.
3. **F1** shows or hides the debug display. **F2** restores the dummies and your health.

**Controls:** WASD moves; left mouse is light attack; right mouse is heavy; **1** sword; **2** axe; **F** parry; **Left Ctrl** dash. Release movement keys before attacking. Your first attack locks on; **Q** toggles lock-on and **Tab** switches targets.

**Walk up to the 3 m dummy and face it.** The 6 m and 9 m dummies are for testing lock-on and Tab.

- **Sword (1):** Left-click three times, clicking again just after each hit. Hits should begin after **10, 8 and 9 frames** and deal **12, 12 and 16 damage**. Right-click for heavy: **26 damage**.
- **Switch:** While Idle, press **2**. The switch should take **24 frames** (0.4 seconds).
- **Axe (2):** Three light attacks should deal **18, 18 and 22 damage**. Press F2, then right-click: **40 damage**.
- **Stagger:** Dummies have **40 poise**. The axe heavy should stagger one for **45 frames** (0.75 seconds).
- **Guard:** Face the blue dummy on the left from its front. A sword light should be blocked (0 damage). Press F2 and use the axe heavy: the guard breaks for **90 frames**. Hit it again with a sword light: **15 damage**, up from 12 (+25%). The breaking hit itself deals **20** (half of 40), without the extra 25%.
- **Parry:** Return to the sword and stand in front of the blue dummy. When **ATTACK INCOMING** counts nearly to zero, press **F**. The display should say perfect (sword frames 3–8) or normal (9–14). Press F away from enemies to check that it reports a missed parry.

**If something is off:** Send a screenshot of the debug display, the keys you pressed, the dummy you hit, and the first red errors from **Window > General > Console**. Mention any missed hits, hits from too far away, sliding, or weapons pointing the wrong way.
