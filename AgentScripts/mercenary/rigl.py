"""Tiny 2D bone rig for pixel-art cells (numpy only): polygon/region paint, joint overlap,
forward kinematics, nearest-neighbour inverse rotation, edge cleanup."""
import numpy as np
from scipy import ndimage as ndi

H, W = 180, 160
YY, XX = np.mgrid[0:H, 0:W]

def poly_mask(pts):
    from PIL import Image, ImageDraw
    im = Image.new("L", (W, H), 0); ImageDraw.Draw(im).polygon([tuple(p) for p in pts], fill=1)
    return np.array(im, bool)

class Rig:
    def __init__(self, img):
        self.img = img; self.alpha = img[..., 3] > 0
        self.bones = {}; self.order = []
        self.taken = np.zeros((H, W), bool)

    def bone(self, name, parent, jx, jy, z, mask=None, overlap=2.0):
        """mask: boolean region (claimed in call order; earlier calls win)."""
        m = (mask if mask is not None else np.zeros((H, W), bool)) & self.alpha & ~self.taken
        self.taken |= m
        self.bones[name] = dict(parent=parent, j=(jx, jy), z=z, own=m, overlap=overlap)
        self.order.append(name)

    def finish(self, fallback):
        rest = self.alpha & ~self.taken
        self.bones[fallback]["own"] |= rest; self.taken |= rest
        for n, b in self.bones.items():
            lay = b["own"].copy()
            p = b["parent"]
            if p:
                jx, jy = b["j"]
                near = ((XX + .5 - jx) ** 2 + (YY + .5 - jy) ** 2) <= b["overlap"] ** 2 * 4
                lay |= self.bones[p]["own"] & near
            b["layer"] = lay

    def owner_map(self):
        cols = [(230, 70, 70), (70, 200, 90), (80, 120, 240), (240, 200, 60), (200, 80, 220), (60, 210, 220), (250, 140, 40), (150, 150, 255), (255, 120, 170), (140, 220, 120), (200, 200, 200), (120, 80, 40)]
        out = np.zeros((H, W, 4), np.uint8); leg = {}
        for i, n in enumerate(self.order):
            c = cols[i % len(cols)]; leg[n] = c
            m = self.bones[n]["own"]
            base = self.img[..., :3].astype(float) * 0.45 + np.array(c) * 0.55
            out[..., :3][m] = base[m].astype(np.uint8); out[..., 3][m] = 255
        for n in self.order:    # joint overlap in lighter tint
            b = self.bones[n]
            ov = b["layer"] & ~b["own"]
            out[..., :3][ov] = np.clip(out[..., :3][ov].astype(int) + 90, 0, 255).astype(np.uint8)
        return out, leg

    def _mats(self, pose):
        M = {}
        for n in self.order:    # parents come before children in call order? ensure by recursion
            pass
        def get(n):
            if n in M: return M[n]
            b = self.bones[n]; ang, dx, dy = pose.get(n, (0, 0, 0)) if isinstance(pose.get(n, 0), tuple) else (pose.get(n, 0), 0, 0)
            jx, jy = b["j"]; a = np.deg2rad(ang); c, s = np.cos(a), np.sin(a)
            R = np.array([[c, -s, jx - c * jx + s * jy + dx], [s, c, jy - s * jx - c * jy + dy], [0, 0, 1]])
            M[n] = (get(b["parent"]) @ R) if b["parent"] else R
            return M[n]
        for n in self.order: get(n)
        return M

    def render(self, pose, shift=(0, 0), only=None):
        M = self._mats(pose)
        out = np.zeros((H, W, 4), np.uint8)
        for n in sorted(self.order, key=lambda n: self.bones[n]["z"]):
            if only is not None and n not in only: continue
            b = self.bones[n]; Minv = np.linalg.inv(M[n])
            T = np.array([[1, 0, -shift[0]], [0, 1, -shift[1]], [0, 0, 1]])
            src = Minv @ T @ np.stack([XX.ravel() + .5, YY.ravel() + .5, np.ones(H * W)])
            sx = np.floor(src[0]).astype(int); sy = np.floor(src[1]).astype(int)
            ok = (sx >= 0) & (sx < W) & (sy >= 0) & (sy < H)
            sxc = np.clip(sx, 0, W - 1); syc = np.clip(sy, 0, H - 1)
            hit = ok & b["layer"][syc, sxc]
            hit = hit.reshape(H, W)
            px = self.img[syc, sxc].reshape(H, W, 4)
            out[hit] = px[hit]
        return out

def tidy(img, minsize=5):
    a = img[..., 3] > 0
    lab, n = ndi.label(a, structure=np.ones((3, 3)))
    if n:
        sizes = ndi.sum(a, lab, range(1, n + 1))
        big = int(np.argmax(sizes)) + 1
        for i, sz in enumerate(sizes, 1):
            if i != big and sz < 12: a[lab == i] = False
    # fill 1px holes inside silhouette by neighbour colour
    holes = ndi.binary_fill_holes(a) & ~a
    out = img.copy(); out[..., 3][~a] = 0
    ys, xs = np.nonzero(holes)
    for y, x in zip(ys, xs):
        for dy, dx in ((0, -1), (0, 1), (-1, 0), (1, 0)):
            yy, xx = y + dy, x + dx
            if 0 <= yy < H and 0 <= xx < W and a[yy, xx]:
                out[y, x] = img[yy, xx] if img[yy, xx, 3] else out[y, x]; out[y, x, 3] = 255; break
    # remove 1px spikes: opaque pixel with <=1 opaque 4-neighbours
    a2 = out[..., 3] > 0
    nb = ndi.convolve(a2.astype(int), np.array([[0, 1, 0], [1, 0, 1], [0, 1, 0]]), mode="constant")
    out[..., 3][a2 & (nb <= 1)] = 0
    return out
