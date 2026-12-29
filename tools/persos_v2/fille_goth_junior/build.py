# Gothique : frange sur un oeil, deux macarons en pointe comme des oreilles, grand pull, bas rayes, bottes a plateforme, peluche chauve-souris.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "commun_filles"))
from fille import *
debut(cheveux=dict(base='18181b', teintes=['16142E', '232350', '343672', '4B5098', '96A4EC']), robe=dict(base='1f1b24', teintes=['241B38', '3A2D56', '534376', '6F5E98', 'B4A6DC']), accent='e11d48', peau='f5d7b8', iris='D0244E', peluche=dict(base='A56BEA', sombre='2A0A4A'), membrane='C23A78')
def chauvesouris(P, x, z):
    b = P.sin(.4, 1, 2) * (1.6 if not P.marche else .8)
    for sx in (-1, 1):
        k = 1 if sx > 0 else .8; p = [(2, 3), (5, 5 + b * .5), (12.6, 11 + b * 1.8), (14, 3 + b * 1.4), (13.6, -4.5 + b), (10.4, 1.4 + b * .8), (8, -5 + b * .5), (5.4, .6), (2, -4)]; p = [(sx * u * k, v) for u, v in p]
        plat('aile', p[::-1] if sx > 0 else p, -12, 'membrane', (x, 0, z))
        for q in ((12.8, 10.2 + b * 1.8), (13, -2.4 + b), (8, -3 + b * .5)): tige('aile', [(x + sx * k * 2, -12.6, z + 3), (x + sx * k * q[0], -12.6, z + q[1])], .75, 'peluche', sub=2)
    boule('peluche', (x, -15, z), (5.6, 3.6, 5.6), 'peluche', 2.3)
    for sx in (-1, 1): tige('peluche', [(x + sx * 3.2, -15, z + 3.6), (x + sx * 4.4, -15, z + 8.6)], [2.3, .5], 'peluche', sub=2)
    motif('peluche', ['EE..EE', '#E..#E', '......', '..WW..'], round(x) - 3, round(z) + 2, -22, {'#': 'ink', 'E': 'eclat', 'W': 'eclat'})
def dessin(P):
    b = P.bob; w = P.sin(1, .9)
    jambes(P, raye=('noir', 'a'), chaussure='noir', style='botte', haut=2, semelle='argent', leve=3)
    cou(P)
    tissu('jupe', [(0, 19 + b, 6.4, 5.2), (0, 15 + b, 7.6, 6), (-.2 - w * .3, 11 + b, 9.2, 7.4)], ['noir', 'a'], lambda a, t, x, z: 1 if t > .84 else 0, plis=10, ampl=1, pointu=True)
    buste(P, ['d', 'a'], lambda a, t, x, z: 0, r=(5.4, 6.4, 6.6, 7.2), bas=14.6, creux=1); tissu('col', [(1.4, 32.4 + b, 3.6, 3.2), (1.2, 29.6 + b, 4.6, 4.2)], ['a']); 
    X, Z = P.tx, P.tz
    tige('cheveux_dos', [(X - 5, 5, Z + 14), (X - 7.4, 6, Z + 5), (X - 8.4 - w * .5, 6, Z - 1.5), (X - 12 - w, 6, Z - 4)], [5.4, 5.6, 4, .6], 'h', bumps=.6)
    tete(P, 'mi_clos', 'sage', None, un_oeil=not P.charme)
    cheveux(P, 'gothj', [(-5.6, -9), (-6, 8), (-4, 9), (0, 9.4), (4.4, 12.4), (6.4, 14.4), (8, 13.4), (10.4, 14.4), (11.2, 12), (11.4, 6), (11.4, -9)] if not P.charme else [(-5.6, -9), (-6, 9), (-4, 13), (0, 13.6), (4.4, 13.4), (6.4, 14.8), (8, 13.6), (10.4, 14.4), (11.2, 12), (11.4, 6), (11.4, -9)], raies=6, raie=(8, 23)) if not P.charme else cheveux(P, 'gothj2', [(-5.6, -9), (-6, 9), (-4, 13), (0, 13.6), (4.4, 13.4), (6.4, 14.8), (8, 13.6), (10.4, 14.4), (11.2, 12), (11.4, 6), (11.4, -9)], raies=6, raie=(8, 23))
    if not P.charme: meche(P, [(7, -9, 20), (2, -13, 15.6), (-2, -14, 9.6), (-2.6 - w * .2, -14, 4)], [2, 3.2, 3, .6], grp='meche_p'); meche(P, [(5.4, -12, 19.6), (.6, -16.4, 14), (-.6 - w * .2, -17, 7)], [.9, 1.3, .5], 'a', grp='meche_p')
    else: meche(P, [(4, -10, 20), (-3, -13, 16.6), (-7, -13, 9)], [1, 1.4, .5], 'a', grp='meche_p')
    meche(P, [(-8, -8, 12), (-9, -9, 4), (-8.4 - w * .3, -9, -1), (-11 - w * .5, -9, -3.4)], [2.4, 2.8, 2, .5]); meche(P, [(11, -6, 14), (12.2, -7, 6), (11.8 - w * .3, -7, .6), (13.6 - w * .5, -7, -1.6)], [1.4, 1.8, 1.4, .5])
    for ox, d, y in ((-8.4, -1, -2), (10, 1, 3)):                  # deux macarons ronds, ruban cramoisi
        for a, L in ((-60, 7.4), (-15, 7), (45, 7)): a = math.radians(a) * -d; m = V((X + ox + d * .6, y, Z + 22.4)); q = V((math.sin(a) * L, 0, math.cos(a) * L)); tige('macaron', [m, m + q * .6, m + q], [3, 1.9, .7], 'h', sub=2)
        boule('macaron', (X + ox + d * .6, y, Z + 22.4), (4.3, 4.2, 4.1), 'h', 2.2); motif('macaron', ['.##.', '#..#', '#.#.'], round(X + ox + d * .6) - 2, Z + 24, y - 8, {'#': 'h1'}); tige('macaron2', [(X + ox - 2.6 - d, y - 3, Z + 19.4 - d), (X + ox + 2.6 - d, y - 3, Z + 19.4 + d)], 1.15, 'a', sub=1)
    g = P.geste if not P.charme else .6; z = 22.5 + b + g * 1.2; chauvesouris(P, 8, z)
    bras(P, 'p', (6.6, 16.6 + g), 'd', y=-16, r=(3.2, 3, 3), revers='a'); bras(P, 'l', (8.6, 16.6), 'd', r=(3, 2.8, 2.6), sens=1)
finir('fille_goth_junior', dessin, menton=29, prio={'macaron': 11.4, 'macaron2': 11.8, 'meche_p': 13, 'aile': 15, 'peluche': 16, 'bras_p': 17}, bob='calme', coeur=((-30, 38), (20, 44)))
