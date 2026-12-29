# Poetesse gothique : longue robe violet sombre et cramoisie, cheveux noirs tres longs, ombrelle de dentelle sur l'epaule. Elle glisse plus qu'elle ne marche.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'commun_filles'))
from fille import *
from fille import _obj, _mesh
debut(cheveux=dict(base='18181b', teintes=['18132C', '282148', '3B326A', '564A90', 'A294E0']), robe=dict(base='4c0519', teintes=['33071A', '4C0519', '74102F', '9A1C42', 'D04668']), accent='e11d48', peau='fff1f2', iris='C81E46')

def ombrelle(P, main):
    """Dome a huit pans couche sur l'epaule, dentelle cramoisie au bord."""
    n = 8; tour = P.a * T / n; R = 19; H = 12; seg = 96; k = 14; v = []; f = []; idx = []
    for i in range(k + 1):
        t = i / k
        for j in range(seg):
            a = T * j / seg; q = ((a + tour) / T * n) % 1; fest = 4 * q * (1 - q)                # entre deux baleines, la toile remonte
            r = R * math.sin(t * math.pi / 2 * .98) * (1 - .08 * fest * t); z = H * math.cos(t * math.pi / 2 * .98) + fest * t ** 4 * 2.6 - 1.2 * t * t * fest; v.append((r * math.sin(a), -r * math.cos(a), z))
    for i in range(k):
        for j in range(seg):
            q = (((j + .5) / seg * T + tour) / T * n) % 1; f.append((i * seg + j, (i + 1) * seg + j, (i + 1) * seg + (j + 1) % seg, i * seg + (j + 1) % seg)); idx.append(2 if i >= k - 2 else 1 if q < .08 or q > .92 else 0)
    pen = math.radians(-42 + P.sin(.6, 1.5)); c = V((-15 + P.bx, 14, 40 + P.bob))
    o = _obj('ombrelle', _mesh('ombrelle', v, f, ['noir', 'd', 'a'], idx), 'ombrelle', c, (0, pen, 0)); ax = V((math.sin(pen), 0, math.cos(pen)))
    tige('ombrelle', [c + ax * (H - 1), c + ax * (H + 4)], [1.4, .9], 'argent', sub=1)
    tige('manche', [main - ax * 5 - V((0, -1, 0)), V((c.x, main.y + 1, c.z)) + ax], 1.1, 'argent', sub=1)

def dessin(P):
    s = P.sin(1.2, .8); b = P.bob
    jambes(P, 'noir', 'noir', 'basse', leve=2.2)
    pan = lambda a, t, x, z: 2 if t > .93 else 1 if abs(a) < .16 + .5 * t else 0
    tissu('jupe', [(0, 19.5 + b, 4.9, 4.2), (-.2, 16 + b, 7, 5.6), (-.8 - s * .4, 9, 9.6, 7.5), (-1.6 - s, 2.4, 13, 9.5)], ['noir', 'd', 'a'], pan, plis=11, ampl=1.0, tourne=.5 * s, creux=1)
    cou(P)
    buste(P, ['noir', 'd', 'a'], lambda a, t, x, z: 1 if abs(a) < .34 else 0, r=(4.6, 5.0, 4.3, 5.2), bas=17)
    tissu('col', [(1.4, 32 + b, 3.4, 3.2), (1.2, 30 + b, 5.2, 4.8), (1, 28 + b, 7, 6.4)], ['blanc'], plis=9, ampl=.7, creux=1.2)     # collerette
    motif('col2', ['.A.', 'AEA', '.A.'], 4, 30 + b, -12, {'A': 'a3', 'E': 'eclat'})
    w = P.sin(1.0, 1.0); w2 = P.sin(1.9, 1.5); tr = 1 if P.marche else 0
    for k, (x, r) in enumerate(((-3, 6), (-7.5, 4.6))): tige('cheveux_dos', [(P.tx + x, 6 - k, P.tz + 17), (P.tx + x - 2, 7 - k, P.tz + 5), (x - 2.4 - w * .5, 7 - k, 22 + b), (x - 3 - w - 1.5 * tr, 7 - k, 13 + b), (x - 3.4 - w2 - 2.5 * tr, 7 - k, 7.5 + b + k * 2)], [r, r + .6, r, r * .75, .8], 'h', bumps=.5, ridges=(4, 7))
    X, Z = tete(P, 'mi_clos', 'sage')
    fr = [(-6, -8), (-6, 13.6), (-3.5, 14.4), (-3, 13.4), (1, 14), (1.6, 13), (5.4, 13.8), (6, 13), (10, 13.8), (11, 12), (11, -8), (14, -8), (14, -9), (-6, -9)]
    cheveux(P, 'goth', fr, raies=5, prof=.3)
    meche(P, [(-7.5, -8, 14), (-8.2, -9, 6), (-8 - w * .4, -9, -2), (-7.6 - w * .8, -9, -7)], [2.6, 2.7, 2.3, .7], grp='meche_p')
    meche(P, [(11.6, -5, 14), (12.2, -6, 7), (12 - w * .3, -6, 0), (11.4 - w * .6, -6, -5)], [1.5, 1.7, 1.5, .6])
    boule('rose', (X - 7, -13, Z + 19.5), (3.2, 2, 3), 'a', 2); motif('rose2', ['.WW.', 'W..W', '.WWW'], X - 9, Z + 21, -17, {'W': 'd2'})
    m = bras(P, 'p', (-2.4, 25.6), 'noir', y=-13, r=(2.8, 2.7, 2.7)); ombrelle(P, m)
    if P.charme: bras(P, 'l', (5.5, 23.5), 'noir', dessus=11, revers='blanc', grp='bras_c')
    else: bras(P, 'l', (8.2 + (P.balance(0, 1.2) if P.marche else 0), 17.5 + P.geste * 3.5), 'noir', revers='blanc')
finir('fille_goth', dessin, prio={'meche_p': 12.5, 'ombrelle': -2, 'manche': 13.5, 'bras_p': 14, 'rose': 14, 'rose2': 15, 'col2': 10, 'bras_c': 9.5}, bob='glisse', coeur=((15, 26), (17, 45)))
