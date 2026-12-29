# Sakura pleureur : tronc fin en S, dome de fleurs et guirlandes de petales de longueurs inegales.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "_planche_v3_vegetation"))
from commun import *
neuf(256); rnd = random.Random(4); d = sk._axes('decor')[2]
dk.limb('tronc', [(0, 0, -3), (-5, 0, 16), (-9, 0, 44), (3, 2, 76), (12, 4, 108), (2, 6, 150)], [12, 9, 7.5, 7, 6.5, 4], 'tronc', 'tronc', seg=40, bumps=1, ridges=(4, 7), twist=.35)
racines('tronc', [(-22, -3, 4.5), (-11, -9, 4), (12, -9, 4), (23, -2, 4.5)], h=13)
dk.limb('br1', [(3, 2, 78), (-14, 0, 100), (-34, -2, 124), (-52, -2, 134)], [6, 5, 4, 3], 'tronc', 'tronc', seg=16, bumps=.5)
dk.limb('br2', [(12, 3, 106), (30, 0, 124), (52, -2, 134)], [5.5, 4.5, 3], 'tronc', 'tronc', seg=16, bumps=.5)
k = dict(leaf=8, forme=RONDE, pend=3, bruit=.05, ventre=.7, l1=2.4, centre=.2)
couronne('fond', 62, 14, 166, 8, lambda c, v: rnd.uniform(66, 96), 'pleureur_ombre', rnd, dec=.5, ym=.5, arriere=True, x0=2, **k)
couronne('bas', 88, 17, 176, 8, lambda c, v: (rnd.choice((34, 56, 74)) + rnd.uniform(-6, 6)) if abs(c) > .45 else rnd.uniform(104, 116), 'pleureur', rnd, ym=.5, x0=2, **k)
couronne('haut', 62, 12, 184, 9, lambda c, v: rnd.uniform(80, 108) if abs(c) > .6 else rnd.uniform(126, 136), 'pleureur', rnd, dec=.5, ym=.6, x0=2, **k)
touffes('dome', [(4, 12, 188, 30, 20, 15), (-26, 12, 178, 24, 18, 12), (32, 12, 176, 26, 18, 13)], 'pleureur', touffe=15, leaf=8, mix=.6, seed=3, bruit=.05, dessous=-.2)
fin('sakura_pleureur')
