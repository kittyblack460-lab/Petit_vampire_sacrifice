# Champignons de nuit : chapeaux bleu lune doucement lumineux (calque lumiere), pieds pales. 4 groupes, vue decor.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '_planche_v3_sols'))
from commun3 import *
sk.new(px=60, palette=palette()); lots = []; CH = [[-1, 'saule2'], [-.35, 'astral0'], [.38, 'astral1'], [.9, 'astral2']]; PIED = [[-1, 'saule3'], [-.1, 'shade2'], [.4, 'shade']]
S = [((-6, 1, 15, 8), (6, -2, 9, 6)), ((0, 0, 19, 9.5), (-11, -2, 9, 5), (10, -3, 7, 4.5)), ((-8, -1, 8, 5.5), (0, 1, 12, 6.5), (9, -2, 7, 5)), ((-4, 0, 12, 9), (9, -2, 14, 6))]
for v, s in enumerate(S):
    rnd = random.Random(11 + v); l = []
    for i, (x, y, z, r) in enumerate(s):
        g = f'champi{i}'; l.append(sk.lathe(f'pied{v}_{i}', [(r * .34, 0), (r * .24, z * .4), (r * .26, z)], [PIED], g, None, (x, y, 0), seg=24))
        haut = r * (.8 if (v + i) % 2 else 1.0); pr = [(.01, z - .5), (r * .8, z - .8), (r, z + .3)] + [(r * math.cos(t * PI / 2) ** .8, z + haut * math.sin(t * PI / 2)) for t in (.2, .4, .6, .8)] + [(.01, z + haut)]
        c = sk.lathe(f'chapeau{v}_{i}', pr, [CH], g, None, (x, y, 0), seg=48); l.append(c)
        for a, e, q in ((-1.9, .55, .17), (-1.1, .95, .15), (-2.6, .95, .13))[:3 if r > 6 else 1]: l.append(sk.ball(f'point{v}_{i}_{q}', (x + r * math.cos(a) * math.cos(e) * .96, y + r * math.sin(a) * math.cos(e) * .96, z + haut * math.sin(e) * .97), max(1.15, r * q), 'astral3', g))
    lots.append(l)
sk.variants(lots); sk.render(frames=range(1, 5), outline='saule0'); sk.done('champignons')
