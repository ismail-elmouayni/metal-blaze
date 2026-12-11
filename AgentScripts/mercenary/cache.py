import os, sys, pickle
sys.path.insert(0, os.path.dirname(__file__))
import numpy as np
import process as P
CACHE = os.path.join(os.path.dirname(__file__), "_cells.pkl")
def get():
    if os.path.exists(CACHE):
        return pickle.load(open(CACHE, "rb"))
    cells, pal = P.build()
    d = {k: [dict(cell=np.array(c["cell"]), flash=np.array(c["flash"])) for c in v] for k, v in cells.items()}
    pickle.dump((d, pal), open(CACHE, "wb"))
    return d, pal
