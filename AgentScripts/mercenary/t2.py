import os, sys, time
sys.path.insert(0, os.path.dirname(__file__))
import numpy as np, pickle
from PIL import Image
import gen2
mk = gen2.Maker()
t = time.time()
run = mk.run(); walk = mk.walk()
print("cycles", time.time() - t)
res = {"run": gen2.render_cycle(mk, run), "runup": gen2.render_cycle(mk, run, "U"),
       "walkup": gen2.render_cycle(mk, walk, "U"), "walk_g": gen2.render_cycle(mk, walk)}
pickle.dump(res, open(os.path.join(os.path.dirname(__file__), "_res.pkl"), "wb"))
