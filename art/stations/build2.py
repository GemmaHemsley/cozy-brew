"""Export phase-2 pack: individual sprites (1x + 4x), labelled strips, screens, manifest."""
import os, sys, json, shutil
sys.path.insert(0, os.path.dirname(__file__))
from px import S, sheet
from sprites2 import *
from screens2 import SCREENS

OUT = '/home/claude/pack2'
shutil.rmtree(OUT, ignore_errors=True)
for d in ('1x', '4x', 'strips', 'screens'):
    os.makedirs(f'{OUT}/{d}', exist_ok=True)

STRIPS = {}


def strip(name, items, pad=4, cols=None):
    """items: list of (label, sprite)"""
    for lab, sp in items:
        fn = f"{name}__{lab}".replace(' ', '_').replace('/', '-').lower()
        sp.save(f'{OUT}/1x/{fn}.png'); sp.save(f'{OUT}/4x/{fn}.png', 4)
    sh, (cw, ch) = sheet([sp for _, sp in items], pad, cols)
    sh.save(f'{OUT}/strips/{name}.png')
    STRIPS[name] = {'file': f'strips/{name}.png', 'w': sh.w, 'h': sh.h, 'cw': cw, 'ch': ch, 'pad': pad,
                    'cols': cols or len(items), 'labels': [l for l, _ in items]}


# coffee
strip('basket', [(s, basket(s)) for s in ['empty', 'loose', 'tamped', 'uneven', 'channel', 'spent']])
strip('bar_tools', [('grinder', grinder()), ('portafilter', portafilter()), ('portafilter full', portafilter(True)),
                    ('tamper', tamper()), ('bubble level', bubble_level()), ('beans', beans_icon())])
strip('stream', [(f'{st} {f}', stream(st, f)) for st in ['dark', 'tiger', 'blonde'] for f in range(4)], pad=3)
strip('cup_side', [(f'fill {i}', cup(i)) for i in range(5)])
strip('latte_art', [(a, cup_top(a)) for a in ['none', 'crema', 'blob', 'heart', 'tulip', 'rosetta']])
strip('pitcher', [(st, pitcher_cutaway(28, 36, l, f, st)) for l, f, st in
                  [(.45, 0, 'cold'), (.5, .12, 'steam'), (.6, .14, 'silky'), (.75, .35, 'bubbly'), (.6, .1, 'scald')]])
strip('meters', [('thermometer', thermo()), ('meter bar', gauge_bar()), ('timer 25%', ring_timer(prog=.25)),
                 ('timer golden', ring_timer(prog=.72)), ('timer burnt', ring_timer(prog=.97))])
# bakery
pitems = []
for p in PASTRIES:
    for st in STAGE:
        pitems.append((f'{p} {st}', PASTRIES[p](st)))
    pitems.append((f'{p} topped', PASTRIES[p]('golden', TOPS[p])))
strip('pastries', pitems, pad=4, cols=5)
strip('ingredients', [(k, ingredient(k)) for k in INGR])
strip('bowl', [(s, bowl(s)) for s in ['empty', 'dry', 'streaky', 'smooth', 'tough']])
strip('top_tools', [(k, topping_tool(k)) for k in TOOLS] + [('whisk', whisk()), ('tray', tray())])
bm, _ = big_muffin(0, True)
bm.save(f'{OUT}/1x/hero_muffin__path.png'); bm.save(f'{OUT}/4x/hero_muffin__path.png', 4)
bm2, _ = big_muffin(1, False)
bm2.save(f'{OUT}/1x/hero_muffin__drizzled.png'); bm2.save(f'{OUT}/4x/hero_muffin__drizzled.png', 4)

import screens2
for k, f in SCREENS.items():
    screens2.CLEAN = False
    im = f()
    im.save(f'{OUT}/screens/{k}_mockup.png'); im.save(f'{OUT}/screens/{k}_mockup_4x.png', 4)
    screens2.CLEAN = True
    bg = f()
    bg.save(f'{OUT}/screens/{k}_bg.png'); bg.save(f'{OUT}/screens/{k}_bg_4x.png', 4)
screens2.CLEAN = False

# station-size parts (exact size used on each screen) + state families at that size
os.makedirs(f'{OUT}/stations', exist_ok=True)
for scr, parts in screens2.PARTS.items():
    os.makedirs(f'{OUT}/stations/{scr}', exist_ok=True)
    for name, sp in parts.items():
        if name in ('basket_r30', 'cup', 'pitcher_cutaway', 'cup_top_r34', 'bowl_w104', 'hero_pastry'):
            continue   # exported as full state families below
        if 'meter' in name or 'timer' in name or name.startswith(('slot_', 'waiting_', 'rack_', 'plate_', 'shelf_', 'added_', 'tool_')):
            continue   # meters/timers are drawn in code; pastries/ingredients/tools use the 1x sprites
        sp.save(f'{OUT}/stations/{scr}/{name}.png')
fam = {
    'espresso': [(f'basket_r30__{st}', basket(st, r=30)) for st in ['empty', 'loose', 'tamped', 'uneven', 'channel', 'spent']]
                + [('tamper_top_r23', tamper_top(23)), ('bubble_level', bubble_level((0, 0)))]
                + [(f'cup__fill{i}', cup(i)) for i in range(5)],
    'milk': [(f'cup_top_r34__{a}', cup_top(a, r=34)) for a in ['none', 'crema', 'blob', 'heart', 'tulip', 'rosetta']]
            + [('pitcher_shell_56x72', pitcher_cutaway(56, 72, 0, 0, 'cold', wand=False))],
    'mix': [(f'bowl_w104__{st}', bowl(st, 104)) for st in ['empty', 'dry', 'streaky', 'smooth', 'tough']],
    'top': [('hero_muffin__plain', big_muffin(0, ghost=False)[0]), ('hero_muffin__guide', big_muffin(0, ghost=True)[0]),
            ('hero_muffin__drizzled', big_muffin(1, ghost=False)[0])],
}
for scr, items in fam.items():
    for name, sp in items:
        sp.save(f'{OUT}/stations/{scr}/{name}.png')

layout = {'note': '1x pixel coords on the 320x180 screen, [x, y, w, h] top-left. Scale by the same integer as the background.',
          'counter_y': screens2.COUNTER, 'screens': screens2.ANCHORS,
          'drizzle_path_muffin': {'relative_to': 'top.hero_pastry', 'points': big_muffin(0)[1]}}
json.dump(layout, open(f'{OUT}/stations/layout.json', 'w'), indent=1)

json.dump(STRIPS, open(f'{OUT}/strips/manifest.json', 'w'), indent=1)
shutil.copy(__file__, f'{OUT}/build2.py')
for f in ('px.py', 'sprites2.py', 'screens2.py'):
    shutil.copy(os.path.join(os.path.dirname(__file__), f), f'{OUT}/{f}')
print(len(os.listdir(f'{OUT}/1x')), 'sprites')
for k, v in STRIPS.items():
    print(k, v['w'], v['h'], v['cw'], v['ch'], v['cols'])
