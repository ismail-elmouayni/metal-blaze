"""Gait generators driving skin.Skin. Pose guides: reference run frames + Gemini GIF (lean, stride width, knee lift)."""
import numpy as np
import skin as SK

def interp(keys, t):
    n = len(keys); t = (t % 1.0) * n; i = int(np.floor(t)) % n; f = t - np.floor(t)
    return keys[i] + (keys[(i + 1) % n] - keys[i]) * f

def to_local(sk, world):
    """world angle dict (missing bones inherit parent) -> local angle dict for Skin.mats."""
    w = {}
    for i, n in enumerate(sk.names):
        p = sk.parent[i]
        w[n] = world.get(n, w[sk.names[p]] if p >= 0 else 0.0)
    loc = {}
    for i, n in enumerate(sk.names):
        p = sk.parent[i]
        loc[n] = w[n] - (w[sk.names[p]] if p >= 0 else 0.0)
    return loc

def leg_world(side, thigh_abs, flex, foot_abs):
    R = SK.REST
    t = thigh_abs - R["thigh" + side]; s = thigh_abs + flex - R["shin" + side]
    return {"thigh" + side: t, "shin" + side: s, "foot" + side: foot_abs}

def make_pose(sk, N, B, lean, head, hair, arms, spine_twist=0.0, pelvis=0.0, dxy=(0, 0)):
    """N = near leg (thigh_abs, flex, foot_abs), B = far leg. All angles in degrees, world frame."""
    world = {"pelvis": pelvis, "spine": lean + spine_twist, "head": head, "hair": hair, "arms": arms}
    world.update(leg_world("N", *N)); world.update(leg_world("B", *B))
    loc = to_local(sk, world); loc["root"] = dxy
    return loc

VARIANTS = {
    # A: tactical run - gun carried at the chest, moderate lean and stride
    "A": dict(thigh=[-36, -24, -2, 20, 28, 6, -24, -38], flex=[12, 28, 14, 12, 26, 95, 92, 44], foot=[-8, 0, 0, 10, 28, 36, 24, 5],
              lean=10, lean_amp=1.2, arms=-14, arms_amp=2.0, head=0.4, bob=[3, 4, 0, 0, 3, 4, 0, 0], lift=[0, 0, 0, 1, 0, 0, 0, 1],
              twist=0.0, hair_amp=6, pelvis_amp=0.0),
    # B: arcade sprint - strong lean, wide stride, high knee, gun pushed forward, short flight phases
    "B": dict(thigh=[-40, -27, -3, 22, 34, 8, -28, -42], flex=[8, 34, 16, 10, 24, 118, 108, 52], foot=[-12, 0, 0, 14, 34, 46, 30, 6],
              lean=19, lean_amp=1.5, arms=-30, arms_amp=2.5, head=0.45, bob=[4, 5, 0, -1, 4, 5, 0, -1], lift=[0, 0, 0, 3, 0, 0, 0, 3],
              twist=0.0, hair_amp=8, pelvis_amp=0.0),
    # C: sprint with torso twist - counter-rotating shoulders against hips, gun low-ready that pumps with the stride
    "C": dict(thigh=[-38, -26, -2, 24, 34, 8, -28, -40], flex=[10, 30, 15, 12, 26, 112, 104, 50], foot=[-10, 0, 0, 12, 32, 42, 28, 5],
              lean=14, lean_amp=2.0, arms=-18, arms_amp=6.0, head=0.4, bob=[3, 4, 0, -2, 3, 4, 0, -2], lift=[0, 0, 0, 3, 0, 0, 0, 3],
              twist=5.0, hair_amp=7, pelvis_amp=4.0),
    # W: walk with the same skeleton (8 frames, little lean, short stride, gun low-ready)
    "W": dict(thigh=[-22, -14, 0, 14, 20, 6, -10, -24], flex=[6, 14, 8, 8, 14, 52, 40, 20], foot=[-8, 0, 0, 10, 22, 22, 12, 0],
              lean=3, lean_amp=0.8, arms=2, arms_amp=1.0, head=0.4, bob=[2, 2, 0, 0, 2, 2, 0, 0], lift=[0] * 8,
              twist=0.0, hair_amp=4, pelvis_amp=0.0),
}

def frame_params(v, k, n=8):
    ph = k / n
    P = VARIANTS[v]
    lean = P["lean"] + P["lean_amp"] * np.sin(2 * np.pi * (2 * ph - .1))
    arms = P["arms"] + P["arms_amp"] * np.sin(2 * np.pi * (2 * ph - .3))
    hair = lean * P["head"] + P["hair_amp"] * np.sin(2 * np.pi * (2 * ph - .45))
    twist = P["twist"] * np.sin(2 * np.pi * ph + .6)
    pel = P["pelvis_amp"] * np.sin(2 * np.pi * ph)
    return dict(lean=lean, arms=arms + (-twist if P["twist"] else 0), head=lean * P["head"], hair=hair, twist=twist, pelvis=pel)

def build(sk, v, n=8):
    P = VARIANTS[v]; frames = []; flex_used = []; self_poses = []
    # body height reference: passing frame with a straight support leg
    def pose(k, fx, supN):
        ph = k / n; fp = frame_params(v, k, n)
        a = [interp(P["thigh"], ph), interp(P["flex"], ph), interp(P["foot"], ph)]
        b = [interp(P["thigh"], ph + .5), interp(P["flex"], ph + .5), interp(P["foot"], ph + .5)]
        (a if supN else b)[1] = fx
        return make_pose(sk, tuple(a), tuple(b), fp["lean"], fp["head"], fp["hair"], fp["arms"], fp["twist"], fp["pelvis"])
    ref = SK.top_of(sk.render(pose(2, 14, True)))
    for k in range(n):
        supN = (k < n // 2)
        lift = P["lift"][k]
        target = ref + P["bob"][k]
        best = None
        for fx in range(0, 91, 3):
            img = sk.render(pose(k, fx, supN), lift=lift)
            e = abs(SK.top_of(img) - target)
            if best is None or e < best[0]: best = (e, fx, img)
        frames.append(sk.render(pose(k, best[1], supN), lift=lift, sc=4)); flex_used.append(best[1]); self_poses.append((pose(k, best[1], supN), sk.last_shift))
    build.poses = self_poses
    return frames, flex_used
