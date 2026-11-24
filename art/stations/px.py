"""Tiny pixel-art helpers in the Little Bean Café palette."""
import math, random
from PIL import Image, ImageDraw

HEX = {
    'E': '#2b1d1f', 'DR': '#4a2f2a', 'WA': '#6e4434', 'OA': '#9a6440', 'HO': '#c48a56',
    'LA': '#e3b98a', 'CR': '#f5e2c4', 'MI': '#fff6e6', 'CH': '#b5453a', 'AP': '#e07a4f',
    'LP': '#f2c45a', 'FE': '#5f8a52', 'MA': '#8fb36a', 'DU': '#4f6d8a', 'SK': '#8db1c4',
    'RO': '#d98a9a', 'PE': '#f0c3a0', 'CI': '#b9785a',
}
NAMES = {
    'E': 'Espresso', 'DR': 'Dark Roast', 'WA': 'Walnut', 'OA': 'Oak', 'HO': 'Honey', 'LA': 'Latte',
    'CR': 'Cream', 'MI': 'Milk', 'CH': 'Cherry', 'AP': 'Apricot', 'LP': 'Lamplight', 'FE': 'Fern',
    'MA': 'Matcha', 'DU': 'Dusk', 'SK': 'Sky', 'RO': 'Rose', 'PE': 'Peach', 'CI': 'Cinnamon',
}


def c(k):
    h = HEX.get(k, k)
    return (int(h[1:3], 16), int(h[3:5], 16), int(h[5:7], 16), 255)


class S:
    def __init__(s, w, h, bg=None):
        s.w, s.h = w, h
        s.im = Image.new('RGBA', (w, h), c(bg) if bg else (0, 0, 0, 0))
        s.px = s.im.load()

    def p(s, x, y, col):
        x, y = int(x), int(y)
        if 0 <= x < s.w and 0 <= y < s.h:
            s.px[x, y] = c(col)

    def g(s, x, y):
        if 0 <= x < s.w and 0 <= y < s.h:
            return s.px[x, y]
        return (0, 0, 0, 0)

    def rect(s, x, y, w, h, col):
        x, y, w, h = int(x), int(y), int(w), int(h)
        for yy in range(y, y + h):
            for xx in range(x, x + w):
                s.p(xx, yy, col)

    def hl(s, x, y, w, col):
        s.rect(x, y, w, 1, col)

    def vl(s, x, y, h, col):
        s.rect(x, y, 1, h, col)

    def box(s, x, y, w, h, fill, ol='E'):
        s.rect(x, y, w, h, ol)
        s.rect(x + 1, y + 1, w - 2, h - 2, fill)

    def ell(s, cx, cy, rx, ry, col, cond=None):
        for yy in range(int(cy - ry - 1), int(cy + ry + 2)):
            for xx in range(int(cx - rx - 1), int(cx + rx + 2)):
                dx = (xx + .5 - cx) / rx
                dy = (yy + .5 - cy) / ry
                if dx * dx + dy * dy <= 1.0 and (cond is None or cond(xx, yy)):
                    s.p(xx, yy, col)

    def disc(s, cx, cy, r, col, cond=None):
        s.ell(cx, cy, r, r, col, cond)

    def poly(s, pts, col):
        ImageDraw.Draw(s.im).polygon(pts, fill=c(col))

    def line(s, x0, y0, x1, y1, col):
        n = max(abs(x1 - x0), abs(y1 - y0), 1)
        for i in range(int(n) + 1):
            s.p(round(x0 + (x1 - x0) * i / n), round(y0 + (y1 - y0) * i / n), col)

    def outline(s, col='E', diag=False):
        """Add an outline outside every opaque pixel."""
        src = s.im.copy().load()
        nb = [(1, 0), (-1, 0), (0, 1), (0, -1)]
        if diag:
            nb += [(1, 1), (-1, -1), (1, -1), (-1, 1)]
        for y in range(s.h):
            for x in range(s.w):
                if src[x, y][3] == 0:
                    for dx, dy in nb:
                        xx, yy = x + dx, y + dy
                        if 0 <= xx < s.w and 0 <= yy < s.h and src[xx, yy][3] > 0 and src[xx, yy] != c(col):
                            s.px[x, y] = c(col)
                            break
        return s

    def paste(s, o, x, y):
        im = o.im if isinstance(o, S) else o
        s.im.alpha_composite(im, (int(x), int(y)))

    def shade_edge(s, base, shade, side='br'):
        """Pixels of colour `base` touching transparent/outline on given side become `shade`."""
        src = s.im.copy().load()
        B, O = c(base), c('E')
        dirs = {'br': [(1, 0), (0, 1)], 'tl': [(-1, 0), (0, -1)], 'b': [(0, 1)], 't': [(0, -1)], 'r': [(1, 0)], 'l': [(-1, 0)]}[side]
        for y in range(s.h):
            for x in range(s.w):
                if src[x, y] == B:
                    for dx, dy in dirs:
                        xx, yy = x + dx, y + dy
                        n = src[xx, yy] if (0 <= xx < s.w and 0 <= yy < s.h) else (0, 0, 0, 0)
                        if n[3] == 0 or n == O:
                            s.px[x, y] = c(shade)
                            break

    def recolor(s, m):
        mm = {c(a): c(b) for a, b in m.items()}
        for y in range(s.h):
            for x in range(s.w):
                v = s.px[x, y]
                if v in mm:
                    s.px[x, y] = mm[v]
        return s

    def copy(s):
        n = S(s.w, s.h)
        n.im = s.im.copy()
        n.px = n.im.load()
        return n

    def flip(s):
        n = S(s.w, s.h)
        n.im = s.im.transpose(Image.FLIP_LEFT_RIGHT)
        n.px = n.im.load()
        return n

    def save(s, path, scale=1):
        im = s.im if scale == 1 else s.im.resize((s.w * scale, s.h * scale), Image.NEAREST)
        im.save(path)


def sheet(sprites, pad=2, cols=None, bg=None):
    """Lay sprites in a row (or grid) of equal cells; returns S and cell size."""
    cw = max(sp.w for sp in sprites)
    ch = max(sp.h for sp in sprites)
    cols = cols or len(sprites)
    rows = math.ceil(len(sprites) / cols)
    out = S(cols * (cw + pad) - pad, rows * (ch + pad) - pad, bg)
    for i, sp in enumerate(sprites):
        r, k = divmod(i, cols)
        out.paste(sp, k * (cw + pad) + (cw - sp.w) // 2, r * (ch + pad) + (ch - sp.h))
    return out, (cw, ch)
