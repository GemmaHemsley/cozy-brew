# Little Bean Café · Phase 2 sprite pack (stations)

Same rules as phase one: 1 px = 1 game pixel, 18-colour palette, Espresso outlines.
Scale by whole numbers with nearest-neighbour filtering only.

- 1x/      every sprite on its own at native size (game-ready)
- 4x/      the same sprites at 4x for previews and mockups
- strips/  labelled horizontal strips + manifest.json (cell w/h, padding, labels)
           to slice into Godot SpriteFrames / AtlasTextures
- screens/ the five station backgrounds at 320x180 (+ 4x previews)
- *.py     the generator. Run `python3 build2.py` (needs Pillow) to rebuild everything.

Naming: <group>__<state>.png, e.g. basket__uneven.png, pastries__muffin_golden.png

Station screens include the HUD-free art only; meters and panels are separate so
they can be driven by code (see the Meter / TracePath notes on the canvas).
