# DSH desktop wallpaper (looping video + static PNG), black & white.
# Typewriter effect for the motto using the custom stencil glyphs.
import math, os, random
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont, ImageChops
import imageio.v2 as imageio
import glyphs as GL
import dsh_boot_anim as BA

OUT = os.path.dirname(os.path.abspath(BA.OUT + os.sep))
OUT = BA.OUT
WW, HH = 1920, 1080
FPS = 30
LOOP = 12.0
N = int(FPS * LOOP)

TEXT = "UT AB IGNORANTIA LIBERER"
SUB = "// THAT I MAY BE FREED FROM IGNORANCE"
CAP = 66
TRACK = 15
CX, CY = WW // 2, 520

MONO = ImageFont.truetype(r"C:\Windows\Fonts\consola.ttf", 17)
MONO_L = ImageFont.truetype(r"C:\Windows\Fonts\consola.ttf", 22)


def clamp(x, a=0.0, b=1.0):
    return max(a, min(b, x))


def seg(t, t0, t1):
    return clamp((t - t0) / (t1 - t0))


# ---- glyph layout ----
GLS = [GL.glyph(c, CAP) for c in TEXT]
xs = []
x = 0
for g in GLS:
    xs.append(x)
    x += g.width + TRACK
TOTAL_W = x - TRACK
X0 = CX - TOTAL_W // 2
Y0 = CY - CAP // 2
CUR_W = int(CAP * 0.42)

# typing schedule with human-ish jitter
rnd = random.Random(7)
T_TYPE0 = 0.9
times = []
tt = T_TYPE0
for c in TEXT:
    times.append(tt)
    tt += 0.075 if c == " " else rnd.uniform(0.09, 0.17)
T_TYPED = tt
T_SUB0 = T_TYPED + 0.35
sub_times = [T_SUB0 + k * 0.028 for k in range(len(SUB))]
T_DEL0 = 9.6
T_DEL_STEP = 0.035

# ---- static background ----
_ba = BA.TXT_BIG
BA.TXT_BIG = Image.new("L", _ba.size, 0)
ghost = Image.fromarray(np.array(BA.render(4.95))).resize((1180, 1180), Image.LANCZOS)
BA.TXT_BIG = _ba
ghost = ghost.point(lambda v: int(v * 0.13))
BG = Image.new("L", (WW, HH), 0)
BG.paste(ghost, (CX - 590, 540 - 590))
_grid = Image.new("L", (WW, HH), 0)
gd = ImageDraw.Draw(_grid)
for gx in range(0, WW, 40):
    for gy in range(0, HH, 40):
        gd.point((gx, gy), fill=55)
        if gx % 200 == 0 and gy % 200 == 0:
            gd.line([gx - 4, gy, gx + 4, gy], fill=70)
            gd.line([gx, gy - 4, gx, gy + 4], fill=70)
BG = ImageChops.lighter(BG, _grid)
d = ImageDraw.Draw(BG)
m = 36
for (x_, y_, sx, sy) in ((m, m, 1, 1), (WW - m, m, -1, 1), (m, HH - m, 1, -1), (WW - m, HH - m, -1, -1)):
    d.line([x_, y_, x_ + sx * 70, y_], fill=200, width=2)
    d.line([x_, y_, x_, y_ + sy * 70], fill=200, width=2)
    d.rectangle([x_ + sx * 8 - 2, y_ + sy * 8 - 2, x_ + sx * 8 + 2, y_ + sy * 8 + 2], fill=200)
d.text((72, 64), "DSH // SPACETREK COLLECTIVE", font=MONO, fill=150)
d.text((72, 88), "TERMINAL 09 .... ONLINE", font=MONO, fill=110)
s = "NOS MUNDUM CREAVIMUS"
d.text((WW - 72 - d.textlength(s, font=MONO), HH - 64 - 17), s, font=MONO, fill=130)
# thin frame lines around text
for yy in (CY - 86, CY + 118):
    d.line([CX - 700, yy, CX + 700, yy], fill=70)
    for xx in (CX - 700, CX + 700):
        d.rectangle([xx - 2, yy - 2, xx + 2, yy + 2], fill=160)
SCAN = np.ones((HH, WW), dtype=np.float32)
SCAN[::3, :] = 0.84


def frame(t, i):
    img = BG.copy()
    dd = ImageDraw.Draw(img)

    # slow rotating tick ring around ghost badge (seamless: 30 deg per loop)
    rot = 30 * t / LOOP
    R0, R1 = 612, 624
    for k in range(120):
        a = math.radians(rot + k * 3 - 90)
        ro = R1 + 8 if k % 10 == 0 else R1
        g = 80 if k % 10 == 0 else 40
        dd.line([CX + R0 * math.cos(a), 540 + R0 * math.sin(a), CX + ro * math.cos(a), 540 + ro * math.sin(a)], fill=g)
    # clock-ish telemetry (top-right)
    secs = t
    lines = [f"UPTIME {int(secs // 60):02d}:{int(secs % 60):02d}.{int(secs * 10 % 10)}",
             f"FREQ {432 + 4 * math.sin(2 * math.pi * t / LOOP):07.3f} MHz"]
    for k, s_ in enumerate(lines):
        dd.text((WW - 72 - dd.textlength(s_, font=MONO), 64 + k * 24), s_, font=MONO, fill=130)

    # how many chars visible
    if t < T_DEL0:
        n = sum(1 for tm in times if t >= tm)
    else:
        n = max(0, len(TEXT) - int((t - T_DEL0) / T_DEL_STEP))
    txt = Image.new("L", (WW, HH), 0)
    glow_src = Image.new("L", (WW, HH), 0)
    for k in range(n):
        g = GLS[k]
        txt.paste(g, (X0 + xs[k], Y0))
        age = t - times[k] if t < T_DEL0 else 9
        if age < 0.35:
            fl = int(255 * (1 - age / 0.35))
            glow_src.paste(g.point(lambda v, fl=fl: v * fl // 255), (X0 + xs[k], Y0))
    # cursor
    if n < len(TEXT):
        cx_ = X0 + xs[n] if n > 0 or t < T_DEL0 else X0
        cx_ = X0 + (xs[n] if n < len(xs) else TOTAL_W)
    else:
        cx_ = X0 + TOTAL_W + TRACK
    typing = (T_TYPE0 <= t < T_TYPED) or (T_DEL0 <= t < T_DEL0 + len(TEXT) * T_DEL_STEP)
    on = typing or (int(t * 2.2) % 2 == 0)
    if on:
        ImageDraw.Draw(txt).rectangle([cx_, Y0, cx_ + CUR_W, Y0 + CAP], fill=235)

    img = ImageChops.lighter(img, txt.filter(ImageFilter.GaussianBlur(9)).point(lambda v: int(v * 0.55)))
    img = ImageChops.add(img, glow_src.filter(ImageFilter.GaussianBlur(14)))
    img = ImageChops.lighter(img, txt)

    # subtitle typed in mono
    if t < T_DEL0:
        ns = sum(1 for tm in sub_times if t >= tm)
    else:
        ns = max(0, len(SUB) - int((t - T_DEL0) / 0.012))
    if ns:
        s_ = SUB[:ns]
        w_ = ImageDraw.Draw(img).textlength(SUB, font=MONO_L)
        ImageDraw.Draw(img).text((CX - w_ / 2, CY + 62), s_, font=MONO_L, fill=170)

    a = np.asarray(img).astype(np.float32) * SCAN
    # rare glitch right when typing completes
    a = np.clip(a, 0, 255).astype(np.uint8)
    if abs(t - T_TYPED) < 0.07 or abs(t - T_DEL0) < 0.05:
        r2 = random.Random(i)
        for _ in range(6):
            y0 = r2.randrange(CY - 80, CY + 100)
            h = r2.randint(3, 14)
            a[y0:y0 + h] = np.roll(a[y0:y0 + h], r2.randint(-24, 24), axis=1)
    return a


def main():
    os.makedirs(OUT, exist_ok=True)
    w = imageio.get_writer(os.path.join(OUT, "dsh_wallpaper_loop.mp4"), fps=FPS, codec="libx264",
                           quality=9, pixelformat="yuv420p", macro_block_size=8)
    for i in range(N):
        a = frame(i / FPS, i)
        w.append_data(np.stack([a] * 3, -1))
        if i % 60 == 0:
            print(f"frame {i}/{N}")
    w.close()
    Image.fromarray(frame(8.0, 240)).save(os.path.join(OUT, "dsh_wallpaper.png"))
    print("done")


if __name__ == "__main__":
    main()

