"""Upper-body donor for aim-up: aimup frame 0 (gun raised), rigid torso+head+gun, aligned to rig A's waist."""
import numpy as np
from rigl import Rig, poly_mask, XX, YY, H, W
import cache

SHIFT = (-2, -2)
def build_rig_u(idx=0):
    d, _ = cache.get()
    src = d["aimup"][idx]["cell"]
    img = np.zeros_like(src)
    dx, dy = SHIFT
    img[max(dy, 0):H + min(dy, 0), max(dx, 0):W + min(dx, 0)] = src[max(-dy, 0):H - max(dy, 0), max(-dx, 0):W - max(dx, 0)]
    # remove the donor's legs/pelvis: keep everything above the belt (y < 111 after shift)
    r = Rig(img)
    r.bone("torso", None, 78, 106, 8, YY < 111)
    r.finish("torso")
    for k in ("own", "layer"): r.bones["torso"][k] = r.bones["torso"][k] & (YY < 111)
    return r
