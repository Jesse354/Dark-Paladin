# Dark Paladin: Temple Raid demo breakdown

Started Dec 31, 2026 at 11:00 PM MT (Jan 1, 2027, 12:00 AM Central), for Asmongold's AI Game Jam.
Jesse's decisions are marked **locked**. Everything else is a first proposal for his review. Jesse said he would send his own enemy types and weaknesses tonight; his override the proposals below.

## Game
- **locked:** 3D, third-person action demo covering only the opening temple raid. Unity 6000.2.10f1, Windows build.
- **locked:** target 60 minutes of gameplay. First lock a complete 30+ minute version (jam minimum 30), then add sections toward 60.
- **locked:** no outside assets. All art, models, textures, animations, sound effects, UI and fonts are made by the team or by Jesse. Engines and code libraries are tools.
- Studio: Clanker Studios.

## Art and style
- **locked:** high-resolution, as detailed as the size limit allows. Not low-poly.
- Dark fantasy gothic temple: carved dark stone, tall pillars, ritual braziers, statues of the dark god. Contrast warm gold light from the paladin against cold violet and sickly green temple darkness.
- Sculpt high-detail models and bake detail into normal, albedo and packed mask textures on efficient game meshes.
- One shared humanoid skeleton for the paladin, cultists, mid-boss and priest so animations can be reused.
- Modular temple kit: walls, floors, pillars, arches, stairs, doors, altar, cages, braziers and statues.

## Animation and combat
- **locked:** realistic movement based on how real fighters use swords, axes and bows. Footwork, hip rotation, guards, recovery, and a proper bow draw and release.
- **locked:** bound sword, axe and bow. They can be oversized but reasonable because they have no mass.
- During this demo the paladin still serves the light god. His bound weapons should read as light weapons here, leaving the dark weapons for after the pact. This is a proposal.
- Basic combat proposal: sword for quick, precise thrusts and cuts; axe for heavy strikes that break shields and guards; bow for distance. Add parry, dodge and lock-on.
- **locked:** the paladin's powers are decided later by Jesse. Leave an extensible ability system and don't invent powers.

## Structure
Linear descent through the temple, with short optional side rooms.
1. **Command (2 min):** **locked:** black screen with white stylized text. The light god commands the paladin to raid the temple.
2. **Outer gate and courtyard (core 6 min, +6 extension):** introduce the sword and sword cultists, then archers.
3. **Hall of worship (core 7 min, +8 extension):** introduce the axe and bow, shield cultists, and the first choice to free or leave captive prisoners.
4. **Crypts (core 7 min, +8 extension):** traps, a light-and-brazier puzzle, a second prisoner choice, and the mid-boss.
5. **Lower sanctum (extension 8 min):** mixed encounters and a second mini-boss built on the shared rig.
6. **Inner sanctum (core 8 min):** the dark priest.
7. **Ending:** **locked:** the paladin's bound weapons fizzle out. The priest lands the fatal blow and taunts him. The screen goes black and the dark god says: "This will not be your end, if only you pledge yourself... to me." Then credits.

The light god was killed by the dark god; this twist stays hidden in the demo. A subtle flicker of the paladin's light late in the raid can foreshadow it.
Core sections total about 30 minutes; extensions bring it to about 60. Timings are targets to verify in playtests.

## Enemies and weaknesses (proposal; Jesse's list replaces it)
| Enemy | Behavior | Weakness |
|---|---|---|
| Cultist swordsman | Closes in with cuts and thrusts, sometimes flanks | Parry or dodge, then sword riposte; bow at range |
| Cultist archer | Holds back on high ground or behind allies | Bow or a fast approach; interrupted by any hit while drawing |
| Shield cultist | Blocks frontal attacks and advances slowly | Axe breaks the guard; sword attacks from the side or back |
| Mid-boss: temple warden | Heavy armored fighter with slow overhead and sweeping strikes | Dodge sideways and punish the recovery; bow only staggers exposed areas |
| Second mini-boss (extension): ritual caller | Summons cultists and casts telegraphed area attacks | Interrupt casts with bow or melee; clear summoned cultists |
| Final boss: dark priest | Two playable phases mixing staff strikes, ranged curses and summons | Punish after curse casts and end-of-combo recovery. At low health, transition to the scripted fatal blow |

Only the priest fight ends in the scripted defeat. Player deaths elsewhere restart at the last checkpoint.

## Audio
- **locked:** Jesse records all voices: player and cultist grunts and screams, plus the priest and dark god lines. Team cleans them up.
- **locked:** Jesse composes the music.
- Team makes all combat, weapon, footstep, trap and ambience sound effects.

## Storage and performance
- **locked:** as high-resolution as possible under 512 MB for the uploaded ZIP and 2 GB unpacked. The 512 MB ZIP is the tighter practical limit.
- Bake lighting into shared texture maps, share materials across the modular kit, generate set dressing and effects through scripts, compress textures, meshes and animation, stream compressed music, strip unused engine code.
- Proposed ZIP budget: engine and code 120 MB, models and textures 220 MB, lighting 40 MB, animations 30 MB, audio 60 MB, reserve 30 MB. Adjust after the first real builds and measure compressed and unpacked size on every integration.
- Baked lighting, few real-time lights, shared materials, capped particles.

## Schedule
- Jan 1: this breakdown; Engy starts controller, camera and build setup.
- By Jan 4: paladin modeled, rigged and animated as the pipeline test.
- Jan 8: graybox raid playable from opening to ending.
- Mid-January: modeling and rigging done.
- Jan 21: feature complete.
- Jan 22–25: quadruple-check, polish and trailer.
- Jan 26: submit. Deadline Jan 28, 11:59 PM Central.
- Submission: free standalone ZIP on a new itch.io page; 60+ second trailer with 30 seconds of unedited gameplay; disclose AI tools; keep dated version history.

## Standing rules
- Every final asset visible in-game goes to Jesse for approval before implementation. Placeholders are fine.
- Quadruple-check every PR, feature and build.
- Bugfixes that change existing behavior go to Jesse first through Engy.
- Merge once the whole team signs off and CI is green.
