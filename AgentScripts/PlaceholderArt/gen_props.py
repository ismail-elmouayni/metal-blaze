"""Generates ORIGINAL placeholder pixel art (Moroccan medina props, parallax silhouettes, ground tiles, stalls, icons).
All PNGs are written under Assets/_Project/Art/Sprites/<Group>/ at 32 PPU. Deterministic (fixed seeds).
Run from the project root: python AgentScripts/PlaceholderArt/gen_props.py"""
import math, os, random
from PIL import Image, ImageDraw

ROOT = 'Assets/_Project/Art/Sprites/'


def save(img, group, name):
    os.makedirs(ROOT + group, exist_ok=True)
    img.save(ROOT + group + '/' + name + '.png')


def new(w, h, fill=(0, 0, 0, 0)):
    return Image.new('RGBA', (w, h), fill)


def px(d, x, y, c):
    if 0 <= x < d.im.size[0] and 0 <= y < d.im.size[1]:
        d.point((x, y), fill=c)


BLUE = (79, 140, 196, 255); BLUE_L = (122, 178, 224, 255); BLUE_D = (52, 100, 160, 255); BLUE_DD = (36, 72, 128, 255)
SAND = (214, 176, 120, 255); SAND_L = (232, 200, 146, 255); SAND_D = (176, 132, 86, 255); SAND_DD = (132, 92, 62, 255)
TERRA = (176, 92, 60, 255); WOOD = (110, 70, 44, 255); WOOD_D = (74, 46, 30, 255); WOOD_L = (150, 100, 62, 255)
BRASS = (212, 164, 62, 255); BRASS_D = (150, 108, 36, 255)


# ---------------------------------------------------------------- zellige tile (tileable 32x32)
def zellige():
    cobalt, turq, white = (28, 70, 140, 255), (40, 160, 170, 255), (240, 236, 220, 255)
    ochre, green, grout = (224, 170, 50, 255), (30, 120, 80, 255), (20, 30, 50, 255)
    img = new(32, 32)
    p = img.load()
    for y in range(32):
        for x in range(32):
            u, v = x % 16, y % 16
            if u == 0 or v == 0:
                p[x, y] = grout
                continue
            dx, dy = u - 8, v - 8
            d = abs(dx) + abs(dy)
            if d <= 2:
                c = ochre
            elif d <= 4:
                c = white
            elif d <= 6:
                c = turq
            elif (dx == 0 or dy == 0 or abs(dx) == abs(dy)) and d <= 9:
                c = white
            elif d <= 9:
                c = cobalt
            elif d <= 12:
                c = green
            else:
                c = turq if (u + v) % 2 == 0 and d == 13 else cobalt
            p[x, y] = c
    save(img, 'Environment', 'Zellige_Tile')
    band = new(32, 16)
    bp = band.load()
    for y in range(16):
        for x in range(32):
            bp[x, y] = p[x, y + 8] if 0 < y < 15 else (ochre if y in (0, 15) else grout)
    save(band, 'Environment', 'Zellige_Band')


# ---------------------------------------------------------------- plaster wall tiles (tileable)
def plaster(name, base, light, dark, seed, trowel=True):
    rng = random.Random(seed)
    img = new(32, 32, base)
    p = img.load()
    for _ in range(26):
        x, y, w, h = rng.randrange(32), rng.randrange(32), rng.randint(2, 6), rng.randint(1, 3)
        c = light if rng.random() < 0.5 else dark
        for yy in range(h):
            for xx in range(w):
                p[(x + xx) % 32, (y + yy) % 32] = c
    if trowel:
        for _ in range(5):
            x, y, w = rng.randrange(32), rng.randrange(32), rng.randint(5, 11)
            for xx in range(w):
                p[(x + xx) % 32, y] = dark
    for _ in range(18):
        p[rng.randrange(32), rng.randrange(32)] = light
    save(img, 'Environment', name)


def ground():
    rng = random.Random(7)
    fill = new(32, 32, SAND_D)
    p = fill.load()
    for _ in range(40):
        p[rng.randrange(32), rng.randrange(32)] = SAND_DD if rng.random() < .5 else SAND
    for _ in range(4):
        x, y = rng.randrange(28), rng.randrange(32)
        for i in range(rng.randint(3, 6)):
            p[(x + i) % 32, y] = SAND_DD
    save(fill, 'Environment', 'Ground_Fill')
    top = fill.copy()
    t = top.load()
    for y in range(6):
        for x in range(32):
            t[x, y] = SAND_L if y < 4 else SAND
    for x in range(32):
        t[x, 6] = SAND_DD
        t[x, 0] = (246, 222, 170, 255)
    for _ in range(14):
        t[rng.randrange(32), rng.randrange(1, 4)] = SAND
    save(top, 'Environment', 'Ground_Top')
    pl = new(32, 16)
    d = ImageDraw.Draw(pl)
    d.rectangle([0, 0, 31, 7], fill=WOOD_L)
    d.rectangle([0, 8, 31, 9], fill=WOOD_D)
    for x in range(0, 32, 8):
        d.line([(x, 0), (x, 7)], fill=WOOD)
    d.line([(0, 0), (31, 0)], fill=(190, 140, 90, 255))
    for x in (3, 27):
        d.rectangle([x, 10, x + 1, 15], fill=WOOD_D)
    save(pl, 'Environment', 'Platform_Wood')


def crate():
    img = new(32, 32)
    d = ImageDraw.Draw(img)
    d.rectangle([0, 0, 31, 31], fill=WOOD_L, outline=WOOD_D)
    d.rectangle([3, 3, 28, 28], outline=WOOD)
    d.line([(3, 3), (28, 28)], fill=WOOD)
    d.line([(28, 3), (3, 28)], fill=WOOD)
    for c in ((1, 1), (30, 1), (1, 30), (30, 30)):
        px(d, c[0], c[1], BRASS_D)
    save(img, 'Props', 'Crate_Wood')


# ---------------------------------------------------------------- lanterns
def lanterns():
    for name, glass, hi in (('Amber', (255, 184, 64, 255), (255, 232, 150, 255)),
                            ('Red', (214, 60, 52, 255), (255, 140, 120, 255)),
                            ('Teal', (52, 190, 180, 255), (170, 240, 232, 255))):
        img = new(16, 28)
        d = ImageDraw.Draw(img)
        d.line([(7, 0), (7, 5)], fill=BRASS_D)
        d.line([(8, 0), (8, 5)], fill=BRASS)
        d.polygon([(7, 5), (8, 5), (11, 9), (4, 9)], fill=BRASS)
        d.rectangle([3, 9, 12, 9], fill=BRASS_D)
        d.polygon([(3, 10), (12, 10), (13, 16), (12, 22), (3, 22), (2, 16)], fill=glass)
        d.rectangle([5, 11, 6, 20], fill=hi)
        for x in (3, 7, 8, 12):
            d.line([(x, 10), (x, 22)], fill=BRASS_D)
        d.rectangle([3, 22, 12, 23], fill=BRASS)
        d.polygon([(4, 24), (11, 24), (8, 27), (7, 27)], fill=BRASS_D)
        save(img, 'Props', 'Lantern_' + name)


# ---------------------------------------------------------------- hanging carpets
def carpets():
    pals = (('Red', (150, 36, 40, 255), (230, 190, 90, 255), (240, 232, 210, 255)),
            ('Blue', (36, 70, 140, 255), (240, 200, 70, 255), (230, 120, 70, 255)),
            ('Green', (30, 100, 80, 255), (230, 170, 60, 255), (240, 232, 210, 255)))
    for name, base, accent, light in pals:
        img = new(32, 50)
        d = ImageDraw.Draw(img)
        d.rectangle([0, 0, 31, 2], fill=WOOD_D)
        d.rectangle([1, 3, 30, 43], fill=base)
        d.rectangle([3, 5, 28, 41], outline=accent)
        d.rectangle([5, 7, 26, 39], outline=light)
        cx, cy = 15.5, 23
        for y in range(8, 39):
            for x in range(6, 26):
                dd = abs(x - cx) + abs(y - cy) * 0.8
                if dd < 3:
                    px(d, x, y, accent)
                elif dd < 6 and int(dd) % 2 == 0:
                    px(d, x, y, light)
                elif dd < 9 and (x + y) % 2 == 0:
                    px(d, x, y, accent)
        for x in range(1, 31, 3):
            d.line([(x, 44), (x, 48)], fill=light)
        save(img, 'Props', 'Carpet_' + name)


# ---------------------------------------------------------------- stalls
def stalls():
    cream = (240, 226, 196, 255)

    def awning(d, x0, x1, y0, y1, c1, c2):
        for x in range(x0, x1 + 1):
            c = c1 if ((x - x0) // 5) % 2 == 0 else c2
            d.line([(x, y0), (x, y1)], fill=c)
        for x in range(x0, x1 + 1, 5):
            d.rectangle([x, y1, min(x + 4, x1), y1 + 1], fill=c1 if ((x - x0) // 5) % 2 == 0 else c2)

    img = new(64, 52)
    d = ImageDraw.Draw(img)
    d.rectangle([5, 8, 7, 51], fill=WOOD_D)
    d.rectangle([56, 8, 58, 51], fill=WOOD_D)
    awning(d, 2, 61, 2, 16, TERRA, cream)
    d.rectangle([4, 30, 59, 51], fill=WOOD_L, outline=WOOD_D)
    for x in range(10, 58, 9):
        d.line([(x, 31), (x, 50)], fill=WOOD)
    for i, c in enumerate(((230, 120, 40, 255), (120, 170, 50, 255), (200, 50, 40, 255), (240, 190, 50, 255))):
        for k in range(3):
            d.ellipse([9 + i * 12 + k * 3, 25 - (k % 2), 13 + i * 12 + k * 3, 29 - (k % 2)], fill=c)
    save(img, 'Props', 'Stall_Intact')
    br = new(64, 52)
    d = ImageDraw.Draw(br)
    d.rectangle([5, 30, 7, 51], fill=WOOD_D)
    d.polygon([(8, 34), (40, 44), (58, 51), (8, 51)], fill=cream, outline=TERRA)
    d.polygon([(12, 36), (22, 40), (14, 44)], fill=TERRA)
    d.rectangle([4, 44, 24, 51], fill=WOOD_L, outline=WOOD_D)
    d.polygon([(40, 51), (60, 51), (56, 46), (46, 47)], fill=WOOD_L, outline=WOOD_D)
    rng = random.Random(3)
    for _ in range(9):
        px(d, rng.randrange(8, 60), rng.randrange(46, 52), (230, 120, 40, 255))
    save(br, 'Props', 'Stall_Broken')


def alert_icon():
    img = new(16, 16)
    d = ImageDraw.Draw(img)
    d.ellipse([1, 1, 14, 14], fill=(250, 220, 60, 255), outline=(30, 20, 10, 255))
    d.rectangle([7, 4, 8, 9], fill=(30, 20, 10, 255))
    d.rectangle([7, 11, 8, 12], fill=(30, 20, 10, 255))
    save(img, 'UI', 'Icon_Alert')


# ---------------------------------------------------------------- parallax silhouettes
def palm(d, cx, base_y, h, col):
    top = base_y - h
    for t in range(h):
        x = cx + int(math.sin(t / h * 1.6) * h * 0.12)
        y = base_y - t
        w = 2 if t < h * 0.6 else 1
        d.rectangle([x, y, x + w, y], fill=col)
    tx = cx + int(math.sin(1.6) * h * 0.12)
    ty = top
    for ang in (-170, -150, -125, -95, -65, -35, -10, 15, 190):
        a = math.radians(ang)
        L = h * 0.5
        for i in range(int(L * 2)):
            t = i / (L * 2)
            x = tx + math.cos(a) * L * t
            y = ty + math.sin(a) * L * t + (t * t) * L * 0.9
            d.rectangle([int(x), int(y), int(x) + 1, int(y) + (1 if t < .7 else 0)], fill=col)


def minaret(d, cx, base_y, h, w, col, accent=None):
    d.rectangle([cx - w // 2, base_y - h, cx + w // 2, base_y], fill=col)
    for yy in (0.62, 0.9):
        y = int(base_y - h * yy)
        d.rectangle([cx - w // 2 - 2, y, cx + w // 2 + 2, y + 2], fill=col)
    ty = base_y - h
    d.rectangle([cx - w // 2 + 1, ty - 8, cx + w // 2 - 1, ty], fill=col)
    d.polygon([(cx - w // 2, ty - 8), (cx + w // 2, ty - 8), (cx, ty - 8 - w)], fill=col)
    d.line([(cx, ty - 8 - w), (cx, ty - 14 - w)], fill=col)
    if accent:
        d.rectangle([cx - w // 2, base_y - int(h * 0.75), cx + w // 2, base_y - int(h * 0.7)], fill=accent)


def parallax():
    bands = [(66, 108, 176), (92, 134, 196), (128, 164, 212), (172, 190, 214), (222, 204, 184), (244, 200, 140), (250, 176, 112)]
    bayer = [[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]
    sky = new(640, 360, (0, 0, 0, 255))
    p = sky.load()
    for y in range(360):
        t = y / 359 * (len(bands) - 1)
        i = min(int(t), len(bands) - 2)
        f = t - i
        for x in range(640):
            c = bands[i + 1] if f > (bayer[y % 4][x % 4] + .5) / 16 else bands[i]
            p[x, y] = c + (255,)
    d = ImageDraw.Draw(sky)
    d.ellipse([456, 86, 520, 150], fill=(252, 232, 190, 255))
    d.ellipse([468, 98, 508, 138], fill=(255, 244, 214, 255))
    save(sky, 'Parallax', 'Sky_Dusk')

    rng = random.Random(11)
    far = new(640, 200)
    d = ImageDraw.Draw(far)
    col = (150, 160, 196, 255)
    hi = (172, 180, 208, 255)
    d.rectangle([0, 176, 639, 199], fill=col)
    x = 4
    while x < 620:
        w = rng.randint(24, 56)
        h = rng.randint(20, 62)
        d.rectangle([x, 176 - h, x + w, 176], fill=col)
        for wx in range(x + 4, x + w - 4, 8):
            if rng.random() < .5:
                d.rectangle([wx, 176 - h + 6, wx + 2, 176 - h + 9], fill=hi)
        if rng.random() < .4:
            d.pieslice([x + 2, 176 - h - w // 2 + 2, x + w - 2, 176 - h + w // 2 + 2], 180, 360, fill=col)
        x += w + rng.randint(2, 12)
    for mx, mh in ((70, 120), (250, 140), (430, 110), (574, 130)):
        minaret(d, mx, 176, mh, 9, col)
    save(far, 'Parallax', 'Far_Skyline')

    mid = new(640, 260)
    d = ImageDraw.Draw(mid)
    cols = [((78, 108, 158, 255), (96, 128, 178, 255)), ((140, 108, 108, 255), (160, 124, 122, 255)), ((62, 90, 140, 255), (80, 110, 160, 255))]
    gy = 236
    d.rectangle([0, gy, 639, 259], fill=cols[0][0])
    x = 0
    while x < 640:
        w = min(rng.randint(48, 96), 640 - x)
        h = rng.randint(60, 120)
        body, lit = rng.choice(cols)
        d.rectangle([x, gy - h, x + w - 1, gy], fill=body)
        d.rectangle([x, gy - h, x + w - 1, gy - h + 2], fill=lit)
        for cx in range(x + 2, x + w - 5, 8):
            d.rectangle([cx, gy - h - 4, cx + 3, gy - h], fill=body)
        for wx in range(x + 10, x + w - 14, 24):
            wy = gy - h + 14
            d.rectangle([wx, wy + 4, wx + 7, wy + 16], fill=(30, 36, 66, 255))
            d.pieslice([wx, wy, wx + 7, wy + 8], 180, 360, fill=(30, 36, 66, 255))
            if rng.random() < .35:
                d.rectangle([wx + 2, wy + 8, wx + 5, wy + 12], fill=(250, 196, 90, 255))
        x += w
    for mx, mh in ((120, 170), (360, 150), (560, 180)):
        minaret(d, mx, gy - 40, mh, 13, (58, 80, 128, 255), (60, 150, 140, 255))
    for px_ in (30, 200, 300, 470, 610):
        palm(d, px_, gy, rng.randint(64, 90), (40, 56, 90, 255))
    save(mid, 'Parallax', 'Mid_Medina')

    mn = new(40, 150)
    d = ImageDraw.Draw(mn)
    minaret(d, 20, 149, 120, 14, (46, 56, 92, 255))
    save(mn, 'Parallax', 'Minaret_Silhouette')
    pm = new(72, 112)
    d = ImageDraw.Draw(pm)
    palm(d, 30, 111, 70, (46, 56, 92, 255))
    save(pm, 'Parallax', 'Palm_Silhouette')


if __name__ == '__main__':
    zellige()
    plaster('Wall_Chefchaouen', BLUE, BLUE_L, BLUE_D, 1)
    plaster('Wall_ChefchaouenDark', BLUE_D, BLUE, BLUE_DD, 2)
    plaster('Wall_Sand', SAND, SAND_L, SAND_D, 3)
    ground()
    crate()
    lanterns()
    carpets()
    stalls()
    alert_icon()
    parallax()
    print('props generated')
