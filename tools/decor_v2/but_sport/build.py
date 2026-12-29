# But du terrain de sport : fourche gothique de fer clair, bras en ogive, fers de lance, chauve-souris au centre, deux rubans.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "_planche_v3_campus"))
from commun import *
sk.new(px=144, palette='decor'); W = 41
dk.facet(sk.lathe('socle', [(12, 0), (12, 4), (9, 6), (7, 11), (4, 13)], 'pierre', 'socle', seg=8, rings=0))
sk.lathe('fut', [(3.4, 12), (3.2, 26), (5, 27), (5, 30), (3.2, 31), (3, 44)], FERB, 'fut')
for s in (-1, 1):
    dk.limb(f'bras{s}', [(0, 0, 45), (s * 15, 0, 45), (s * 28, 0, 45.5), (s * 36, 0, 49), (s * W, 0, 58), (s * W, 0, 74), (s * W, 0, 98)], [3, 3, 3, 3, 2.9, 2.7, 2.5], FERB, 'bras', seg=14)
    dk.limb(f'volute{s}', [(s * 2, 0, 24), (s * 7, 0, 30), (s * 14, 0, 36), (s * 24, 0, 43)], [2, 2, 2, 2], FERB, 'bras', seg=8)
    sk.lathe(f'bague{s}', [(4.4, 95), (4.8, 97), (4.4, 99)], 'gold', f'bague{s}', loc=(s * W, 0, 0))
    dk.plate(f'lance{s}', [(s * W - 1.5, 98), (s * W + 1.5, 98), (s * W + 5, 104), (s * W, 114), (s * W - 5, 104)], 4, FERB, f'lance{s}', bevel=1.4)
    c = CRAM if s < 0 else CREME
    dk.limb(f'ruban{s}', [(s * W, -3, 93), (s * (W - 6), -3, 90), (s * (W - 8), -3, 83), (s * (W - 13), -3, 78)], [2, 2.4, 2.4, 1], c, f'ruban{s}', seg=8); sk.ball(f'noeud{s}', (s * W, -3, 93), 3, c, f'noeud{s}')
    dk.limb(f'rubanb{s}', [(s * W, -3.6, 93), (s * (W - 2.5), -3.6, 86), (s * (W - 1), -3.6, 80), (s * (W - 4), -3.6, 74)], [2, 2.2, 2, 1], c, f'rubanb{s}', seg=8)
a = [(0, 6), (2, 9.5), (3.4, 6), (7, 7), (11, 11), (18, 10), (15.5, 6), (15, 1.5), (11, 3), (8, -1), (4.5, .6), (0, -5)]
dk.plate('chauve', [(x, z + 45) for x, z in a] + [(-x, z + 45) for x, z in a[-2:0:-1]], 3, r5('cape_d', 'cape_e', 'red_d', 'red_m', 'red'), 'chauve', loc=(0, -4.5, 0), bevel=1)
sk.render(); sk.done('but_sport')
