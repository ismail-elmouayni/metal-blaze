import sys, os
sys.path.insert(0, os.path.dirname(__file__))
import numpy as np
from PIL import Image
import process as P
cells, _ = P.build()
out = os.environ["OUTDIR"]
def gif(name, imgs, delay, scale=3):
    crop = (10, 30, 150, 180)
    fr = []
    for im in imgs:
        t = im.crop(crop); bg = Image.new("RGBA", t.size, (92, 104, 120, 255))
        bg.alpha_composite(t)
        fr.append(bg.convert("RGB").resize((t.width * scale, t.height * scale), Image.NEAREST))
    fr[0].save(os.path.join(out, name), save_all=True, append_images=fr[1:], duration=delay, loop=0)
gif("stage1_run.gif", [c["cell"] for c in cells["run"]], 90)
gif("stage1_idle.gif", [c["cell"] for c in cells["idle"]] + [c["cell"] for c in cells["idle"]][-2:0:-1], 140)
# metrics
for k in ("run", "walk", "idle"):
    r = []
    for c in cells[k]:
        a = np.array(c["cell"])[..., 3] > 0; ys, xs = np.nonzero(a)
        r.append((int(ys.min()), int(ys.max()), int(xs.min()), int(xs.max())))
    print(k, r)
