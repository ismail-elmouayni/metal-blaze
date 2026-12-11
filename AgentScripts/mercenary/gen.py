import os, sys
sys.path.insert(0, os.path.dirname(__file__))
import numpy as np
from PIL import Image
import rigA, rigl

def interp(keys, t):
    n = len(keys); t = (t % 1.0) * n; i = int(np.floor(t)) % n; f = t - np.floor(t)
    a, b = keys[i], keys[(i + 1) % n]
    f = f * f * (3 - 2 * f) * 0 + f      # linear (frames are discrete keys anyway)
    return a + (b - a) * f

class Poser:
    def __init__(self, rig):
        self.r = rig
    def leg(self, side, thigh_abs, flex, foot_abs, pelvis=0.0):
        R = rigA.REST
        th = thigh_abs - R["thigh" + side]; sh = thigh_abs + flex - R["shin" + side]
        return {"thigh" + side: th - pelvis, "shin" + side: sh - th, "foot" + side: foot_abs - sh}
    def pose(self, legF, legB, lean=0.0, head=0.0, pony=0.0, arms=0.0, pelvis=0.0, dxy=(0, 0)):
        p = {"pelvis": (pelvis, dxy[0], dxy[1])}
        p.update(self.leg("F", *legF, pelvis=pelvis)); p.update(self.leg("B", *legB, pelvis=pelvis))
        p["torso"] = lean - pelvis; p["head"] = head - lean; p["pony"] = pony - head; p["arms"] = arms - lean
        return p
    def frame(self, pose, ground=173, lift=0, dx=0):
        img = self.r.render(pose)
        ys = np.nonzero(img[..., 3].any(1))[0]
        shift = (dx, ground - lift - ys.max())
        img = self.r.render(pose, shift=shift)
        return rigl.tidy(img)

def top_of(img):
    return int(np.nonzero(img[..., 3].any(1))[0].min())

def solve_flex(poser, build, support, target, lift=0, lo=0, hi=85):
    """pick the support-leg flex that puts the head top at `target` (controls body bob)."""
    best = None
    for fx in range(lo, hi + 1, 3):
        pose = build(fx)
        im = poser.frame(pose, lift=lift)
        e = abs(top_of(im) - target)
        if best is None or e < best[0]: best = (e, fx)
    return best[1]

def run_cycle(poser, n=8, lean0=9.0, bob_arm=2.0, targets=(43, 45, 42, 42, 43, 45, 42, 42), stride=1.0, label=False):
    thigh = [-52, -30, -2, 24, 36, 8, -30, -54]
    flex = [10, 30, 15, 12, 28, 100, 95, 45]
    foot = [-8, 0, 0, 10, 30, 38, 25, 5]
    frames = []; info = []
    for k in range(n):
        ph = k / n
        lf = [interp(thigh, ph), interp(flex, ph), interp(foot, ph)]
        lb = [interp(thigh, ph + .5), interp(flex, ph + .5), interp(foot, ph + .5)]
        lean = lean0 + 1.5 * np.sin(2 * np.pi * (ph * 2 - .1))
        pony = 10 + 14 * np.sin(2 * np.pi * (ph * 2 - .35))
        arms = bob_arm * np.sin(2 * np.pi * (ph * 2 - .3))
        lift = 2 if k in (3, 7) else 0
        sup = lf if k < 4 else lb
        def build(fx, sup=sup):
            s = list(sup); s[1] = fx
            a, b = (s, lb) if sup is lf else (lf, s)
            return poser.pose(tuple(a), tuple(b), lean=lean, head=lean * .35, pony=pony + lean, arms=arms + lean)
        fx = solve_flex(poser, build, sup, targets[k], lift=lift)
        info.append(fx)
        frames.append(poser.frame(build(fx), lift=lift))
    return frames
