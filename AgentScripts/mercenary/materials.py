"""Material clustering + master palette. Materials = k-means clusters (chroma-weighted) on clean key frames;
every frame is labelled by nearest cluster centre, mode-filtered, luma-matched to the key frame and mapped to the material ramp."""
import numpy as np
from scipy import ndimage as ndi
from process import hsv

K = 11
LUMA = np.array([.299, .587, .114])

def feats(rgb):
    h, s, v = hsv(rgb)
    r = np.deg2rad(h)
    lum = rgb.astype(float) @ LUMA / 255
    return np.stack([s * np.cos(r) * 2.2 * (v > 0.1), s * np.sin(r) * 2.2 * (v > 0.1), lum * 1.1], -1)

def kmeans(X, k, seed=1, iters=40):
    rng = np.random.default_rng(seed)
    c = [X[rng.integers(len(X))]]
    for _ in range(k - 1):
        d2 = np.min(((X[:, None, :] - np.array(c)[None]) ** 2).sum(-1), axis=1)
        c.append(X[rng.choice(len(X), p=d2 / d2.sum())])
    c = np.array(c)
    for _ in range(iters):
        idx = ((X[:, None, :] - c[None]) ** 2).sum(-1).argmin(1)
        for j in range(k):
            if (idx == j).any(): c[j] = X[idx == j].mean(0)
    return c

def hair_mask(a, headh=31):
    al = a[..., 3] > 0; top = int(np.nonzero(al.any(1))[0].min())
    h, s, v = hsv(a[..., :3])
    m = al & (s > 0.5) & (v > 0.14) & (v < 0.72) & ((h < 24) | (h > 335))
    m[top + headh:] = False
    # keep only the hair blob(s) attached to the top of the head (not shoulder / jacket pixels that fall in the band)
    lab, n = ndi.label(ndi.binary_closing(m, iterations=1), structure=np.ones((3, 3)))
    if n:
        keep = np.unique(lab[top:top + 6][m[top:top + 6]])
        keep = keep[keep > 0]
        m &= np.isin(lab, keep)
    return m

def face_mask(a, hair, headh=31):
    al = a[..., 3] > 0
    if hair.sum() < 20: return np.zeros_like(al)
    ys, xs = np.nonzero(hair); top = ys.min()
    h, sat, v = hsv(a[..., :3])
    m = al & ~hair & (sat > 0.12) & (v > 0.22) & ((h < 45) | (h > 335))
    box = np.zeros_like(al); box[top:top + headh + 2, max(0, xs.min() - 4):xs.max() + 8] = True
    return m & box

class Master:
    def __init__(self, key_frames, ramp_n=None):
        hp = np.concatenate([a[..., :3][hair_mask(a)] for a in key_frames]).astype(float)
        hl = hp @ LUMA; nq = 7
        c = np.quantile(hl, (np.arange(nq) + .5) / nq)
        for _ in range(25):
            idx = np.abs(hl[:, None] - c[None]).argmin(1)
            for t in range(nq):
                if (idx == t).any(): c[t] = hl[idx == t].mean()
        c = np.sort(c); idx = np.abs(hl[:, None] - c[None]).argmin(1)
        self.hair_ramp = np.array([hp[idx == t].mean(0) for t in range(nq)]).round().astype(np.uint8)
        self.hair_lum = np.sort(hl)
        fp = np.concatenate([a[..., :3][face_mask(a, hair_mask(a))] for a in key_frames]).astype(float)
        fl = fp @ LUMA; nf = 7; c = np.quantile(fl, (np.arange(nf) + .5) / nf)
        for _ in range(25):
            idx = np.abs(fl[:, None] - c[None]).argmin(1)
            for t in range(nf):
                if (idx == t).any(): c[t] = fl[idx == t].mean()
        c = np.sort(c); idx = np.abs(fl[:, None] - c[None]).argmin(1)
        self.face_ramp = np.array([fp[idx == t].mean(0) for t in range(nf)]).round().astype(np.uint8)
        self.face_lum = np.sort(fl)
        px = np.concatenate([a[..., :3][a[..., 3] > 0] for a in key_frames])
        sub = px[np.random.default_rng(0).choice(len(px), min(len(px), 20000), replace=False)]
        self.c = kmeans(feats(sub), K)
        lab = self.label_px(px)
        self.px = px; self.lab = lab
        # name clusters from their mean colour
        self.names = []
        for j in range(K):
            m = px[lab == j].astype(float).mean(0); h, s, v = [float(x[0]) for x in hsv(m.reshape(1, 3).astype(np.uint8))]
            self.names.append(f"{j}:{'hair' if (h<30 or h>335) and s>0.45 else 'skin' if s>0.25 and 10<h<35 and v>0.65 else 'brown' if s>0.28 and 10<h<55 else 'olive' if s>0.15 and 40<h<110 else 'dark' if v<0.2 else 'grey' if v<0.5 else 'light'}")
        # ramps: 1D k-means on luma inside each cluster, colour = mean RGB per bin
        self.ramps = []
        for j in range(K):
            p = px[lab == j].astype(float); n = int(np.clip(round(len(p) / 550), 4, 6))
            lum = p @ LUMA
            q = np.quantile(lum, (np.arange(n) + .5) / n); c = q.copy()
            for _ in range(25):
                idx = np.abs(lum[:, None] - c[None]).argmin(1)
                for t in range(n):
                    if (idx == t).any(): c[t] = lum[idx == t].mean()
            c = np.sort(c); idx = np.abs(lum[:, None] - c[None]).argmin(1)
            self.ramps.append(np.array([p[idx == t].mean(0) if (idx == t).any() else p.mean(0) for t in range(n)]).round().astype(np.uint8))
        self.keylum = [np.sort(px[lab == j].astype(float) @ LUMA) for j in range(K)]

    def label_px(self, rgb):
        F = feats(rgb.reshape(-1, 3)); return ((F[:, None, :] - self.c[None]) ** 2).sum(-1).argmin(1)

    def label(self, a):
        al = a[..., 3] > 0
        lab = np.full(al.shape, -1)
        lab[al] = self.label_px(a[..., :3][al])
        out = lab.copy(); cnt = []
        for j in range(K): cnt.append(ndi.uniform_filter((lab == j).astype(float), 3, mode="constant") * 9)
        cnt = np.array(cnt); arg = cnt.argmax(0); best = cnt.max(0)
        flip = al & (arg != lab) & (best >= 5)
        out[flip] = arg[flip]
        return out

    def stats(self, a, lab):
        r = {}
        for j in range(K):
            sel = lab == j
            if sel.sum() >= 10: r[j] = (a[..., :3][sel].astype(float).mean(0), int(sel.sum()))
        return r

    def apply(self, a, match=True):
        lab = self.label(a); out = np.zeros_like(a); out[..., 3] = a[..., 3]
        lum = a[..., :3].astype(float) @ LUMA
        hm = hair_mask(a); lab[hm] = -2
        fm = face_mask(a, hm)
        if fm.sum() >= 20:
            L = lum[fm]
            if match: L = L + np.clip(self.face_lum.mean() - L.mean(), -30, 30)
            rl = self.face_ramp @ LUMA
            out[..., :3][fm] = self.face_ramp[np.abs(L[:, None] - rl[None]).argmin(1)]
            lab[fm] = -3
        if hm.sum() >= 20:
            L = lum[hm]
            if match:
                L = L + (self.hair_lum.mean() - L.mean())
            rl = self.hair_ramp @ LUMA
            out[..., :3][hm] = self.hair_ramp[np.abs(L[:, None] - rl[None]).argmin(1)]
        for j in range(K):
            sel = lab == j
            if sel.sum() == 0: continue
            L = lum[sel]
            if match and sel.sum() >= 40:
                # luma histogram specification onto the key frame's distribution of this material
                if sel.sum() >= 150:
                    order = np.argsort(np.argsort(L)); L = np.quantile(self.keylum[j], (order + .5) / len(L))
                else: L = L + np.clip(self.keylum[j].mean() - L.mean(), -25, 25)
            rl = self.ramps[j] @ LUMA
            idx = np.abs(L[:, None] - rl[None]).argmin(1)
            out[..., :3][sel] = self.ramps[j][idx]
        return out, lab

    def palette(self):
        return [(self.names[j], self.ramps[j]) for j in range(K)] + [('hair-master', self.hair_ramp), ('face-master', self.face_ramp)]
