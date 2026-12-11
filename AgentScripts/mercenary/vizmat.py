import sys; sys.path.insert(0,'.')
import cache_raw, materials as M, numpy as np
from PIL import Image
d=cache_raw.get()
keys=[d['idle'][6]['cell'],d['idle'][5]['cell'],d['walk'][2]['cell'],d['fire'][1]['cell'],d['aimfwd'][0]['cell']]
ms=M.Master(keys); print(ms.names, [len(r) for r in ms.ramps])
cols=np.array([(0,0,0),(230,60,60),(255,200,170),(60,200,60),(150,150,255),(230,160,40),(255,255,0),(0,200,200),(200,0,200)])
sel=[('idle',6),('walk',2),('fire',1),('run',0)]
tiles=[]
for k,i in sel:
    a=d[k][i]['cell']; lab=ms.label(a); q,_=ms.apply(a)
    viz=np.zeros(a.shape[:2]+(3,),np.uint8); viz[lab>=0]=cols[lab[lab>=0]]
    for im in (a[...,:3]*(a[...,3:]>0), viz, q[...,:3]*(q[...,3:]>0)):
        tiles.append(Image.fromarray(np.ascontiguousarray(im)).crop((25,28,150,176)).resize((250,296),Image.NEAREST))
sh=Image.new('RGB',(250*4,296*3))
for j,t in enumerate(tiles): sh.paste(t,((j//3)*250,(j%3)*296))
sh.save('previews/_mat.png')
