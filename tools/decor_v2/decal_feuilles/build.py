# Feuilles mortes au sol : 4 semis, bruns, ocres et prunes sourds. Vue du dessus.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '_planche_v3_sols'))
from commun3 import *
C = [('4A2A2C', '6B3A34', '86503F'), ('5A3524', '85532F', 'A8733F'), ('3E2236', '5C3148', '76445A')]
sk.new(px=84, palette=palette(**{f'mort{i}{k}': h for i, t in enumerate(C) for k, h in enumerate(t)})); lots = []; M = ['herbe1'] + [f'mort{i}{k}' for i in range(3) for k in range(3)]
OVALE = [(-.5, 0), (-.25, -.24), (.1, -.27), (.55, 0), (.1, .27), (-.25, .24)]
LOBES = [(-.42, -.06), (-.3, -.42), (-.08, -.24), (.1, -.5), (.2, -.2), (.56, 0), (.2, .2), (.1, .5), (-.08, .24), (-.3, .42), (-.42, .06)]
def feuille(p, x, y, l, a, z, c, f):
    m = 1 + c * 3; t = lambda q, u=0, w=0: [(i + u, j + w) for i, j in cm.place(q, x, y, a, l)]
    cm.poly(p, t(f, -.5, -1.2), z, 0); cm.poly(p, t(f), z + .2, m + 1); h = [q for q in f if q[1] >= 0] if math.cos(a) > 0 else [q for q in f if q[1] <= 0]
    cm.poly(p, t(h), z + .3, m + 2); cm.trait(p, t([(-.72, 0), (.3, 0)]), 1.25, z + .4, m)
for v in range(4):
    rnd = random.Random(80 + v); p = dk.Pile(M); pose = []; n = (10, 7, 12, 6)[v]; g = v * 1.1
    while len(pose) < n:
        r = abs(rnd.gauss(0, 19)); a = rnd.random() * 2 * PI; x, y = r * math.cos(a), r * math.sin(a) * .7; x, y = x * math.cos(g) - y * math.sin(g), x * math.sin(g) * .8 + y * math.cos(g)
        if math.hypot(x, y) < 33 and all(math.hypot(x - c, y - d) > 9.5 for c, d in pose): pose.append((x, y))
    for i, (x, y) in enumerate(pose): lob = i % 3 == 0; feuille(p, x, y, rnd.uniform(10.5, 12.5) if lob else rnd.uniform(8, 11), rnd.random() * 6.28, 1 + i, rnd.choice((0, 0, 1, 1, 2)), LOBES if lob else OVALE)
    lots.append([p.build(f'feuilles{v}', 'sol')])
sk.variants(lots); sk.render(frames=range(1, 5), views=('sol',), min_island=5); sk.done('decal_feuilles')
