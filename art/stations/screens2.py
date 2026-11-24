"""Phase 2 station screens at 320x180."""
import sys, os, random, math
sys.path.insert(0, os.path.dirname(__file__))
from px import S, c
from sprites2 import *

W, H = 320, 180
CLEAN = False          # True = background only (no moving parts)
ANCHORS = {}           # screen -> name -> [x, y, w, h] in 1x px
PARTS = {}             # screen -> name -> sprite as placed
_CUR = ['']


def dyn(s, name, sp, x, y):
    """Paste a moving part unless CLEAN; always record where it goes."""
    x, y = int(x), int(y)
    ANCHORS.setdefault(_CUR[0], {})[name] = [x, y, sp.w, sp.h]
    PARTS.setdefault(_CUR[0], {})[name] = sp
    if not CLEAN:
        s.paste(sp, x, y)


def anchor(name, x, y, w, h):
    ANCHORS.setdefault(_CUR[0], {})[name] = [int(x), int(y), int(w), int(h)]
COUNTER = 118


def brick(s, x0, y0, w, h):
    s.rect(x0, y0, w, h, 'CH')
    for row, y in enumerate(range(y0, y0 + h, 8)):
        s.hl(x0, y, w, 'AP')
        off = 0 if row % 2 == 0 else 8
        for x in range(x0 - 16 + off, x0 + w, 16):
            if x >= x0:
                s.vl(x, y, 8, 'AP')
            s.hl(max(x + 1, x0), y + 1, 3, '#c25a45' if False else 'CH')
        for x in range(x0 + off, x0 + w, 16):
            s.rect(x + 1, y + 6, 15, 1, '#9e3b32' if False else 'CH')
    # subtle shade near the ceiling
    s.hl(x0, y0, w, 'DR')


def tile_wall(s, x0, y0, w, h):
    s.rect(x0, y0, w, h, 'CR')
    for y in range(y0, y0 + h, 10):
        s.hl(x0, y, w, 'LA')
    for y in range(y0, y0 + h, 10):
        off = 0 if ((y - y0) // 10) % 2 == 0 else 7
        for x in range(x0 + off, x0 + w, 14):
            s.vl(x, y, 10, 'LA')
    s.rect(x0, y0 + h - 14, w, 14, 'SK')
    s.hl(x0, y0 + h - 14, w, 'MI')
    for x in range(x0, x0 + w, 14):
        s.vl(x, y0 + h - 13, 13, 'DU')


def counter(s, y=COUNTER):
    s.rect(0, y, W, 6, 'HO')
    s.hl(0, y, W, 'LA')
    s.hl(0, y + 5, W, 'OA')
    s.rect(0, y + 6, W, H - y - 6, 'WA')
    s.hl(0, y + 6, W, 'E')
    for x in range(6, W, 52):
        s.rect(x, y + 12, 44, 40, 'OA')
        s.rect(x + 1, y + 13, 42, 38, 'WA')
        s.hl(x + 1, y + 13, 42, 'DR')


def shelf(s, x, y, w):
    s.rect(x, y, w, 4, 'OA'); s.hl(x, y, w, 'HO'); s.hl(x, y + 3, w, 'WA')
    s.rect(x + 4, y + 4, 3, 5, 'WA'); s.rect(x + w - 7, y + 4, 3, 5, 'WA')
    s.outline_rect = None


def hanging_lamp(s, x, y=0, l=14):
    s.vl(x, y, l, 'E')
    s.poly([(x - 6, y + l + 6), (x - 3, y + l), (x + 3, y + l), (x + 6, y + l + 6)], 'FE')
    s.hl(x - 6, y + l + 6, 13, 'E')
    s.rect(x - 2, y + l + 7, 5, 2, 'LP')


def machine(s, x0, y0, w, h, side_wand=None):
    """Front of the red espresso machine, top-left at x0,y0."""
    m = S(w, h)
    m.rect(0, 0, w, h, 'CH')
    m.vl(1, 0, h, 'AP'); m.vl(2, 0, h, 'AP')
    m.vl(w - 2, 0, h, 'DR')
    m.rect(0, 0, w, 5, 'SK'); m.hl(0, 0, w, 'MI'); m.hl(0, 4, w, 'DU')
    m.rect(0, h - 5, w, 5, 'SK'); m.hl(0, h - 5, w, 'MI')
    m.outline()
    s.paste(m, x0, y0)
    return m


def gauge_dial(s, cx, cy, r, a):
    s.disc(cx, cy, r + 1, 'E'); s.disc(cx, cy, r, 'MI')
    for k in range(5):
        t = math.radians(-120 + k * 60)
        s.p(cx - .5 + math.sin(t) * (r - 1.2), cy - .5 - math.cos(t) * (r - 1.2), 'DU')
    t = math.radians(a)
    s.line(round(cx - .5), round(cy - .5), round(cx - .5 + math.sin(t) * (r - 2)), round(cy - .5 - math.cos(t) * (r - 2)), 'CH')


def dotted_ellipse(s, cx, cy, rx, ry, col, step=10):
    for a in range(0, 360, step):
        t = math.radians(a)
        s.p(cx + math.cos(t) * rx, cy + math.sin(t) * ry, col)


# ------------------------------------------------------------------ screens
def espresso_screen():
    _CUR[0] = 'espresso'
    s = S(W, H, 'CH')
    brick(s, 0, 0, W, COUNTER)
    hanging_lamp(s, 40); hanging_lamp(s, 152, l=8)
    counter(s)
    # grinder + portafilter + dose gauge
    g = grinder()
    s.paste(g, 22, COUNTER - g.h)
    dyn(s, 'portafilter_at_grinder', portafilter(True).flip(), 14, COUNTER - 9)
    dyn(s, 'dose_meter', gauge_bar(46, (.7, .86), .78, vertical=True), 56, 66)
    # tamping inset: wooden mat, basket, tamper from above, bubble level on knob
    s.rect(98, 30, 84, 80, 'E'); s.rect(99, 31, 82, 78, 'DR'); s.rect(101, 33, 78, 74, 'WA')
    for y in range(36, 106, 6):
        s.hl(102, y, 76, 'DR')
    b = basket('loose', r=30)
    dyn(s, 'basket_r30', b, 109, 39)
    cx, cy = 109 + b.w / 2, 39 + b.h / 2
    anchor('tamper_top_r23', cx - 24.5, cy - 24.5, 52, 52)
    if not CLEAN:
      if True:
        s.disc(cx + 2, cy + 3, 23, 'DR')                                  # tamper shadow
        s.disc(cx, cy, 23, 'E'); s.disc(cx, cy, 22, 'SK')
        s.disc(cx, cy, 22, 'MI', cond=lambda x, y: (x + .5 - cx + 3) ** 2 + (y + .5 - cy + 3) ** 2 > 21 ** 2)
        s.disc(cx, cy, 22, 'DU', cond=lambda x, y: (x + .5 - cx - 2) ** 2 + (y + .5 - cy - 2) ** 2 > 21 ** 2)
        s.disc(cx, cy, 13, 'E'); s.disc(cx, cy, 12, 'OA'); s.disc(cx - 2, cy - 2, 9, 'HO', cond=lambda x, y: (x + .5 - cx - 1) ** 2 + (y + .5 - cy - 1) ** 2 > 81)
    bl = bubble_level((2, -1))
    dyn(s, 'bubble_level', bl, cx - 10, cy - 10)
    # pressure gauge right of inset
    dyn(s, 'pressure_meter', gauge_bar(70, (.62, .8), .55, vertical=True), 186, 36)
    # machine on the right
    machine(s, 214, 0, 106, 74)
    s.rect(214, 74, 106, 1, 'E')
    gauge_dial(s, 236, 22, 9, 40)
    gauge_dial(s, 298, 22, 9, -10)
    for i, col in enumerate(['LP', 'MI', 'MI']):
        s.rect(256 + i * 9, 14, 6, 5, 'E'); s.rect(257 + i * 9, 15, 4, 3, col)
    s.rect(254, 30, 32, 3, 'DR')
    # group head + locked portafilter
    s.rect(256, 60, 26, 14, 'SK'); s.hl(256, 60, 26, 'MI'); s.rect(256, 60, 1, 14, 'E'); s.rect(281, 60, 1, 14, 'E')
    s.rect(258, 74, 22, 5, 'DU'); s.rect(258, 74, 22, 1, 'E')
    pf = portafilter(True)
    dyn(s, 'portafilter_locked', pf.flip(), 245, 76)
    # stream into cup
    st = stream('tiger', 0)
    dyn(s, 'shot_stream', st, 263, 88)
    s.rect(232, COUNTER - 5, 84, 5, 'DU'); s.hl(232, COUNTER - 5, 84, 'SK'); s.hl(232, COUNTER - 1, 84, 'E')
    for x in range(236, 314, 4):
        s.p(x, COUNTER - 3, 'E')
    cp = cup(3)
    dyn(s, 'cup', cp, 256, COUNTER - 5 - cp.h + 1)
    dyn(s, 'shot_timer', ring_timer(11, .55, (.66, .88), .95), 222, 84)
    return s


def milk_screen():
    _CUR[0] = 'milk'
    s = S(W, H, 'CH')
    brick(s, 0, 0, W, COUNTER)
    hanging_lamp(s, 176); hanging_lamp(s, 290, l=8)
    counter(s)
    machine(s, 0, 0, 74, 62)
    gauge_dial(s, 18, 22, 9, 70)
    s.rect(40, 14, 22, 16, 'E'); s.rect(41, 15, 20, 14, 'DR'); s.disc(51, 22, 5, 'LP'); s.disc(51, 22, 3, 'HO')  # steam knob
    s.rect(60, 62, 4, 10, 'DU'); s.vl(60, 62, 10, 'SK')
    s.rect(58, 60, 8, 3, 'SK'); s.outline_ = None
    pc = pitcher_cutaway(56, 72, .55, .13, 'steam', wand_depth=.12)
    dyn(s, 'pitcher_cutaway', pc, 52, COUNTER - pc.h)
    anchor('steam_puffs', 88, 14, 24, 20)
    for (x, y) in ([] if CLEAN else [(92, 30), (100, 24), (96, 18), (108, 28)]):
        s.disc(x, y, 3, 'MI'); s.disc(x + 1, y + 1, 2, 'CR')
    dyn(s, 'thermometer', thermo(64, .5), 140, 34)
    # pour inset
    s.rect(182, 22, 124, 92, 'E'); s.rect(183, 23, 122, 90, 'DR'); s.rect(185, 25, 118, 86, 'WA')
    for y in range(28, 110, 6):
        s.hl(186, y, 116, 'DR')
    cp = cup_top('crema', r=34)
    dyn(s, 'cup_top_r34', cp, 204, 27)
    if CLEAN:
        return s
    # ghost heart target
    ref = cup_top('heart', r=34)
    for y in range(ref.h):
        for x in range(ref.w):
            if ref.g(x, y) == c('MI') and 6 < x < 62 and 10 < y < 62 and (x + y) % 2 == 0:
                inner = cp.g(x, y)
                if inner in (c('HO'), c('OA'), c('LA')):
                    s.p(204 + x, 27 + y, 'CR')
    # first pour blob
    s.ell(204 + 36, 27 + 42, 5, 4, 'MI')
    # pitcher tilting in from the right
    tp = S(30, 24)
    tp.poly([(2, 4), (22, 0), (26, 14), (8, 20)], 'SK')
    tp.poly([(0, 6), (6, 3), (4, 9)], 'SK')
    tp.rect(22, 6, 6, 3, 'SK')
    tp.outline()
    tp.hl(8, 3, 12, 'MI')
    dyn(s, 'pour_pitcher', tp, 266, 36)
    s.vl(268, 44, 22, 'MI'); s.vl(269, 44, 22, 'CR')
    return s


def mix_screen():
    _CUR[0] = 'mix'
    s = S(W, H, 'CR')
    tile_wall(s, 0, 0, W, COUNTER)
    hanging_lamp(s, 160, l=6)
    shelf(s, 10, 48, 300)
    for i, k in enumerate(INGR):
        ic = ingredient(k)
        dyn(s, f'shelf_{k}', ic, 22 + i * 32, 48 - ic.h)
    counter(s)
    b = bowl('streaky', 104)
    bx, by = 108, COUNTER + 3 - b.h
    dyn(s, 'bowl_w104', b, bx, by)
    ry = int(104 * .65) * .22
    anchor('stir_ring', bx + b.w / 2 - 30, by + ry + 2 - (ry - 6), 60, 2 * (ry - 6))
    if not CLEAN:
        dotted_ellipse(s, bx + b.w / 2, by + ry + 2, 30, ry - 6, 'E', step=12)
    wk = whisk()
    dyn(s, 'whisk', wk, bx + 64, by - 8)
    # recipe tray of added ingredients to the left
    for i, k in enumerate(['flour', 'egg', 'berries']):
        ic = ingredient(k)
        dyn(s, f'added_{i}', ic, 24 + i * 18, COUNTER - ic.h)
    dyn(s, 'stir_meter', gauge_bar(104, (.55, .78), .48), bx, COUNTER + 14)
    return s


def oven_screen():
    _CUR[0] = 'oven'
    s = S(W, H, 'CR')
    tile_wall(s, 0, 0, W, COUNTER)
    counter(s)
    ox, oy, ow, oh = 92, 8, 136, 110
    o = S(ow, oh)
    o.rect(0, 0, ow, oh, 'DU'); o.vl(1, 0, oh, 'SK'); o.vl(2, 0, oh, 'SK'); o.vl(ow - 2, 0, oh, 'E')
    o.rect(0, 0, ow, 34, 'SK'); o.hl(0, 0, ow, 'MI'); o.hl(0, 33, ow, 'DU')
    o.rect(6, 42, ow - 12, 2, 'MI')                               # handle bar
    o.rect(8, 50, ow - 16, oh - 56, 'E')                           # window frame
    o.rect(10, 52, ow - 20, oh - 60, 'DR')
    o.hl(12, 54, ow - 24, 'CH'); o.hl(12, 55, ow - 24, 'AP')      # top element glow
    o.hl(12, oh - 11, ow - 24, 'AP'); o.hl(12, oh - 10, ow - 24, 'CH')
    o.rect(4, oh - 4, 10, 4, 'E'); o.rect(ow - 14, oh - 4, 10, 4, 'E')
    o.outline()
    s.paste(o, ox, oy)
    # window glare
    s.line(ox + 18, oy + 60, ox + 24, oy + 54, 'WA')
    # tray + pastries at three stages
    t = tray(3, 108)
    dyn(s, 'oven_tray', t, ox + 14, oy + 88)
    items = [croissant('raw'), muffin('under'), cookie('golden')]
    for i, it in enumerate(items):
        dyn(s, f'slot_{i}_pastry', it, ox + 22 + i * 36, oy + 89 - it.h)
    # per-slot timers on the control panel
    for i, prog in enumerate([.22, .5, .72]):
        dyn(s, f'slot_{i}_timer', ring_timer(10, prog, (.64, .82), .93), ox + 20 + i * 36, oy + 6)
    # temperature dial
    gauge_dial(s, ox + 124, oy + 17, 6, 30)
    # left: waiting raw tray, right: cooling rack
    s.rect(10, COUNTER - 3, 70, 3, 'DU'); s.hl(10, COUNTER - 3, 70, 'SK')
    for i, it in enumerate([cookie('raw'), muffin('raw')]):
        dyn(s, f'waiting_{i}', it, 18 + i * 26, COUNTER - 3 - it.h)
    for yy in (62, 92):
        s.rect(240, yy, 72, 2, 'E'); s.hl(240, yy, 72, 'SK')
    s.vl(242, 50, COUNTER - 50, 'E'); s.vl(309, 50, COUNTER - 50, 'E')
    for i, it in enumerate([croissant('golden'), muffin('golden'), cookie('burnt')]):
        dyn(s, f'rack_top_{i}', it, 248 + i * 21, 62 - it.h)
    for i, it in enumerate([cake('golden')]):
        dyn(s, f'rack_low_{i}', it, 252 + i * 22, 92 - it.h)
    return s


def top_screen(prog=.55):
    _CUR[0] = 'top'
    s = S(W, H, 'CR')
    tile_wall(s, 0, 0, W, COUNTER)
    hanging_lamp(s, 60, l=4)
    counter(s)
    shelf(s, 6, 64, 108)
    for i, k in enumerate(TOOLS):
        tl = topping_tool(k)
        x = 12 + i * 20
        dyn(s, f'tool_{k}', tl, x, 64 - tl.h)
        if i == 0 and not CLEAN:
            s.rect(x, 69, 16, 2, 'LP')
    # turntable + hero muffin
    s.ell(160, 112, 44, 6, 'E'); s.ell(160, 111, 43, 5, 'SK'); s.ell(160, 110, 40, 3.5, 'MI')
    s.rect(156, 116, 8, 2, 'DU')
    m, _ = big_muffin(prog)
    dyn(s, 'hero_pastry', m, 160 - m.w // 2 + 1, 112 - m.h + 2)
    # icing bottle in hand, tip at end of drizzle
    bt = topping_tool('icing')
    bt2 = S(bt.w, bt.h); bt2.im = bt.im.rotate(180); bt2.px = bt2.im.load()
    dyn(s, 'held_tool', bt2, 156, 36)
    # done plate right
    s.ell(272, 112, 26, 4, 'E'); s.ell(272, 111, 25, 3, 'MI')
    for i, it in enumerate([cookie('golden', 'drizzle'), croissant('golden', 'sugar')]):
        dyn(s, f'plate_{i}', it, 252 + i * 22, 110 - it.h)
    return s


SCREENS = {
    'espresso': espresso_screen, 'milk': milk_screen, 'mix': mix_screen, 'oven': oven_screen, 'top': top_screen,
}

if __name__ == '__main__':
    os.makedirs('/tmp/scr', exist_ok=True)
    for k, f in SCREENS.items():
        f().save(f'/tmp/scr/{k}.png', 3)
