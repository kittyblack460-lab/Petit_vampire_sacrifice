# Etudiante en art : grand beret corail, cheveux magenta ondules, blouse ample tachee, palette et pinceau leve.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "commun_filles"))
from fille import *
debut(cheveux='c026d3', robe='a855f7', accent='f43f5e', peau='ffe4d6', iris='9333EA', bois='B8743C')
def dessin(P):
    b = P.bob; w = P.sin(1, 1.2); w2 = P.sin(2, 1.6)
    jambes(P, 'noir', 'a', 'basket', semelle='blanc', leve=3.6)
    tissu('jupe', [(0, 24 + b, 6, 5), (0, 18 + b, 7.6, 6), (-.3 - w * .3, 8.6 + b, 11, 8.4)], ['d'], plis=9, ampl=1.2)
    for x, z, c in ((-3, 14, 'c1'), (2, 11, 'c2'), (6, 16, 'c3')): motif('jupe', ['CC', 'CC', '.C'], x, z + b, -14, {'C': {'c1': 'or4', 'c2': 'ciel', 'c3': 'a3'}[c]})
    cou(P); buste(P, ['d'], None, r=(5.4, 6, 6, 6.6), bas=17)
    for k, (x, r) in enumerate(((-6.6, 4.4), (-10.6, 3.2))): tige('cheveux_dos', [(P.tx + x + 3, 5, P.tz + 16), (P.tx + x - 2, 6, P.tz + 8), (P.tx + x + .4 - w * .5, 6, P.tz + 1), (P.tx + x - 3 - w, 6, P.tz - 5), (P.tx + x - 1.6 - w2, 6, P.tz - 10 + 3 * k)], [r, r + 1, r, r - .4, .8], 'h', bumps=.6)
    X, Z = tete(P, 'grand', 'sourire', 'doux')
    cheveux(P, 'artist', [(-5.6, -9), (-6, 8), (-5.4, 12), (-3, 13.6), (0, 17), (3, 14.6), (6, 13.6), (9.4, 15.4), (11, 12), (11.4, 6), (11.4, -9)], raies=6)
    meche(P, [(-8, -8, 13), (-9.6, -9, 6), (-7.6 - w * .4, -9, 0), (-9.8 - w * .8, -9, -5)], [2.6, 3, 2.6, .7], grp='meche_p'); meche(P, [(11, -6, 14), (12.8, -7, 7), (11.4 - w * .3, -7, 1), (13 - w * .6, -7, -3)], [1.6, 2, 1.8, .6])
    # beret penche
    boule('beret', (X - 3, 0, Z + 22.2), (13.4, 11.5, 4.9), 'a', 2.3, (0, math.radians(-11), 0), seg=48); tige('beret', [(X - 4, -1, Z + 26.4), (X - 3.2, -1, Z + 28.6)], [1.2, .9], 'a', sub=1); tige('beret2', [(X - 10.8, -9, Z + 16.8), (X, -11.4, Z + 18.6), (X + 10.8, -7, Z + 20.8)], 1.3, 'a_f', sub=4)
    # foulard
    tissu('col', [(1.4, 32 + b, 4.4, 3.8), (1, 28.4 + b, 6, 5.4)], ['a'], plis=6, ampl=.4); tige('col', [(4, -7, 29 + b), (5.4, -8, 26 + b), (4.8 - w * .4, -8, 22 + b)], [1.5, 2, 1.6], 'a')
    m = bras(P, 'p', (-8.5 + (P.balance(.4, 1) if P.marche else 0), 19.5), 'd', revers='blanc')
    boule('palette', (m.x - 2, -13, m.z - .4), (7.4, 1.2, 5.6), 'bois', 2.2, (0, math.radians(-14), 0))
    for dx, dz, c in ((-6, 2, 'a3'), (-2, 4, 'or4'), (2, 3, 'ciel'), (-6, -2, 'eclat'), (-1, -3, 'h3')): motif('palette', ['CC', 'CC'], round(m.x - 2.4) + dx, round(m.z) + dz, -16, {'C': c})
    boule('bras_p', (m.x + 1.6, -17, m.z - .4), (1.6, 1, 1.5), 's')
    u = P.a * T; g = 0 if P.marche or P.charme else 1
    m = bras(P, 'l', (11.6 + g * 2.2 * math.sin(u), 24 + g * 2.6 * (1 - math.cos(u)) + (P.sin(.7, .7) if P.marche else 0)), 'd', revers='blanc', sens=1, y=-9, grp='bras_c')
    ax = V((.5, 0, .87)); q = V((m.x, -12, m.z)); tige('pinceau', [q - ax * 4, q + ax * 7], .95, 'bois', sub=1); tige('pinceau', [q + ax * 7, q + ax * 8.4], 1.3, 'argent', sub=1); tige('pinceau', [q + ax * 8.2, q + ax * 10.4, q + ax * 12.4], [1.4, 1.7, .5], 'a', sub=2); boule('bras_c', (m.x, -13.5, m.z), (1.9, 1, 1.9), 's')
from fille import PAL
finir('fille_artist', dessin, prio={'meche_p': 12.5, 'beret': 14, 'beret2': 13.8, 'palette': 15, 'bras_p': 14.5, 'bras_c': 16, 'pinceau': 15.5}, bob='leger', coeur=((-30, 36), (18, 45)))
