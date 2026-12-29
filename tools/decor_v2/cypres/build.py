# Cypres : une seule flamme etroite faite de langues de feuillage qui montent.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "_planche_v3_vegetation"))
from commun import *
neuf(256); rnd = random.Random(3); d = sk._axes('decor')[2]
dk.limb('tronc', [(0, 0, -2), (1, 0, 10), (0, 0, 30)], [8, 6.5, 6], 'tronc', 'tronc', bumps=.8)
racines('tronc', [(-12, -3, 3.5), (12, -3, 3.5), (2, -8, 3)], h=9)
sk.lathe('coeur', [(14, 14), (17, 30), (17, 70), (12, 115), (5, 150), (1, 170)], 'cyp_ombre', 'coeur', rings=1, seg=48)
# grandes langues de feuillage : depart z, hauteur, rayon, nombre, largeur, decalage
for e, (z, H, r, n, l, dec) in enumerate(((14, 88, 16, 7, 9, 0), (44, 92, 16, 6, 9, .5), (80, 86, 12, 5, 8, .1), (112, 74, 5, 3, 7.5, .4), (138, 62, 0, 1, 7, 0))):
    for k in range(n):
        a = -math.pi / 2 + 2 * math.pi * (k + dec) / n; u = V((math.cos(a), math.sin(a), 0))
        if u.dot(d) < -.3: continue
        p = dk.Pile(['cyp']); h = H * rnd.uniform(.86, 1.1); b = u * r + V((0, 1.5 * e, 0)); nm = (u + V((.12, 0, .3))).normalized(); s = 4 * rnd.choice((-1, 1)); z0 = z + rnd.uniform(-4, 4) * (e > 0)
        P = [b * .8 + V((0, 0, z0)), b + V((-s * .4, 0, z0 + h * .28)) + u * 3, b * .85 + V((s * .3, 0, z0 + h * .62)) + u * 2, b * .5 + V((s, 0, z0 + h))]
        meche(p, P, l * .8, .8, rnd, leaf=8, nm=nm, mix=.4, bas=-.35, tete=.95, pend=-.3, bruit=.03, pas=1.5, ventre=.5); p.build(f'langue{e}_{k}', f'langue{e}_{k}')
fin('cypres')
