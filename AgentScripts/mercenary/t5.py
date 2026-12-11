import sys, os, pickle, time
sys.path.insert(0,'.')
import numpy as np
from PIL import Image
import skin as SK, runs, view
key=np.array(Image.open('_work3/final/idle_6.png'))
sk=SK.Skin(key)
res={}
for v in "ABC":
    t=time.time(); fr,fx=runs.build(sk,v); res[v]=fr; print(v,time.time()-t,fx,[SK.top_of(f) for f in fr])
pickle.dump(res,open('_runs.pkl','wb'))
for v in "ABC":
    view.strip(res[v],cols=4,scale=3,labels=[f"{v}{i}" for i in range(8)]).save(f'previews/_run{v}.png')
