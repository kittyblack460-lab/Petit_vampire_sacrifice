# Cailloux : petites pierres a facettes a demi enfouies, seules ou groupees, un peu d'herbe au pied. 6 formes, vue decor.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '_planche_v3_sols'))
from commun3 import *
sk.new(px=60, palette=palette()); lots = []; R = [[-1, 'pierre1'], [-.25, 'pierre2'], [.25, 'pierre3'], [.8, 'pierre4']]
S = [((0, 0, 10, 7, 9),), ((-6, 1, 9, 6, 11), (7, -2, 6, 5, 5)), ((-9, 0, 5.5, 4, 5), (1, -3, 4.5, 4, 4), (9, 1, 6.5, 5, 7)), ((0, 0, 14, 8, 6),), ((-5, -2, 6, 5, 5), (5, 2, 8, 6, 12)), ((-10, 1, 4.5, 4, 4), (0, -2, 7, 5, 6), (10, 0, 4, 3.5, 3.5))]
for v, s in enumerate(S):
    rnd = random.Random(3 + v); l = [roc(f'roc{v}_{i}', *q, rnd, [R]) for i, q in enumerate(s)]; h = dk.Pile(['herbe3', 'herbe4', 'herbe5', 'feuille3'])
    for i, (x, y, rx, ry, rz) in enumerate(s):
        for t in [rnd.uniform(-.7, -.25), rnd.uniform(.2, .7)][:2 if rx > 6 else 1]:      # deux ou trois brins devant la pierre, jamais hors de la silhouette
            for q, m, lo in ((-.5, 1, 5), (.1, 3, 6.5), (.6, 2, 4.5)): lame(h, x + t * rx + q * 3, y - ry * math.sqrt(1 - t * t) * .9, lo, 2.8, q, m, q * .4)
    lots.append(l + [h.build(f'herbe{v}', 'herbe')])
sk.variants(lots); sk.render(frames=range(1, 7), outline='pierre0'); sk.done('cailloux')
