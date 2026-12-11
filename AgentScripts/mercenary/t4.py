import os, sys, pickle
sys.path.insert(0, os.path.dirname(__file__))
import gen2
mk = gen2.Maker()
res = pickle.load(open(os.path.join(os.path.dirname(__file__), "_res.pkl"), "rb"))
if len(sys.argv) > 1 and sys.argv[1] == "cycles":
    run = mk.run(); walk = mk.walk()
    res.update({"run": gen2.render_cycle(mk, run), "runup": gen2.render_cycle(mk, run, "U"), "walkup": gen2.render_cycle(mk, walk, "U"), "walk_g": gen2.render_cycle(mk, walk)})
res.update(death=gen2.death(mk), kick=gen2.kick(mk), aimdown=gen2.aimdown(mk), land=gen2.land(mk))
pickle.dump(res, open(os.path.join(os.path.dirname(__file__), "_res.pkl"), "wb"))
