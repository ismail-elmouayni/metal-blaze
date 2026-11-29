"""Original pixel art for Metal Blitz (projectiles, VFX frames, pickup icons, prisoner, UI icons, title logo helper).
All drawn procedurally here (no third-party content). Run from the project root:  python AgentScripts/PlaceholderArt/gen_art2.py
Outputs PNGs under Assets/_Project/Art/Sprites/{Projectiles,VFX,Pickups,Characters,UI}. Sliced/imported by AgentScripts/ArtPass.cs.
Sheets are uniform grids; cell sizes are mirrored in ArtPass.cs (Sheets table)."""
import os
from PIL import Image

OUT = 'Assets/_Project/Art/Sprites/'
for d in ('Projectiles', 'VFX', 'Pickups', 'Characters', 'UI'):
    os.makedirs(OUT + d, exist_ok=True)

K = (20, 14, 12, 255)   # outline


def canvas(w, h):
    return Image.new('RGBA', (w, h), (0, 0, 0, 0))


def px(im, x, y, c):
    if 0 <= x < im.width and 0 <= y < im.height:
        im.putpixel((x, y), c)


def rect(im, x, y, w, h, c):
    for j in range(h):
        for i in range(w):
            px(im, x + i, y + j, c)


def disc(im, cx, cy, r, c):
    for j in range(-r, r + 1):
        for i in range(-r, r + 1):
            if i * i + j * j <= r * r + r * 0.6:
                px(im, cx + i, cy + j, c)


def outline(im, c=K):
    """1px outline around opaque pixels (drawn on a copy so it never overwrites art)."""
    src = im.copy()
    for y in range(im.height):
        for x in range(im.width):
            if src.getpixel((x, y))[3] == 0:
                for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    nx, ny = x + dx, y + dy
                    if 0 <= nx < im.width and 0 <= ny < im.height and src.getpixel((nx, ny))[3] > 0:
                        im.putpixel((x, y), c)
                        break


def sheet(frames, cw, ch, cols=None):
    cols = cols or len(frames)
    rows = (len(frames) + cols - 1) // cols
    s = canvas(cw * cols, ch * rows)
    for i, f in enumerate(frames):
        s.alpha_composite(f, ((i % cols) * cw, (i // cols) * ch))
    return s


def save(im, rel):
    im.save(OUT + rel)
    print('wrote', rel, im.size)


# 3x5 pixel font for crate letters
FONT = {
    'H': ['101', '101', '111', '101', '101'], 'S': ['111', '100', '111', '001', '111'],
    'R': ['110', '101', '110', '101', '101'], '1': ['010', '110', '010', '010', '111'],
    'U': ['101', '101', '101', '101', '111'], 'P': ['111', '101', '111', '100', '100'],
    'G': ['011', '100', '101', '101', '011'],
}


def glyph(im, ch, x, y, c, scale=1):
    for j, row in enumerate(FONT[ch]):
        for i, bit in enumerate(row):
            if bit == '1':
                rect(im, x + i * scale, y + j * scale, scale, scale, c)


# ---------------- projectiles ----------------
def bullet(w, h, core, tail):
    im = canvas(w, h)
    rect(im, 0, 1, w - 1, h - 2, tail)
    rect(im, w // 2, 0, w - w // 2, h, core)
    px(im, w - 1, 0, (0, 0, 0, 0)); px(im, w - 1, h - 1, (0, 0, 0, 0))
    return im


save(bullet(12, 4, (255, 250, 190, 255), (255, 170, 40, 255)), 'Projectiles/Bullet_Player.png')
save(bullet(10, 4, (255, 190, 190, 255), (230, 50, 50, 255)), 'Projectiles/Bullet_Enemy.png')

p = canvas(6, 6); disc(p, 3, 3, 2, (255, 200, 70, 255)); px(p, 2, 2, (255, 250, 200, 255)); save(p, 'Projectiles/Pellet.png')

r = canvas(24, 9)
rect(r, 4, 2, 15, 5, (190, 195, 205, 255)); rect(r, 4, 2, 15, 1, (235, 238, 245, 255)); rect(r, 4, 6, 15, 1, (110, 115, 130, 255))
rect(r, 19, 3, 3, 3, (215, 60, 50, 255)); px(r, 22, 4, (215, 60, 50, 255))
rect(r, 6, 0, 3, 2, (150, 60, 50, 255)); rect(r, 6, 7, 3, 2, (150, 60, 50, 255))   # fins
rect(r, 0, 3, 4, 3, (255, 190, 50, 255)); rect(r, 1, 4, 2, 1, (255, 250, 200, 255))  # exhaust
save(r, 'Projectiles/Rocket.png')


def grenade(body, hi):
    g = canvas(10, 10)
    disc(g, 5, 6, 3, body); px(g, 4, 5, hi); px(g, 4, 4, hi)
    rect(g, 4, 1, 3, 2, (170, 170, 175, 255)); px(g, 7, 1, (230, 200, 60, 255))
    outline(g)
    return g


save(grenade((95, 120, 70, 255), (150, 180, 110, 255)), 'Projectiles/Grenade_Player.png')
save(grenade((130, 70, 70, 255), (190, 120, 110, 255)), 'Projectiles/Grenade_Enemy.png')

sh = canvas(16, 16)
disc(sh, 8, 8, 6, (60, 52, 55, 255)); disc(sh, 8, 8, 3, (230, 120, 40, 255)); disc(sh, 8, 8, 1, (255, 235, 150, 255))
outline(sh)
save(sh, 'Projectiles/Shell_Boss.png')

# ---------------- VFX ----------------
def star(size, rad, cols, spikes):
    im = canvas(size, size)
    c = size // 2
    disc(im, c, c, rad, cols[0])
    disc(im, c, c, max(1, rad - 2), cols[1])
    for (dx, dy, ln) in spikes:
        for k in range(ln):
            px(im, c + dx * (rad + k), c + dy * (rad + k), cols[0])
    return im


# muzzle flash: 3 frames, 24x16, pivot left-centre (flash points right)
mf = []
for i, (ln, hh) in enumerate(((10, 3), (14, 4), (8, 2))):
    f = canvas(24, 16)
    for x in range(ln):
        hgt = max(1, int(hh * (1 - x / (ln + 2)) + 0.5))
        rect(f, x, 8 - hgt, 1, hgt * 2, (255, 190, 50, 255))
        rect(f, x, 8 - max(0, hgt - 1), 1, max(0, hgt - 1) * 2 or 1, (255, 245, 190, 255))
    mf.append(f)
save(sheet(mf, 24, 16), 'VFX/MuzzleFlash.png')

hs = []
for rad in (2, 4, 3):
    f = canvas(16, 16)
    for k in range(rad + 2):
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (-1, -1), (1, -1), (-1, 1)):
            px(f, 8 + dx * (k + 1), 8 + dy * (k + 1), (255, 245, 170, 255) if k < rad else (255, 160, 40, 255))
    disc(f, 8, 8, 1, (255, 255, 255, 255))
    hs.append(f)
save(sheet(hs, 16, 16), 'VFX/HitSpark.png')


def puff(size, radii, col, hi):
    frames = []
    for i, r in enumerate(radii):
        f = canvas(size, size)
        disc(f, size // 2, size - r - 1, r, col)
        disc(f, size // 2 - r // 2, size - r - 1 - r // 3, max(1, r // 2), hi)
        # fade by dropping pixels
        if i >= len(radii) - 2:
            for y in range(size):
                for x in range(size):
                    if (x + y) % 2 == 0 and f.getpixel((x, y))[3] > 0:
                        f.putpixel((x, y), (0, 0, 0, 0))
        frames.append(f)
    return frames


save(sheet(puff(24, (4, 6, 8, 9, 10), (215, 190, 150, 235), (240, 225, 195, 235)), 24, 24), 'VFX/Dust.png')
save(sheet(puff(32, (6, 9, 11, 13, 14), (225, 120, 40, 235), (250, 190, 90, 235)), 32, 32), 'VFX/SpiceCloud.png')

sm = canvas(32, 32)
for ring in (14, 15):
    for a in range(360):
        import math
        px(sm, 16 + int(round(math.cos(math.radians(a)) * ring)), 16 + int(round(math.sin(math.radians(a)) * ring)), (255, 60, 50, 255))
rect(sm, 15, 2, 2, 6, (255, 60, 50, 255)); rect(sm, 15, 24, 2, 6, (255, 60, 50, 255))
rect(sm, 2, 15, 6, 2, (255, 60, 50, 255)); rect(sm, 24, 15, 6, 2, (255, 60, 50, 255))
save(sm, 'VFX/ShellMarker.png')

cs = canvas(4, 2); rect(cs, 0, 0, 4, 2, (220, 175, 60, 255)); rect(cs, 0, 0, 4, 1, (250, 225, 130, 255)); save(cs, 'VFX/Casing.png')

# ---------------- pickups (24x24, pivot centre) ----------------
def crate(letter, band):
    im = canvas(24, 24)
    rect(im, 2, 4, 20, 16, (88, 100, 70, 255))
    rect(im, 2, 4, 20, 2, (120, 135, 96, 255))
    rect(im, 2, 18, 20, 2, (60, 70, 50, 255))
    rect(im, 2, 11, 20, 2, band)
    outline(im)
    glyph(im, letter, 8, 6, (250, 240, 200, 255), 2) if False else None
    # letter on a light plate
    rect(im, 8, 6, 8, 12, (240, 232, 200, 255))
    glyph(im, letter, 9, 8, (40, 36, 34, 255), 2)
    outline(im)
    return im


save(crate('H', (230, 190, 50, 255)), 'Pickups/Icon_HeavyMG.png')
save(crate('S', (215, 100, 40, 255)), 'Pickups/Icon_Shotgun.png')
save(crate('R', (200, 60, 55, 255)), 'Pickups/Icon_Rocket.png')

gb = canvas(24, 24)
rect(gb, 2, 4, 20, 16, (100, 90, 60, 255)); rect(gb, 2, 4, 20, 2, (135, 122, 84, 255)); rect(gb, 2, 18, 20, 2, (66, 58, 40, 255))
disc(gb, 12, 13, 5, (95, 125, 70, 255)); disc(gb, 11, 12, 2, (160, 190, 120, 255))
rect(gb, 10, 6, 4, 2, (180, 180, 185, 255))
outline(gb)
save(gb, 'Pickups/Icon_Grenades.png')

fr = canvas(24, 24)
disc(fr, 12, 14, 7, (235, 130, 30, 255)); disc(fr, 9, 11, 2, (255, 190, 100, 255))
rect(fr, 12, 4, 2, 4, (90, 60, 30, 255)); rect(fr, 14, 4, 4, 2, (80, 160, 60, 255)); rect(fr, 15, 6, 2, 1, (80, 160, 60, 255))
outline(fr)
save(fr, 'Pickups/Icon_Fruit.png')

sf = canvas(24, 24)
rect(sf, 6, 8, 12, 12, (210, 170, 90, 255)); rect(sf, 6, 8, 12, 2, (240, 210, 140, 255)); rect(sf, 5, 5, 14, 3, (120, 60, 40, 255))
for i, x in enumerate((8, 10, 12, 14, 16)):
    rect(sf, x, 11 + (i % 2), 1, 5, (225, 60, 30, 255))
outline(sf)
save(sf, 'Pickups/Icon_Saffron.png')

gl = canvas(24, 24)
rect(gl, 11, 1, 2, 4, (200, 160, 40, 255)); rect(gl, 8, 5, 8, 2, (235, 195, 60, 255))
rect(gl, 7, 7, 10, 10, (245, 205, 70, 255)); rect(gl, 9, 8, 6, 8, (255, 240, 160, 255)); rect(gl, 11, 9, 2, 6, (255, 255, 220, 255))
rect(gl, 8, 17, 8, 2, (235, 195, 60, 255)); rect(gl, 10, 19, 4, 3, (200, 160, 40, 255))
outline(gl)
save(gl, 'Pickups/Icon_GoldLantern.png')

md = canvas(24, 24)
rect(md, 8, 1, 3, 9, (60, 90, 190, 255)); rect(md, 13, 1, 3, 9, (200, 50, 50, 255))
disc(md, 12, 15, 6, (240, 195, 60, 255)); disc(md, 12, 15, 4, (255, 232, 130, 255)); disc(md, 12, 15, 1, (240, 195, 60, 255))
outline(md)
save(md, 'Pickups/Icon_Medal.png')

up = canvas(24, 24)
rect(up, 2, 5, 20, 14, (60, 150, 80, 255)); rect(up, 2, 5, 20, 2, (110, 200, 120, 255)); rect(up, 2, 17, 20, 2, (35, 100, 55, 255))
outline(up)
glyph(up, '1', 4, 8, (255, 250, 220, 255), 2) if False else None
for ch, x in (('1', 5), ('U', 10), ('P', 15)):
    glyph(up, ch, x, 9, (255, 250, 220, 255), 1)
save(up, 'Pickups/Icon_1Up.png')

# ---------------- prisoner (32x44 cells, pivot bottom-centre) ----------------
ROBE = (62, 96, 150, 255); ROBE_D = (42, 68, 112, 255); ROBE_L = (92, 130, 190, 255)
SKIN = (196, 144, 100, 255); SKIN_D = (150, 104, 70, 255); ROPE = (190, 150, 80, 255); ROPE_D = (130, 98, 50, 255)
SCARF = (215, 90, 60, 255)


def prisoner_frame(kind, t):
    """kind: bound (hands tied, head bowed), freed (arms raised), run."""
    f = canvas(32, 44)
    bob = 1 if (kind == 'bound' and t % 2) else 0
    # djellaba: long hooded robe to the ankles
    body_top = 18 + bob
    for y in range(body_top, 41):
        w = 10 + (y - body_top) // 3
        x0 = 16 - w // 2
        rect(f, x0, y, w, 1, ROBE)
        rect(f, x0, y, 1, 1, ROBE_D); rect(f, x0 + w - 1, y, 1, 1, ROBE_D)
    rect(f, 14, body_top, 4, 14, ROBE_L)                       # centre placket highlight
    for y in range(body_top + 2, 40, 4):
        px(f, 16, y, ROBE_D)                                    # buttons
    # hood (pointed qob) + face
    rect(f, 11, 9 + bob, 10, 10, ROBE)
    rect(f, 13, 6 + bob, 6, 4, ROBE); rect(f, 15, 3 + bob, 2, 4, ROBE)
    rect(f, 11, 9 + bob, 1, 10, ROBE_D); rect(f, 20, 9 + bob, 1, 10, ROBE_D)
    rect(f, 13, 11 + bob, 6, 7, SKIN); rect(f, 13, 17 + bob, 6, 1, SKIN_D)
    px(f, 14, 13 + bob, K); px(f, 17, 13 + bob, K)             # eyes
    if kind == 'freed' or kind == 'run':
        rect(f, 14, 16 + bob, 4, 1, (240, 235, 220, 255))      # smile
    # feet (babouche slippers)
    leg = (t % 2) if kind == 'run' else 0
    rect(f, 11 - leg, 40, 4, 3, (215, 170, 70, 255)); rect(f, 17 + leg, 40, 4, 3, (215, 170, 70, 255))
    if kind == 'bound':
        # arms behind/in front, rope around the torso and wrists
        rect(f, 9, 22, 14, 2, ROPE); rect(f, 9, 22, 14, 1, ROPE_D)
        rect(f, 9, 28, 14, 2, ROPE); rect(f, 9, 28, 14, 1, ROPE_D)
        rect(f, 12, 33, 8, 2, SKIN); rect(f, 12, 34, 8, 1, ROPE)   # tied hands
    elif kind == 'freed':
        up = 3 if t % 2 else 0
        rect(f, 6, 14 - up, 3, 11 + up, ROBE); rect(f, 23, 14 - up, 3, 11 + up, ROBE)       # arms raised
        rect(f, 6, 12 - up, 3, 3, SKIN); rect(f, 23, 12 - up, 3, 3, SKIN)
        rect(f, 13, 20, 6, 2, SCARF)
    else:
        sw = 2 if t % 2 else -2
        rect(f, 8, 22 + sw, 3, 8, ROBE); rect(f, 21, 22 - sw, 3, 8, ROBE)
        rect(f, 8, 29 + sw, 3, 2, SKIN); rect(f, 21, 29 - sw, 3, 2, SKIN)
        rect(f, 13, 20, 6, 2, SCARF)
    outline(f)
    return f


frames = [prisoner_frame('bound', 0), prisoner_frame('bound', 1), prisoner_frame('freed', 0), prisoner_frame('freed', 1)]
frames += [prisoner_frame('run', i) for i in range(4)]
save(sheet(frames, 32, 44, 4), 'Characters/Prisoner.png')

# ---------------- UI ----------------
ic = canvas(12, 12)
rect(ic, 3, 1, 6, 4, ROBE); rect(ic, 4, 4, 4, 4, SKIN); rect(ic, 2, 7, 8, 5, ROBE); rect(ic, 5, 5, 1, 1, K); rect(ic, 7, 5, 1, 1, K)
outline(ic)
save(ic, 'UI/Icon_Prisoner.png')

hr = canvas(12, 12)
disc(hr, 6, 5, 4, (215, 90, 60, 255)); disc(hr, 6, 5, 2, (250, 190, 120, 255)); rect(hr, 4, 8, 4, 3, (100, 130, 80, 255))
outline(hr)
save(hr, 'UI/Icon_Life.png')

# ---------------- recolours of third-party CC0 sheets (kept out of Assets/ThirdParty so their import settings stay untouched) ----------------
import colorsys
import shutil

def recolor_green_to_grey(src, dst, tone=(0.58, 0.54, 0.47)):
    im = Image.open(src).convert('RGBA')
    px_ = im.load()
    for y in range(im.height):
        for x in range(im.width):
            r, g, b, a = px_[x, y]
            if a == 0:
                continue
            h, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
            if 0.18 < h < 0.5 and s > 0.25:           # green hull -> warm grey (Legion colours)
                lum = v
                rr, gg, bb = (min(1.0, c * (0.45 + lum * 1.2)) for c in tone)
                px_[x, y] = (int(rr * 255), int(gg * 255), int(bb * 255), a)
    im.save(dst)
    print('wrote', dst)

recolor_green_to_grey('Assets/ThirdParty/OGA_Tank32/Tank_Standard.png', OUT + 'Characters/Tank_Legion.png')
shutil.copyfile('Assets/ThirdParty/OGA_Explosion7/explosion7_sheet.png', OUT + 'VFX/Explosion.png')
print('wrote VFX/Explosion.png (copy of OGA Explosion7, CC0)')
