"""Finds the white 1px frame boxes in the Open Gunner sheets (analysis helper for gen_art.py)."""
import numpy as np
from PIL import Image
from scipy import ndimage

def find_boxes(path, min_w=20, min_h=20, max_fill=0.25):
    a = np.array(Image.open(path).convert('RGBA'))
    white = (a[:, :, 0] == 255) & (a[:, :, 1] == 255) & (a[:, :, 2] == 255)
    lab, n = ndimage.label(white, structure=np.ones((3, 3)))
    boxes = []
    for i, sl in enumerate(ndimage.find_objects(lab), start=1):
        h = sl[0].stop - sl[0].start; w = sl[1].stop - sl[1].start
        if w < min_w or h < min_h: continue
        fill = (lab[sl] == i).sum() / float(w * h)
        if fill > max_fill: continue
        boxes.append((sl[1].start, sl[0].start, w, h, i))
    return a, lab, boxes

if __name__ == '__main__':
    import sys
    for f in ['OpenGunnerHeroVer2', 'OpenGunnerEnemySoldier_0', 'OpenGunnerMechs']:
        a, lab, b = find_boxes('Assets/ThirdParty/OGA_OpenGunner/' + f + '.png')
        print(f, len(b))
        for x in sorted(b, key=lambda t: (t[1] // 20, t[0]))[:80]: print('  ', x[:4])
