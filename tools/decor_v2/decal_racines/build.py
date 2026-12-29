# Racines a fleur de terre : elles sortent du sol, se divisent et y replongent. 3 formes, vue du dessus.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '_planche_v3_sols'))
from commun3 import *
R = [[-1, 'rac0'], [-.2, 'rac1'], [.15, 'rac2'], [.66, 'rac3'], [.93, 'rac4']]; sk.new(px=112, palette=palette(rac0='22171F', rac1='35252D', rac2='4C363B', rac3='654A4C', rac4='806264')); lots = []
F = [[([(-40, 6), (-24, 1), (-8, 5), (8, -1), (24, 4), (40, -3)], 5.2), ([(-8, 5), (2, 14), (16, 19), (27, 26)], 3.6), ([(8, -1), (14, -11), (27, -17)], 3.2), ([(-24, 1), (-31, -10), (-42, -14)], 3)],
     [([(-30, 26), (-19, 14), (-7, 8), (4, -3), (17, -9), (27, -24)], 5.4), ([(-7, 8), (8, 13), (22, 11), (36, 16)], 3.6), ([(4, -3), (-7, -13), (-10, -27)], 3.5), ([(-19, 14), (-34, 9)], 2.8)],
     [([(-38, -8), (-22, -13), (-4, -7), (12, -13), (30, -9)], 4.6), ([(-22, 14), (-6, 9), (11, 14), (30, 10), (41, 14)], 4.4), ([(-4, -7), (3, 1), (-6, 9)], 3), ([(12, -13), (22, -23)], 2.8)]]
for v, f in enumerate(F):
    rnd = random.Random(70 + v); t = dk.Pile(['terre5', 'terre5', 'terre6']); h = dk.Pile(['herbe3', 'herbe4', 'herbe5']); l = []
    for i, (pts, r) in enumerate(f):
        n = len(pts); rr = [r * (1 - .72 * (k / (n - 1)) ** 1.3) if (v, i) in ((0, 1), (0, 2), (0, 3), (1, 1), (1, 2), (1, 3), (2, 2), (2, 3)) else r * (1 - .75 * abs(2 * k / (n - 1) - 1) ** 1.6) for k in range(n)]
        l.append(dk.limb(f'racine{v}_{i}', [(x, y, 1 + rr[k] * .5) for k, (x, y) in enumerate(pts)], rr, [R], 'racines', bumps=.7, seed=v + i))
        for k in range(n - 1):
            for q in range(9):
                u = q / 9; x, y = pts[k][0] + (pts[k + 1][0] - pts[k][0]) * u, pts[k][1] + (pts[k + 1][1] - pts[k][1]) * u; e = rr[k] + (rr[k + 1] - rr[k]) * u
                cm.poly(t, galet(rnd, x + rnd.uniform(-1.5, 1), y - 1.4 + rnd.uniform(-1.5, .6), e + rnd.uniform(1.5, 4.5), .85, 7), -6, 1 if q % 3 else 2)
                if rnd.random() < .34 or u + k > n - 1.4 or (k == 0 and u < .3 and i == 0): brin(h, x + rnd.uniform(-e, e), y - e - rnd.uniform(1.5, 3.5), rnd.uniform(4, 7.5), 2.8, rnd.gauss(0, .4), 14, rnd.choice((0, 1, 1, 2)))
    lots.append(l + [t.build(f'terre{v}', 'racines'), h.build(f'herbe{v}', 'racines')])
sk.variants(lots); sk.render(frames=range(1, 4), views=('sol',), min_island=5); sk.done('decal_racines')
