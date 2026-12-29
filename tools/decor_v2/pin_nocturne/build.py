# Pin de nuit : six jupes de branches nettes, chacune claire dessus et creusee dessous.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "_planche_v3_vegetation"))
from commun import *
neuf(256); rnd = random.Random(5); d = sk._axes('decor')[2]
dk.limb('tronc', [(0, 0, -2), (1, 0, 14), (0, 0, 60)], [9, 7.5, 6], 'tronc', 'tronc', bumps=.8); racines('tronc', [(-15, -3, 4), (15, -3, 4), (3, -10, 3.5)], h=10)
for e, (z, H, r, n) in enumerate(((22, 62, 60, 13), (50, 56, 51, 12), (78, 50, 42, 10), (105, 44, 33, 9), (130, 40, 24, 7), (150, 46, 13, 6))):
    g = f'jupe{e}'; sk.lathe(f'cone{e}', [(r * .62, z + 6), (r * .5, z + H * .3), (r * .24, z + H * .65), (.5, z + H)], 'pin_ombre', g, rings=1, seg=48)
    p = dk.Pile(['pin'])
    for k in range(n):
        a = -math.pi / 2 + 2 * math.pi * (k + .5 * (e % 2)) / n; u = V((math.cos(a), math.sin(a), 0))
        if u.dot(d) < -.45: continue
        q = r * rnd.uniform(.93, 1.05); dz = rnd.uniform(-3, 3); nm = (u * .75 + V((.12, 0, .42))).normalized()
        P = [u * q * .06 + V((0, 0, z + H)), u * q * .34 + V((0, 0, z + H * .5)), u * q * .72 + V((0, 0, z + H * .16 + dz)), u * q + V((0, 0, z + dz + 1))]
        meche(p, P, 3 if e < 5 else .8, .8, rnd, leaf=8, nm=nm, mix=.5, bas=.05, tete=1.0 if e < 5 else .1, pend=.45, bruit=.03, pas=1.5, ventre=2.4 * r / 60 + .8)
    p.build(g, g)
sk.lathe('pointe', [(2.6, 180), (2, 192), (.4, 206)], 'pin', 'jupe5', rings=1); fin('pin_nocturne')
