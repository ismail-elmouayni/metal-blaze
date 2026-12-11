import sys, os, pickle
sys.path.insert(0,'.')
import numpy as np
from PIL import Image
import skin as SK, runs
os.makedirs('_work4/raw', exist_ok=True)
key=np.array(Image.open('_work3/final/idle_6.png')); sk=SK.Skin(key)
poses={}
for v in "ABCW":
    fr,fx=runs.build(sk,v); poses[v]=runs.build.poses
    for i,f in enumerate(fr): Image.fromarray(f).save(f'_work4/raw/{v}_{i}.png')
    print(v,fx,[SK.top_of(f) for f in fr])
pickle.dump(poses,open('_work4/poses.pkl','wb'))
