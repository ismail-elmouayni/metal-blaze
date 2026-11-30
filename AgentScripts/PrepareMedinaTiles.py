from pathlib import Path

from PIL import Image, ImageOps


ROOT = Path(__file__).resolve().parents[1]
ART = ROOT / "Assets" / "_Project" / "Art" / "Sprites" / "Environment"
SOURCE = ART / "Moroccan Medina Pixel Art Tileset.png"


def repeatable(image, vertical=False):
    result = Image.new("RGBA", (image.width * 2, image.height))
    result.paste(image, (0, 0))
    result.paste(ImageOps.mirror(image), (image.width, 0))
    if vertical:
        doubled = Image.new("RGBA", (result.width, result.height * 2))
        doubled.paste(result, (0, 0))
        doubled.paste(ImageOps.flip(result), (0, result.height))
        result = doubled
    if result.crop((0, 0, 1, result.height)).tobytes() != result.crop(
        (result.width - 1, 0, result.width, result.height)
    ).tobytes():
        raise ValueError("Horizontal repeat boundary is not continuous.")
    if vertical and result.crop((0, 0, result.width, 1)).tobytes() != result.crop(
        (0, result.height - 1, result.width, result.height)
    ).tobytes():
        raise ValueError("Vertical repeat boundary is not continuous.")
    return result


def main():
    with Image.open(SOURCE) as original:
        source = original.convert("RGBA")
    if source.size != (1672, 941):
        raise ValueError("Medina extraction requires the supplied 1672x941 sheet.")
    pixels = source.load()
    for y in range(source.height):
        for x in range(source.width):
            if pixels[x, y][3] < 32:
                pixels[x, y] = (0, 0, 0, 0)

    panorama = source.crop((0, 0, 1672, 408))
    sky = Image.new("RGBA", panorama.size, (97, 156, 244, 255))
    sky.alpha_composite(panorama)
    extended = Image.new("RGBA", (sky.width, 480))
    extended.paste(sky.crop((0, 0, sky.width, 1)).resize(
        (sky.width, 72), Image.Resampling.NEAREST), (0, 0))
    extended.paste(sky, (0, 72))
    repeatable(extended).save(ART / "MedinaPanorama.png")
    repeatable(source.crop((40, 684, 527, 733))).save(ART / "MedinaStoneTop.png")
    repeatable(source.crop((40, 740, 525, 770)), vertical=True).save(ART / "MedinaStoneFill.png")
    for name, rect in {
        "MedinaArch": (587, 454, 750, 665),
        "MedinaPalm": (553, 677, 744, 929),
        "MedinaFountain": (846, 821, 969, 923),
        "MedinaCrate": (1439, 873, 1501, 924),
        "MedinaStall": (1097, 673, 1254, 805),
    }.items():
        source.crop(rect).save(ART / f"{name}.png")
    print("Prepared 8 Medina sprites; panorama and ground repeats have identical boundary pixels.")


if __name__ == "__main__":
    main()
