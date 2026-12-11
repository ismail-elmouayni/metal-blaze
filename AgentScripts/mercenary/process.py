"""Stage 1b/c: clean mercenary frames (defringe, hair recolor, flash split, palette, anchor) + previews."""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage as ndi
import segment as S

CW, CH = 160, 180
FOOT = 174          # foot baseline row in the 160x180 cell (pivot 6/180 as before)
NCOL = 64
HAIR_T = (11.0, 0.59, 0.40)   # target mean hue / sat / val of the "red" hair palette

def hsv(a):
    a = a.astype(float) / 255; mx = a.max(-1); mn = a.min(-1); d = mx - mn + 1e-9
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    h = np.where(mx == r, ((g - b) / d) % 6, np.where(mx == g, (b - r) / d + 2, (r - g) / d + 4)) * 60
    return h, d / (mx + 1e-9), mx

def from_hsv(h, s, v):
    h = (h % 360) / 60; c = v * s; x = c * (1 - np.abs(h % 2 - 1)); m = v - c
    z = np.zeros_like(h); i = h.astype(int) % 6
    r = np.choose(i, [c, x, z, z, x, c]); g = np.choose(i, [x, c, c, x, z, z]); b = np.choose(i, [z, z, x, c, c, x])
    return (np.stack([r + m, g + m, b + m], -1) * 255).clip(0, 255).astype(np.uint8)

def defringe(a):
    al = a[..., 3] > 0
    for _ in range(2):
        er = ndi.binary_erosion(al, iterations=1)
        ring = al & ~er
        h, s, v = hsv(a[..., :3])
        light = ring & (v > 0.42) & (s < 0.35)       # grey bg-blend pixels on the outer ring
        # also drop ring pixels much lighter than their inner neighbours
        al = al & ~light
    return al

def hair_region(a, al):
    h, s, v = hsv(a[..., :3])
    hair = al & (s > 0.18) & (v > 0.05) & (v < 0.75) & ((h < 50) | (h > 340))
    rows = np.nonzero(hair.sum(1) >= 3)[0]
    t = rows.min() if len(rows) else 0
    reg = hair.copy(); reg[t + 30:] = False
    return reg, h, s, v

def recolor_hair(a, al):
    reg, h, s, v = hair_region(a, al)
    if reg.sum() < 20: return a, False
    hh = np.where(h > 340, h - 360, h)
    mh, ms, mv = hh[reg].mean(), s[reg].mean(), v[reg].mean()
    if mh < 14.5: return a, False
    out = a.copy()
    nh = hh[reg] + (HAIR_T[0] - mh)
    ns = np.clip(s[reg] * HAIR_T[1] / ms, 0, 1)
    nv = np.clip(v[reg] * HAIR_T[2] / mv, 0, 1)
    out[..., :3][reg] = from_hsv(nh, ns, nv)
    return out, True

def split_flash(a, al):
    h, s, v = hsv(a[..., :3])
    fl = al & (v > 0.85) & (s > 0.25) & (h > 15) & (h < 65) & (a[..., 0] > 225)
    fl = ndi.binary_dilation(fl, iterations=1) & al & (v > 0.6) & (s > 0.15)
    lab, n = ndi.label(fl, structure=np.ones((3, 3)))
    keep = np.zeros_like(fl)
    for i in range(1, n + 1):
        if (lab == i).sum() > 25: keep |= lab == i
    return keep

def tidy(mask):
    # remove 1px specks and fill 1px holes
    lab, n = ndi.label(mask, structure=np.ones((3, 3)))
    sizes = ndi.sum(mask, lab, range(1, n + 1))
    for i, sz in enumerate(sizes, 1):
        if sz < 6: mask[lab == i] = False
    holes = ndi.binary_fill_holes(mask) & ~mask
    lab, n = ndi.label(holes)
    for i in range(1, n + 1):
        if (lab == i).sum() <= 2: mask[lab == i] = True
    return mask

def build(raw=False):
    seg = S.segment()
    frames = {}   # name -> list of dict(rgb, mask, flash, anchorx, bottom)
    ground = {"run": None, "jump": None}
    for k, v in seg.items():
        if k in ground: ground[k] = max(im.bottom_abs for im in v)
    for k, v in seg.items():
        lst = []
        for im in v:
            a = np.array(im)
            al = defringe(a)
            flash = np.zeros_like(al)
            if k == "fire": flash = split_flash(a, al)
            a, rec = recolor_hair(a, al)
            body = al & ~flash
            body = tidy(body)
            lst.append(dict(rgb=a[..., :3].copy(), mask=body, flash=flash, rec=rec,
                            bottom=im.bottom_abs, h=im.height, w=im.width))
        frames[k] = lst
    # global palette from all body pixels: k-means in a chroma-boosted space so olive/skin/red survive
    px = np.concatenate([f["rgb"][f["mask"]] for l in frames.values() for f in l]).astype(float)
    def boost(c):
        g = c.mean(-1, keepdims=True); return g + 2.2 * (c - g)
    X = boost(px); rng = np.random.default_rng(3)
    sub = X[rng.choice(len(X), min(len(X), 60000), replace=False)]
    cent = sub[rng.choice(len(sub), NCOL, replace=False)]
    for _ in range(25):
        idx = ((sub[:, None, :] - cent[None]) ** 2).sum(-1).argmin(1)
        for j in range(NCOL):
            sel = sub[idx == j]
            if len(sel): cent[j] = sel.mean(0)
    # recover true colours: mean of original pixels assigned to each centre
    idx = ((X[::3, None, :] - cent[None]) ** 2).sum(-1).argmin(1)
    palette = np.array([px[::3][idx == j].mean(0) if (idx == j).any() else cent[j] for j in range(NCOL)]).round().astype(np.uint8)
    pb = boost(palette.astype(float))
    def quant(rgb):
        if raw: return rgb
        flat = boost(rgb.reshape(-1, 3).astype(float))
        i = ((flat[:, None, :] - pb[None]) ** 2).sum(-1).argmin(1)
        return palette[i].reshape(rgb.shape)
    cells = {}
    for k, l in frames.items():
        out = []
        for f in l:
            q = quant(f["rgb"])
            m = f["mask"]; ys, xs = np.nonzero(m)
            y0, y1 = ys.min(), ys.max() + 1
            hh = y1 - y0
            # anchor x: centre of hip rows
            r0, r1 = y0 + int(hh * 0.45), y0 + int(hh * 0.65)
            hip = m[r0:r1]
            hx = np.nonzero(hip.any(0))[0]
            ax = (hx.min() + hx.max()) // 2
            gb = ground.get(k) if ground.get(k) else None
            drop = (gb - f["bottom"]) if gb else 0     # airborne frames lift off the shared baseline
            cell = np.zeros((CH, CW, 4), np.uint8)
            top = FOOT - hh - drop; left = CW // 2 - ax
            ysl = slice(max(top, 0), min(top + hh, CH))
            for yy in range(hh):
                ty = top + yy
                if not 0 <= ty < CH: continue
                for xx in range(m.shape[1]):
                    tx = left + xx
                    if 0 <= tx < CW and m[y0 + yy, xx]:
                        cell[ty, tx, :3] = q[y0 + yy, xx]; cell[ty, tx, 3] = 255
            flash = np.zeros((CH, CW, 4), np.uint8)
            if f["flash"].any():
                fm = f["flash"]
                for yy in range(fm.shape[0]):
                    ty = top + yy - y0
                    for xx in range(fm.shape[1]):
                        tx = left + xx
                        if fm[yy, xx] and 0 <= ty < CH and 0 <= tx < CW:
                            flash[ty, tx, :3] = f["rgb"][yy, xx]; flash[ty, tx, 3] = 255
            out.append(dict(cell=Image.fromarray(cell, "RGBA"), flash=Image.fromarray(flash, "RGBA"), rec=f["rec"]))
        cells[k] = out
    return cells, palette

def checker(w, h, s=8):
    a = np.zeros((h, w, 3), np.uint8)
    yy, xx = np.mgrid[0:h, 0:w]
    a[:] = np.where(((yy // s + xx // s) % 2)[..., None] == 0, (62, 66, 74), (78, 82, 90))
    return Image.fromarray(a)

def tile(cellimg, flash, scale, crop=None):
    im = cellimg.copy()
    if flash is not None: im.alpha_composite(flash)
    if crop: im = im.crop(crop)
    im = im.resize((im.width * scale, im.height * scale), Image.NEAREST)
    bg = checker(im.width, im.height).convert("RGBA"); bg.alpha_composite(im)
    return bg.convert("RGB")

OUT = os.environ.get("OUTDIR", ".")
if __name__ == "__main__":
    cells, palette = build()
    ORIG = S.segment()
    SHOW = {'idle': 3, 'run': 3, 'crouch': 2, 'aimdiag': 1, 'fire': 1, 'hit': 0}
    CROP = (10, 36, 150, 178)    # 140 x 142 view window
    scale = 2
    tw, th = (CROP[2] - CROP[0]) * scale, (CROP[3] - CROP[1]) * scale
    cols = 7
    names = list(cells)
    rows = []
    sheet_h = sum(1 for _ in names) * (th + 14)
    sheet = Image.new("RGB", (cols * tw + 340, sheet_h), (30, 30, 34))
    d = ImageDraw.Draw(sheet)
    y = 0
    for k in names:
        d.text((4, y + 2), k, fill=(255, 255, 0))
        for i, c in enumerate(cells[k]):
            t = tile(c["cell"], c["flash"] if k == "fire" else None, scale, CROP)
            sheet.paste(t, (i * tw, y + 14))
            d.text((i * tw + 4, y + 16), f"{k}{i}{'*' if c['rec'] else ''}", fill=(255, 255, 255))
        if k in SHOW:
            o = ORIG[k][SHOW[k]]; bg = checker(o.width * 2, o.height * 2).convert("RGBA")
            oo = o.resize((o.width * 2, o.height * 2), Image.NEAREST); bg.alpha_composite(oo)
            sheet.paste(bg.convert("RGB"), (cols * tw + 20, y + 14 + th - o.height * 2 - 4))
            d.text((cols * tw + 20, y + 16), f"ORIGINAL {k}{SHOW[k]}", fill=(0, 255, 255))
        y += th + 14
    sheet.save(os.path.join(OUT, "stage1_frames.png"))
    print("saved", sheet.size, "palette", len(palette))
