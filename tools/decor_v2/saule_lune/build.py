# Saule de lune : dome large, longs rideaux bleu argente qui s'ouvrent sur un gros tronc.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "_planche_v3_vegetation"))
from commun import *
neuf(256); rnd = random.Random(8); d = sk._axes('decor')[2]
dk.limb('tronc', [(0, 0, -3), (-3, 0, 20), (3, 0, 54), (-2, 2, 90), (4, 4, 140)], [17, 12, 10, 10, 6], 'tronc', 'tronc', seg=48, bumps=1.4, ridges=(4, 7), twist=.25)
racines('tronc', [(-30, -3, 6), (-15, -12, 5.5), (15, -12, 5.5), (31, -2, 6)], h=16)
couronne('fond', 74, 18, 172, 10, lambda c, v: rnd.uniform(30, 46), 'saul_ombre', rnd, dec=.5, ym=.5, arriere=True, l1=3, mix=.2, bas=.9)
couronne('bas', 88, 20, 178, 10, lambda c, v: rnd.uniform(12, 30) if abs(c) > .5 else rnd.uniform(92, 108), 'saul', rnd, dec=.12, bas=.75, bruit=.015, ym=.5, l1=2.4)
couronne('haut', 64, 14, 196, 10, lambda c, v: rnd.uniform(50, 80) if abs(c) > .6 else rnd.uniform(112, 126), 'saul', rnd, dec=.5, ym=.6, l1=2)
fin('saule_lune')
