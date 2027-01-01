"""Regenerate the seal, type strips and timing data for Nebula Live."""
from pathlib import Path
import json
from PIL import Image, ImageFilter
import wallpaper as w


def main():
    root = Path(__file__).resolve().parents[1] / 'live' / 'nebula-live'
    w.ghost.save(root / 'seal.png', optimize=True)
    strip = Image.new('L', (w.TOTAL_W + 124, 146))
    for x, glyph in zip(w.xs, w.GLS):
        strip.paste(glyph, (40 + x, 40))

    for name, mask in [('type', strip), ('halo', strip.filter(ImageFilter.GaussianBlur(9)))]:
        img = Image.new('RGBA', mask.size, 'white')
        img.putalpha(mask)
        img.save(root / f'{name}.png', optimize=True)

    timing = dict(text=w.TEXT, sub=w.SUB, times=[round(v, 5) for v in w.times],
                  typed=w.T_TYPED, sub0=w.T_SUB0, erase=w.T_DEL0, step=w.T_DEL_STEP,
                  loop=w.LOOP, x=w.xs, width=w.TOTAL_W, log=w.BA.BOOT_LINES)
    (root / 'timing.json').write_text(json.dumps(timing, indent=2), encoding='utf-8', newline='\r\n')


if __name__ == '__main__':
    main()
