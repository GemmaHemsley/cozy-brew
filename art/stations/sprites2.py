"""Phase 2 sprites: coffee bar + bakery stations. Run: python3 sprites2.py  -> ../pack2/"""
import math, random, os, sys
sys.path.insert(0, os.path.dirname(__file__))
from px import S, c, sheet

SPR = {}


def reg(name, sp):
    SPR[name] = sp
    return sp


# ---------------------------------------------------------------- COFFEE
def basket(state, r=19):
    """Top-down portafilter basket. state: empty|loose|tamped|uneven|channel|spent"""
    d = 2 * r + 2
    s = S(d, d)
    cx = cy = d / 2
    rnd = random.Random(7)
    s.disc(cx, cy, r, 'DU')
    s.disc(cx, cy, r - 1, 'SK')
    s.disc(cx - 1, cy - 1, r - 1, 'MI', cond=lambda x, y: (x + .5 - cx + 1) ** 2 + (y + .5 - cy + 1) ** 2 > (r - 2.2) ** 2)
    ir = r - 4
    s.disc(cx, cy, ir + 1, 'DU')
    inside = lambda x, y: (x + .5 - cx) ** 2 + (y + .5 - cy) ** 2 <= ir * ir
    if state == 'empty':
        s.disc(cx, cy, ir, 'SK')
        for yy in range(int(cy - ir), int(cy + ir), 3):
            for xx in range(int(cx - ir), int(cx + ir), 3):
                if inside(xx, yy):
                    s.p(xx, yy, 'DU')
    elif state == 'loose':
        s.disc(cx, cy, ir, 'WA')
        s.disc(cx - 2, cy - 2, ir * .6, 'OA')
        s.disc(cx - 3, cy - 3, ir * .25, 'HO')
        for _ in range(int(ir * ir * 1.2)):
            x = rnd.uniform(cx - ir, cx + ir); y = rnd.uniform(cy - ir, cy + ir)
            if inside(int(x), int(y)):
                s.p(x, y, rnd.choice(['DR', 'DR', 'OA', 'WA']))
    elif state in ('tamped', 'spent'):
        base = 'DR' if state == 'tamped' else 'E'
        s.disc(cx, cy, ir, base)
        hi = 'WA' if state == 'tamped' else 'DR'
        for a in range(200, 260, 2):
            t = math.radians(a)
            s.p(cx + math.cos(t) * (ir - 3), cy + math.sin(t) * (ir - 3), hi)
        if state == 'spent':
            for _ in range(6):
                s.p(rnd.uniform(cx - ir + 3, cx + ir - 3), rnd.uniform(cy - ir + 3, cy + ir - 3), 'WA')
        else:
            s.disc(cx, cy, 2, 'WA')  # tamper logo dimple
            s.p(cx - .5, cy - .5, 'DR')
    elif state == 'uneven':
        s.disc(cx, cy, ir, 'DR')
        s.disc(cx, cy, ir, 'OA', cond=lambda x, y: (x - cx) + (y - cy) * .6 < -3)
        s.disc(cx, cy, ir, 'WA', cond=lambda x, y: -3 <= (x - cx) + (y - cy) * .6 < 0)
    elif state == 'channel':
        s.disc(cx, cy, ir, 'E')
        for i in range(ir):
            s.p(cx - 4 + i * .3, cy - ir + 3 + i * 1.4, 'OA')
            s.p(cx - 3 + i * .3, cy - ir + 3 + i * 1.4, 'WA')
        s.disc(cx + 5, cy + 3, 1.6, 'WA')
    s.outline()
    return s


def portafilter(filled=False):
    s = S(36, 12)
    s.rect(14, 4, 21, 4, 'DR')            # handle
    s.hl(14, 4, 21, 'WA')
    s.rect(32, 4, 3, 4, 'WA')
    s.rect(1, 2, 14, 7, 'SK')              # basket body
    s.hl(1, 2, 14, 'MI')
    s.hl(1, 8, 14, 'DU')
    s.rect(5, 9, 6, 2, 'DU')               # spouts
    s.p(5, 10, 'SK'); s.p(10, 10, 'SK')
    if filled:
        s.rect(2, 1, 12, 1, 'WA'); s.rect(4, 0, 8, 1, 'OA')
    s.outline()
    return s


def tamper():
    s = S(14, 22)
    s.ell(7, 5, 4.5, 5, 'OA')
    s.ell(6, 4, 2, 2.5, 'HO')
    s.rect(5, 10, 4, 5, 'DU'); s.vl(5, 10, 5, 'SK')
    s.rect(1, 15, 12, 5, 'SK'); s.hl(1, 15, 12, 'MI'); s.hl(1, 19, 12, 'DU')
    s.outline()
    return s


def grinder():
    s = S(30, 50)
    # hopper (glass with beans)
    s.poly([(5, 1), (24, 1), (20, 15), (9, 15)], 'SK')
    rnd = random.Random(3)
    for y in range(6, 15):
        for x in range(6, 24):
            if s.g(x, y) == c('SK') and rnd.random() < .7:
                s.p(x, y, rnd.choice(['WA', 'DR', 'OA']))
    s.vl(7, 2, 4, 'MI')
    s.rect(4, 0, 22, 2, 'DR')
    # body
    s.rect(6, 15, 18, 22, 'CH')
    s.vl(6, 15, 22, 'AP'); s.vl(23, 15, 22, 'DR')
    s.rect(10, 19, 10, 6, 'E'); s.rect(11, 20, 8, 4, 'SK'); s.rect(12, 21, 3, 2, 'MI')  # dose window
    s.disc(15, 30, 2.5, 'LP'); s.p(15, 30, 'E')                 # dial
    s.rect(12, 37, 6, 4, 'DU'); s.rect(13, 41, 4, 2, 'DU')       # chute
    s.rect(3, 47, 24, 3, 'DR'); s.hl(3, 47, 24, 'WA')           # base
    s.rect(9, 43, 2, 4, 'DR'); s.rect(19, 43, 2, 4, 'DR')       # fork
    s.outline()
    return s


def stream(stage, frame):
    """Two-spout shot stream, 8x24. stage: dark|tiger|blonde"""
    s = S(8, 24)
    cols = {'dark': ['DR', 'E', 'DR'], 'tiger': ['WA', 'HO', 'OA', 'HO'], 'blonde': ['LA', 'HO', 'LA']}[stage]
    for y in range(24):
        col = cols[(y + frame) % len(cols)]
        w = 1 if stage == 'blonde' and (y + frame) % 5 == 0 else 2
        s.rect(1, y, w, 1, col)
        s.rect(5, y, w, 1, col)
    return s


def cup(level, crema=True):
    """Side-view cup 20x18, level 0..4"""
    s = S(22, 18)
    s.rect(2, 2, 15, 14, 'MI')
    s.rect(2, 2, 15, 1, 'CR')
    s.vl(15, 3, 12, 'CR'); s.vl(16, 3, 12, 'LA')
    s.rect(4, 16, 11, 1, 'CR')
    s.rect(17, 5, 3, 1, 'MI'); s.rect(19, 5, 1, 6, 'MI'); s.rect(17, 10, 3, 1, 'MI')  # handle
    s.rect(4, 7, 10, 2, 'RO')  # band
    s.outline()
    if level:
        # coffee visible at rim as a lip
        s.hl(3, 2, 13, 'DR' if level < 4 else ('HO' if crema else 'DR'))
    return s


def cup_top(art, r=15):
    """Top-down cup with latte art. art: none|crema|blob|heart|tulip|rosetta"""
    d = 2 * r + 8
    s = S(d, d)
    cx = cy = r + 1.5
    s.rect(int(cx + r - 2), int(cy - 2), 6, 5, 'MI')  # handle
    s.disc(cx, cy, r, 'MI')
    s.disc(cx + .5, cy + .5, r, 'CR', cond=lambda x, y: (x + .5 - cx + 1.2) ** 2 + (y + .5 - cy + 1.2) ** 2 > r * r)
    ir = r - 3
    if art == 'none':
        s.disc(cx, cy, ir, 'LA')
        s.disc(cx, cy, ir - 1, 'CR')
    else:
        s.disc(cx, cy, ir, 'OA')
        s.disc(cx, cy, ir - 1.5, 'HO')
        rnd = random.Random(art)
        for _ in range(12):
            s.p(rnd.uniform(cx - ir + 2, cx + ir - 2), rnd.uniform(cy - ir + 2, cy + ir - 2), 'LA')
        k = ir / 12
        if art == 'blob':
            s.ell(cx + 1, cy + 1, 6 * k, 4.5 * k, 'MI')
            s.ell(cx + 4 * k, cy - 3 * k, 2 * k, 1.5 * k, 'CR')
        elif art == 'heart':
            s.disc(cx - 3.2 * k, cy - 2 * k, 4 * k, 'MI')
            s.disc(cx + 3.2 * k, cy - 2 * k, 4 * k, 'MI')
            s.poly([(cx - 7 * k, cy - 1 * k), (cx + 7 * k, cy - 1 * k), (cx, cy + 7.5 * k)], 'MI')
            s.vl(int(cx), int(cy - 4 * k), int(9 * k), 'CR')
        elif art == 'tulip':
            for i, (yy, rr) in enumerate([(4.5, 4.6), (-.5, 4), (-5, 3.2)]):
                s.ell(cx, cy + yy * k, rr * k * 1.25, rr * k * .8, 'MI')
                if i < 2:
                    s.ell(cx, cy + (yy - 1.6) * k, rr * k * .9, rr * k * .45, 'HO')
            s.vl(int(cx), int(cy - 6 * k), int(14 * k), 'CR')
        elif art == 'rosetta':
            for i in range(6):
                yy = cy + (5 - i * 2.2) * k
                w = (7.5 - i * 1.0) * k
                s.ell(cx, yy, w, 1.3 * k, 'MI')
            s.ell(cx, cy - 8 * k, 1.8 * k, 1.8 * k, 'MI')
            s.vl(int(cx), int(cy - 8 * k), int(16 * k), 'CR')
    s.outline()
    return s


def pitcher_cutaway(w, h, level, foam, state='steam', wand=True, wand_depth=.18):
    """Side cutaway of a steel pitcher. level/foam are 0..1 fractions of inner height.
    state: cold|steam|silky|bubbly|scald"""
    s = S(w + 14, h + 12)
    ox, oy = 2, 10
    iw, ih = w - 4, h - 4
    # body
    s.poly([(ox, oy), (ox + w, oy), (ox + w - 2, oy + h), (ox + 2, oy + h)], 'SK')
    s.rect(ox + w, oy + 4, 8, 3, 'SK'); s.rect(ox + w + 5, oy + 4, 3, h * .6, 'SK')  # handle
    s.poly([(ox - 2, oy - 3), (ox + 6, oy), (ox, oy + 2)], 'SK')  # spout
    s.outline()
    # cutaway interior
    ix, iy = ox + 3, oy + 2
    s.rect(ix, iy, iw - 2, ih, 'DU')
    milk_top = iy + ih - int(ih * level)
    foam_h = int(ih * foam)
    if level > 0:
        s.rect(ix, milk_top, iw - 2, iy + ih - milk_top, 'MI')
        s.vl(ix + iw - 3, milk_top, iy + ih - milk_top, 'CR')
    if foam_h:
        fc = {'silky': 'MI', 'bubbly': 'CR', 'scald': 'LA'}.get(state, 'CR')
        s.rect(ix, milk_top - foam_h, iw - 2, foam_h, fc)
        rnd = random.Random(int(level * 100))
        if state in ('steam', 'bubbly'):
            n = 8 if state == 'steam' else 18
            for _ in range(n):
                bx = rnd.randint(ix + 1, ix + iw - 4); by = rnd.randint(milk_top - foam_h, milk_top - 1)
                rr = 1 if state == 'steam' else rnd.choice([1, 1, 2])
                s.disc(bx + .5, by + .5, rr + .3, 'SK'); s.p(bx, by, 'MI')
        if state == 'silky':
            s.hl(ix + 2, milk_top - foam_h, iw - 6, 'CR')
            for i in range(3):
                s.p(ix + 4 + i * 5, milk_top - foam_h + 2, 'CR')
    # whirlpool lines
    if state in ('steam', 'silky') and level > 0:
        for i in range(3):
            yy = milk_top + 4 + i * 5
            if yy < iy + ih - 2:
                s.line(ix + 3 + i * 2, yy, ix + iw - 7 - i * 2, yy + 2, 'SK')
    if wand:
        top_y = 0
        tip = milk_top + int(ih * wand_depth) - foam_h // 2
        tip = max(tip, iy + 4)
        s.rect(ix + 4, top_y, 3, tip - top_y, 'DU')
        s.vl(ix + 4, top_y, tip - top_y, 'SK')
        s.rect(ix + 3, tip, 5, 2, 'E')
        if state in ('steam', 'silky', 'bubbly'):
            s.p(ix + 2, tip + 2, 'MI'); s.p(ix + 8, tip + 2, 'MI'); s.p(ix + 5, tip + 3, 'MI')
    if state == 'scald':
        for i, (dx, dy) in enumerate([(4, -4), (10, -7), (16, -3)]):
            s.p(ix + dx, iy + dy, 'MI'); s.p(ix + dx + 1, iy + dy - 1, 'MI'); s.p(ix + dx, iy + dy - 2, 'MI')
    return s


def thermo(h=60, temp=.62):
    """Vertical thermometer gauge. Zones: cold Dusk, sweet Fern (55-65C), hot Cherry."""
    s = S(14, h + 8)
    s.box(3, 0, 8, h, 'MI')
    zones = [(0, .55, 'SK'), (.55, .72, 'MA'), (.72, .85, 'LP'), (.85, 1.0, 'AP')]
    for a, b, col in zones:
        y0 = 1 + int((1 - b) * (h - 2)); y1 = 1 + int((1 - a) * (h - 2))
        s.rect(4, y0, 1, y1 - y0, col)
        s.rect(9, y0, 1, y1 - y0, col)
    fill_top = 1 + int((1 - temp) * (h - 2))
    s.rect(6, fill_top, 2, h - 1 - fill_top, 'CH')
    s.disc(7, h + 2, 4.5, 'CH'); s.disc(6, h + 1, 1.5, 'AP')
    s.outline()
    for i in range(1, 10):
        s.p(1, int(i * h / 10), 'E')
    return s


def gauge_bar(w=64, zone=(.55, .75), val=.6, vertical=False, warn=True):
    """Pixel meter frame with sweet zone + marker."""
    if vertical:
        s = gauge_bar(w, zone, val, False, warn)
        n = S(s.h, s.w)
        n.im = s.im.rotate(90, expand=True)
        n.px = n.im.load()
        return n
    s = S(w, 12)
    s.box(0, 2, w, 8, 'CR')
    s.rect(1, 3, w - 2, 6, 'LA')
    z0, z1 = int(zone[0] * (w - 2)) + 1, int(zone[1] * (w - 2)) + 1
    if warn:
        s.rect(z1, 3, w - 1 - z1, 6, 'AP')
    s.rect(z0, 3, z1 - z0, 6, 'MA')
    s.hl(z0, 3, z1 - z0, 'FE')
    for x in range(1, w - 1):
        if x < 1 + int(val * (w - 2)):
            s.p(x, 7, 'HO'); s.p(x, 8, 'OA')
    mx = 1 + int(val * (w - 2))
    s.rect(mx - 1, 0, 3, 12, 'E'); s.vl(mx, 1, 10, 'MI')
    return s


def ring_timer(r=10, prog=.5, zone=(.6, .8), burn=.95):
    d = 2 * r + 4
    s = S(d, d)
    cx = cy = d / 2
    s.disc(cx, cy, r + 1, 'E')
    s.disc(cx, cy, r, 'CR')
    for y in range(d):
        for x in range(d):
            dx, dy = x + .5 - cx, y + .5 - cy
            dist = math.hypot(dx, dy)
            if r - 3.2 <= dist <= r - .2:
                a = (math.degrees(math.atan2(dx, -dy)) % 360) / 360
                col = 'LA'
                if zone[0] <= a <= zone[1]:
                    col = 'MA'
                elif a > burn:
                    col = 'AP'
                if a <= prog:
                    col = {'LA': 'HO', 'MA': 'FE', 'AP': 'CH'}[col]
                s.p(x, y, col)
    a = prog * 2 * math.pi
    s.line(round(cx - .5), round(cy - .5), round(cx - .5 + math.sin(a) * (r - 2)), round(cy - .5 - math.cos(a) * (r - 2)), 'E')
    s.p(cx - .5, cy - .5, 'CH')
    return s


def bubble_level(off=(2, -1)):
    s = S(20, 20)
    s.disc(10, 10, 9, 'DU'); s.disc(10, 10, 8, 'SK')
    s.disc(10, 10, 3.5, 'MA')
    s.disc(10, 10, 2.5, 'SK')
    s.disc(10 + off[0], 10 + off[1], 2.6, 'MI'); s.p(9 + off[0], 9 + off[1], 'CR')
    s.outline()
    return s


def beans_icon():
    s = S(12, 12)
    for (x, y) in [(4, 4), (8, 7), (4, 8)]:
        s.ell(x, y, 2.6, 3.2, 'WA'); s.vl(x, y - 2, 4, 'DR')
    s.outline()
    return s


# ---------------------------------------------------------------- BAKERY
STAGE = {  # base, shade, highlight
    'raw': ('CR', 'PE', 'MI'),
    'under': ('LA', 'HO', 'CR'),
    'golden': ('HO', 'OA', 'LP'),
    'burnt': ('WA', 'DR', 'OA'),
}


def croissant(stage, top=None):
    b, sh, hi = STAGE[stage]
    s = S(18, 14)
    s.ell(9, 8, 6.5, 4.5, b)
    s.ell(3, 9.5, 2.8, 2.5, b); s.ell(15, 9.5, 2.8, 2.5, b)
    s.ell(1.6, 11.5, 1.6, 1.6, b); s.ell(16.4, 11.5, 1.6, 1.6, b)
    s.shade_edge(b, sh, 'br')
    for x in (6, 9, 12):
        s.vl(x, 5, 7, sh)
    s.hl(7, 4, 4, hi); s.p(4, 7, hi)
    if top == 'sugar':
        rnd = random.Random(1)
        for _ in range(16):
            x, y = rnd.randint(3, 15), rnd.randint(3, 9)
            if s.g(x, y)[3]:
                s.p(x, y, 'MI')
    s.outline()
    return s


def muffin(stage, top=None):
    b, sh, hi = STAGE[stage]
    s = S(16, 16)
    s.poly([(2, 9), (13, 9), (12, 15), (3, 15)], 'RO')
    for x in (4, 7, 10):
        s.vl(x, 10, 5, 'CH')
    domr = 3.6 if stage == 'raw' else 5
    s.ell(7.5, 9.5 - (0 if stage == 'raw' else 1), 6.5, domr, b, cond=lambda x, y: y < 10)
    s.shade_edge(b, sh, 'r')
    s.hl(4, 9 - int(domr) + 1, 4, hi)
    for (x, y) in [(5, 7), (9, 6), (10, 8)]:
        if s.g(x, y)[3]:
            s.p(x, y, 'DU')
    if top == 'streusel':
        rnd = random.Random(4)
        for _ in range(14):
            x, y = rnd.randint(2, 13), rnd.randint(4, 8)
            if s.g(x, y)[3] and s.g(x, y) != c('RO'):
                s.p(x, y, rnd.choice(['CR', 'LA', 'MI']))
    s.outline()
    return s


def cookie(stage, top=None):
    b, sh, hi = STAGE[stage]
    s = S(16, 14)
    r = 5.2 if stage == 'raw' else 6.5
    s.ell(8, 7, r + .4, r * .82, b)
    s.shade_edge(b, sh, 'br')
    s.hl(5, int(7 - r * .82) + 1, 3, hi)
    for (x, y) in [(6, 5), (10, 6), (7, 9), (11, 9), (4, 8)]:
        if s.g(x, y)[3]:
            s.p(x, y, 'E' if stage != 'burnt' else 'DR')
    if stage in ('golden', 'burnt'):
        s.line(9, 3, 8, 5, sh); s.line(4, 6, 5, 7, sh)
    if top == 'drizzle':
        for x in range(2, 15):
            y = 4 + (x % 4 if (x // 4) % 2 == 0 else 3 - x % 4) + 1
            if s.g(x, y)[3]:
                s.p(x, y, 'MI')
    s.outline()
    return s


def cake(stage, top=None):
    b, sh, hi = STAGE[stage]
    s = S(18, 16)
    if top:
        # turned out & frosted
        s.rect(2, 6, 14, 8, b); s.vl(15, 6, 8, sh)
        s.rect(2, 9, 14, 1, 'MI')
        s.rect(1, 3, 16, 3, 'MI'); s.rect(1, 6, 3, 1, 'MI'); s.rect(7, 6, 2, 2, 'MI'); s.rect(13, 6, 3, 1, 'MI')
        s.hl(2, 3, 12, 'MI'); s.hl(14, 4, 3, 'CR')
        s.disc(6, 2, 1.4, 'CH'); s.disc(10, 1.8, 1.4, 'CH'); s.disc(13, 2.4, 1.2, 'RO')
        s.p(5, 1, 'AP'); s.p(9, 1, 'AP')
        s.rect(0, 14, 18, 2, 'SK'); s.hl(0, 15, 18, 'DU')
    else:
        rise = {'raw': 0, 'under': 2, 'golden': 3, 'burnt': 3}[stage]
        s.ell(9, 9 - rise, 7, 2 + rise * .6, b)
        s.rect(2, 8, 14, 6, 'SK')
        s.hl(2, 8, 14, 'MI'); s.vl(15, 8, 6, 'DU')
        s.shade_edge(b, sh, 'r')
        s.hl(5, int(8 - rise - rise * .6), 3, hi)
    s.outline()
    return s


PASTRIES = {'croissant': croissant, 'muffin': muffin, 'cookie': cookie, 'cake': cake}
TOPS = {'croissant': 'sugar', 'muffin': 'streusel', 'cookie': 'drizzle', 'cake': 'frosting'}


def ingredient(kind):
    s = S(14, 14)
    if kind == 'flour':
        s.poly([(2, 4), (11, 4), (12, 13), (1, 13)], 'CR')
        s.rect(4, 1, 6, 4, 'CR'); s.hl(3, 4, 8, 'LA')
        s.rect(4, 7, 6, 4, 'MI'); s.p(6, 8, 'DU'); s.p(7, 9, 'DU')
        s.vl(11, 5, 8, 'LA')
    elif kind == 'sugar':
        for (x, y) in [(2, 7), (7, 7), (4, 2)]:
            s.rect(x, y, 5, 5, 'MI'); s.hl(x, y + 4, 5, 'CR'); s.vl(x + 4, y, 5, 'CR')
    elif kind == 'egg':
        s.ell(7, 7.5, 4.5, 5.5, 'MI'); s.shade_edge('MI', 'CR', 'br'); s.p(5, 4, 'MI')
    elif kind == 'butter':
        s.poly([(1, 7), (6, 4), (13, 7), (8, 10)], 'LP')
        s.rect(1, 7, 7, 4, 'LP'); s.poly([(8, 10), (13, 7), (13, 10), (8, 13)], 'HO')
        s.rect(1, 9, 7, 3, 'MI'); s.poly([(8, 12), (13, 9), (13, 11), (8, 13)], 'CR')
        s.rect(1, 7, 7, 4, 'LP'); s.rect(1, 10, 7, 2, 'MI')
    elif kind == 'milk':
        s.rect(3, 4, 8, 9, 'MI'); s.poly([(3, 4), (7, 0), (11, 4)], 'SK')
        s.rect(3, 6, 8, 3, 'SK'); s.vl(10, 4, 9, 'CR')
    elif kind == 'berries':
        for (x, y) in [(4, 8), (9, 8), (6.5, 4.5)]:
            s.disc(x, y, 3, 'DU'); s.p(x - 1, y - 1, 'SK')
    elif kind == 'choc':
        s.rect(1, 3, 12, 8, 'DR')
        for x in (5, 9):
            s.vl(x, 3, 8, 'E')
        s.hl(1, 7, 12, 'E'); s.hl(2, 4, 3, 'WA')
    elif kind == 'cinnamon':
        for i, y in enumerate((4, 8)):
            s.rect(1 + i, y, 11, 3, 'CI'); s.hl(1 + i, y, 11, 'AP'); s.rect(11 + i, y, 1, 3, 'WA')
    elif kind == 'honey':
        s.rect(3, 4, 8, 9, 'LP'); s.rect(3, 9, 8, 4, 'HO'); s.rect(4, 2, 6, 2, 'CH'); s.vl(4, 5, 3, 'MI')
    s.outline()
    return s


INGR = ['flour', 'sugar', 'egg', 'butter', 'milk', 'berries', 'choc', 'cinnamon', 'honey']


def bowl(state, w=40):
    """Mixing bowl, side view with top surface visible. state: empty|dry|streaky|smooth|tough"""
    h = int(w * .65)
    s = S(w + 2, h + 2)
    cx = (w + 2) / 2
    ry = h * .22
    rimy = ry + 1
    s.ell(cx, rimy + 1, w / 2, h - rimy, 'SK', cond=lambda x, y: y >= rimy)
    s.rect(int(cx - w * .2), h - 2, int(w * .4), 3, 'SK')
    s.ell(cx, rimy + 1, w / 2, h - rimy, 'DU', cond=lambda x, y: y >= rimy + (h - rimy) * .35 and y < rimy + (h - rimy) * .35 + 2)
    s.shade_edge('SK', 'DU', 'r')
    s.ell(cx, rimy, w / 2, ry, 'MI')
    s.ell(cx, rimy + .5, w / 2 - 2, ry - 1.5, 'DU')
    inner = lambda x, y: ((x + .5 - cx) / (w / 2 - 3)) ** 2 + ((y + .5 - rimy - 1) / (ry - 2.2)) ** 2 <= 1
    rnd = random.Random(state)
    if state == 'dry':
        s.ell(cx, rimy + 1, w / 2 - 3, ry - 2.2, 'CR')
        s.ell(cx - w * .18, rimy + 1, w * .1, ry * .4, 'MI')
        s.ell(cx + w * .12, rimy + .5, w * .07, ry * .32, 'LP'); s.p(cx + w * .12, rimy, 'AP')
        s.rect(int(cx + w * .02), int(rimy + 1), 4, 3, 'LP')
    elif state == 'streaky':
        s.ell(cx, rimy + 1, w / 2 - 3, ry - 2.2, 'LA')
        for i in range(5):
            a0 = rnd.uniform(0, 6.28)
            for t in range(16):
                a = a0 + t * .18
                x = cx + math.cos(a) * (w * .08 + i * w * .045); y = rimy + 1 + math.sin(a) * (ry * .2 + i * ry * .12)
                if inner(int(x), int(y)):
                    s.p(x, y, 'MI' if i % 2 else 'CR')
        for _ in range(6):
            x, y = rnd.uniform(cx - w * .3, cx + w * .3), rnd.uniform(rimy - ry * .4, rimy + ry * .6)
            if inner(int(x), int(y)):
                s.p(x, y, 'MI'); s.p(x + 1, y, 'CR')
    elif state == 'smooth':
        s.ell(cx, rimy + 1, w / 2 - 3, ry - 2.2, 'LA')
        for t in range(40):
            a = t * .32
            rr = 1 + t * .22
            x, y = cx + math.cos(a) * rr * w / 40, rimy + 1 + math.sin(a) * rr * ry / 12
            if inner(int(x), int(y)):
                s.p(x, y, 'HO')
        s.hl(int(cx - w * .2), int(rimy), int(w * .12), 'CR')
    elif state == 'tough':
        s.ell(cx, rimy + 1, w / 2 - 3, ry - 2.2, 'HO')
        for _ in range(int(w * .6)):
            x, y = rnd.uniform(cx - w * .35, cx + w * .35), rnd.uniform(rimy - ry, rimy + ry)
            if inner(int(x), int(y)):
                s.p(x, y, rnd.choice(['OA', 'CI']))
    s.outline()
    return s


def whisk():
    s = S(10, 26)
    s.rect(4, 0, 3, 11, 'OA'); s.vl(4, 0, 11, 'HO')
    for x0 in (1, 3, 5, 7):
        s.line(5, 11, x0, 18, 'SK'); s.line(x0, 18, 5, 24, 'SK')
    s.ell(5, 18, 4.5, 6.5, 'SK', cond=lambda x, y: abs(x + .5 - 5) > 3.5)
    s.outline()
    return s


def tray(n=3, w=58):
    s = S(w, 6)
    s.rect(0, 1, w, 4, 'DU'); s.hl(0, 1, w, 'SK'); s.hl(1, 4, w - 2, 'E')
    s.outline()
    return s


def topping_tool(kind):
    s = S(16, 22)
    if kind == 'icing':        # squeeze bottle
        s.rect(3, 6, 10, 14, 'MI'); s.vl(12, 6, 14, 'CR'); s.rect(5, 3, 6, 3, 'RO'); s.rect(7, 0, 2, 3, 'RO')
        s.rect(4, 11, 8, 4, 'RO')
    elif kind == 'sifter':
        s.rect(2, 8, 12, 10, 'SK'); s.hl(2, 8, 12, 'MI'); s.rect(13, 11, 3, 2, 'DU'); s.rect(2, 18, 12, 2, 'DU')
        for x in range(3, 13, 2):
            s.p(x, 13, 'DU')
        s.rect(4, 4, 8, 4, 'MI')
    elif kind == 'sprinkles':
        s.rect(3, 6, 10, 15, 'SK'); s.rect(3, 3, 10, 3, 'CH'); s.hl(3, 3, 10, 'AP')
        rnd = random.Random(9)
        for _ in range(20):
            s.p(rnd.randint(4, 11), rnd.randint(8, 19), rnd.choice(['CH', 'LP', 'RO', 'MA', 'SK', 'MI']))
    elif kind == 'berries':
        s.ell(8, 15, 7.5, 5.5, 'CR', cond=lambda x, y: y >= 13); s.hl(1, 13, 15, 'MI')
        for (x, y) in [(5, 12), (9, 11), (12, 12.5), (7, 10)]:
            s.disc(x, y, 2.2, 'CH'); s.p(x - 1, y - 1, 'AP')
    elif kind == 'streusel':
        s.ell(8, 15, 7.5, 5.5, 'DU', cond=lambda x, y: y >= 13); s.hl(1, 13, 15, 'SK')
        rnd = random.Random(2)
        for _ in range(18):
            s.p(rnd.randint(3, 13), rnd.randint(9, 13), rnd.choice(['CR', 'LA', 'HO']))
    s.outline()
    return s


TOOLS = ['icing', 'sifter', 'sprinkles', 'berries', 'streusel']


def big_muffin(drizzle_upto=1.0, ghost=True):
    """64x60 hero muffin for the topping station."""
    s = S(70, 66)
    s.poly([(8, 34), (61, 34), (55, 64), (14, 64)], 'RO')
    for i, x in enumerate(range(14, 58, 6)):
        s.line(x, 35, x + 1 - (x - 35) // 12, 63, 'CH')
    s.hl(9, 34, 52, 'MI')
    s.ell(34.5, 32, 30, 22, 'HO', cond=lambda x, y: y < 36)
    s.ell(34.5, 32, 30, 22, 'OA', cond=lambda x, y: y < 36 and ((x + .5 - 37.5) / 30) ** 2 + ((y + .5 - 34) / 22) ** 2 > 1)
    s.ell(26, 18, 9, 4, 'LP')
    for (x, y) in [(20, 26), (44, 20), (50, 29), (32, 14), (38, 28)]:
        s.disc(x, y, 2.2, 'DU'); s.p(x - 1, y - 1, 'SK')
    s.outline()
    # zigzag drizzle path
    pts = []
    for i in range(9):
        x = 12 + i * 6
        y = 18 + (0 if i % 2 == 0 else 14) - (8 if 3 <= i <= 5 else (4 if i in (2, 6) else 0))
        pts.append((x, y))
    total = len(pts) - 1
    done = drizzle_upto * total
    for i in range(total):
        (x0, y0), (x1, y1) = pts[i], pts[i + 1]
        n = max(abs(x1 - x0), abs(y1 - y0))
        for t in range(n + 1):
            f = i + t / n
            x = round(x0 + (x1 - x0) * t / n); y = round(y0 + (y1 - y0) * t / n)
            if f <= done:
                s.p(x, y, 'MI'); s.p(x, y + 1, 'MI'); s.p(x + 1, y + 1, 'CR')
            elif ghost and t % 3 == 0:
                s.p(x, y, 'CR')
    return s, pts


def tamper_top(r=23):
    """Tamper seen from above (place bubble_level on the knob)."""
    d = 2 * r + 6
    s = S(d, d)
    cx = cy = r + 1.5
    s.disc(cx + 2, cy + 3, r, 'DR')
    s.disc(cx, cy, r, 'E'); s.disc(cx, cy, r - 1, 'SK')
    s.disc(cx, cy, r - 1, 'MI', cond=lambda x, y: (x + .5 - cx + 3) ** 2 + (y + .5 - cy + 3) ** 2 > (r - 2) ** 2)
    s.disc(cx, cy, r - 1, 'DU', cond=lambda x, y: (x + .5 - cx - 2) ** 2 + (y + .5 - cy - 2) ** 2 > (r - 2) ** 2)
    s.disc(cx, cy, 13, 'E'); s.disc(cx, cy, 12, 'OA')
    s.disc(cx - 2, cy - 2, 9, 'HO', cond=lambda x, y: (x + .5 - cx - 1) ** 2 + (y + .5 - cy - 1) ** 2 > 81)
    return s


if __name__ == '__main__':
    pass
