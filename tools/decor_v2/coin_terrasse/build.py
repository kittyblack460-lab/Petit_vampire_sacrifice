# Coins de la bordure de la terrasse : de carre avec un losange prune, comme les cabochons du sol. Sortants NE NO SE SO, centres sur l'angle.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '_planche_v3_sols'))
from commun3 import *
sk.new(px=84, palette=palette(joint='46303A', prune='4C2F49', prune3='62415B', **MARGE)); lots = []
for i, (nom, sx, sy) in enumerate(COINS):
    rnd = random.Random(190 + i); p = pile_marge(); h = dk.Pile(['herbe3', 'herbe4', 'herbe5'])
    for f in (lambda s, t: (s * sx, t * sy), lambda s, t: (t * sx, s * sy)): cm.poly(p, [f(-46, -8), f(8, -8), f(8, 7.4), f(-46, 7.4)], 0, 1); pierre_marge(p, rnd, f, -42, -10); pierre_marge(p, rnd, f, -70, -42)
    cm.poly(p, dk.rough_rect(-11, -11, 22, 22, 2.5, .3, rnd), .3, 1); p.slab(dk.rough_rect(-10, -10, 20, 20, 2.5, .3, rnd), .5, 6, 2.4, 0); cm.poly(p, [(5.4, 0), (0, 5.4), (-5.4, 0), (0, -5.4)], 7, 5); cm.poly(p, [(4, 0), (0, 4), (-4, 0), (0, -4)], 7.2, 3)
    pied_marge(h, rnd, [(rnd.uniform(-36, -12) * sx, 7.5 * sy), (7.5 * sx, rnd.uniform(-36, -14) * sy), (rnd.uniform(-8, 8), 10 if sy > 0 else -11)])
    lots.append([p.build('coin' + nom, 'sol'), h.build('herbe' + nom, 'sol')])
sk.variants(lots); sk.render(frames=range(1, 5), views=('sol',), edges='NSEW', min_island=4); sk.done('coin_terrasse')
