import os, sys, pickle
sys.path.insert(0, os.path.dirname(__file__))
import numpy as np
from PIL import Image, ImageDraw
import view, cache
OUT = os.environ["OUTDIR"]
res = pickle.load(open(os.path.join(os.path.dirname(__file__), "_res.pkl"), "rb"))
d, _ = cache.get()
ref = lambda k, i: d[k][i]["cell"]
old = view.old_sheet([11, 12, 13, 14, 15])
# run strip: new (top, 8) vs old in-game (bottom)
new_run = view.strip(res["run"], cols=8, scale=2, labels=[f"run{i}" for i in range(8)])
old_row = view.strip(old, cols=8, scale=2, labels=[f"OLD tactical_{11+i}" for i in range(5)])
sh = Image.new("RGB", (new_run.width, new_run.height + old_row.height + 6), (30, 30, 34)); sh.paste(new_run, (0, 0)); sh.paste(old_row, (0, new_run.height + 6))
sh.save(os.path.join(OUT, "stage2_run_strip.png"))
# all generated
rows = [("run (8)", res["run"], [ref("run", 3)], ["ref run3"]),
        ("runup (8)", res["runup"], [ref("aimup", 0)], ["donor aimup0"]),
        ("walkup (6)", res["walkup"], [ref("walk", 2)], ["donor walk2"]),
        ("death (6)", res["death"], [ref("hit", 4)], ["ref hit4"]),
        ("kick (4)", res["kick"], [ref("knife", 1)], ["ref knife1"]),
        ("aimdown (2)", res["aimdown"], [ref("jump", 4)], ["ref jump4"]),
        ("land (2)", res["land"], [ref("crouch", 0)], ["ref crouch0"])]
crop = (10, 30, 155, 178); sc = 2; w, h = 145 * sc, 148 * sc; cols = 10
img = Image.new("RGB", (w * cols, (h + 14) * len(rows)), (30, 30, 34)); dr = ImageDraw.Draw(img)
for r, (name, frames, refs, rl) in enumerate(rows):
    dr.text((4, r * (h + 14) + 1), name, fill=(255, 255, 0))
    y = r * (h + 14) + 14
    strip = view.strip(frames, cols=len(frames), scale=sc, labels=[f"{name.split()[0]}{i}" for i in range(len(frames))])
    img.paste(strip, (0, y))
    for j, rf in enumerate(refs):
        t = view.strip([rf], cols=1, scale=sc, labels=["REF " + rl[j]])
        img.paste(t, (9 * w, y))
img.save(os.path.join(OUT, "stage2_new.png")); print(img.size)
view.gif(res["run"], os.path.join(OUT, "stage2_run.gif"), 85)
view.gif(res["runup"], os.path.join(OUT, "stage2_runup.gif"), 85)
view.gif(res["walkup"], os.path.join(OUT, "stage2_walkup.gif"), 110)
view.gif(res["death"], os.path.join(OUT, "stage2_death.gif"), 140, crop=(0, 60, 160, 180))
view.gif(res["kick"], os.path.join(OUT, "stage2_kick.gif"), 110)
