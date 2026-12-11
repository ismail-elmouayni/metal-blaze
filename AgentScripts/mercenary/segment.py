"""Stage 1a: segment the red-haired mercenary reference sheet into per-frame RGBA crops.
Pure numpy/scipy/PIL. Outputs a dict {anim: [RGBA PIL images]} via segment()."""
from pathlib import Path
import numpy as np
from PIL import Image
from scipy import ndimage as ndi

ROOT = Path(__file__).resolve().parents[2]
SRC = ROOT / "Assets/_Project/Art/Sprites/Characters/Red-Haired Mercenary Sprite Sheet.png"

# (name, x0, x1, y0, y1, expected frames)
BANDS = [
    ("idle", 140, 1100, 0, 158, 7), ("walk", 140, 1100, 158, 306, 6),
    ("run", 120, 1100, 306, 440, 6), ("fire", 120, 1100, 440, 572, 6),
    ("jump", 140, 1100, 572, 692, 6), ("crouch", 140, 1100, 692, 800, 4),
    ("hit", 140, 1100, 799, 905, 5), ("grenade", 140, 1100, 905, 1024, 7),
    ("pose", 1200, 1536, 270, 425, 2), ("knife", 1198, 1536, 432, 562, 3),
    ("aimup", 1200, 1536, 580, 716, 4), ("aimdiag", 1200, 1536, 724, 862, 4),
    ("aimfwd", 1200, 1536, 868, 1024, 4),
]

def bgmask(rgb):
    bg = np.array([208, 208, 208], float)
    d = np.abs(rgb.astype(float) - bg).max(axis=2)
    cand = d < 26
    lab, n = ndi.label(cand)
    border = set(np.unique(np.concatenate([lab[0], lab[-1], lab[:, 0], lab[:, -1]])))
    border.discard(0)
    return np.isin(lab, list(border))

def segment():
    rgb = np.array(Image.open(SRC).convert("RGB"))
    bg = bgmask(rgb)
    fg = ~bg
    out = {}
    for name, x0, x1, y0, y1, expect in BANDS:
        sub = fg[y0:y1, x0:x1].copy()
        # drop label boxes: dark neutral grey components
        lab, n = ndi.label(sub, structure=np.ones((3, 3)))
        for i in range(1, n + 1):
            m = lab == i
            ys, xs = np.nonzero(m)
            col = rgb[y0:y1, x0:x1][m].mean(axis=0)
            if ys.size > 400 and abs(col[0] - col[2]) < 8 and col.mean() < 90 and (xs.max() - xs.min()) > 60 and (ys.max() - ys.min()) < 60 and name not in ():
                sub[m] = False
        lab, n = ndi.label(sub, structure=np.ones((3, 3)))
        # drop small strays touching the band's top/bottom/left/right edge (neighbouring rows, label remnants)
        H, Wd = sub.shape
        for i, sl in enumerate(ndi.find_objects(lab), 1):
            if sl is None: continue
            area = (lab[sl] == i).sum()
            touches = sl[0].start == 0 or sl[0].stop == H or sl[1].start == 0 or sl[1].stop == Wd
            if touches and area < 1500:
                sub[lab == i] = False
        lab, n = ndi.label(sub, structure=np.ones((3, 3)))
        objs = ndi.find_objects(lab)
        comps = []
        for i, sl in enumerate(objs, 1):
            area = (lab[sl] == i).sum()
            if area < 25: continue
            comps.append([sl[1].start, sl[1].stop, i, area])
        comps.sort()
        groups = []
        for c in comps:
            if groups and c[0] <= groups[-1]["x1"] + 3:
                groups[-1]["x1"] = max(groups[-1]["x1"], c[1]); groups[-1]["ids"].append(c[2])
            else:
                groups.append({"x0": c[0], "x1": c[1], "ids": [c[2]]})
        groups = [g for g in groups if np.isin(lab, g['ids']).sum() >= 800]
        while len(groups) < expect:
            g = max(groups, key=lambda g: g["x1"] - g["x0"])
            m = np.isin(lab, g["ids"])
            occ = m.sum(axis=0)
            lo, hi = g["x0"] + (g["x1"] - g["x0"]) // 4, g["x0"] + 3 * (g["x1"] - g["x0"]) // 4
            cut = lo + int(np.argmin(occ[lo:hi]))
            ids = [i for i in np.unique(lab[:, :cut][m[:, :cut]]) if i]
            ids2 = [i for i in np.unique(lab[:, cut:][m[:, cut:]]) if i and i not in ids]
            # split pixel-wise: relabel by cut column
            lab2 = lab.copy(); newid = lab.max() + 1
            sel = m.copy(); sel[:, :cut] = False
            lab2[sel] = newid; lab = lab2
            g0 = {"x0": g["x0"], "x1": cut, "ids": [i for i in np.unique(lab[m & ~sel]) if i]}
            g1 = {"x0": cut, "x1": g["x1"], "ids": [newid]}
            groups.remove(g); groups += [g0, g1]; groups.sort(key=lambda g: g["x0"])
        frames = []
        for g in groups:
            m = np.isin(lab, g["ids"])
            ys, xs = np.nonzero(m)
            if m.sum() < 800: continue
            y_a, y_b, x_a, x_b = ys.min(), ys.max() + 1, xs.min(), xs.max() + 1
            # keep a little margin so the soft edge survives; mask = component dilated by 2 minus bg
            md = ndi.binary_dilation(m, iterations=2) & fg[y0:y1, x0:x1]
            patch = rgb[y0:y1, x0:x1][y_a:y_b, x_a:x_b]
            a = (md[y_a:y_b, x_a:x_b] * 255).astype(np.uint8)
            im = Image.fromarray(np.dstack([patch, a]), "RGBA")
            im.bottom_abs = y0 + int(y_b); im.left_abs = x0 + int(x_a)
            frames.append(im)
        if len(frames) != expect:
            print(f"WARN {name}: found {len(frames)} expected {expect}")
        out[name] = frames
    return out

if __name__ == "__main__":
    f = segment()
    for k, v in f.items(): print(k, [im.size for im in v])
