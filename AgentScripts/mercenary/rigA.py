"""Rig built on walk frame 2 (clean SMG hold, visible ponytail, clearly separated legs)."""
import numpy as np
from rigl import Rig, poly_mask, XX, YY, H, W
import cache

def build_rig(img=None, name="walk2"):
    d, pal = cache.get()
    img = d["walk"][2]["cell"] if img is None else img
    img = img.copy()
    reg = img[66:72, 60:71]
    wh = (reg[..., 3] > 0) & (reg[..., :3].min(-1) > 150)
    reg[..., :3][wh] = (87, 73, 54)      # white nape-tie strip floats away when the ponytail swings
    r = Rig(img)
    P = poly_mask
    pony = P([(56, 50), (72, 50), (72, 60), (70, 66), (56, 66)])
    head = P([(64, 28), (116, 28), (116, 67), (64, 67)])
    arms = P([(80, 86), (112, 86), (112, 115), (86, 115), (80, 100)]) | P([(52, 85), (82, 85), (82, 99), (52, 99)])
    pelv = (YY >= 100) & (YY < 109)
    pouch = P([(56, 100), (69, 100), (69, 129), (56, 129)])
    B = (XX < 78); F = ~B
    low = YY >= 109
    KB, KF = 134, 134
    r.bone("pony", "head", 72, 58, 7.6, pony)
    r.bone("head", "torso", 82, 66, 10, head)
    r.bone("arms", "torso", 76, 78, 9, arms)
    r.bone("footB", "shinB", 56, 156, 1, low & B & (YY >= 157))
    r.bone("shinB", "thighB", 67, 138, 2, low & B & (YY >= KB) & (YY < 157))
    r.bone("thighB", "pelvis", 74, 112, 3, (low & B & (YY < KB)) | pouch)
    r.bone("footF", "shinF", 88, 157, 4, low & F & (YY >= 157))
    r.bone("shinF", "thighF", 88, 137, 5, low & F & (YY >= KF) & (YY < 157))
    r.bone("thighF", "pelvis", 80, 112, 6, low & F & (YY < KF))
    r.bone("pelvis", None, 78, 110, 7, pelv)
    r.bone("torso", "pelvis", 78, 106, 8, np.ones((H, W), bool))
    r.finish("torso")
    fore = (P([(52, 85), (82, 85), (82, 99), (52, 99)]) | P([(80, 86), (91, 86), (91, 106), (80, 106)])) & r.bones["arms"]["own"]
    r.bones["torso"]["layer"] = r.bones["torso"]["layer"] | fore    # keeps the jacket filled when the arms swing away
    return r

REST = dict(thighB=15.1, shinB=31.4, thighF=-17.7, shinF=0.0)   # absolute direction, deg clockwise from straight down
