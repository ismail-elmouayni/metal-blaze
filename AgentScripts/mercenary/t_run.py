import os, sys
sys.path.insert(0, os.path.dirname(__file__))
import numpy as np
from PIL import Image
import rigA, gen
OUT = os.environ["OUTDIR"]
r = rigA.build_rig(); p = gen.Poser(r)
fr = gen.run_cycle(p)
def strip(frames, crop=(15, 30, 150, 178), scale=2, cols=8):
    w, h = (crop[2] - crop[0]) * scale, (crop[3] - crop[1]) * scale
    rows = (len(frames) + cols - 1) // cols
    sh = Image.new("RGB", (w * cols, h * rows), (70, 76, 88))
    for i, f in enumerate(frames):
        im = Image.fromarray(f).crop(crop).resize((w, h), Image.NEAREST); bg = Image.new("RGBA", im.size, (70, 76, 88, 255)); bg.alpha_composite(im)
        sh.paste(bg.convert("RGB"), (i % cols * w, i // cols * h))
    return sh
strip(fr, cols=4, scale=3).save(os.path.join(OUT, "stage2_run_strip.png"))
for i,f in enumerate(fr):
    a=f[...,3]>0; ys=np.nonzero(a.any(1))[0]; xs=np.nonzero(a.any(0))[0]; print(i, ys.min(), ys.max(), xs.min(), xs.max())
