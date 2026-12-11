import sys; sys.path.insert(0, 'AgentScripts/mercenary')
import segment as S
from PIL import Image, ImageDraw
f = S.segment()
rows = list(f.items())
W = 1500; cellH = 170
sheet = Image.new("RGB", (W, cellH*len(rows)), (90,100,120))
d = ImageDraw.Draw(sheet)
for r,(k,v) in enumerate(rows):
    x = 60
    d.text((4, r*cellH+4), k, fill=(255,255,255))
    base = r*cellH+cellH-6
    d.line([(0,base),(W,base)], fill=(255,0,255))
    for im in v:
        sheet.paste(im.convert("RGB"), (x, base-im.height), im.split()[3])
        x += im.width + 12
sheet.save(sys.argv[1])
