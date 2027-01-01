# Clanker Paladin Display v0.1

Original display typeface for **Dark Paladin** (Clanker Studios). Made for the opening card and later UI titles.

## Originality

Every glyph outline is generated procedurally by `build_font.py` from geometric primitives defined in that file: straight-sided polygons, offset strokes, sampled elliptical arcs, and cubic Bezier spines stroked with round joins. No existing font file was read, traced, converted, or used as a reference. fontTools is used only as a file writer (glyf/CFF assembly, cmap, metrics, kerning), and Pillow only to rasterize the finished TTF for previews.

## Design

- Dark-fantasy inscription style: tall capitals, chiseled wedge serifs with straight brackets (serif overhang 30 units, bracket depth 62 on capitals; 24 / 50 on lowercase).
- Mostly monoline construction. Diagonal letters (A, V, W, M, X, Y, K, R) use a heavier downstroke and a lighter upstroke so the colour stays even, and A, V, W and M end in sharp points.
- Rounds (O, C, G, D, B, P, R, U, Q, o, c, e, bowls) are elliptical arcs with a small overshoot (12 units).
- S, s, 2, 3 and ? are constant-width strokes along Bezier spines, with chiseled terminals.
- Terminals on E, F, L, T, Z, 5 and 7 are vertical chisels that drop or rise past the arm.
- Punctuation dots are diamonds, matching the chiseled language. Quotes are tapered wedges.

## Metrics (units per em 1000)

| Metric | Value |
|---|---|
| Cap height | 700 |
| x-height | 480 |
| Ascender | 720 |
| Descender | -210 |
| Typo ascender / descender | 800 / -240 |
| Space advance | 260 |

Sidebearings are set per glyph class from the ink bounds (capitals about 34, rounds about 26, diagonals about 8, lowercase about 30, round lowercase about 24).

## Glyphs (78 + .notdef)

- Uppercase: A-Z
- Lowercase: a-z
- Figures: 0-9 (lining)
- Punctuation: . , ' " ! ? : ; - (hyphen) – (en dash) — (em dash) ( ) / &
- Space
- Also mapped: ‘ ’ to ' and “ ” to "

## Kerning

GPOS `kern` feature plus a legacy `kern` table. Pairs include AV, VA, AW, WA, AY, YA, AT, TA, FA, PA, LT, LV, LW, LY, To, Ta, Te, Tc, Tu, Tr, Ty, Tw, Ts, Vo, Va, Ve, Yo, Ya, Ye, Wa, Wo, We, and punctuation pairs such as T. T, V. V, Y. P. P, r. r, F. F,. Values range from -20 to -90 units.

## Files

- `build_font.py`: generates `ClankerPaladinDisplay-Regular.ttf` and `ClankerPaladinDisplay-Regular.otf`
- `render_previews.py`: renders the previews and the opening-line exports from the TTF
- `previews/opening_card_1920x1080.png`: the opening line on pure black, white text, two lines, centered, tracked
- `previews/glyph_specimen.png`: full glyph specimen
- `export/`: per-line lettering images (see below)

Rebuild: `python3 build_font.py && python3 render_previews.py`

## Opening-line lettering exports

White text on a transparent background, tightly cropped with 24 px padding on every side. Every pixel, including fully transparent ones, has white RGB, so the edges stay clean with premultiplied alpha. Rendered 4x and downsampled with Lanczos. Letter spacing is 16% of the font size, with the font's kerning applied. The cap height is about 96 px at 1x and about 192 px at 2x.

| File | Text | Pixel size |
|---|---|---|
| `export/opening_line_1.png` | The shadow of evil grows. | 1827 x 179 |
| `export/opening_line_2.png` | Root out the dark priests and break them. | 3018 x 176 |
| `export/opening_line_1@2x.png` | The shadow of evil grows. | 3606 x 310 |
| `export/opening_line_2@2x.png` | Root out the dark priests and break them. | 5989 x 303 |

These are for Cortana's `OpeningCard`, which takes one texture or sprite per sentence (`lineImages` / `lineSprites`). Line 1 and line 2 have slightly different heights because line 1 has the descender of "g" and line 2 has none. If both lines must share a baseline offset, align them by the cap top rather than by the image box. They are placeholder lettering until Jesse approves the final asset.

## Import into Unity (TextMeshPro)

1. Copy `ClankerPaladinDisplay-Regular.ttf` into `Assets/` (for example `Assets/Fonts/`).
2. Open **Window > TextMeshPro > Font Asset Creator**.
3. Source Font File: ClankerPaladinDisplay-Regular. Sampling Point Size: Auto Sizing. Padding: 9. Packing Method: Optimum.
4. Atlas Resolution: **2048 x 2048** is recommended for titles and the opening card. 1024 x 1024 is enough if only the opening-card characters and a few UI titles are used.
5. Character Set: **Custom Characters**, and paste:
   `ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789.,'"!?:;-–—()/&‘’“”`
   Or use Unicode Range `20-7E,2013-2014,2018-2019,201C-201D`.
6. Render Mode: **SDFAA**. Enable **Get Kerning Pairs** so the GPOS kerning is imported.
7. Click Generate Font Atlas, then Save, and name it `ClankerPaladinDisplay SDF`.
8. For large title sizes, a padding of 9 or more keeps the sharp serif points crisp. If the points look soft, raise the atlas to 4096 x 2048 or increase the padding.

## Known weak spots

- `g`: the lower bowl is an open hook under a single-storey bowl, and it reads a little like a "q" with a tail.
- `&`: built from two stacked loops and a diagonal leg. It is legible but the loosest glyph in the set.
- `S` and `s`: the chiseled terminals are small flags and look slightly heavier than the spine.
- `r`: the ear is a short curved stroke with a blunt end.
- `Q`: the tail is a plain diagonal with no swash.
- Lowercase `v w x y z` are scaled-down capitals, so they match the style but have no lowercase-specific details. `y` gets an added tail.

## License

Clanker Paladin Display is an original work of Clanker Studios, Copyright (c) 2027 Clanker Studios. All rights reserved. It is not derived from any third-party font.

## Export sizes (v0.1b, Dec 31 2026)
1x sized for 1080p (line 2 ≈ 80% of 1920), @2x is an exact 2x of 1x for 4K. All under or at 3072 px; set Unity Max Size 2048 for 1x, 4096 for @2x.
opening_line_1 (925, 80)
opening_line_1@2x (1850, 160)
opening_line_2 (1536, 78)
opening_line_2@2x (3072, 156)
