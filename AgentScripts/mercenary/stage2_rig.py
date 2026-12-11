import os, sys
sys.path.insert(0, os.path.dirname(__file__))
import numpy as np
from PIL import Image, ImageDraw
import rigA, ruler
OUT = os.environ["OUTDIR"]
r = rigA.build_rig()
chk = r.render({})
print("rest identical:", (chk == r.img).all() or int((chk != r.img).any(-1).sum()))
om, leg = r.owner_map()
big = ruler.ruler(om, (40, 34, 125, 178), 6)
d = ImageDraw.Draw(big)
for n, b in r.bones.items():
    x, y = b["j"]; X, Y = (x - 40) * 6, (y - 34) * 6
    d.ellipse([X - 5, Y - 5, X + 5, Y + 5], outline=(255, 255, 255), width=2); d.text((X + 7, Y - 5), n, fill=(255, 255, 255))
ref = Image.fromarray(r.img).convert("RGBA"); bg = Image.new("RGBA", ref.size, (70, 76, 88, 255)); bg.alpha_composite(ref)
orig = bg.crop((40, 34, 125, 178)).resize((85 * 3, 144 * 3), Image.NEAREST).convert("RGB")
leg_im = Image.new("RGB", (260, 24 * len(leg) + 8), (30, 30, 34)); ld = ImageDraw.Draw(leg_im)
for i, (n, c) in enumerate(leg.items()):
    ld.rectangle([6, 8 + i * 24, 24, 24 + i * 24], fill=c); ld.text((32, 10 + i * 24), n + f"  (z {r.bones[n]['z']})", fill=(255, 255, 255))
sheet = Image.new("RGB", (big.width + 260 + 20 + orig.width, big.height), (30, 30, 34))
sheet.paste(big, (0, 0)); sheet.paste(leg_im, (big.width + 10, 0)); sheet.paste(orig, (big.width + 280, 0))
sheet.save(os.path.join(OUT, "stage2_rig.png")); print(sheet.size)
