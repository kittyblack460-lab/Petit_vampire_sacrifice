# Petites taches de sang au sol, 4 variantes, taille reelle. Le jeu les garde quelques secondes puis les efface.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '_planche_effets'))
from commun import *
import random
sk.new(px=60, palette='decor'); im = []
def tache(cx, cy, r, m, rnd, dents=.22, k=.60, n=26):
    f = [rnd.uniform(0, 6.28) for _ in range(3)]; h = z()
    R = lambda a: r * (1 + dents * (.6 * math.sin(3 * a + f[0]) + .5 * math.sin(5 * a + f[1]) + .35 * math.sin(8 * a + f[2])))
    return poly([(cx + R(a) * math.cos(a), cy + k * R(a) * math.sin(a)) for a in (2 * math.pi * i / n for i in range(n))], m, h)
for s, R in enumerate((8.5, 11, 7, 12.5)):
    rnd = random.Random(40 + s); l = [tache(0, 0, R, 'cape_e', rnd), tache(-.4, -.2, R * .78, 'red_d', rnd, .2), tache(-.8, -.5, R * .42, 'red_m', rnd, .15)]
    l.append(poly([(R * .10, R * .30), (R * .44, R * .20), (R * .42, R * .32), (R * .14, R * .42)], 'red_l', z()))      # reflet cote lune
    for i in range(3 + s % 3):
        a = rnd.uniform(0, 6.28); d = R * rnd.uniform(1.35, 1.9); l.append(tache(d * math.cos(a), .6 * d * math.sin(a), rnd.uniform(1.4, 2.5), 'red_d' if i % 2 else 'cape_e', rnd, .1, .7, 10))
    im.append(l)
bande(im, 'tache_sang', soft=None, ms=500, min_island=2)
