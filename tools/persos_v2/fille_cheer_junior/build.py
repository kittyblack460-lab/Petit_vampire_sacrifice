# Pom-pom girl : deux couettes bondissantes, veste d equipe a manches blanches, fanion. Elle sautille.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "commun_filles"))
from fille import *
debut(cheveux=dict(base='facc15', sombre='6A1C10'), robe='e11d48', accent=dict(base='ffffff', teintes=['7F739E', 'A79CC2', 'CFC6E2', 'F6F2FC', 'FFFFFF']), peau='d89a67', iris='7A4A1E')
def dessin(P):
    b = P.bob; w = P.sin(1, 1.6); w2 = P.sin(2, 2.6); up = 1.5 * (1 if P.marche else 0)
    jambes(P, 's', 'd', 'botte', tige_mat='blanc', semelle='blanc', haut=5, leve=4.2)
    tissu('jupe', [(0, 18 + b, 6, 5), (0, 15 + b, 7.6, 6), (-.3 - w * .2, 8.6 + b, 9.8, 7.6)], ['a', 'd'], lambda a, t, x, z: 1 if t > .82 else 0, plis=10, ampl=1.1, pointu=True)
    cou(P)
    buste(P, ['d', 'a'], lambda a, t, x, z: 1 if t > .9 or .78 < t < .84 or abs(a) < .14 else 0, r=(5.4, 6.4, 6.6, 6.8), bas=15.5, creux=1); tissu('col', [(1.4, 32 + b, 4, 3.6), (1.2, 29.2 + b, 5.4, 4.8)], ['a', 'd'], lambda a, t, x, z: 1 if .35 < t < .7 else 0)
    motif('buste', ['.CC', 'CC.', 'CC.', '.CC'], -3, 25 + b, -9, {'C': 'a3'})
    # couettes : une de chaque cote, chacune serree par une boule blanche
    X, Z = P.tx, P.tz
    for sx, ox, y, g in ((-1, -9.5, -2, 'couette_p'), (1, 11, 6, 'couette_l')):
        tige(g, [(X + ox, y, Z + 18), (X + ox + sx * 5.4, y, Z + 19.5 + up), (X + ox + sx * 9 - w * .4, y, Z + 13 + up * .8), (X + ox + sx * 8 - w * .8, y, Z + 5), (X + ox + sx * 11.4 - w2 * .7, y, Z - 1 + abs(w2) * .5)], [2, 4, 4.6, 3.6, .7], 'h', bumps=.5, ridges=(3, 5)); boule(g + '2', (X + ox + sx * 1.6, y - 5, Z + 19), 2.9, 'a')
    tete(P, 'grand', 'rire', 'doux', oreille=True)
    cheveux(P, 'junior', [(-5, -9), (-5.4, 7), (-6, 11), (-4, 14), (-1, 13.4), (1, 15.6), (3.4, 13.4), (6, 15.4), (8.4, 13.4), (10.4, 14), (11.6, 11), (12, 6), (12, -9)], [[(-14, -3), (-14, 7), (-8, 6), (-6, 9), (-4, 6), (-4, -3)]], raies=6, raie=(1, 24))
    meche(P, [(-6, -9, 12), (-6.8, -10, 7), (-6 - w * .4, -10, 2)], [1.5, 1.6, .5])
    bras(P, 'p', (-7.8 + (P.balance(.4, 4) if P.marche else 0), 17.6 + (abs(P.balance(.4)) if P.marche else 0)), 'a', revers='d', r=(3, 2.8, 2.5))
    g = P.geste if not P.charme else 0; m = bras(P, 'l', (11 + g * .8 - (P.balance(.4, 1.5) if P.marche else 0), 20.5 + g * 5), 'a', revers='d', sens=1, y=-9, grp='bras_c', r=(3, 2.8, 2.5))
    q = V((m.x, -11, m.z)); ax = V((.26, 0, .966)); tige('fanion', [q - ax * 4, q + ax * 14], .9, 'cuir', sub=1); s = P.sin(.5, 1.3, 2 if P.marche else 1); a, c = q + ax * 13.4, q + ax * 5
    plat('fanion', [(a.x, a.z), (a.x + 6, a.z - 2 + s * .6), (a.x + 13, a.z - 5.4 - s), (c.x + 6, c.z + 2 + s * .5), (c.x, c.z)][::-1], -12, 'd'); motif('fanion', ['CC', 'CC'], round(a.x) + 2, round(a.z) - 3, -13, {'C': 'a3'}); boule('bras_c', (m.x, -13, m.z), (2, 1, 2), 's')
finir('fille_cheer_junior', dessin, prio={'couette_p': 13, 'couette_p2': 14, 'couette_l': 1, 'couette_l2': 1.5, 'ecusson': 8, 'bras_c': 10, 'fanion': 9.8}, bob='saute', coeur=((-32, 40), (25, 45)))
