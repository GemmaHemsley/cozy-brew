# Little Bean Café · Phase 2 sprite pack (stations)

Same rules as phase one: 1 px = 1 game pixel, 18-colour palette, Espresso outlines.
Scale by whole numbers with nearest-neighbour filtering only.

- 1x/  4x/        every sprite on its own, native size and 4x preview
                  naming: <group>__<state>.png, e.g. basket__uneven.png, pastries__muffin_golden.png
- strips/         labelled strips + manifest.json (cell w/h, padding, labels) for slicing
- screens/        <station>_bg.png      clean backgrounds (no moving parts) at 320x180, + _4x
                  <station>_mockup.png  the annotated look from the canvas, reference only
- stations/<station>/*.png   moving parts at the exact size used on that screen
                  (basket_r30 states, tamper_top_r23, bubble_level, cup fills, cup_top_r34 art,
                   pitcher_shell_56x72, pour_pitcher, bowl_w104 states, whisk, oven_tray, hero muffin)
- stations/layout.json       where each moving part sits on each screen ([x, y, w, h] at 1x),
                  the counter line, and the muffin drizzle path (relative to top.hero_pastry)
- *.py            the generator. `python3 build2.py` (needs Pillow) rebuilds everything.

Drawn in code, not sprites: meters, ring timers, milk level and foam inside the pitcher,
the poured milk and the drizzle line. The meters strip shows the intended look.

Pitcher interior (for milk/foam rects) is the rect (5, 12, 50, 68) inside pitcher_shell_56x72.png;
the steam wand sits 9 px from the shell's left edge.

Known gap: hero-size (~64 px) art exists only for the muffin. Croissant, cookie and cake use their
16 px sprites scaled 4x on the topping screen until hero art is drawn.
