import json
from pathlib import Path

import cv2
import numpy as np
from PIL import Image, ImageDraw


ROOT = Path(__file__).resolve().parents[1]
ART = ROOT / "Assets" / "_Project" / "Art" / "Sprites" / "Characters"
SOURCE = ART / "Gemini_Generated_Gif_myvh5jmyvh5jmyvh.gif"
OUTPUT = ART / "GeminiSoldierSheet.png"


def cutout(frame, index):
    rgb = np.array(frame.convert("RGB"))
    mask = np.full(rgb.shape[:2], cv2.GC_BGD, dtype=np.uint8)
    mask[:350, 160:560] = cv2.GC_PR_FGD
    # Sample the changing flash-lit background, not just the much darker outer corners.
    mask[65:345, 430:560] = cv2.GC_BGD
    effects = rgb[65:345, 430:560].max(axis=2) > 100
    mask[65:345, 430:560][effects] = cv2.GC_PR_FGD
    core = rgb[90:190, 270:320]
    seeds = (core.max(axis=2) > 38) | (core.min(axis=2) < 5)
    mask[90:190, 270:320][seeds] = cv2.GC_FGD
    legs = rgb[180:342, 175:410]
    leg_seeds = (legs.max(axis=2) > 38) | (legs.min(axis=2) < 8)
    mask[180:342, 175:410][leg_seeds] = cv2.GC_FGD
    outlines = (rgb.min(axis=2) < 8).astype(np.uint8) * 255
    outlines[:, :160] = 0
    outlines[:, 560:] = 0
    outlines[342:] = 0
    protected = cv2.morphologyEx(outlines, cv2.MORPH_CLOSE, np.ones((3, 3), np.uint8))
    count, labels, stats, _ = cv2.connectedComponentsWithStats(255 - protected, connectivity=8)
    for label in range(1, count):
        left, top, width, height, area = stats[label]
        if area <= 3000 and left >= 300 and top > 0 and top + height < 180 and left + width < 560:
            protected[labels == label] = 255
    mask[outlines > 0] = cv2.GC_FGD
    # Brown illumination outside the body is background, not a muzzle-effect silhouette.
    y, x = np.indices(mask.shape)
    halo = ((x >= 350) | (x < 240)) & (y < 180)
    halo &= (rgb.max(axis=2) < 60) & (rgb.min(axis=2) > 12)
    halo &= rgb[:, :, 0].astype(np.int16) - rgb[:, :, 2] > 3
    halo &= cv2.dilate(protected, np.ones((5, 5), np.uint8)) == 0
    if index < 18:
        halo[:] = False
    else:
        if index <= 24:
            start, end = (320, 145), (390, 20)
        elif index == 25:
            start, end = (320, 140), (330, 15)
        elif index == 26:
            start, end = (280, 130), (275, 30)
        elif index == 27:
            start, end = (270, 130), (230, 40)
        else:
            start, end = (275, 140), (210, 40)
        dx, dy = end[0] - start[0], end[1] - start[1]
        weapon = abs(dx * (y - start[1]) - dy * (x - start[0])) <= 20 * np.hypot(dx, dy)
        halo &= ~weapon
        if index <= 24:
            halo[100:166, 300:378] = False
    mask[halo] = cv2.GC_BGD
    background = np.zeros((1, 65), dtype=np.float64)
    foreground = np.zeros((1, 65), dtype=np.float64)
    cv2.grabCut(cv2.cvtColor(rgb, cv2.COLOR_RGB2BGR), mask, None,
                background, foreground, 5, cv2.GC_INIT_WITH_MASK)
    alpha = np.where((mask == cv2.GC_FGD) | (mask == cv2.GC_PR_FGD), 255, 0).astype(np.uint8)
    count, labels, stats, _ = cv2.connectedComponentsWithStats(alpha, connectivity=8)
    cleaned = np.zeros_like(alpha)
    for label in range(1, count):
        if stats[label, cv2.CC_STAT_AREA] >= 12:
            cleaned[labels == label] = 255
    count, labels, stats, _ = cv2.connectedComponentsWithStats(255 - cleaned, connectivity=8)
    for label in range(1, count):
        left, top, width, height, area = stats[label]
        if area <= 64 and left > 0 and top > 0 and left + width < cleaned.shape[1] and top + height < cleaned.shape[0]:
            cleaned[labels == label] = 255
    if np.count_nonzero(cleaned) < 1000:
        raise ValueError("The soldier silhouette could not be recovered.")
    result = Image.fromarray(rgb, "RGB").convert("RGBA")
    result.putalpha(Image.fromarray(cleaned, "L"))
    return result


def main():
    cv2.setRNGSeed(0)
    frames, durations = [], []
    with Image.open(SOURCE) as gif:
        if gif.size != (640, 360):
            raise ValueError("Foreground guides require the supplied 640x360 GIF.")
        loop = gif.info.get("loop")
        for index in range(gif.n_frames):
            gif.seek(index)
            duration = gif.info.get("duration")
            if duration is None or duration <= 0:
                raise ValueError(f"Missing or invalid duration for frame {index}.")
            frames.append(cutout(gif.convert("RGBA").copy(), index))
            durations.append(duration)
    bounds = [frame.getbbox() for frame in frames]
    left = max(0, min(box[0] for box in bounds) - 3)
    top = max(0, min(box[1] for box in bounds) - 3)
    right = min(frames[0].width, max(box[2] for box in bounds) + 3)
    bottom = min(frames[0].height, max(box[3] for box in bounds) + 3)
    crop = (left, top, right, bottom)
    frames = [frame.crop(crop) for frame in frames]
    width, height = frames[0].size
    columns, rows = 6, (len(frames) + 5) // 6
    sheet = Image.new("RGBA", (columns * width, rows * height))
    records = []
    for index, frame in enumerate(frames):
        x, y = index % columns * width, index // columns * height
        sheet.paste(frame, (x, y))
        records.append({"name": f"GeminiSoldier_{index:02}", "x": x, "y": y,
                        "width": width, "height": height, "durationMs": durations[index]})
    sheet.save(OUTPUT)
    metadata = {"source": SOURCE.name, "origin": "top-left", "columns": columns, "rows": rows,
                "frameWidth": width, "frameHeight": height, "loopCount": loop,
                "sourceCrop": list(crop), "frames": records}
    OUTPUT.with_suffix(".json").write_text(json.dumps(metadata, indent=2) + "\n", encoding="utf-8")

    previews = ROOT / "Screenshots"
    previews.mkdir(exist_ok=True)
    background = Image.new("RGBA", (width, height), (173, 190, 206, 255))
    draw = ImageDraw.Draw(background)
    for y in range(0, height, 12):
        for x in range(0, width, 12):
            if (x // 12 + y // 12) % 2:
                draw.rectangle((x, y, x + 11, y + 11), fill=(217, 226, 235, 255))
    images = []
    for frame in frames:
        preview = background.copy()
        preview.alpha_composite(frame)
        images.append(preview.convert("RGB"))
    images[0].save(previews / "GeminiSoldierTransparent.gif", save_all=True,
                   append_images=images[1:], duration=durations, loop=loop, disposal=2)
    all_frames = Image.new("RGB", sheet.size)
    for index, image in enumerate(images):
        all_frames.paste(image, (index % columns * width, index // columns * height))
    all_frames.save(previews / "GeminiSoldierAllFrames.png")
    contact = Image.new("RGB", (width * 6, height))
    for column, index in enumerate(range(0, len(images), max(1, len(images) // 6))):
        if column == 6:
            break
        contact.paste(images[index], (column * width, 0))
    contact.save(previews / "GeminiSoldierContact.png")
    print(f"Exported {len(frames)} frames, {width}x{height} cells, {sheet.width}x{sheet.height} sheet.")
    print(f"Timing: {durations}; source GIF unchanged.")


if __name__ == "__main__":
    main()
