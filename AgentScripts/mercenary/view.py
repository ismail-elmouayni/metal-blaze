import os, sys, pickle
sys.path.insert(0, os.path.dirname(__file__))
import numpy as np
from PIL import Image, ImageDraw
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
BG = (70, 76, 88)
def strip(frames, crop=(10, 30, 155, 178), scale=2, cols=8, labels=None, extra=None):
    w, h = (crop[2] - crop[0]) * scale, (crop[3] - crop[1]) * scale
    rows = (len(frames) + cols - 1) // cols
    sh = Image.new("RGB", (w * cols, h * rows), BG); d = ImageDraw.Draw(sh)
    for i, f in enumerate(frames):
        im = Image.fromarray(f).crop(crop).resize((w, h), Image.NEAREST)
        bg = Image.new("RGBA", im.size, BG + (255,)); bg.alpha_composite(im)
        x, y = i % cols * w, i // cols * h
        sh.paste(bg.convert("RGB"), (x, y))
        d.text((x + 3, y + 2), labels[i] if labels else str(i), fill=(255, 255, 0))
    return sh
def gif(frames, path, delay=90, scale=3, crop=(10, 30, 155, 178), bg=(92, 104, 120)):
    fr = []
    for f in frames:
        im = Image.fromarray(f).crop(crop); b = Image.new("RGBA", im.size, bg + (255,)); b.alpha_composite(im)
        fr.append(b.convert("RGB").resize((im.width * scale, im.height * scale), Image.NEAREST))
    fr[0].save(path, save_all=True, append_images=fr[1:], duration=delay, loop=0)
def old_sheet(idx):
    im = Image.open(os.path.join(ROOT, "Assets/_Project/Art/Sprites/Characters/TacticalSoldier.png")).convert("RGBA")
    return [np.array(im.crop((i % 8 * 160, i // 8 * 180, i % 8 * 160 + 160, i // 8 * 180 + 180))) for i in idx]
