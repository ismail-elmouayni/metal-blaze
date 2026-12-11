"""Smooth linear-blend-skinning for a single key frame (pixel art).
- per-pixel bone weights: region paint (polygons) -> gaussian falloff across every joint (weights are smooth),
- forward LBS on a 4x nearest-upsampled copy, splat, close tiny holes, 4x->1x downsample by MODE (palette colour kept),
- two layers: the far leg is its own texture drawn behind the body (no holes when the near leg swings away)."""
import numpy as np
from scipy import ndimage as ndi
from rigl import poly_mask, XX, YY, H, W

S = 4
LUMA = np.array([.299, .587, .114])

# name, parent, joint(x,y) in key-frame cell coords, layer (0 far, 1 near), z, rest world angle
BONES = [
    ("pelvis", None, (73, 108), 1, 2),
    ("spine", "pelvis", (73, 100), 1, 2),
    ("head", "spine", (74, 64), 1, 4),
    ("hair", "head", (67, 46), 1, 3.5),
    ("arms", "spine", (62, 70), 1, 3),
    ("thighN", "pelvis", (80, 114), 1, 1),
    ("shinN", "thighN", (89, 133), 1, 1),
    ("footN", "shinN", (87, 153), 1, 1),
    ("pelvisF", "pelvis", (73, 108), 0, 0),        # far layer copy of the hip block so the far leg stays attached
    ("thighB", "pelvisF", (66, 114), 0, 1),
    ("shinB", "thighB", (62, 134), 0, 1),
    ("footB", "shinB", (56, 153), 0, 1),
]
REST = dict(thighN=-25.3, shinN=5.7, thighB=11.3, shinB=17.5)   # absolute leg directions (deg, clockwise from straight down)

def P(*pts): return poly_mask(pts)

def make_regions():
    B = XX < 76
    leg = YY >= 112
    arms_poly = P((47, 64), (65, 64), (66, 86), (74, 88), (74, 98), (47, 98)) | P((74, 86), (113, 86), (113, 121), (86, 121), (74, 104))
    hair_poly = P((54, 42), (69, 42), (69, 64), (54, 64))
    head_poly = (YY < 64)
    r = {}
    r["hair"] = hair_poly
    r["head"] = head_poly & ~hair_poly
    r["arms"] = arms_poly & ~r["hair"] & ~r["head"]
    taken = r["hair"] | r["head"] | r["arms"]
    r["spine"] = (YY < 98) & ~taken
    r["pelvis"] = (YY >= 98) & (YY < 112) & ~taken
    r["thighN"] = leg & ~B & (YY < 133) & ~taken
    r["shinN"] = leg & ~B & (YY >= 133) & (YY < 153) & ~taken
    r["footN"] = leg & ~B & (YY >= 153) & ~taken
    r["pelvisF"] = (YY >= 106) & (YY < 112) & B
    r["thighB"] = leg & B & (YY < 134) & ~taken
    r["shinB"] = leg & B & (YY >= 134) & (YY < 153) & ~taken
    r["footB"] = leg & B & (YY >= 153) & ~taken
    return r

class Skin:
    def __init__(self, key, sigma=2.4):
        self.key = key; self.al = key[..., 3] > 0
        self.names = [b[0] for b in BONES]; self.bi = {n: i for i, n in enumerate(self.names)}
        self.parent = [self.bi[b[1]] if b[1] else -1 for b in BONES]
        self.joint = np.array([b[2] for b in BONES], float)
        self.layer = [b[3] for b in BONES]; self.z = np.array([b[4] for b in BONES], float)
        reg = make_regions()
        self.reg = reg
        self.pix = []     # per layer: dict(xy (n,2) 4x-subpixel source cell coords, rgba (n,4), w (n,nb), z (n,))
        for L in (0, 1):
            names = [n for n, b in zip(self.names, BONES) if b[3] == L]
            # per-layer ownership: far layer owns only its regions; near layer excludes far-leg pixels
            maps = {}
            for n in names:
                m = reg[n] & self.al
                maps[n] = m
            owned = np.zeros((H, W), bool)
            for n in names: owned |= maps[n]
            wsm = np.zeros((len(self.names), H, W), np.float32)
            for n in names:
                g = ndi.gaussian_filter(maps[n].astype(np.float32), sigma)
                wsm[self.bi[n]] = g
            tot = wsm.sum(0)
            ok = tot > 1e-6
            wsm[:, ok] /= tot[ok]
            self.wm = getattr(self, "wm", {}); self.wm[L] = wsm.copy(); self.own = getattr(self, "own", {}); self.own[L] = owned
            wsm = wsm * owned[None]
            # up-sample weights bilinearly to the 4x grid, normalise again
            w4 = np.stack([ndi.zoom(wsm[i], S, order=1) for i in range(len(self.names))])
            own4 = np.kron(owned.astype(np.uint8), np.ones((S, S), np.uint8)).astype(bool)
            ys, xs = np.nonzero(own4)
            w = w4[:, ys, xs].T
            w = w / np.maximum(w.sum(1, keepdims=True), 1e-6)
            rgba = np.kron(key, np.ones((S, S, 1), np.uint8))[ys, xs]
            # texture of this layer = only its own pixels (alpha of other-layer pixels never enters)
            xy = np.stack([(xs + .5) / S, (ys + .5) / S], 1)
            zz = (w * self.z[None]).sum(1) + 0.0
            order = np.argsort(zz, kind="stable")
            self.pix.append(dict(L=L, bones=[self.bi[n] for n in names], xy=xy[order], rgba=rgba[order], w=w[order], ys=ys[order], xs=xs[order]))

    # ------------------------------------------------------------ kinematics
    def mats(self, pose):
        """pose: dict bone -> world angle delta (deg); 'root' -> (dx, dy). Returns (nb,3,3) rest->posed (cell coords)."""
        nb = len(self.names); M = np.zeros((nb, 3, 3)); self.wang = np.zeros(nb)
        dx, dy = pose.get("root", (0.0, 0.0))
        for i in range(nb):
            a = pose.get(self.names[i], 0.0)
            jx, jy = self.joint[i]; r = np.deg2rad(a); c, s = np.cos(r), np.sin(r)
            R = np.array([[c, -s, jx - c * jx + s * jy], [s, c, jy - s * jx - c * jy], [0, 0, 1]])
            p = self.parent[i]
            M[i] = (M[p] @ R) if p >= 0 else (np.array([[1, 0, dx], [0, 1, dy], [0, 0, 1]]) @ R)
            self.wang[i] = (self.wang[p] if p >= 0 else 0.0) + a
        return M

    def render4(self, pose, shift=(0.0, 0.0)):
        M = self.mats(pose)
        out = np.zeros((H * S, W * S, 4), np.uint8)
        for L in (0, 1):
            d = self.pix[L]
            # blend rotation ANGLE about the blended pivot (2D dual-quaternion style): no candy-wrapper collapse
            th = np.deg2rad(d["w"] @ self.wang); c, s_ = np.cos(th), np.sin(th)
            jh = np.c_[self.joint, np.ones(len(self.joint))]
            Mj = np.einsum("bij,bj->bi", M, jh)[:, :2]                # posed joints
            o_rest = d["w"] @ self.joint; o_pose = d["w"] @ Mj
            x, y = d["xy"][:, 0] - o_rest[:, 0], d["xy"][:, 1] - o_rest[:, 1]
            X = o_pose[:, 0] + c * x - s_ * y + shift[0]
            Y = o_pose[:, 1] + s_ * x + c * y + shift[1]
            ix = np.floor(X * S).astype(int); iy = np.floor(Y * S).astype(int)
            ok = (ix >= 0) & (ix < W * S) & (iy >= 0) & (iy < H * S)
            lay = np.zeros_like(out)
            lay[iy[ok], ix[ok]] = d["rgba"][ok]                 # sorted by z: later (front) writes win
            m = lay[..., 3] > 0
            # close sub-pixel holes opened by stretching
            filled = ndi.binary_closing(m, structure=np.ones((3, 3)), iterations=1)
            holes = filled & ~m
            if holes.any():
                idx = ndi.distance_transform_edt(~m, return_indices=True)[1]
                hy, hx = np.nonzero(holes)
                lay[hy, hx] = lay[idx[0][hy, hx], idx[1][hy, hx]]
            mm = lay[..., 3] > 0
            out[mm] = lay[mm]
        return out

    def _blend(self, L, p, M):
        """forward blended transform of source points p (n,2) -> (dest (n,2), angle (n,))"""
        from scipy.ndimage import map_coordinates
        n = len(p); nbs = self.pix[L]["bones"]
        w = np.zeros((n, len(self.names)))
        for b in nbs:
            w[:, b] = map_coordinates(self.wm[L][b], [p[:, 1] - .5, p[:, 0] - .5], order=1, mode="nearest")
        w /= np.maximum(w.sum(1, keepdims=True), 1e-6)
        th = np.deg2rad(w @ self.wang); c, s_ = np.cos(th), np.sin(th)
        jh = np.c_[self.joint, np.ones(len(self.joint))]
        Mj = np.einsum("bij,bj->bi", M, jh)[:, :2]
        o_rest = w @ self.joint; o_pose = w @ Mj
        x, y = p[:, 0] - o_rest[:, 0], p[:, 1] - o_rest[:, 1]
        return np.stack([o_pose[:, 0] + c * x - s_ * y, o_pose[:, 1] + s_ * x + c * y], 1), th

    def render_inv(self, pose, sc=4, iters=5):
        """inverse mapping: every output sub-pixel is pulled from the key frame (no holes, no streaks)."""
        M = self.mats(pose)
        Hh, Ww = H * sc, W * sc
        out = np.zeros((Hh, Ww, 4), np.uint8)
        for L in (0, 1):
            d = self.pix[L]
            # forward splat of source coordinates (init guess)
            th = np.deg2rad(d["w"] @ self.wang); c, s_ = np.cos(th), np.sin(th)
            jh = np.c_[self.joint, np.ones(len(self.joint))]
            Mj = np.einsum("bij,bj->bi", M, jh)[:, :2]
            o_rest = d["w"] @ self.joint; o_pose = d["w"] @ Mj
            x, y = d["xy"][:, 0] - o_rest[:, 0], d["xy"][:, 1] - o_rest[:, 1]
            X = o_pose[:, 0] + c * x - s_ * y; Y = o_pose[:, 1] + s_ * x + c * y
            ix = np.floor(X * sc).astype(int); iy = np.floor(Y * sc).astype(int)
            ok = (ix >= 0) & (ix < Ww) & (iy >= 0) & (iy < Hh)
            lay = np.zeros_like(out); sxm = np.full((Hh, Ww), np.nan); sym = np.full((Hh, Ww), np.nan)
            lay[iy[ok], ix[ok]] = d["rgba"][ok]
            sxm[iy[ok], ix[ok]] = d["xy"][ok, 0]; sym[iy[ok], ix[ok]] = d["xy"][ok, 1]
            have = lay[..., 3] > 0
            # holes opened by stretching: pull them from the key frame with an inverse-mapping solve
            closed = ndi.binary_closing(have, structure=np.ones((3, 3)), iterations=2)
            cand = closed & ~have
            if cand.any():
                idx = ndi.distance_transform_edt(~have, return_indices=True)[1]
                ys, xs = np.nonzero(cand)
                p = np.stack([sxm[idx[0][ys, xs], idx[1][ys, xs]], sym[idx[0][ys, xs], idx[1][ys, xs]]], 1)
                q = np.stack([(xs + .5) / sc, (ys + .5) / sc], 1)
                for _ in range(iters):
                    f, th_ = self._blend(L, p, M)
                    e = q - f
                    ce, se = np.cos(-th_), np.sin(-th_)
                    p = p + np.stack([ce * e[:, 0] - se * e[:, 1], se * e[:, 0] + ce * e[:, 1]], 1)
                f, _ = self._blend(L, p, M)
                res = np.linalg.norm(q - f, axis=1)
                sx = np.floor(p[:, 0]).astype(int); sy = np.floor(p[:, 1]).astype(int)
                good = (sx >= 0) & (sx < W) & (sy >= 0) & (sy < H) & (res < 0.3)
                sxc = np.clip(sx, 0, W - 1); syc = np.clip(sy, 0, H - 1)
                good &= self.own[L][syc, sxc]
                lay[ys[good], xs[good]] = self.key[syc[good], sxc[good]]
                rest = ~good
                lay[ys[rest], xs[rest]] = lay[idx[0][ys[rest], xs[rest]], idx[1][ys[rest], xs[rest]]]   # tiny leftovers: nearest colour
            mm = lay[..., 3] > 0
            out[mm] = lay[mm]
        return out

    @staticmethod
    def down(img4):
        """4x -> 1x: opaque if >= half of the block is opaque; colour = most common opaque colour (palette kept)."""
        h4, w4 = img4.shape[:2]
        SS = h4 // H
        blk = img4.reshape(H, SS, W, SS, 4).transpose(0, 2, 1, 3, 4).reshape(H, W, SS * SS, 4)
        al = blk[..., 3] > 0
        key = (blk[..., 0].astype(np.int64) << 16) | (blk[..., 1].astype(np.int64) << 8) | blk[..., 2].astype(np.int64)
        key = np.where(al, key, -1)
        eq = (key[..., :, None] == key[..., None, :]) & al[..., :, None] & al[..., None, :]
        cnt = eq.sum(-1)
        best = cnt.argmax(-1)
        out = np.take_along_axis(blk, best[..., None, None], axis=2)[:, :, 0]
        keep = al.sum(-1) * 2 >= SS * SS
        out[~keep] = 0
        return out

    def render(self, pose, ground=173, lift=0, shift_x=0, sc=2):
        img4 = self.render_inv(pose, sc=sc)
        ys = np.nonzero(img4[..., 3].any(1))[0]
        dy = (ground - lift + 1) * sc - 1 - ys.max()
        img4 = self._shift4(img4, shift_x * sc, dy)
        self.last_shift = (shift_x, dy / sc)
        return self.down(img4)

    @staticmethod
    def _shift4(a, dx, dy):
        out = np.zeros_like(a); h, w = a.shape[:2]
        xs, xe = max(dx, 0), w + min(dx, 0); ys, ye = max(dy, 0), h + min(dy, 0)
        out[ys:ye, xs:xe] = a[ys - dy:ye - dy, xs - dx:xe - dx]
        return out

def top_of(img): return int(np.nonzero(img[..., 3].any(1))[0].min())
