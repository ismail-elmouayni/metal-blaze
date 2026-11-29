"""Builds cleaned + recoloured character sheets from the Open Gunner sheets (CC-BY 3.0, Master484).
Writes PNGs to Assets/_Project/Art/Sprites/Characters and a slices JSON consumed by AgentScripts/SpriteSlicing.cs.
Run from the project root: python AgentScripts/PlaceholderArt/gen_characters.py"""
import json, os, colorsys
import numpy as np
from PIL import Image
from find_frames import find_boxes

SRC = 'Assets/ThirdParty/OGA_OpenGunner/'
OUT = 'Assets/_Project/Art/Sprites/Characters/'
BG = (77, 75, 118)
os.makedirs(OUT, exist_ok=True)

def recolor(arr, mode):
    """arr: HxWx4 uint8 (bg already transparent)."""
    a = arr.astype(np.float32) / 255.0
    r, g, b, al = a[..., 0], a[..., 1], a[..., 2], a[..., 3]
    mx = np.maximum(np.maximum(r, g), b); mn = np.minimum(np.minimum(r, g), b)
    d = mx - mn
    s = np.where(mx > 0, d / np.maximum(mx, 1e-6), 0)
    h = np.zeros_like(mx)
    m = d > 1e-6
    rc = (mx == r) & m; gc = (mx == g) & m & ~rc; bc = m & ~rc & ~gc
    h[rc] = (((g - b)[rc] / d[rc]) % 6) / 6
    h[gc] = (((b - r)[gc] / d[gc]) + 2) / 6
    h[bc] = (((r - g)[bc] / d[bc]) + 4) / 6
    v = mx
    if mode == 'heroine':      # blue suit -> olive, keep red accents (ponytail-red accent colour)
        sel = (h > 0.5) & (h < 0.74) & (s > 0.2)
        h = np.where(sel, 0.2, h); s = np.where(sel, np.minimum(s * 1.1 + 0.05, 1), s); v = np.where(sel, v * 0.62, v)
    elif mode == 'legion':     # green -> desaturated warm grey (enemy faction)
        sel = (h > 0.2) & (h < 0.5) & (s > 0.2)
        h = np.where(sel, 0.08, h); s = np.where(sel, s * 0.18, s); v = np.where(sel, v * 0.95, v)
    # hsv -> rgb
    i = np.floor(h * 6).astype(int) % 6; f = h * 6 - np.floor(h * 6)
    p = v * (1 - s); q = v * (1 - f * s); t = v * (1 - (1 - f) * s)
    rr = np.choose(i, [v, q, p, p, t, v]); gg = np.choose(i, [t, v, v, q, p, p]); bb = np.choose(i, [p, p, t, v, v, q])
    out = np.stack([rr, gg, bb, al], -1)
    return (np.clip(out, 0, 1) * 255 + 0.5).astype(np.uint8)

def grid(bx, by, cw, ch, names, stride=None):
    """Frames (name, inner x, y, w, h) of a row of touching cells inside a 1px frame box at outer (bx,by)."""
    stride = stride or cw + 1
    return [(n, bx + 1 + i * stride, by + 1, cw, ch) for i, n in enumerate(names) if n]

def make_sheet(src, rows, mode, outname, prefix):
    a, lab, boxes = find_boxes(SRC + src)
    a = a.copy()
    bgmask = (a[..., 0] == BG[0]) & (a[..., 1] == BG[1]) & (a[..., 2] == BG[2])
    a[bgmask, 3] = 0
    border = np.isin(lab, [b[4] for b in boxes]) & (a[..., 0] == 255) & (a[..., 1] == 255) & (a[..., 2] == 255)
    a[border] = 0
    gap = 2
    sheet_w = max(sum(f[3] + gap for f in r) for r in rows)
    sheet_h = sum(max(f[4] for f in r) + gap for r in rows)
    sheet = np.zeros((sheet_h, sheet_w, 4), np.uint8)
    slices = []; y = 0
    for r in rows:
        ch = max(f[4] for f in r)
        cells = [(n, a[sy:sy + h, sx:sx + w]) for n, sx, sy, w, h in r]
        margins = []
        for _, c in cells:
            filled = np.where(c[..., 3].max(axis=1) > 0)[0]
            margins.append(c.shape[0] - 1 - filled.max() if len(filled) else 0)
        margin = int(min(margins))
        x = 0
        for (n, c), f in zip(cells, r):
            h, w = c.shape[:2]
            sheet[y:y + h, x:x + w] = c
            slices.append(dict(name=prefix + n, x=x, y=y, w=w, h=h, px=0.5, py=round(margin / h, 4)))
            x += w + gap
        y += ch + gap
    if mode: sheet = recolor(sheet, mode)
    Image.fromarray(sheet, 'RGBA').save(OUT + outname)
    return dict(sheet=OUT + outname, ppu=32, sprites=slices)

def n3(side): return ['stand_' + side, 'crouch_' + side, 'jump_' + side]
def seq(fmt, n=8): return [fmt % i for i in range(n)]

sheets = []

# ---- Heroine: hero sheet, blue suit -> olive, red accents kept (distinct from the Legion grey grunts)
H = [grid(23, 142, 50, 50, n3('r')), grid(23, 199, 50, 50, n3('l')),
     grid(201, 142, 50, 50, ['hurt_r']), grid(201, 199, 50, 50, ['hurt_l']),
     grid(23, 314, 50, 50, seq('run_r_%d')), grid(23, 374, 50, 50, seq('run_l_%d')),
     grid(24, 675, 50, 57, seq('aimstand_a_%d', 6), stride=56), grid(24, 738, 50, 57, seq('aimstand_b_%d', 6), stride=56)]
for blk, bxx in (('a', 24), ('b', 453)):
    for r, byy in enumerate((855, 924, 993, 1062)):
        H.append(grid(bxx, byy, 50, 57, seq('runaim_%s%d_%%d' % (blk, r)), stride=51))
sheets.append(make_sheet('OpenGunnerHeroVer2.png', H, 'heroine', 'Heroine.png', 'heroine_'))

# ---- Legion grunt: enemy soldier, green -> warm grey
E = [grid(23, 128, 50, 50, n3('r')), grid(23, 185, 50, 50, n3('l')),
     grid(201, 128, 50, 50, ['hurt_r']), grid(201, 185, 50, 50, ['hurt_l']),
     grid(23, 285, 50, 50, seq('run_r_%d')), grid(23, 345, 50, 50, seq('run_l_%d'))]
sheets.append(make_sheet('OpenGunnerEnemySoldier_0.png', E, 'legion', 'Grunt_Legion.png', 'grunt_'))

# ---- Mechs (cells 140x109): green -> Legion grey ; blue -> heroine olive
def mech_rows(y0):
    return [grid(135, y0, 140, 109, ['stand_l', 'stand_r']),
            grid(135, y0 + 112, 140, 109, ['shoot_l0', 'shoot_l1', 'shoot_r0', 'shoot_r1']),
            grid(135, y0 + 224, 140, 109, ['jump_l', 'jump_r'])]
sheets.append(make_sheet('OpenGunnerMechs.png', mech_rows(154), 'legion', 'Mech_Legion.png', 'mechlegion_'))
sheets.append(make_sheet('OpenGunnerMechs.png', mech_rows(583), 'heroine', 'Mech_Heroine.png', 'mechhero_'))

json.dump({'sheets': sheets}, open('AgentScripts/PlaceholderArt/slices_characters.json', 'w'), indent=1)
print([(s['sheet'], len(s['sprites'])) for s in sheets])
