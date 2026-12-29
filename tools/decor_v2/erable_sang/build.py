# Erable de sang : tronc double, plateaux de feuillage en nuages etages, branches visibles entre eux.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "_planche_v3_vegetation"))
from commun import *
neuf(256)
dk.limb('tronc', [(0, 0, -3), (3, 0, 16), (-3, 0, 40), (6, 2, 66), (2, 4, 100), (10, 6, 150)], [14, 11, 9, 8, 6, 4], 'tronc', 'tronc', seg=40, bumps=1.1, ridges=(4, 7), twist=.3)
racines('tronc', [(-24, -3, 5), (-12, -10, 4.5), (13, -10, 4.5), (25, -2, 5)])
dk.limb('br1', [(0, 1, 44), (-20, -2, 62), (-42, -4, 74), (-50, -4, 110)], [7, 6, 4.5, 3], 'tronc', 'tronc', seg=16, bumps=.6)
dk.limb('br2', [(5, 1, 62), (24, -2, 74), (46, -4, 82), (56, -4, 100)], [6.5, 5.5, 4, 3], 'tronc', 'tronc', seg=16, bumps=.6)
dk.limb('br3', [(3, 4, 96), (-14, 2, 112), (-26, 2, 140)], [5, 4, 3], 'tronc', 'tronc', seg=16, bumps=.5)
for i, (x, y, z, a, b, c) in enumerate(((8, 26, 189, 32, 22, 17), (-24, 4, 160, 38, 28, 16), (38, 4, 150, 36, 28, 16), (-48, -4, 122, 36, 28, 15), (54, -4, 110, 34, 28, 14), (4, -20, 124, 32, 24, 14), (-30, -22, 92, 24, 20, 10))):
    touffes(f'nuage{i}', [(x, y, z, a, b, c)], 'erab' if i < 3 else 'erab_ombre', touffe=17, leaf=9, mix=.6, plat=.7, seed=i + 2, forme=ERABLE, bruit=.05, noyau=1.02)
sk.ball('ombre', (0, 34, 146), (46, 5, 46), 'erab2', 'ombre'); fin('erable_sang')
