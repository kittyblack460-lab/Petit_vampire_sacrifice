# Bordure de la terrasse : petites pierres claires, 13 px de large. N S E O, limite au milieu de la case, repetition de 84 dans la longueur.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '_planche_v3_sols'))
from commun3 import *
sk.new(px=84, palette=palette(joint='46303A', prune='4C2F49', prune3='62415B', **MARGE)); lots = []
for i, nom in enumerate('NSEO'):
    rnd = random.Random(180 + i); f = (lambda s, t: (s, t), lambda s, t: (s, -t), lambda s, t: (t, s), lambda s, t: (-t, s))[i]; p = pile_marge(); h = dk.Pile(['herbe3', 'herbe4', 'herbe5'])
    cm.poly(p, [f(-46, -8), f(46, -8), f(46, 7.4), f(-46, 7.4)], 0, 1)
    for s0, s1 in ((-70, -42), (-42, -14), (-14, 14), (14, 42), (42, 70)): st = random.Random(round((s0 + 42) % 84) + i); pierre_marge(p, st, f, s0, s1)
    q = [(rnd.uniform(-38, 38), 7.5) for _ in range(6)]; pied_marge(h, rnd, [f(*k) for k in q])
    lots.append([p.build('marge' + nom, 'sol'), h.build('herbe' + nom, 'sol')])
sk.variants(lots); sk.render(frames=range(1, 5), views=('sol',), edges='NSEW', min_island=4); sk.done('bord_terrasse')
