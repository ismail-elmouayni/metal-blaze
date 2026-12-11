import numpy as np
from PIL import Image, ImageDraw
def ruler(arr, box, scale, step=10, bones=None):
    x0, y0, x1, y1 = box
    im = Image.fromarray(arr[y0:y1, x0:x1]).convert("RGBA")
    bg = Image.new("RGBA", im.size, (70, 76, 88, 255)); bg.alpha_composite(im)
    big = bg.resize((im.width * scale, im.height * scale), Image.NEAREST).convert("RGB")
    d = ImageDraw.Draw(big)
    for x in range((x0 // step + 1) * step, x1, step):
        X = (x - x0) * scale; d.line([(X, 0), (X, big.height)], fill=(0, 255, 255) if x % 50 == 0 else (60, 140, 160)); d.text((X + 2, 2), str(x), fill=(255, 255, 0))
    for y in range((y0 // step + 1) * step, y1, step):
        Y = (y - y0) * scale; d.line([(0, Y), (big.width, Y)], fill=(0, 255, 255) if y % 50 == 0 else (60, 140, 160)); d.text((2, Y + 2), str(y), fill=(255, 255, 0))
    return big
