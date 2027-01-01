# DSH boot animation (black & white), Spacetrek-Collective style mission patch.
# Outputs: dsh_boot.mp4 (1024x1024), dsh_boot_1080p.mp4 (1920x1080), dsh_boot.gif (960x540), PNG stills.
import math, os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont, ImageChops
import imageio.v2 as imageio

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "output")
W = 1024
S = 2
C = W * S
FPS = 30
DUR = 5.0
N = int(FPS * DUR)
cx = cy = C / 2

R_OUT = 0.44 * C
R_RING_IN = 0.335 * C
R_DISK = 0.315 * C


def clamp(x, a=0.0, b=1.0):
    return max(a, min(b, x))


def seg(t, t0, t1):
    return clamp((t - t0) / (t1 - t0))


def ease_out(x):
    return 1 - (1 - x) ** 3


def ease_in_out(x):
    return 3 * x * x - 2 * x * x * x


def back_out(x, s=2.2):
    x -= 1
    return x * x * ((s + 1) * x + s) + 1


def arc(draw, r, start, extent, width, fill):
    if extent <= 0.2:
        return
    draw.arc([cx - r, cy - r, cx + r, cy + r], start, start + extent, fill=fill, width=int(width))


def star_poly(x, y, r):
    pts = []
    for i in range(8):
        rr = r if i % 2 == 0 else r * 0.32
        a = i * math.pi / 4 - math.pi / 2
        pts.append((x + rr * math.cos(a), y + rr * math.sin(a)))
    return pts


def load_font(size):
    try:
        f = ImageFont.truetype(r"C:\Windows\Fonts\bahnschrift.ttf", size)
        try:
            f.set_variation_by_name("Bold")
        except Exception:
            pass
        return f
    except Exception:
        return ImageFont.truetype(r"C:\Windows\Fonts\arialbd.ttf", size)


FONT = load_font(int(0.2 * C))

disk_mask = Image.new("L", (C, C), 0)
ImageDraw.Draw(disk_mask).ellipse([cx - R_DISK, cy - R_DISK, cx + R_DISK, cy + R_DISK], fill=255)
badge_mask = Image.new("L", (C, C), 0)
ImageDraw.Draw(badge_mask).ellipse([cx - R_OUT, cy - R_OUT, cx + R_OUT, cy + R_OUT], fill=255)
badge_mask_small = badge_mask.resize((W, W), Image.LANCZOS)

ORB_A, ORB_B, ORB_ROT = 0.27 * C, 0.11 * C, math.radians(-32)


def orbit_pt(th):
    x, y = ORB_A * math.cos(th), ORB_B * math.sin(th)
    return (cx + x * math.cos(ORB_ROT) - y * math.sin(ORB_ROT),
            cy + 0.02 * C + x * math.sin(ORB_ROT) + y * math.cos(ORB_ROT))


STAR_ANG = [math.radians(a) for a in np.linspace(-160, -20, 9)]
R_STAR = (R_OUT + R_RING_IN) / 2 - 0.004 * C

# pre-render text layer (custom stencil glyphs)
import glyphs as GL
_dsh = GL.text("DSH", int(0.13 * C), int(0.025 * C))
_txt = Image.new("L", (C, C), 0)
_txt.paste(_dsh, (int(cx - _dsh.width / 2), int(cy - _dsh.height / 2)))
TXT_BIG = _txt

# motto along the bottom arc of the star band
MOTTO = "NOS MUNDUM CREAVIMUS"


def _motto_font(size):
    f = ImageFont.truetype(r"C:\Windows\Fonts\bahnschrift.ttf", size)
    try:
        f.set_variation_by_name("SemiBold")
    except Exception:
        pass
    return f


def build_motto():
    cap = int(0.042 * C)
    track = 0.013 * C
    R = R_STAR
    while True:
        gls = [GL.glyph(ch, cap) for ch in MOTTO]
        widths = [g.width for g in gls]
        total = sum(widths) + track * (len(MOTTO) - 1)
        span = math.degrees(total / R)
        if span <= 124 or cap < 30:
            break
        cap -= 3
    glyphs = []
    ang = 90 + span / 2
    for ch, wch, g in zip(MOTTO, widths, gls):
        half = math.degrees((wch / 2) / R)
        ang -= half
        if ch != " ":
            box = int(max(g.width, g.height) * 1.6)
            gi = Image.new("L", (box, box), 0)
            gi.paste(g, ((box - g.width) // 2, (box - g.height) // 2))
            gi = gi.rotate(-(ang - 90), resample=Image.BICUBIC)
            a = math.radians(ang)
            x, y = cx + R * math.cos(a), cy + R * math.sin(a)
            glyphs.append((gi, int(x - box / 2), int(y - box / 2)))
        ang -= half + math.degrees(track / R)
    ends = [90 + span / 2 + 5, 90 - span / 2 - 5]
    return glyphs, ends


MOTTO_GLYPHS, MOTTO_ENDS = build_motto()


def render(t):
    img = Image.new("L", (C, C), 0)
    d = ImageDraw.Draw(img)

    # badge base fill
    p = ease_out(seg(t, 0.6, 1.4))
    if p > 0:
        img.paste(Image.new("L", (C, C), int(22 * p)), (0, 0), badge_mask)
        d = ImageDraw.Draw(img)

    # outer rings draw in
    p = ease_in_out(seg(t, 0.0, 0.9))
    arc(d, R_OUT, -90, 360 * p, 0.012 * C, 255)
    p = ease_in_out(seg(t, 0.2, 1.1))
    arc(d, R_OUT - 0.022 * C, -90, 360 * p, 0.003 * C, 170)

    # star band inner ring (counter-clockwise)
    p = ease_in_out(seg(t, 0.35, 1.25))
    arc(d, R_RING_IN, -90 - 360 * p, 360 * p, 0.006 * C, 230)

    # inner disk: grid + rising planet horizon
    p = ease_out(seg(t, 0.9, 1.8))
    if p > 0:
        layer = Image.new("L", (C, C), 0)
        ld = ImageDraw.Draw(layer)
        g = int(70 * p)
        for k in (0.33, 0.66):
            r = R_DISK * k
            ld.ellipse([cx - r, cy - r, cx + r, cy + r], outline=g, width=int(0.002 * C))
        for ang in range(0, 180, 30):
            a = math.radians(ang)
            dx, dy = R_DISK * math.cos(a), R_DISK * math.sin(a)
            ld.line([cx - dx, cy - dy, cx + dx, cy + dy], fill=g, width=int(0.0018 * C))
        rise = (1 - p) * 0.12 * C
        PR = 0.9 * C
        py = cy + 0.2 * C + PR + rise
        ld.ellipse([cx - PR, py - PR, cx + PR, py + PR], fill=int(45 * p), outline=int(235 * p), width=int(0.005 * C))
        img = Image.composite(layer, img, disk_mask)
        d = ImageDraw.Draw(img)

    p = ease_in_out(seg(t, 0.6, 1.5))
    arc(d, R_DISK, 90, 360 * p, 0.004 * C, 200)

    # radar sweep inside the disk
    pr = seg(t, 1.8, 2.4)
    if pr > 0:
        sweep = Image.new("L", (C, C), 0)
        sd = ImageDraw.Draw(sweep)
        head = -90 + (t - 1.8) * 140
        box = [cx - R_DISK, cy - R_DISK, cx + R_DISK, cy + R_DISK]
        for k in range(30):
            sd.pieslice(box, head - (k + 1) * 2, head - k * 2, fill=int(46 * pr * (1 - k / 30) ** 1.6))
        a = math.radians(head)
        sd.line([cx, cy, cx + R_DISK * math.cos(a), cy + R_DISK * math.sin(a)], fill=int(120 * pr), width=int(0.002 * C))
        img = ImageChops.add(img, ImageChops.multiply(sweep, disk_mask))
        d = ImageDraw.Draw(img)

    # orbit ellipse + satellite
    p = ease_in_out(seg(t, 1.4, 2.3))
    if p > 0:
        th0 = math.pi * 0.9
        steps = 240
        pts = [orbit_pt(th0 + 2 * math.pi * p * i / steps) for i in range(steps + 1)]
        d.line(pts, fill=235, width=int(0.004 * C), joint="curve")
    if t > 1.4:
        x, y = orbit_pt(math.pi * 0.9 + (t - 1.4) * 2.2)
        r = 0.009 * C
        d.ellipse([x - r, y - r, x + r, y + r], fill=255)

    # nine stars pop in
    for i, a in enumerate(STAR_ANG):
        ps = seg(t, 1.6 + i * 0.09, 1.95 + i * 0.09)
        if ps <= 0:
            continue
        sc = back_out(ps)
        tw = 1.0
        if t > 4.1:
            tw = 0.85 + 0.15 * math.sin((t - 4.1) * 7 + i * 1.3)
        x, y = cx + R_STAR * math.cos(a), cy + R_STAR * math.sin(a)
        d.polygon(star_poly(x, y, 0.024 * C * sc * tw), fill=255)

    # motto letters fade in one by one
    n = len(MOTTO_GLYPHS)
    for i, (gi, gx, gy) in enumerate(MOTTO_GLYPHS):
        pa = ease_out(seg(t, 2.0 + i * 0.045, 2.35 + i * 0.045))
        if pa <= 0:
            continue
        m = gi if pa >= 1 else gi.point(lambda v, pa=pa: int(v * pa))
        img.paste(235, (gx, gy), m)
    pe = back_out(seg(t, 2.0, 2.4))
    if pe > 0:
        for e in MOTTO_ENDS:
            a = math.radians(e)
            x, y = cx + R_STAR * math.cos(a), cy + R_STAR * math.sin(a)
            r = 0.006 * C * pe
            d.ellipse([x - r, y - r, x + r, y + r], fill=255)

    # HUD: rotating tick ring outside the badge
    pt = ease_in_out(seg(t, 0.3, 1.5))
    if pt > 0:
        rot = t * 6
        r0, r1, r2 = 0.458 * C, 0.468 * C, 0.476 * C
        nt = 120
        for k in range(int(nt * pt)):
            a = math.radians(rot + k * 360 / nt - 90)
            ro = r2 if k % 10 == 0 else r1
            g = 230 if k % 10 == 0 else 120
            d.line([cx + r0 * math.cos(a), cy + r0 * math.sin(a), cx + ro * math.cos(a), cy + ro * math.sin(a)],
                   fill=g, width=int(0.0025 * C) if k % 10 == 0 else int(0.0015 * C))
    # HUD: segmented arcs counter-rotating
    pa = ease_out(seg(t, 0.8, 1.8))
    if pa > 0:
        rr = 0.489 * C
        for st, ex, sp in ((0, 48, -22), (120, 80, -22), (250, 22, -22), (300, 30, -22)):
            arc(d, rr, st + t * sp, ex * pa, 0.005 * C, 210)
        rr2 = 0.452 * C
        for st, ex in ((30, 14), (150, 30), (210, 8), (330, 20)):
            arc(d, rr2, st + t * 35, ex * pa, 0.004 * C, 160)

    small = img.resize((W, W), Image.LANCZOS)

    # DSH text with glow
    p = seg(t, 2.4, 3.2)
    if p > 0:
        txt = TXT_BIG
        sc = 1.12 - 0.12 * ease_out(p)
        if abs(sc - 1) > 1e-3:
            nw = int(C * sc)
            off = (nw - C) // 2
            txt = txt.resize((nw, nw), Image.BILINEAR).crop((off, off, off + C, off + C))
        txt = txt.resize((W, W), Image.LANCZOS)
        a = ease_out(p)
        shadow = txt.filter(ImageFilter.GaussianBlur(14)).point(lambda v: min(255, int(v * 2 * a)))
        small = ImageChops.subtract(small, shadow)
        glow = txt.filter(ImageFilter.GaussianBlur(10)).point(lambda v: int(v * 0.9 * a))
        small = ImageChops.add(small, glow)
        small = ImageChops.lighter(small, txt.point(lambda v: int(v * a)))

    # light sweep
    p = seg(t, 3.3, 4.1)
    if 0 < p < 1:
        band = Image.new("L", (W, W), 0)
        bd = ImageDraw.Draw(band)
        x0 = -0.5 * W + p * 2.0 * W
        bw = 0.12 * W
        bd.polygon([(x0, 0), (x0 + bw, 0), (x0 + bw - 0.5 * W, W), (x0 - 0.5 * W, W)], fill=110)
        band = band.filter(ImageFilter.GaussianBlur(30))
        small = ImageChops.add(small, ImageChops.multiply(band, badge_mask_small))

    return small


def wings(t, Wc, Hc, bx, by, br):
    # horizontal extension lines on both sides of the badge
    img = Image.new("L", (Wc, Hc), 0)
    d = ImageDraw.Draw(img)
    gap = 22
    L = bx - br - gap - 70
    specs = [(0, 1.00, 3, 255, 0.9), (-16, 0.66, 1, 200, 1.05), (16, 0.66, 1, 200, 1.05),
             (-32, 0.38, 1, 140, 1.2), (32, 0.38, 1, 140, 1.2)]
    pulse = Image.new("L", (Wc, Hc), 0)
    pd = ImageDraw.Draw(pulse)
    for side in (-1, 1):
        x0 = bx + side * (br + gap)
        for dy, lf, wd, g, t0 in specs:
            p = ease_in_out(seg(t, t0, t0 + 0.9))
            if p <= 0:
                continue
            ln = L * lf * p
            y = by + dy
            x1 = x0 + side * ln
            d.line([min(x0, x1), y - wd // 2, max(x0, x1), y - wd // 2 + wd - 1], fill=g, width=1) if wd > 1 else d.line([x0, y, x1, y], fill=g, width=1)
            if wd > 1:
                d.rectangle([min(x0, x1), y - 1, max(x0, x1), y + 1], fill=g)
            if dy == 0:
                k = 48
                while k < ln - 20:
                    tx = x0 + side * k
                    th = 7 if (k // 48) % 4 else 13
                    d.line([tx, y - th, tx, y - 3], fill=150)
                    d.line([tx, y + 3, tx, y + th], fill=150)
                    k += 48
                s = 7
                d.polygon([(x1, y - s), (x1 + s, y), (x1, y + s), (x1 - s, y)], outline=255, fill=0)
            else:
                d.ellipse([x1 - 2, y - 2, x1 + 2, y + 2], fill=g)
        q = seg(t, 3.3, 4.1)
        if 0 < q < 1:
            pos = x0 + side * L * ease_in_out(q)
            pd.line([pos - side * 90, by, pos, by], fill=255, width=5)
    if pulse.getbbox():
        img = ImageChops.add(img, pulse.filter(ImageFilter.GaussianBlur(6)))
        img = ImageChops.add(img, pulse.filter(ImageFilter.GaussianBlur(1.5)).point(lambda v: v // 2))
    return img


MONO = ImageFont.truetype(r"C:\Windows\Fonts\consola.ttf", 17)
MONO_B = ImageFont.truetype(r"C:\Windows\Fonts\consolab.ttf", 19)
BOOT_LINES = [
    (0.30, "DSH // SPACETREK COLLECTIVE"),
    (0.55, "BOOT SEQUENCE ........ v2.7.0"),
    (0.85, "CORE RESONANCE ....... [ OK ]"),
    (1.15, "FREQ LOCK 9 PROBES ... [ OK ]"),
    (1.45, "ORBITAL SYNC ......... [ OK ]"),
    (1.80, "STARGATE LINK ........ [ OK ]"),
    (2.20, "IDENTITY ............. DSH"),
]
_grid = Image.new("L", (1920, 1080), 0)
_gd = ImageDraw.Draw(_grid)
for gx in range(0, 1920, 40):
    for gy in range(0, 1080, 40):
        _gd.point((gx, gy), fill=60)
        if gx % 200 == 0 and gy % 200 == 0:
            _gd.line([gx - 4, gy, gx + 4, gy], fill=70); _gd.line([gx, gy - 4, gx, gy + 4], fill=70)
_hole = Image.new("L", (1920, 1080), 255)
ImageDraw.Draw(_hole).ellipse([960 - 480, 540 - 480, 960 + 480, 540 + 480], fill=0)
GRID = ImageChops.multiply(_grid, _hole)
SCAN = np.ones((1080, 1920), dtype=np.float32)
SCAN[::3, :] = 0.82


def typed(s, p):
    n = int(len(s) * clamp(p))
    return s[:n] + ("_" if 0 < p < 1 else "")


def hud(t, i):
    import random
    rnd = random.Random(i // 2)
    img = Image.new("L", (1920, 1080), 0)
    d = ImageDraw.Draw(img)
    # corner brackets
    p = ease_out(seg(t, 0.1, 0.7))
    if p > 0:
        L_ = int(70 * p)
        m = 36
        for (x, y, sx, sy) in ((m, m, 1, 1), (1920 - m, m, -1, 1), (m, 1080 - m, 1, -1), (1920 - m, 1080 - m, -1, -1)):
            d.line([x, y, x + sx * L_, y], fill=220, width=2)
            d.line([x, y, x, y + sy * L_], fill=220, width=2)
            d.rectangle([x + sx * 8 - 2, y + sy * 8 - 2, x + sx * 8 + 2, y + sy * 8 + 2], fill=220)
    # boot log (top-left)
    y = 64
    for t0, s in BOOT_LINES:
        q = seg(t, t0, t0 + 0.25)
        if q > 0:
            txt = typed(s, q)
            d.text((72, y), txt, font=MONO, fill=210 if "OK" not in txt else 235)
        y += 24
    # telemetry (top-right)
    if t > 0.4:
        lat = 23.4 + 0.013 * t + rnd.random() * 0.002
        lon = 113.27 + 0.021 * t
        lines = [f"T+ {int(t // 60):02d}:{int(t % 60):02d}.{int((t * 100) % 100):02d}",
                 f"LAT {lat:08.4f}  LON {lon:08.4f}",
                 f"FREQ {432.0 + 6 * math.sin(t * 3):07.3f} MHz",
                 f"SIG  {'|' * (6 + int(6 * abs(math.sin(t * 5))))}"]
        for k, s in enumerate(lines):
            w_ = d.textlength(s, font=MONO)
            d.text((1920 - 72 - w_, 64 + k * 24), s, font=MONO, fill=190)
    # hex stream (bottom-left)
    if t > 0.6:
        for k in range(4):
            s = " ".join(f"{rnd.randrange(65536):04X}" for _ in range(6))
            d.text((72, 940 + k * 22), s, font=MONO, fill=90 + 25 * k)
    # spectrum bars (bottom-right)
    if t > 0.6:
        for k in range(24):
            h = 6 + 46 * abs(math.sin(t * 4.3 + k * 0.7) * math.sin(t * 1.7 + k * 0.33))
            x = 1920 - 72 - (24 - k) * 12
            d.rectangle([x, 1030 - h, x + 7, 1030], fill=170)
    # progress bar (bottom center)
    pb = ease_in_out(seg(t, 0.3, 4.0))
    if t > 0.3:
        x0, x1, yb = 760, 1160, 1046
        d.rectangle([x0, yb - 1, x1, yb + 1], fill=60)
        d.rectangle([x0, yb - 2, x0 + (x1 - x0) * pb, yb + 2], fill=240)
        label = "SYSTEM ONLINE" if t > 4.1 else "INITIALIZING"
        if t > 4.1 and int(t * 6) % 2 == 0 and t < 4.6:
            label = ""
        d.text((x0, yb - 28), label, font=MONO_B, fill=240)
        pct = f"{int(pb * 100):3d}%"
        d.text((x1 - d.textlength(pct, font=MONO_B), yb - 28), pct, font=MONO_B, fill=240)
    return img


def glitch(a, t, i):
    import random
    if not (2.40 < t < 2.58 or 3.26 < t < 3.33 or 0.05 < t < 0.12):
        return a
    rnd = random.Random(i * 7)
    out = a.copy()
    for _ in range(rnd.randint(4, 9)):
        y0 = rnd.randrange(60, 1000)
        hgt = rnd.randint(4, 30)
        sh = rnd.randint(-28, 28)
        out[y0:y0 + hgt] = np.roll(a[y0:y0 + hgt], sh, axis=1)
    return out


def compose_wide(f, t, i=0):
    canvas = Image.new("L", (1920, 1080), 0)
    canvas.paste(Image.fromarray(f).resize((960, 960), Image.LANCZOS), (480, 60))
    canvas = ImageChops.lighter(canvas, wings(t, 1920, 1080, 960, 540, 0.495 * 960))
    pg = ease_out(seg(t, 0.0, 1.2))
    canvas = ImageChops.lighter(canvas, GRID.point(lambda v: int(v * pg)))
    canvas = ImageChops.lighter(canvas, hud(t, i))
    a = np.asarray(canvas).astype(np.float32) * SCAN
    flick = 1.0 if t > 0.5 else (0.7 + 0.3 * ((i * 37) % 3 == 0))
    a = glitch(np.clip(a * flick, 0, 255).astype(np.uint8), t, i)
    return Image.fromarray(a)


def main():
    os.makedirs(OUT, exist_ok=True)
    frames = []
    for i in range(N):
        frames.append(np.array(render(i / FPS)))
        if i % 30 == 0:
            print(f"frame {i}/{N}")

    Image.fromarray(frames[-1]).save(os.path.join(OUT, "dsh_boot_final.png"))

    w = imageio.get_writer(os.path.join(OUT, "dsh_boot.mp4"), fps=FPS, codec="libx264",
                           quality=9, pixelformat="yuv420p", macro_block_size=16)
    for f in frames:
        w.append_data(np.stack([f] * 3, -1))
    w.close()

    w = imageio.get_writer(os.path.join(OUT, "dsh_boot_1080p.mp4"), fps=FPS, codec="libx264",
                           quality=9, pixelformat="yuv420p", macro_block_size=8)
    wide = []
    for i, f in enumerate(frames):
        a = np.array(compose_wide(f, i / FPS, i))
        wide.append(a)
        w.append_data(np.stack([a] * 3, -1))
    w.close()
    Image.fromarray(wide[-1]).save(os.path.join(OUT, "dsh_boot_final_wide.png"))

    gif = [Image.fromarray(f).resize((960, 540), Image.LANCZOS) for f in wide[::2]]
    gif += [gif[-1]] * 15
    gif[0].save(os.path.join(OUT, "dsh_boot.gif"), save_all=True, append_images=gif[1:],
                duration=int(1000 / 15), loop=0, optimize=True)
    print("done")


if __name__ == "__main__":
    main()
