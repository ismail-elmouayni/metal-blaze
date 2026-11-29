from pathlib import Path

from PIL import Image


ROOT = Path(__file__).resolve().parents[1]
SOURCE = ROOT / "Assets" / "ThirdParty" / "Characters" / "Tactical Soldier Pixel Sprite Sheet.png"
OUTPUT = ROOT / "Assets" / "_Project" / "Art" / "Sprites" / "Characters" / "TacticalSoldier.png"
PREVIEWS = ROOT / "Screenshots"

# Source rectangles and body anchors, measured in the supplied illustration.
# Labels, equipment icons, and frames with baked muzzle flashes are excluded.
GROUPS = [
    ("idle", 78, 220, [(20, 90, 53), (115, 183, 148), (205, 273, 239), (292, 361, 327), (384, 451, 418)]),
    ("walk", 248, 362, [(10, 91, 53), (92, 176, 138), (182, 264, 223), (271, 351, 312), (356, 442, 399), (444, 533, 489)]),
    ("run", 252, 362, [(586, 688, 643), (692, 794, 755), (800, 908, 863), (914, 1027, 976), (1035, 1162, 1101)]),
    ("forward", 398, 522, [(14, 99, 54), (101, 185, 143), (186, 258, 222), (264, 337, 298)]),
    ("up", 397, 522, [(386, 470, 427), (472, 552, 512), (554, 634, 594)]),
    ("fire", 551, 679, [(10, 112, 55), (116, 211, 155), (398, 478, 433), (479, 568, 513)]),
    ("crouch", 716, 804, [(17, 90, 53), (105, 173, 140), (203, 277, 240), (303, 379, 338)]),
    ("jump", 709, 823, [(720, 793, 753), (794, 855, 824), (857, 919, 888), (921, 998, 959)]),
    ("land", 720, 823, [(1030, 1111, 1070), (1121, 1196, 1159)]),
    ("hurt", 835, 955, [(17, 92, 54), (103, 190, 142), (195, 275, 230), (285, 364, 325), (371, 452, 412)]),
    ("die", 840, 953, [(464, 539, 499), (548, 646, 594), (646, 800, 694)]),
    ("knife", 845, 951, [(843, 943, 891), (962, 1072, 1016), (1080, 1171, 1127)]),
    ("grenade", 991, 1107, [(16, 92, 54), (99, 183, 140), (190, 272, 231), (275, 368, 317), (380, 476, 426), (484, 569, 524)]),
]


def breathe(base, lift):
    """Keep the pelvis/feet fixed; expand the chest without rescaling the head."""
    frame = Image.new("RGBA", base.size)
    frame.alpha_composite(base.crop((0, 126, 160, 180)), (0, 126))
    chest = base.crop((0, 90, 160, 126))
    chest = chest.resize((160, 36 + lift), Image.Resampling.NEAREST)
    frame.alpha_composite(chest, (0, 90 - lift))
    frame.alpha_composite(base.crop((0, 0, 160, 90)), (0, -lift))
    return frame


def aiming_stride(upper, legs, lift):
    frame = Image.new("RGBA", upper.size)
    lower = legs.crop((0, 126, 160, 180))
    pixels = lower.load()
    for y in range(lower.height):
        for x in range(lower.width):
            # Exclude the lowered donor rifle and hand, retaining the moving thighs.
            if (y < 20 and x > 94) or (y < 12 and x < 65):
                pixels[x, y] = (0, 0, 0, 0)
    frame.alpha_composite(lower, (0, 126))
    frame.alpha_composite(upper.crop((0, 0, 160, 126)), (0, -lift))
    # Extend the belt seam when the torso rises by one pixel.
    if lift:
        frame.alpha_composite(upper.crop((0, 125, 160, 126)), (0, 125))
    return frame


def preview(name, frames, duration):
    background = Image.new("RGBA", (320, 360), (63, 74, 85, 255))
    images = []
    for frame in frames:
        image = background.copy()
        image.alpha_composite(frame.resize(image.size, Image.Resampling.NEAREST))
        images.append(image.convert("RGB"))
    PREVIEWS.mkdir(exist_ok=True)
    images[0].save(PREVIEWS / f"{name}.gif", save_all=True, append_images=images[1:],
                   duration=duration, loop=0, disposal=2)
    contact = Image.new("RGB", (1280, 720), (63, 74, 85))
    for index, image in enumerate(images):
        contact.paste(image, (index % 4 * 320, index // 4 * 360))
    contact.save(PREVIEWS / f"{name}.png")


def main():
    source = Image.open(SOURCE).convert("RGB")
    if source.size != (1212, 1298):
        raise ValueError("The measured rectangles require the 1212-by-1298 tactical sheet.")
    frames = []
    for name, top, floor, boxes in GROUPS:
        for index, (left, right, anchor) in enumerate(boxes):
            crop = source.crop((left, top, right, floor)).convert("RGBA")
            pixels = crop.load()
            for y in range(crop.height):
                for x in range(crop.width):
                    r, g, b, _ = pixels[x, y]
                    # This PNG contains a painted checkerboard, not an alpha channel.
                    # Remove its light neutral pixels; preserve coloured skin/uniform pixels.
                    if min(r, g, b) >= 160 and max(r, g, b) - min(r, g, b) <= 30:
                        pixels[x, y] = (0, 0, 0, 0)
            # Keep the connected character, not nearby headings or effects.
            remaining = {(x, y) for y in range(crop.height) for x in range(crop.width)
                         if pixels[x, y][3]}
            largest = set()
            while remaining:
                seed = remaining.pop()
                component = {seed}
                pending = [seed]
                while pending:
                    x, y = pending.pop()
                    for dx in (-1, 0, 1):
                        for dy in (-1, 0, 1):
                            neighbour = (x + dx, y + dy)
                            if neighbour in remaining:
                                remaining.remove(neighbour)
                                component.add(neighbour)
                                pending.append(neighbour)
                if len(component) > len(largest):
                    largest = component
            if len(largest) < 300:
                raise ValueError(f"Character extraction failed for {name}_{index:02}")
            for y in range(crop.height):
                for x in range(crop.width):
                    if (x, y) not in largest:
                        pixels[x, y] = (0, 0, 0, 0)
            frame = Image.new("RGBA", (160, 180))
            frame.alpha_composite(crop, (80 - (anchor - left), 174 - crop.height))
            frames.append(frame)
            print(f"{len(frames) - 1:02} {name}_{index:02}")
    # One master drawing per stance prevents the source's changing head/body proportions.
    idle = [breathe(frames[0], lift) for lift in (0, 1, 1, 2, 2, 1, 1, 0)]
    aim = [breathe(frames[21], lift) for lift in (0, 0, 1, 1, 1, 1, 0, 0)]
    walk_up = [aiming_stride(frames[21], frames[5 + i], 0) for i in range(6)]
    run_up = [aiming_stride(frames[21], frames[5 + i], int(i in (1, 4))) for i in range(6)]
    for name, animation, duration in (
        ("TacticalIdle", idle, 150), ("TacticalAimUp", aim, 150),
        ("TacticalWalkUp", walk_up, 100), ("TacticalRunUp", run_up, 80),
    ):
        preview(name, animation, duration)
        frames.extend(animation)
    for name, animation in (("idle", idle), ("aim", aim)):
        bounds = [frame.getbbox() for frame in animation]
        heights = [bottom - top for _, top, _, bottom in bounds]
        if max(heights) - min(heights) > 2 or len({bottom for _, _, _, bottom in bounds}) != 1:
            raise ValueError(f"{name} proportions or foot anchor drifted")
    rows = (len(frames) + 7) // 8
    sheet = Image.new("RGBA", (1280, rows * 180))
    for index, frame in enumerate(frames):
        sheet.paste(frame, ((index % 8) * 160, (index // 8) * 180))
    sheet.save(OUTPUT)
    print(f"Prepared {len(frames)} original frames: {OUTPUT}")


if __name__ == "__main__":
    main()
