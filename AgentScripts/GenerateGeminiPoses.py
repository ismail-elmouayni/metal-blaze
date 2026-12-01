import json
from math import cos, pi, sin
from pathlib import Path

import numpy as np
from PIL import Image


ROOT = Path(__file__).resolve().parents[1]
ART = ROOT / "Assets" / "_Project" / "Art" / "Sprites" / "Characters"


def pose(master, lean, drop, bend):
    # Inverse-map hip, knee and ankle scanlines. The upper body translates rigidly;
    # below the ankle both coordinates are unchanged.
    # Integer translation avoids alternating duplicated/skipped pixel rows at half-pixel offsets.
    lean, drop = round(lean), round(drop)
    y, x = np.indices(master.shape[:2])
    joints = [0, 205, 260, 310, 345]
    source_y = np.interp(y, [drop, 205 + drop, 260 + drop / 2, 310, 345], joints)
    hip = np.interp(source_y, joints, [1, 1, 0.4, 0, 0])
    knee = np.interp(source_y, joints, [0, 0, 1, 0, 0])
    side = np.clip((x - 140) / 18, -1, 1)
    source_x = np.rint(x - hip * lean - knee * bend * side).astype(int)
    result = master[np.rint(source_y).astype(int), source_x.clip(0, master.shape[1] - 1)].copy()
    result[result[:, :, 3] == 0] = 0
    return Image.fromarray(result)


def main():
    source = ART / "GeminiSoldierSheet.png"
    with Image.open(source) as image:
        if image.mode != "RGBA" or image.size != (1854, 1730):
            raise ValueError("Expected the original 6x5 Gemini atlas with 309x346 cells.")
        master = np.array(image.crop((0, 0, 309, 346)))
    output = ART / "GeminiSoldierPoses.png"
    # Same canvas for every frame; trim only unused margins shared by both motions.
    crop = (57, 14, 273, 346)
    width, height = crop[2] - crop[0], crop[3] - crop[1]
    sheet = Image.new("RGBA", (8 * width, 2 * height))
    records, previews = [], []
    for row, name in enumerate(("WeightShift", "DuckRecover")):
        for i in range(8):
            phase = i * pi / 4
            depth = (1 - cos(phase)) / 2
            if row == 0:
                frame = pose(master, 10 * sin(phase), 4 * depth, 3 * depth)
            else:
                frame = pose(master, -13 * depth + 2 * sin(phase), 37 * depth, 19 * depth)
            left, top, right, bottom = frame.getchannel("A").getbbox()
            if not (crop[0] < left < right < crop[2] and crop[1] < top < bottom < crop[3]):
                raise ValueError(f"{name} frame {i} would be clipped.")
            frame = frame.crop(crop)
            x, y = i * width, row * height
            sheet.paste(frame, (x, y))
            records.append(dict(name=f"{name}_{i:02}", x=x, y=y, width=width,
                                height=height, durationMs=100))
            preview = Image.new("RGB", frame.size, "#9caeb7")
            preview.paste(frame, mask=frame.getchannel("A"))
            previews.append(preview)
    sheet.save(output)
    output.with_suffix(".json").write_text(json.dumps(dict(source=source.name, origin="top-left",
        columns=8, rows=2, frameWidth=width, frameHeight=height, frames=records), indent=2) + "\n")
    folder = ROOT / "Screenshots"
    folder.mkdir(exist_ok=True)
    previews[0].save(folder / "GeminiSoldierPoses.gif", save_all=True,
                     append_images=previews[1:], duration=100, loop=0, disposal=2)


if __name__ == "__main__":
    main()
