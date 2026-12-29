# Petales de sakura tombes au sol : 4 semis legers, plus denses au milieu. Vue du dessus.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '_planche_v3_sols'))
from commun3 import *
sk.new(px=84, palette=palette()); lots = []
def petale(p, x, y, l, a, z, m):
    """Petale en coeur : pointe d'un cote, encoche de l'autre ; moitie basse plus sombre."""
    f = [(-.5, 0), (-.2, -.27), (.2, -.36), (.48, -.2), (.34, 0), (.48, .2), (.2, .36), (-.2, .27)]; t = lambda q: cm.place(q, x, y, a, l)
    cm.poly(p, [(u - .5, v - 1.1) for u, v in t(f)], z, 0); cm.poly(p, t(f), z + .2, m); cm.poly(p, t([(-.5, 0), (-.12, -.2), (-.12, .2)]), z + .3, m - 1)
for v in range(4):
    rnd = random.Random(30 + v); p = dk.Pile(['herbe1', 'petale0', 'petale1', 'petale2', 'petale3']); pose = []; n = (15, 11, 18, 9)[v]; g = rnd.random() * PI
    while len(pose) < n:
        r = abs(rnd.gauss(0, 18)); a = rnd.random() * 2 * PI; x, y = r * math.cos(a) * 1.25, r * math.sin(a) * .8; x, y = x * math.cos(g) - y * math.sin(g) * .6, x * math.sin(g) * .6 + y * math.cos(g)
        if math.hypot(x, y) < 35 and all(math.hypot(x - c, y - d) > 7.5 for c, d in pose): pose.append((x, y))
    for i, (x, y) in enumerate(pose): petale(p, x, y, rnd.uniform(6.5, 8.5), rnd.random() * 6.28, 1 + i, 2 if math.hypot(x, y) > 20 or i % 3 == 0 else 3 if i % 5 else 4)
    lots.append([p.build(f'petales{v}', 'sol')])
sk.variants(lots); sk.render(frames=range(1, 5), views=('sol',), min_island=4); sk.done('decal_petales')
