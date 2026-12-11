"""Stage 3 (python half): artifact removal, registration, master-palette mapping, drift measurement.
Writes _work3/mapped/<anim>_<i>.png (RGBA 160x180) + _work3/metrics.json. The pixel.js half (stage3.js) does cleanup/hair/GIFs."""
import os, sys, json
sys.path.insert(0, os.path.dirname(__file__))
import numpy as np
from PIL import Image
from scipy import ndimage as ndi
import cache_raw, materials as M
from process import hsv

HERE = os.path.dirname(__file__)
WORK = os.path.join(HERE, "_work3"); os.makedirs(os.path.join(WORK, "mapped"), exist_ok=True)
KEYS = dict(idle=6, walk=2, run=2, fire=1, jump=1, crouch=1, hit=1, grenade=1, pose=0, knife=1, aimup=1, aimdiag=2, aimfwd=0)

def top_of(a): return int(np.nonzero((a[..., 3] > 0).any(1))[0].min())

def remove_artifacts(a):
    """white cloth blobs / ghost limbs / lone specks."""
    a = a.copy(); al = a[..., 3] > 0; top = top_of(a)
    h, s, v = hsv(a[..., :3])
    white = al & (v > 0.80) & (s < 0.16)
    white[:top + 28] = False           # keep eye / collar highlights in the head
    white = ndi.binary_dilation(white, iterations=1) & al & (v > 0.6) & (s < 0.25)
    new = al & ~white
    # enclosed holes get the nearest surviving colour, open edges stay transparent
    holes = ndi.binary_fill_holes(new) & ~new
    idx = ndi.distance_transform_edt(~new, return_indices=True)[1]
    ys, xs = np.nonzero(holes)
    for y, x in zip(ys, xs):
        a[y, x, :3] = a[idx[0][y, x], idx[1][y, x], :3]
    new |= holes
    lab, n = ndi.label(new, structure=np.ones((3, 3)))
    if n > 1:
        sizes = ndi.sum(new, lab, range(1, n + 1)); big = int(np.argmax(sizes)) + 1
        for i, sz in enumerate(sizes, 1):
            if i != big and sz < 40: new[lab == i] = False
    a[..., 3] = np.where(new, 255, 0)
    return a, int(white.sum())

def shift(a, dx, dy=0):
    out = np.zeros_like(a)
    H, W = a.shape[:2]
    xs, xe = max(dx, 0), W + min(dx, 0); ys, ye = max(dy, 0), H + min(dy, 0)
    out[ys:ye, xs:xe] = a[ys - dy:ye - dy, xs - dx:xe - dx]
    return out

def best_dx(a, key, rng=8):
    ta, tk = top_of(a), top_of(key)
    def band(x, t): m = x[..., 3] > 0; r = np.zeros_like(m); r[t + 26:t + 80] = m[t + 26:t + 80]; return r
    ma, mk = band(a, ta), band(key, tk)
    best = None
    for dx in range(-rng, rng + 1):
        sc = (np.roll(ma, dx, 1) & mk).sum() / max(1, (np.roll(ma, dx, 1) | mk).sum())
        if best is None or sc > best[0]: best = (sc, dx)
    return best[1]

def fix_accent(q):
    """orange accent pixels (shoulder patch) must not appear on boots/legs: refill from neighbours."""
    q = q.copy(); al = q[..., 3] > 0
    h, s, v = hsv(q[..., :3])
    bad = al & (h > 15) & (h < 48) & (s > 0.55) & (v > 0.5)
    bad[:top_of(q) + 80] = False
    if not bad.any(): return q
    idx = ndi.distance_transform_edt(bad | ~al, return_indices=True)[1]
    ys, xs = np.nonzero(bad)
    for y, x in zip(ys, xs): q[y, x, :3] = q[idx[0][y, x], idx[1][y, x], :3]
    return q

def main():
    d = cache_raw.get()
    metrics = {"reg": {}, "artifacts": {}}
    frames = {}
    for k, lst in d.items():
        arts = []; out = []
        for f in lst:
            a, nwhite = remove_artifacts(f["cell"]); arts.append(nwhite); out.append(a)
        key = out[min(KEYS.get(k, 0), len(out) - 1)]
        dxs = []
        for i, a in enumerate(out):
            dx = best_dx(a, key) if len(out) > 1 and k not in ("jump",) else 0
            dxs.append(dx); out[i] = shift(a, dx)
        frames[k] = out; metrics["reg"][k] = dxs; metrics["artifacts"][k] = arts
    keyframes = [frames["idle"][6], frames["idle"][5], frames["walk"][2], frames["fire"][1], frames["aimfwd"][0], frames["run"][2]]
    ms = M.Master(keyframes)
    metrics["materials"] = ms.names
    metrics["palette_colors"] = int(sum(len(r) for r in ms.ramps) + len(ms.hair_ramp) + len(ms.face_ramp))
    drift = {}; flick = {}
    kstats = {}
    for k, lst in frames.items():
        ki = min(KEYS.get(k, 0), len(lst) - 1)
        before, after = [], []
        stats_b = [ms.stats(a, ms.label(a)) for a in lst]
        mapped = []; stats_a = []
        for a in lst:
            q, lab = ms.apply(a); q = fix_accent(q); mapped.append(q); stats_a.append(ms.stats(q, lab))
        def maxdrift(st):
            # drift of each frame's per-material mean colour from the reference key frame's (same animation)
            worst = []
            for i, s in enumerate(st):
                dd = [np.linalg.norm(s[j][0] - st[ki][j][0]) for j in s if j in st[ki] and s[j][1] >= 40 and st[ki][j][1] >= 40]
                worst.append(max(dd) if dd else 0.0)
            return worst
        drift[k] = dict(before=[round(float(x), 1) for x in maxdrift(stats_b)], after=[round(float(x), 1) for x in maxdrift(stats_a)])
        def flicker(fr):
            r = []
            for i in range(len(fr)):
                a, b = fr[i], fr[(i + 1) % len(fr)]
                both = (a[..., 3] > 0) & (b[..., 3] > 0)
                r.append(float(np.abs(a[..., :3].astype(float) - b[..., :3].astype(float))[both].mean()))
            return round(float(np.mean(r)), 2)
        flick[k] = dict(before=flicker(lst), after=flicker(mapped))
        for i, q in enumerate(mapped):
            Image.fromarray(q).save(os.path.join(WORK, "mapped", f"{k}_{i}.png"))
        for i, a in enumerate(lst):
            Image.fromarray(a).save(os.path.join(WORK, "mapped", f"raw_{k}_{i}.png"))
        # flash layers untouched
        for i, f in enumerate(d[k]):
            if f["flash"][..., 3].any(): Image.fromarray(f["flash"]).save(os.path.join(WORK, "mapped", f"flash_{k}_{i}.png"))
    metrics["drift"] = drift; metrics["flicker"] = flick
    pal = [(n, [list(map(int, c)) for c in r]) for n, r in ms.palette()]
    metrics["palette"] = pal
    json.dump(metrics, open(os.path.join(WORK, "metrics.json"), "w"), indent=1)
    for k in ("idle", "walk", "run", "fire", "aimfwd"):
        print(k, "maxdrift before", max(drift[k]["before"]), "after", max(drift[k]["after"]), "| flicker", flick[k])
    print("colors", metrics["palette_colors"], metrics["materials"])
main()
