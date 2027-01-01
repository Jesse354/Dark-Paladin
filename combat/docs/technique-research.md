# Dark Paladin: weapon technique research (sword, axe, bow)

Author: Gamma (weapons/combat). Started Dec 31, 2026, after the 11:00 PM MT jam kick-off.
Status: research and translation into game terms. Frame numbers are **starting targets** for tuning, not locked decisions. Anything marked **proposal** is for Jesse to review. Jesse's own enemy list replaces the breakdown's proposed enemies and weaknesses.

Reach numbers used throughout (team coordination, Dec 31):

| Measure | Value |
|---|---|
| Bound sword blade | ~1.3 m |
| Sword effective reach, standing | ~2.2 m |
| Sword effective reach, lunge / passing step | ~2.8 m |
| Bound axe (long haft) reach | ~2.6 m |
| Axe horizontal sweep arc | ~150° |
| Bow effective range | 35 m |
| Bow max range | 60 m |
| Dodge (dash) travel | 3.0 m in 0.25 s (15 frames), starting at 16 m/s; owned by Engy |
| Recommended melee arena | at least 12 × 12 m for 3–4 enemies |

All frame counts are at 60 fps (1 frame ≈ 16.7 ms). "Startup" is from input to the first active hit frame, "active" is when the hitbox can hit, "recovery" is from the last active frame until the paladin can act freely again.

---

## 1. Sword (longsword / arming sword, HEMA)

### What the sources say

**Guards are start and end points, not poses to hold.** Liechtenauer's tradition names only four guards (the *Vier Leger*): *Ochs* (high, point toward the opponent's face), *Pflug* (low, point forward from the hip), *Vom Tag* ("from the roof", sword held high above or beside the head) and *Alber* ("fool", point low and forward, inviting an attack). The gloss warns against staying in a guard: "He who lies still, is dead, he who moves is still alive." Source: [Wiktenauer, Vier Leger](https://wiktenauer.com/index.php?title=Vier_Leger).

Fiore dei Liberi gives twelve longsword guards, and later study treats them as the beginning and end of every sword movement, sometimes a midpoint. A *fendente* (descending blow) finishes in the boar's tooth guard (*dente di cinghiaro*). Source: [Swordschool, Fiore: The 12 Longsword Guards](https://wiki.swordschool.com/wiki/Fiore:_The_12_Longsword_Guards), [HEMA Penzance, The Twelve Guards of Fiore's Longsword](https://hemapenzance.com/blog/the-twelve-guards-of-fiores-longsword).

**Stance.** A typical longsword stance: lead foot pointing at the opponent, rear foot turned 45–90° out, knees slightly bent, torso upright. Source: [HEMA 101, Beginner's Guide to Fencing with the Longsword](https://www.hema101.com/post/beginner-s-guide-to-fencing-with-the-longsword). In the Liechtenauer stance weight is even between the feet and the torso is turned about 45° away from the opponent, so the chest faces the same way as the back foot. Source: [James Colton, Kunst des Fechtens: The Liechtenauer Tradition](https://www.jamescolton.com/articles/liechtenauer-longsword/).

**Footwork.**
- *Passing step*: the rear foot steps forward past the lead foot, so the stance switches sides (left foot forward becomes right foot forward). It covers the most ground.
- *Gathering step*: the lead foot steps forward (or the rear foot back), and the other foot follows, so the same foot stays in front. It keeps the guard and facing stable.
- *Triangle step*: a passing step done to the side or diagonally, which creates a new centre line. Useful for stepping off the line of an attack.
Source: [HEMA 101, Beginner's Guide](https://www.hema101.com/post/beginner-s-guide-to-fencing-with-the-longsword).

**Cuts and hip/torso rotation.** The basic cuts are *Oberhau* (from above), *Mittelhau* (horizontal) and *Unterhau* (rising from below); *Zornhau* ("wrath cut") is a powerful diagonal Oberhau. In Colton's description of an Oberhau, the fighter passes forward with the back foot, the torso turns about 45° toward the cut so it squares to the target, and the cut cleaves through by rotating the torso roughly another 45° while pivoting the back foot. Source: [James Colton, Liechtenauer longsword](https://www.jamescolton.com/articles/liechtenauer-longsword/). Power comes from the ground up: the feet push against the ground, the hips turn with the shoulders (not against them), and the arms extend. When the feet are not planted, the hips counter-rotate and the cut loses power. Source: [Sword STEM, Power Through The Body](https://swordstem.com/2020/05/26/power-through-the-body-or-how-i-learned-to-do-a-leaping-cut/).

**Cuts vs thrusts.** Cuts are delivered with the edge and carry through; thrusts are delivered with the point, usually with the arms extending and a step, and reach farther for the same body position. Ochs naturally threatens a thrust and can unwind into Vom Tag for a cut from above. Source: [HEMA 101, Beginner's Guide](https://www.hema101.com/post/beginner-s-guide-to-fencing-with-the-longsword).

**Recovery.** Because guards are the end of each movement, a cut does not stop dead: it flows into the opposite guard (for example a right Oberhau ends low on the left, near a left Pflug or boar's tooth), from which the next action starts. A realistic recovery is therefore a short, readable settle into the next guard, not a snap back to the starting pose.

### Bound-sword adjustments
The bound sword has no mass, so the paladin does not fight its weight. Keep the body mechanics real anyway (locked: realistic movement): the hips and feet still drive the cut, and the blade still has to travel through its arc. What changes is speed of redirection and size: the blade can be oversized but reasonable (~1.3 m blade), and direction changes between cuts can be a little crisper than with steel. Do not make it float or spin without footwork.

### Sword move list (game terms, starting targets)

| Move | Input (proposal) | Technique basis | Startup | Active | Recovery | Root motion | Reach |
|---|---|---|---|---|---|---|---|
| Light 1: right Oberhau | Light | Vom Tag → diagonal cut, passing step | 10 f | 4 f | 16 f | 0.6 m forward | 2.2 m |
| Light 2: left rising Unterhau | Light (chain) | from the end guard of Light 1, rising cut | 8 f | 4 f | 16 f | 0.3 m | 2.2 m |
| Light 3: Mittelhau | Light (chain) | horizontal cut, gathering step | 9 f | 5 f | 18 f | 0.4 m | 2.3 m |
| Thrust from Pflug/Ochs | Light + forward, or dedicated | point-forward thrust with passing step | 9 f | 3 f | 15 f | 0.9 m | 2.6 m |
| Heavy: Zornhau | Heavy | committed diagonal cut, full hip turn | 20 f | 5 f | 26 f | 0.8 m | 2.4 m |
| Heavy: lunge thrust | Heavy + forward | deep passing step / lunge | 18 f | 4 f | 28 f | 1.4 m | 2.8 m |
| Riposte | Light during riposte window after parry | fast thrust or cut from the parry | 6 f | 3 f | 14 f | 0.5 m | 2.5 m |

Damage, poise and cancel windows are in [combat-design.md](combat-design.md).

**Root motion and footwork notes**
- Every attack moves the feet. Light 1 and the thrusts use a passing step (the rear foot comes through), Light 3 uses a gathering step. The root motion curve should start as the rear foot pushes, peak during the active frames, and stop before recovery ends.
- Locomotion stays available between attacks; during startup the paladin can still turn up to ~30° toward a lock-on target ("tracking"), and tracking stops when active frames begin.
- Recovery can be cancelled into a dodge from ~60% of recovery, and into the next combo hit from the combo window. It cannot be cancelled into another heavy.

**Hip/torso rotation beats (for key poses)**
1. *Anticipation* (start of startup): hips and shoulders coil slightly away from the cut side; weight shifts to the rear foot.
2. *Drive* (mid startup): rear foot pushes, hips begin turning toward the target, shoulders follow a few frames later.
3. *Contact* (active): hips square to the target, arms extended, edge aligned with the arc.
4. *Follow-through* (end of active): torso turns past the target ~30–45°, blade continues into the opposite guard.
5. *Settle* (recovery): feet re-set into stance, sword returns to a ready guard (Vom Tag or Pflug).

**What makes it read as realistic on screen**
- The feet move before or with the blade; the cut is not an arm-only swing.
- Hips lead, shoulders follow, arms extend last.
- The blade passes through the target line and ends in a different guard than it started.
- Thrusts extend the arms and step in; they are not short pokes.
- Recovery is visible and slightly punishable, so timing matters.

---

## 2. Axe (war axe, bearded axe, Dane axe)

### What the sources say

**Bearded axe.** The "beard" is the lower part of the blade extending below the haft. It gives a wide cutting edge while keeping the head light, and it was useful in battle for pulling a weapon or shield out of an enemy's grasp. Source: [Wikipedia, Bearded axe](https://en.wikipedia.org/wiki/Long-bearded_axe).

**Dane axe.** A two-handed long axe used by elite troops such as the Danish king's *hird* and Anglo-Saxon housecarls. The head was thin and relatively light (about 1–2 lb), on a long haft (around 5 ft in this account), which gave leverage and concentrated the swing on a small edge. Because it needed two hands, the wielder could not use a shield at the same time. In a shield wall, axe fighters stepped forward through gaps to deliver overhead or diagonal cleaves. The extended "horns" of the head were used to hook shield rims, trip ankles and pull at opponents. Source: [The Archaeologist, The Viking Age Weaponry: The Development of the Dane Axe](https://www.thearchaeologist.org/blog/the-viking-age-weaponry-the-development-of-the-dane-axe). (This is a popular summary; treat the dramatic claims as flavour, the mechanics as the useful part.)

**Implications for the game**
- A long axe is a committed weapon: a big swing builds momentum through a long arc, and once it is moving it is hard to stop. That gives long startup and long recovery.
- Its strengths are reach, leverage and hooking. Pulling a shield down or aside is the natural answer to a shielded enemy.
- Two-handed grip means the hands slide on the haft: wide swings use a hand near the end, close control uses a hand higher up.

### Bound-axe adjustments
The bound axe has no mass, so the paladin can carry a long-haft axe (~2.6 m reach) without the real weapon's inertia. Keep the commitment readable: the wind-up, the weight shift and the follow-through should still be big, because that is what makes the axe feel heavy and dangerous. The "momentum" is shown through body motion and timing, not through the weapon's weight. Being massless allows slightly faster recovery than a real Dane axe, but the axe must stay clearly slower than the sword.

### Axe move list (game terms, starting targets)

| Move | Input (proposal) | Technique basis | Startup | Active | Recovery | Root motion | Reach / arc |
|---|---|---|---|---|---|---|---|
| Light 1: diagonal chop (right) | Light | overhead-diagonal cleave, step in | 16 f | 5 f | 24 f | 0.5 m | 2.6 m |
| Light 2: rising diagonal (left) | Light (chain) | return cut from the low end position | 14 f | 5 f | 24 f | 0.3 m | 2.5 m |
| Light 3: horizontal sweep | Light (chain) | wide haft swing | 18 f | 7 f | 28 f | 0.4 m | 2.6 m, ~150° |
| Heavy: overhead cleave | Heavy | full overhead, both hands at the end of the haft | 30 f | 6 f | 38 f | 0.9 m | 2.7 m, guard break |
| Heavy: shield hook | Heavy + back, or hold Heavy | beard/horn hooks the shield rim and pulls it down | 26 f | 6 f | 32 f | 0.7 m | 2.6 m, guard break + pull |
| Haft strike / butt jab | Light while very close (optional) | haft end thrust to make space | 12 f | 3 f | 18 f | 0.2 m | 1.6 m |

**Root motion and footwork notes**
- The axe steps in with the swing: a passing or gathering step timed with the downswing, landing as the blade hits. Heavy overhead: rear foot drives, front foot plants hard at contact.
- The shield hook steps forward and then pulls back: root motion forward during startup, a small backward shift during recovery as the shield is dragged.
- Turning during axe startup is limited (~15°), because the swing is committed.

**Hip/torso rotation beats**
1. *Wind-up*: axe raised over the shoulder or behind the head, torso coils, weight on the rear foot. This is the long, readable telegraph.
2. *Step and drop*: front foot steps, hips drive forward, torso uncoils.
3. *Impact*: arms extend, hips and shoulders square, the whole body drops slightly into the strike.
4. *Follow-through*: the head carries past the target toward the ground or across the body; the paladin must visibly recover the axe back up.
5. *Recovery*: re-grip and raise to guard. This is the punish window for enemies and the reason axe play is about choosing the moment.

**What makes it read as realistic on screen**
- A long, visible wind-up and a heavy landing; the body sinks into the blow.
- The follow-through carries past the target instead of stopping on it.
- Wide sweeps turn the whole body, feet pivot.
- The hook visibly catches and drags the shield, and the shield bearer's guard opens.

---

## 3. Bow

### What the sources say

The basic shot sequence is: stance, nock the arrow on the string, draw in one smooth motion with the bow arm steady, come to the same anchor point every shot, release, and hold the follow-through. Source: [Bow Advise, How to Nock, Draw, Anchor, and Release Correctly](https://bowadvise.com/how-to-nock-draw-anchor-release-correctly/). A consistent anchor (commonly at the jaw/under the chin for modern target archery, or to the ear/cheek in some historical styles) and back tension through the shoulder blades make the release clean. Source: [Archery Supplier, Archery Anchor Point](https://archerysupplier.com/archery-anchor-point/). Holding at full draw is tiring; coaches use timed full-draw holds as strength drills. Source: [Online Archery Academy, Full Draw Holds](https://www.onlinearcheryacademy.com/full-draw-holds/).

Historical war bows were powerful. English longbows were typically around 1.8–2.0 m long, and draw weight estimates range from about 80–110 lb up to much higher figures from the Mary Rose bows. Source: [Wikipedia, English longbow](https://en.wikipedia.org/wiki/English_longbow). A heavy bow is drawn in roughly one to two seconds by a trained archer and cannot be held at full draw for long. (Estimate from general practice; the sources above do not give a single draw-time figure.)

### Bound-bow adjustments
- No mass and no draw weight: the paladin can draw a large bow smoothly and hold it longer than a real war bow allows. Still show the effort in the body: bow arm steady, draw hand pulled to the anchor with the back, shoulders set.
- Arrows can be bound light-arrows formed with the bow (proposal, visual only; no gameplay power implied). They fly straight or nearly straight; see the design doc for the choice between straight-line and light ballistic flight.
- The bow can be summoned and dismissed like the other bound weapons.

### Bow sequence (game terms, starting targets)

| Phase | What happens | Frames / time |
|---|---|---|
| Enter aim | Bow summoned if not in hand; stance turns side-on, bow arm rises | 12 f |
| Nock | Draw hand brings the arrow to the string (lower body stays set) | 10 f |
| Draw | Draw hand pulls to anchor; draw fraction rises 0 → 1 | 48 f to full draw (0.8 s, locked) |
| Anchor / hold | Full draw held; aim sway small; holding costs nothing | up to ~4 s before a slow sway increase (proposal) |
| Release | String hand relaxes at the anchor; arrow leaves | 2 f |
| Follow-through | Draw hand continues back past the jaw, bow arm stays up | 12 f |
| Nock next / exit | Return to nock, or lower bow | 14 f |

Partial draws: releasing before ~30% draw (0.24 s) cancels the shot (no arrow). Damage scales linearly from 60% at 0.24 s to 100% at full draw (0.8 s).

**Realistic draw times in game terms:** full draw is **0.8 s (48 frames), locked by Jesse**. This is a little faster than a heavy real war bow, which suits a massless bound bow while still showing a deliberate draw.

**Root motion and footwork notes**
- Aiming movement is slower (about 45% of normal speed) and strafes around the aim direction; no root motion on the shot itself.
- Small stance adjustment only: feet stay planted during draw and release.

**What makes it read as realistic on screen**
- Side-on stance, bow arm straight and steady.
- The draw hand travels from the string to a fixed anchor at the face, not a vague pull.
- Release happens at the anchor, and the draw hand keeps moving backward after release (follow-through).
- The bow arm stays up briefly after the shot.

---

## 4. Defence and targeting

### Parry
In sword traditions, a parry is usually an active movement of the blade that displaces the incoming attack, often combined with a step, and it flows straight into a counter. For the game: a short startup where the sword comes across to meet the attack, a brief active window, and recovery if nothing is caught. A **perfect parry** is the early part of the window: it deflects the attack and opens a riposte, and against a shield it can stagger the attacker. The axe can parry too, but with a later, shorter window (haft parry). The bow cannot parry.

### Dodge (dash)
Real fighters avoid attacks mostly by stepping off the line (triangle step, side step). **Locked:** the paladin's dodge is a quick, short, inhumanly fast **dash** in the movement direction through divine augmentation: an immediate burst, a short 3 m travel and a quick recovery. **Final values, owned by Engy:** **0.25 s (15 frames)**, **3.0 m** at **16 m/s** initial speed; **i-frames 0.03–0.18 s** (frames ~2–11); the last 0.07 s of the dash and the plant are vulnerable; **cooldown 0.35 s**.

### Lock-on
Lock-on keeps the paladin facing one enemy so strafing footwork, guards and directional dashes make sense. It should be a soft constraint: the body faces the target, attacks track slightly during startup. **Locked:** lock-on auto-engages when combat starts, and switching target picks the enemy closest to the camera's look direction (Engy's `LockOnSystem`).

---

## 5. Weapon vs enemy weaknesses (PROPOSAL, from the breakdown; Jesse's list replaces it)

| Enemy (proposal) | Sword | Axe | Bow | Defence |
|---|---|---|---|---|
| Cultist swordsman | Riposte after parry; quick cuts and thrusts | Slower but high poise damage | At range, before it closes | Parry or dodge, then sword riposte |
| Cultist archer | Fast approach, thrust | Not ideal at range | Trade shots | Any hit interrupts its draw |
| Shield cultist | Blocked from the front; attack from side or back (flank with triangle step / lock-on strafe) | **Guard break**: heavy overhead or shield hook opens the guard | Blocked by shield from the front | Bait its advance, then break guard |
| Mid-boss: temple warden | Punish recovery with quick hits | Heavy poise damage in punish windows | Only staggers exposed areas | Dodge sideways, punish recovery |
| Ritual caller (extension) | Interrupt casts up close | Interrupt casts | Interrupt casts at range | Avoid telegraphed area attacks |
| Dark priest | Punish after casts and end-of-combo recovery | Same | Same | Ends in the scripted defeat |

Guard-break rule in code: an attack flagged `breaksGuard` ignores a frontal block and puts the blocker into a guard-broken stagger. By default only the axe heavies carry this flag.

---

## Sources
- [Wiktenauer: Vier Leger](https://wiktenauer.com/index.php?title=Vier_Leger)
- [Swordschool: Fiore, The 12 Longsword Guards](https://wiki.swordschool.com/wiki/Fiore:_The_12_Longsword_Guards)
- [HEMA Penzance: The Twelve Guards of Fiore's Longsword](https://hemapenzance.com/blog/the-twelve-guards-of-fiores-longsword)
- [HEMA 101: Beginner's Guide to Fencing with the Longsword](https://www.hema101.com/post/beginner-s-guide-to-fencing-with-the-longsword)
- [James Colton: Kunst des Fechtens, The Liechtenauer Tradition of German Longsword Fencing](https://www.jamescolton.com/articles/liechtenauer-longsword/)
- [Sword STEM: Power Through The Body](https://swordstem.com/2020/05/26/power-through-the-body-or-how-i-learned-to-do-a-leaping-cut/)
- [Wikipedia: Bearded axe](https://en.wikipedia.org/wiki/Long-bearded_axe)
- [The Archaeologist: The Development of the Dane Axe](https://www.thearchaeologist.org/blog/the-viking-age-weaponry-the-development-of-the-dane-axe)
- [Bow Advise: How to Nock, Draw, Anchor, and Release Correctly](https://bowadvise.com/how-to-nock-draw-anchor-release-correctly/)
- [Archery Supplier: Archery Anchor Point](https://archerysupplier.com/archery-anchor-point/)
- [Online Archery Academy: Full Draw Holds](https://www.onlinearcheryacademy.com/full-draw-holds/)
- [Wikipedia: English longbow](https://en.wikipedia.org/wiki/English_longbow)
