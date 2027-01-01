# Custom geometric stencil glyphs (Spacetrek / Solaris-script inspired).
# Units: cap height = 100, stroke = 20, stencil slit = 6.
from PIL import Image, ImageDraw

U = 4  # px per unit at master size (cap height 400 px)

WIDTHS = {"O": 72, "C": 70, "D": 72, "S": 70, "N": 74, "M": 92, "U": 72, "R": 72,
          "E": 64, "A": 72, "V": 74, "I": 20, "H": 72, " ": 34,
          "T": 72, "L": 60, "B": 72, "G": 72}


def _glyph(ch):
    w = WIDTHS[ch]
    img = Image.new("L", (w * U + 2, 100 * U + 2), 0)
    d = ImageDraw.Draw(img)

    def sc(b):
        return [v * U for v in b]

    def R(*b):
        d.rectangle(sc(b), fill=255)

    def K(*b):
        d.rectangle(sc(b), fill=0)

    def P(pts, fill=255):
        d.polygon([(x * U, y * U) for x, y in pts], fill=fill)

    def RR(b, r, corners, fill=255):
        d.rounded_rectangle(sc(b), radius=r * U, fill=fill, corners=corners)

    def ring(x0, y0, x1, y1, r, corners):
        RR((x0, y0, x1, y1), r, corners)
        RR((x0 + 20, y0 + 20, x1 - 20, y1 - 20), max(r - 20, 2), corners, fill=0)

    T, F = True, False
    if ch == "O":
        ring(0, 0, 72, 100, 32, (T, F, T, F))
        K(46, 0, 52, 20); K(20, 80, 26, 100)
    elif ch == "C":
        ring(0, 0, 70, 100, 32, (T, F, F, T))
        K(50, 22, 71, 78); K(30, 80, 36, 100)
    elif ch == "D":
        R(0, 0, 20, 100)
        ring(20, 0, 72, 100, 34, (F, T, T, F))
        K(20, 20, 40, 80); K(20, 0, 26, 20)
    elif ch == "S":
        RR((0, 0, 70, 60), 28, (T, F, F, F))
        K(20, 20, 71, 40)
        RR((0, 40, 70, 100), 28, (F, F, T, F))
        K(-1, 60, 50, 80)
    elif ch == "N":
        R(0, 0, 20, 100); R(54, 0, 74, 100)
        P([(0, 0), (27, 0), (74, 100), (47, 100)])
        K(20, 0, 26, 30)
    elif ch == "M":
        RR((0, 0, 92, 100), 30, (T, T, F, F))
        K(20, 20, 36, 100); K(56, 20, 72, 100)
        K(43, 0, 49, 20)
    elif ch == "U":
        RR((0, 0, 72, 100), 32, (F, F, T, T))
        K(20, 0, 52, 80)
        K(33, 80, 39, 100)
    elif ch == "R":
        R(0, 0, 20, 100)
        ring(26, 0, 72, 60, 28, (F, T, T, F))
        K(26, 20, 46, 40)
        P([(40, 60), (62, 60), (72, 76), (72, 100), (52, 100), (52, 80)])
    elif ch == "E":
        RR((0, 0, 20, 100), 12, (T, F, F, T))
        R(26, 0, 64, 20); R(26, 40, 56, 60); R(26, 80, 64, 100)
    elif ch == "A":
        RR((0, 0, 72, 100), 34, (T, T, F, F))
        K(20, 20, 52, 40); K(20, 60, 52, 100)
        K(33, 0, 39, 20)
    elif ch == "V":
        P([(0, 0), (21, 0), (37, 70), (53, 0), (74, 0), (48, 100), (26, 100)])
        K(34, 86, 40, 100)
    elif ch == "I":
        R(0, 0, 20, 100); K(0, 47, 20, 53)
    elif ch == "H":
        R(0, 0, 20, 100); R(52, 0, 72, 100); R(20, 40, 46, 60)
    elif ch == "T":
        RR((0, 0, 72, 20), 10, (T, F, F, F))
        R(26, 26, 46, 100)
    elif ch == "L":
        RR((0, 0, 20, 100), 12, (F, F, F, T))
        R(26, 80, 60, 100)
    elif ch == "B":
        R(0, 0, 20, 100)
        ring(20, 0, 68, 56, 24, (F, T, T, F))
        ring(20, 44, 72, 100, 26, (F, T, T, F))
        K(20, 20, 40, 36); K(20, 64, 40, 80); K(20, 0, 26, 20)
    elif ch == "G":
        ring(0, 0, 72, 100, 32, (T, F, F, T))
        K(52, 20, 73, 46)
        R(34, 46, 72, 62)
        K(30, 80, 36, 100)
    return img


_cache = {}


def glyph(ch, cap):
    """glyph mask scaled so cap height == cap px"""
    key = (ch, int(cap))
    if key not in _cache:
        g = _cache.get((ch, 0)) or _glyph(ch)
        _cache[(ch, 0)] = g
        s = cap / (100 * U)
        _cache[key] = g.resize((max(1, round(g.width * s)), max(1, round(g.height * s))), Image.LANCZOS)
    return _cache[key]


def text(s, cap, track):
    gs = [glyph(c, cap) for c in s]
    wtot = int(sum(g.width for g in gs) + track * (len(gs) - 1))
    img = Image.new("L", (wtot, gs[0].height), 0)
    x = 0
    for g in gs:
        img.paste(g, (int(x), 0))
        x += g.width + track
    return img
