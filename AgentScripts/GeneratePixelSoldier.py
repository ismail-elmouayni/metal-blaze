from pathlib import Path

from PIL import Image, ImageOps


ROOT = Path(__file__).resolve().parents[1]
SOURCE = ROOT / "Assets" / "ThirdParty" / "Characters" / "Pixel Soldier Action Sprite Sheet.gif"
OUTPUT = SOURCE.with_name("PixelSoldier.png")


def main():
    source = Image.open(SOURCE)
    if source.n_frames != 20 or source.size != (256, 368):
        raise ValueError("Expected the original 20-frame, 256-by-368 soldier GIF.")
    left_facing = {0, 1, 2, 3, 4, 5, 6, 7, 8, 12, 13, 19}
    frames = []
    for i in range(source.n_frames):
        source.seek(i)
        frame = source.convert("RGBA")
        frames.append(ImageOps.mirror(frame) if i in left_facing else frame)

    torso = Image.new("RGBA", source.size)
    torso.paste(frames[2].crop((0, 0, 256, 205)), (24, 0))
    # Reuse the supplied stride poses with a fixed upper body. Mirror the lower
    # half for the opposite step; artwork and proportions remain the user's.
    for reflected in (False, True):
        for index, hip_y, anchor in ((2, 205, 104), (4, 195, 93), (5, 200, 112)):
            legs = frames[index].crop((0, hip_y, 256, 368))
            # The spent casing in pose 5 is outside the legs.
            if index == 5:
                legs.paste((0, 0, 0, 0), (0, 0, 64, 40))
            lower = Image.new("RGBA", source.size)
            lower.paste(legs, (128 - anchor, 205))
            if reflected:
                lower = ImageOps.mirror(lower)
            walk = torso.copy()
            walk.alpha_composite(lower)
            frames.append(walk)

    sheet = Image.new("RGBA", (5 * 256, 6 * 368))
    for i, frame in enumerate(frames):
        sheet.paste(frame, ((i % 5) * 256, (i // 5) * 368))
    sheet.save(OUTPUT)
    print(f"Exported {len(frames)} frames to {OUTPUT}")


if __name__ == "__main__":
    main()
