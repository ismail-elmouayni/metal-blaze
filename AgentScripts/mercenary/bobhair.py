"""Replace every head (hair+face) with the key bob head (idle6), rotated/shifted to each frame's head pose.
Removes every ponytail; frames keep their own body, gun, neck/jacket pixels."""
import os, sys
sys.path.insert(0, os.path.dirname(__file__))
import numpy as np
from PIL import Image
from scipy import ndimage as ndi
import materials as M
from process import hsv

FIN = '_work3/final'; OUT = '_work4/bob'
os.makedirs(OUT, exist_ok=True)
COUNTS = dict(idle=7, walk=6, run=6, fire=6, jump=6, crouch=4, hit=5, grenade=7, pose=2, knife=3, aimup=4, aimdiag=4, aimfwd=4)

def head_sets(a, headh=31):
    al = a[..., 3] > 0
    hair = M.hair_mask(a, headh)
    if hair.sum() < 30: return None
    face = M.face_mask(a, hair, headh)
    # keep skin that touches the hair blob (not hands / neck far away)
    comp, n = ndi.label(face, structure=np.ones((3, 3)))
    near = ndi.binary_dilation(hair, iterations=3)
    keep = np.unique(comp[near & face]); keep = keep[keep > 0]
    face = np.isin(comp, keep)
    h, s, v = hsv(a[..., :3])
    dark = al & (v < 0.2)
    outline = dark & ndi.binary_dilation(hair | face, iterations=1)
    return hair, face, outline

def centroid(m):
    ys, xs = np.nonzero(m); return np.array([xs.mean(), ys.mean()])

def rot_paste(src_rgba, mask, pivot, ang_deg, target_pivot):
    """rotate masked pixels of src about pivot by ang (clockwise positive) and move pivot onto target_pivot (nearest sampling)."""
    H, W = mask.shape
    out = np.zeros_like(src_rgba)
    a = np.deg2rad(ang_deg); c, s = np.cos(a), np.sin(a)
    ys, xs = np.mgrid[0:H, 0:W]
    dx = xs + .5 - target_pivot[0]; dy = ys + .5 - target_pivot[1]
    sx = np.floor(pivot[0] + c * dx + s * dy).astype(int)     # inverse rotation
    sy = np.floor(pivot[1] - s * dx + c * dy).astype(int)
    ok = (sx >= 0) & (sx < W) & (sy >= 0) & (sy < H)
    ok[ok] &= mask[sy[ok], sx[ok]]
    out[ok] = src_rgba[sy[ok], sx[ok]]
    return out

def fix_badge(a):
    """shoulder badge: keep the single biggest orange blob, repaint speckles with neighbouring jacket colour."""
    al = a[..., 3] > 0
    h, s, v = hsv(a[..., :3])
    org = al & (h > 14) & (h < 46) & (s > 0.55) & (v > 0.5)
    ys = np.nonzero(al.any(1))[0]; top = ys.min()
    org[:top + 20] = False; org[top + 70:] = False
    lab, n = ndi.label(org, structure=np.ones((3, 3)))
    if n == 0: return a
    sizes = ndi.sum(org, lab, range(1, n + 1)); big = int(np.argmax(sizes)) + 1
    bad = org & (lab != big)
    if not bad.any(): return a
    idx = ndi.distance_transform_edt(bad | ~al, return_indices=True)[1]
    out = a.copy()
    for y, x in zip(*np.nonzero(bad)): out[y, x, :3] = a[idx[0][y, x], idx[1][y, x], :3]
    return out

def main():
    key = np.array(Image.open(f'{FIN}/idle_6.png'))
    kh, kf, ko = head_sets(key)
    kmask = kh | kf | ko
    kmask[:, :] &= True
    ky = np.nonzero(kmask.any(1))[0]; kmask[ky.min() + 34:] = False        # head + neck only
    kface_c = centroid(kf); kcrown = centroid(kh & (np.arange(180)[:, None] < ky.min() + 8))
    kvec = kcrown - kface_c
    kang = np.degrees(np.arctan2(kvec[0], -kvec[1]))                         # tilt of the face->crown axis
    stats = {}
    for anim, n in COUNTS.items():
        for i in range(n):
            a = np.array(Image.open(f'{FIN}/{anim}_{i}.png'))
            if anim == 'idle' and i == 6: Image.fromarray(a).save(f'{OUT}/{anim}_{i}.png'); continue
            sets = head_sets(a)
            if sets is None: Image.fromarray(a).save(f'{OUT}/{anim}_{i}.png'); print('skip', anim, i); continue
            hair, face, outline = sets
            erase = hair | face | outline
            h_, s_, v_ = hsv(a[..., :3])
            ty = np.nonzero(erase.any(1))[0].min(); xs_ = np.nonzero(erase.any(0))[0]
            box = np.zeros_like(erase); box[ty:ty + 36, max(0, xs_.min() - 6):xs_.max() + 6] = True
            erase |= box & (a[..., 3] > 0) & (v_ > 0.5) & (s_ < 0.22)      # nape tie / white collar flecks
            top = np.nonzero(erase.any(1))[0].min()
            erase[top + 36:] = False
            fc = centroid(face) if face.sum() > 8 else centroid(hair) + np.array([8, 14])
            near_face = np.abs(np.arange(160)[None, :] - fc[0]) < 16
            crown = centroid(hair & near_face & (np.arange(180)[:, None] < top + 9))
            vec = crown - fc; ang = np.degrees(np.arctan2(vec[0], -vec[1]))
            delta = float(np.clip(0.6 * (ang - kang), -12, 12))
            new = rot_paste(key, kmask, kface_c, delta, fc)
            out = a.copy(); out[erase] = 0
            put = (new[..., 3] > 0) & (out[..., 3] == 0)
            out[put] = new[put]
            al = out[..., 3] > 0
            lab, nn = ndi.label(al, structure=np.ones((3, 3)))
            if nn > 1:
                sizes = ndi.sum(al, lab, range(1, nn + 1))
                for q, sz in enumerate(sizes, 1):
                    if sz < 40 and sz < sizes.max(): out[lab == q] = 0
            out = fix_badge(out)
            Image.fromarray(out).save(f'{OUT}/{anim}_{i}.png')
            stats[f'{anim}_{i}'] = round(delta, 1)
    print(stats)
main()
