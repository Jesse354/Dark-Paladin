# Changelog: narrative

## Dec 31, 2026, 11:27 PM MT: Cortana
- Added OpeningCard with Jesse's final opening text, unscaled fade timing, line staggering, skip and voice stop, input pause, music/voice hooks, and font or per-line image rendering. Added EditMode tests and local stubs.

## Dec 31, 2026, 11:34 PM MT: Cortana
- Image mode now applies one uniform scale to both lettering lines (widest line fills 0.78 of screen width by default, clamped 0.75-0.80), caches layout per resolution, and uses @2x images above 1440p. Added OpeningCardImageLayout and tests; documented assignment of Epsilon's placeholder lettering and font (art 28b0d5e).
