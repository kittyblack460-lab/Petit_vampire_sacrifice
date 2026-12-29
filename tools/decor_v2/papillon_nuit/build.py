# Papillon de nuit pale, croissants de lune sur les ailes, 4 images de battement. Taille reelle, centre = corps.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '_planche_effets'))
from commun import *
sk.new(px=60, palette='decor'); im = []
H = [(.6, .5), (3.6, 5.2), (8.4, 7.4), (10.2, 4.6), (7.8, .8), (3.4, -.6), (.6, -.8)]; B = [(.6, -.4), (4.6, -1.2), (7.0, -4.0), (5.4, -7.4), (2.8, -6.6), (.8, -2.6)]
for k, a in enumerate((8, 48, 78, 40)):
    o = [sk.ball('corps', (0, 0, .6), (1.3, 4.0, 1.2), 'statue2', 'c'), sk.ball('tete', (0, 4.2, .6), 1.6, 'statue5', 'c'), sk.box('ant1', (-2.2, 7, .6), (1.1, 4.4, .5), 'statue2', 'c', rot=(0, 0, .6)), sk.box('ant2', (2.2, 7, .6), (1.1, 4.4, .5), 'statue2', 'c', rot=(0, 0, -.6))]
    for s in (-1, 1):
        e = sk.empty('pivot'); e.rotation_euler.y = math.radians(-s * a)
        for n, S, m in (('h', H, 'statue4'), ('b', B, 'statue3')):
            o.append(poly([(s * x, y) for x, y in S][::s], m, .2 if n == 'b' else .4)); o[-1].parent = e
        o.append(poly([(s * x, y) for x, y in ((5.0, 3.0), (7.4, 5.4), (8.4, 4.0), (6.8, 2.4))][::s], 'hair_m', .7)); o[-1].parent = e
        o.append(poly([(s * x, y) for x, y in ((3.4, -3.0), (5.2, -3.2), (4.6, -5.0))][::s], 'wine', .6)); o[-1].parent = e
    im.append(o)
bande(im, 'papillon_nuit', soft=None, ms=90, min_island=2, outline=None)
