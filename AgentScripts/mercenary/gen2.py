import os, sys
sys.path.insert(0, os.path.dirname(__file__))
import numpy as np
import rigA, rigU, rigl
from gen import interp, top_of

LEGS = {"pelvis", "thighB", "shinB", "footB", "thighF", "shinF", "footF"}

class Maker:
    def __init__(self):
        self.A = rigA.build_rig(); self.U = rigU.build_rig_u()
    # ---- pose building (angles are WORLD deltas from the donor rest pose, deg, clockwise positive)
    def leg(self, side, thigh_abs, flex, foot_abs, pelvis=0.0):
        R = rigA.REST
        th = thigh_abs - R["thigh" + side]; sh = thigh_abs + flex - R["shin" + side]
        return {"thigh" + side: th - pelvis, "shin" + side: sh - th, "foot" + side: foot_abs - sh}
    def pose(self, legF, legB, lean=0.0, head=0.0, pony=0.0, arms=None, pelvis=0.0, dxy=(0, 0)):
        arms = lean if arms is None else arms
        p = {"pelvis": (pelvis, dxy[0], dxy[1])}
        p.update(self.leg("F", *legF, pelvis=pelvis)); p.update(self.leg("B", *legB, pelvis=pelvis))
        p["torso"] = lean - pelvis; p["head"] = head - lean; p["pony"] = pony - head; p["arms"] = arms - lean
        return p
    def frame(self, pose, upper="A", ground=173, lift=0, center=False, lean_u=None, keepx=True):
        legsOnly = LEGS if upper == "U" else None
        img = self.A.render(pose, only=legsOnly)
        ys = np.nonzero(img[..., 3].any(1))[0]
        sx = 0
        if center:
            xs = np.nonzero(img[..., 3].any(0))[0]; sx = 80 - (xs.min() + xs.max()) // 2
        shift = (sx, ground - lift - ys.max())
        out = self.A.render(pose, shift=shift, only=legsOnly)
        if upper == "U":
            up = self.U.render({"torso": pose["torso"] if lean_u is None else lean_u}, shift=shift)
            m = up[..., 3] > 0; out[m] = up[m]
        return rigl.tidy(out)

    def head_top(self, pose, lift=0):
        return top_of(self.frame(pose, lift=lift))

    def solve(self, build, target, lift=0, hi=85):
        best = None
        for fx in range(0, hi + 1, 3):
            e = abs(self.head_top(build(fx), lift) - target)
            if best is None or e < best[0]: best = (e, fx)
        return best[1]

    # ---- cycles
    def cycle(self, thigh, flex, foot, targets, lean0, lifts, pony_amp=14, arm_amp=2.0, per_cycle=2, n=None):
        n = len(thigh); out = []
        for k in range(n):
            ph = k / n
            lf = [interp(thigh, ph), interp(flex, ph), interp(foot, ph)]
            lb = [interp(thigh, ph + .5), interp(flex, ph + .5), interp(foot, ph + .5)]
            lean = lean0 + 1.5 * np.sin(2 * np.pi * (ph * 2 - .1))
            pony = 10 + pony_amp * np.sin(2 * np.pi * (ph * 2 - .35))
            arms = arm_amp * np.sin(2 * np.pi * (ph * 2 - .3))
            lift = lifts[k]
            supF = (ph < .5)
            def build(fx, supF=supF, lf=lf, lb=lb, lean=lean, pony=pony, arms=arms):
                a, b = list(lf), list(lb)
                (a if supF else b)[1] = fx
                return self.pose(tuple(a), tuple(b), lean=lean, head=lean * .35, pony=pony + lean, arms=arms + lean)
            fx = self.solve(build, targets[k], lift)
            out.append(dict(pose=build(fx), lift=lift, lean=lean))
        return out

    def run(self):
        return self.cycle([-44, -28, -2, 24, 36, 8, -28, -46], [10, 30, 15, 12, 28, 100, 95, 45],
                          [-8, 0, 0, 10, 30, 38, 25, 5], (43, 45, 42, 42, 43, 45, 42, 42), 14.0,
                          [0, 0, 0, 2, 0, 0, 0, 2])
    def walk(self):
        return self.cycle([-28, -12, 6, 26, 4, -18], [5, 18, 8, 15, 60, 32], [-8, 0, 0, 20, 28, 10],
                          (35, 36, 35, 35, 36, 35), 3.0, [0] * 6, pony_amp=7, arm_amp=1.0)

def render_cycle(mk, cyc, upper="A", lean_u_off=0.0):
    out = []
    for c in cyc:
        lu = None
        if upper == "U":
            lu = c["pose"]["torso"] * 0.5 + lean_u_off
        out.append(mk.frame(c["pose"], upper=upper, lift=c["lift"], lean_u=lu))
    return out

# ---------------------------------------------------------------- one-shot animations
def death(mk):
    """(legF, legB, lean, head, pony, arms, pelvis, dxy, center)"""
    P = mk.pose
    seq = [
        # stagger back
        dict(legF=(-30, 50, 10), legB=(20, 30, 5), lean=-14, head=-22, pony=30, arms=-22, pelvis=-6, dxy=(-3, 0)),
        dict(legF=(-55, 70, 20), legB=(30, 60, 10), lean=-34, head=-48, pony=40, arms=-48, pelvis=-18, dxy=(-6, 4)),
        # buckle and fall
        dict(legF=(-70, 90, 20), legB=(40, 85, 0), lean=-58, head=-70, pony=50, arms=-65, pelvis=-38, dxy=(-10, 10)),
        dict(legF=(-82, 60, -20), legB=(-60, 40, -30), lean=-80, head=-92, pony=60, arms=-75, pelvis=-68, dxy=(-8, 20)),
        # lying
        dict(legF=(-88, 18, -80), legB=(-82, 30, -60), lean=-90, head=-100, pony=70, arms=-62, pelvis=-88, dxy=(0, 0)),
        dict(legF=(-90, 8, -85), legB=(-86, 14, -75), lean=-90, head=-104, pony=75, arms=-50, pelvis=-90, dxy=(0, 0)),
    ]
    out = []
    for s in seq:
        pose = mk.pose(s["legF"], s["legB"], lean=s["lean"], head=s["head"], pony=s["pony"], arms=s["arms"], pelvis=s["pelvis"], dxy=s["dxy"])
        out.append(mk.frame(pose, center=True))
    return out

def kick(mk):
    seq = [  # chamber, extend, hold, retract   (leg F kicks, leg B is the planted leg)
        dict(legF=(-62, 105, 25), legB=(6, 10, 0), lean=-4, head=-2, pony=18, arms=-6),
        dict(legF=(-84, 6, -8), legB=(8, 14, 0), lean=-10, head=-6, pony=26, arms=-14),
        dict(legF=(-88, 2, -12), legB=(8, 16, 0), lean=-13, head=-8, pony=30, arms=-16),
        dict(legF=(-58, 70, 22), legB=(6, 12, 0), lean=-5, head=-3, pony=16, arms=-6),
    ]
    return [mk.frame(mk.pose(s["legF"], s["legB"], lean=s["lean"], head=s["head"], pony=s["pony"], arms=s["arms"])) for s in seq]

def aimdown(mk):
    out = []
    for arms, lean, head in ((12, 6, 4), (52, 12, 10)):
        pose = mk.pose((-26, 55, 18), (12, 62, 25), lean=lean, head=head, pony=lean + 20, arms=arms)
        out.append(mk.frame(pose, lift=3))
    return out

def land(mk):
    seq = [dict(legF=(-52, 105, 40), legB=(-18, 100, 40), lean=26, head=10, pony=-10, arms=22),
           dict(legF=(-30, 60, 18), legB=(0, 55, 15), lean=14, head=6, pony=2, arms=12)]
    return [mk.frame(mk.pose(s["legF"], s["legB"], lean=s["lean"], head=s["head"], pony=s["pony"], arms=s["arms"])) for s in seq]
