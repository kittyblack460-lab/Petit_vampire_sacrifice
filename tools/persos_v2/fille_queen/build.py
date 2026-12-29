# Reine de sororite : diademe, tres longs cheveux clairs, manteau magenta borde de fourrure, sceptre. Demarche lente, main sur la hanche.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "commun_filles"))
from fille import *
debut(cheveux=dict(base='fef08a', teintes=['8A4E3A', 'C68A48', 'E9BE5E', 'FBE583', 'FFFBD6']), robe='db2777', accent=dict(base='fbbf24', sombre='7A200C'), peau='ffe4d6', iris='C0268E')
def dessin(P):
    b = P.bob; w = P.sin(1, 1.1); w2 = P.sin(2, 1.8); g = P.geste if not P.charme else 0; tr = 1 if P.marche else 0
    jambes(P, 'blanc', 'blanc', 'talon', haut=6, leve=2.8)
    tissu('jupe', [(0, 19.5 + b, 4.8, 4.3), (-.2, 15 + b, 7, 5.6), (-.9 - w * .3, 9 + b * .5, 9.6, 7.6), (-1.8 - w * .7, 4.4, 12, 9)], ['d', 'a', 'blanc'], lambda a, t, x, z: 2 if t > .8 else 1 if abs(a) < .1 + .03 * t else 0, plis=8, ampl=1.1)
    cou(P); buste(P, ['d', 'a'], lambda a, t, x, z: 1 if abs(a) < .13 or t > .86 else 0, r=(4.7, 5.2, 4.3, 5.4), bas=17.5)
    for k, (x, r) in enumerate(((-3.5, 6), (-8.4, 4.8))):
        k1 = g * 3 * k; tige('cheveux_dos', [(P.tx + x, 7, P.tz + 17), (P.tx + x - 3.4, 8, P.tz + 7), (P.tx + x - 1.6 - w * .5 - k1, 8, P.tz - 2), (P.tx + x - 4.6 - w - 1.5 * tr - k1 * 1.5, 8, P.tz - 11), (P.tx + x - 2.4 - w2 - 2 * tr - k1, 8, P.tz - 17), (P.tx + x - 5.4 - w2 - 3 * tr - k1, 8, P.tz - 21 + 3 * k)], [r, r + .8, r - .2, r, r - 1.4, .7], 'h', bumps=.7, ridges=(3, 5))
    X, Z = tete(P, 'mi_clos', 'coin', 'fier')
    cheveux(P, 'queen', [(-5.8, -9), (-6.2, 6), (-6, 11), (-3, 14.6), (2, 18.6), (4, 18.8), (7.4, 16), (10.6, 11.6), (11.4, 6), (11.4, -9)], raies=6, raie=(3.4, 24))
    meche(P, [(-8, -8, 13), (-9.4, -9, 5), (-7.6 - w * .4, -10, -2), (-9.4 - w * .8, -10, -9)], [2.7, 3, 2.6, .7], grp='meche_p'); meche(P, [(11.2, -6, 14), (12.8, -7, 6), (11.6 - w * .3, -7, -1), (13 - w * .6, -7, -6)], [1.6, 2, 1.8, .6])
    # diademe
    tige('diademe', [(X - 7.6, -10, Z + 19), (X + 1.6, -13, Z + 20.4), (X + 10, -9, Z + 19)], 1.2, 'or', sub=4)
    for dx, h in ((-6.4, 5), (1.6, 8), (9, 5)): tige('diademe', [(X + dx, -12, Z + 19.6), (X + dx, -12, Z + 20 + h)], [2.3, .9], 'or', sub=2); boule('diademe', (X + dx, -12, Z + 20.4 + h), 1.35, 'or')
    for dx in (-2.4, 5.4): tige('diademe', [(X + dx, -12, Z + 19.6), (X + dx, -12, Z + 23.4)], [1.5, 1], 'or', sub=1)
    motif('diademe', ['RR', 'RR'], X + 1, Z + 23, -15, {'R': 'coeur'})
    # col de fourrure
    for x, y, z, r in ((-5.4, -3, 28, 2.8), (-2.6, -6, 28.8, 2.9), (.8, -8, 27.8, 2.8), (4.4, -8, 27.6, 2.7), (7, -4, 28.6, 2.5)): boule('fourrure', (x, y, z + b), (r, r, r * .85), 'blanc')
    boule('broche', (3, -12, 27 + b), 1.5, 'or')
    if g > .3: bras(P, 'p', (-9 - g * 1.5, 26 + g * 7), 'd', revers='blanc', sens=1, y=-11)
    else: bras(P, 'p', (-4.4, 19.2), 'd', revers='blanc', sens=1, l=(5.6, 5.4))
    m = bras(P, 'l', (14.4 + (P.balance(0, .8) if P.marche else 0), 21.5 + (P.sin(.6, .5) if P.marche else 0)), 'd', revers='blanc', sens=1, y=-8, grp='bras_c')
    ax = V((.3, 0, .954)); q = V((m.x, -10.5, m.z)); tige('sceptre', [q - ax * 8, q + ax * 9], 1.05, 'or', sub=1); boule('sceptre', q + ax * 10, (2.4, 2, 1.2), 'or'); boule('sceptre2', q + ax * 13, 2.9, 'a_r'); tige('sceptre', [q + ax * 15.4, q + ax * 18], [1.2, .5], 'or', sub=1); motif('sceptre2', ['E'], round(q.x + 2), round(q.z + 15), -16, {'E': 'eclat'}); boule('bras_c', (m.x, -12.5, m.z), (2, 1, 2), 's')
import fille; fille.rampe('a_r', 'E62950'); sk.S['pal'] = fille.PAL
finir('fille_queen', dessin, menton=29, prio={'meche_p': 12.5, 'diademe': 14, 'fourrure': 9.5, 'broche': 9.8, 'bras_c': 10, 'sceptre': 9.9, 'sceptre2': 10.5}, bob='glisse', coeur=((-31, 36), (25, 46)))
