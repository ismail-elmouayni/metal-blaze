import os, sys, pickle
sys.path.insert(0, os.path.dirname(__file__))
import view
OUT = os.environ["OUTDIR"]
res = pickle.load(open(os.path.join(os.path.dirname(__file__), "_res.pkl"), "rb"))
old = view.old_sheet([11, 12, 13, 14, 15])
which = sys.argv[1]
frs = res[which] if which != "oldrun" else old
view.strip(frs, cols=4, scale=3, labels=[f"{which}{i}" for i in range(len(frs))]).save(os.path.join(OUT, "tmp_" + which + ".png"))
