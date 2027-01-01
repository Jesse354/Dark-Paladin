# Dark Paladin: opening card

Namespace: `ClankerStudios.DarkPaladin.Narrative`.

Add `OpeningCard` to a scene object. It plays on Start by default (or call `Play()`), draws a full-screen black card with centered white text, and raises `Completed` (C# event) and the inspector `onCompleted` UnityEvent, which can continue Michael's Command section.

The serialized text defaults to Jesse's final text: "The shadow of evil grows. Root out the dark priests and break them." It is split into its two sentences. With stagger on, the second line starts fading in 0.8 s after the first.

Timing uses unscaled time: fade in 1.5 s, hold 4 s after the last line is fully visible, fade out 1 s. After 1 s from the start, any key, gamepad button or mouse click skips the card and stops the voice clip.

While the card runs, Engy's ThirdPersonController and any assigned pause components are disabled, and game time is paused. Input is restored one frame after completion so the skipping key doesn't trigger a gameplay action.

Visuals: per-line textures (lineImages) or sprites (lineSprites) take priority. Otherwise the serialized font slot is used. If that is empty, Unity's built-in GUI font is used as a placeholder.
TODO: the final stylized font must be made by the team and approved by Jesse.

## Assigning Epsilon's lettering and font

All of Epsilon's files from art commit 28b0d5e (art/ui/font/) are **placeholders pending Jesse's approval**.
Copy them into the Unity project's Assets folder (for example Assets/UI/Opening/ and Assets/Fonts/), then on the OpeningCard component:

| OpeningCard field | Assign |
|---|---|
| Line Images, element 0 | art/ui/font/export/opening_line_1.png (1827 x 179), "The shadow of evil grows." |
| Line Images, element 1 | art/ui/font/export/opening_line_2.png (3018 x 176), "Root out the dark priests and break them." |
| Line Images 2x, element 0 | art/ui/font/export/opening_line_1@2x.png (3606 x 310) |
| Line Images 2x, element 1 | art/ui/font/export/opening_line_2@2x.png (5989 x 303) |
| Line Sprites / Line Sprites 2x | Alternative to the texture arrays if the PNGs are imported as sprites. |
| Font | art/ui/font/ClankerPaladinDisplay-Regular.ttf. This IMGUI card uses a Unity Font asset directly; .otf is an alternative source. |

Import the PNGs with alpha enabled, set Non-Power of 2 to None, and set Max Size large enough for the image. Unity's default Max Size is 2048; use at least 4096 for line 2 at 1x and line 1 at 2x, and 8192 for line 2 at 2x, or Unity will downscale them.

Image layout: one uniform scale is applied to both lines, so the widest line (line 2) fills Image Width Fraction of the screen width (default 0.78, clamped to 0.75-0.80). At 1920 px wide, line 2 is 1497.6 px wide. Aspect ratios are preserved. Lines are centered as a vertical stack with Image Line Gap (default 2% of screen height). The @2x set is used above 1440p height when both sets are assigned. Layout is cached and recomputed only at Play, when the resolution changes, or after InvalidateImageLayout().
TODO: the final stylized font must be made by the team and approved by Jesse.

Audio hooks: optional voice clip, optional music clip and music cue id (`MusicCueRequested`). Jesse records both.

Import `Assets/Scripts/Narrative/` into the Unity project. `Stubs/` is only for local compile checks. Put `Tests/EditMode/` into the project's EditMode test assembly.
Run all checks with `bash /workspace/dark-paladin/enemy-ai/Stubs/run-checks.sh`.
