# Etudiante serieuse : chignon traverse d un crayon, lunettes rondes, pile de livres serree contre elle, petits pas rapides.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "commun_filles"))
from fille import *
debut(cheveux='6b3e26', robe='60a5fa', accent=dict(base='fef08a', sombre='7A4A10'), peau='ffe0cc', iris='3B82D6', livre1='c22f4a', livre2='2f8f6b')
def livre(g, x, z, y, w, h, mat, rot):
    bloc(g, (x, y, z), (w, 2.4, h), mat, (0, math.radians(rot), 0)); a = math.radians(rot); q = w / 2 - .6
    bloc(g, (x + math.cos(a) * q, y - .3, z - math.sin(a) * q), (1.6, 2.4, h - 2), 'blanc', (0, a, 0))
def dessin(P):
    b = P.bob; w = P.sin(1, 1)
    jambes(P, 'blanc', 'cuir', 'basse', leve=3)
    tissu('jupe', [(0, 19 + b, 4.9, 4.4), (0, 16 + b, 6.8, 5.6), (-.3 - w * .3, 8.5 + b, 9.6, 7.6)], ['d', 'a'], lambda a, t, x, z: 1 if .74 < t < .86 else 0, plis=10, ampl=1)
    cou(P)
    buste(P, ['d', 'blanc', 'a'], lambda a, t, x, z: 1 if abs(a) < .5 - .35 * t * 1.6 else 0, bas=17)
    X, Z = tete(P, 'grand', 'sage', 'doux', oreille=True, lunettes='rondes')
    for sx in (-1, 1): plat('col', [(0, 0), (sx * 4.6, .6), (sx * 3.4, -3.4)], -8, 'blanc', (3 + P.bx, 0, 30.6 + b))
    boule('ruban', (3, -9, 28.4 + b), (1.5, 1, 1.4), 'a'); boule('ruban', (.8, -9, 28 + b), (1.7, .8, 1.3), 'a'); boule('ruban', (5.2, -9, 28 + b), (1.7, .8, 1.3), 'a')
    # chignon haut derriere, crayon
    boule('chignon', (X - 9.4, 2, Z + 21.6 + round(w * .3)), (5.8, 5, 5.5), 'h', 2.2); motif('chignon', ['..###.', '.#...#', '#..#..', '#.#..#', '.#..#.'], X - 12, Z + 25, -5, {'#': 'h1'})
    tige('attache', [(X - 9, -4, Z + 16.4), (X - 3.4, -4, Z + 21.6)], 1.3, 'd', sub=1)
    tige('crayon', [(X - 17.4, 0, Z + 24.4), (X - 13, 0, Z + 23.4)], 1.2, 'or', sub=1)
    cheveux(P, 'study', [(-5, -9), (-5.4, 7), (-6, 12), (-4.5, 15.6), (0, 14.6), (5, 17), (8, 18), (10.6, 15), (11.6, 11), (12, 6), (12, -9)], [[(-14, -3), (-14, 7), (-8, 6), (-6, 9), (-4, 6), (-4, -3)]], raies=6, raie=(-8, 20))
    meche(P, [(-6, -9, 13), (-6.6, -10, 8), (-5.8 - w * .4, -10, 3)], [1.7, 1.5, .5]); meche(P, [(11, -6, 15), (12, -7, 9), (11.6 - w * .4, -7, 3)], [1.3, 1.5, .5])
    # livres serres, main proche par-dessus, main lointaine qui remonte les lunettes
    dz = 21.5 + b; livre('livres', 7.4, dz + .6, -8.5, 9, 12, 'livre2', 6); livre('livres2', 5.4, dz - .4, -11, 9.4, 11.6, 'livre1', -4); motif('livres2', ['.OO.', 'O...', 'O...', '.OO.'], 3, round(dz) + 2, -13, {'O': 'a3'})
    bras(P, 'p', (6.5, 18.6), 'd', y=-14, revers='blanc', grp='bras_p')
    g = P.geste if not P.charme else 0
    if g > .5: bras(P, 'l', (11.5, 31 + 7 * (g - .5) * 2), 'd', y=-15.5, revers='blanc', grp='bras_c', sens=1)
    else: bras(P, 'l', (10.5, 17.5), 'd', revers='blanc', sens=1)
finir('fille_study', dessin, menton=29, prio={'chignon': 9, 'attache': 12.6, 'crayon': 12.5, 'ruban': 9.6, 'livres': 11, 'livres2': 12, 'bras_c': 17}, bob='calme')
