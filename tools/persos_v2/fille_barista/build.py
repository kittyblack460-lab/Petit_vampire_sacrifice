# Barista de minuit : fichu vert, queue de cheval basse et souple, long tablier creme, grande tasse fumante tendue devant elle.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "commun_filles"))
from fille import *
debut(cheveux='9a3412', robe='15803d', accent=dict(base='fff7ed', teintes=['8A6A78', 'C2A6A4', 'E6D0C6', 'FFF7ED', 'FFFFFF']), peau='f8d5bd', iris='2F9E63', cafe='6A3420')
def tasse(P, x, z):
    boule('plateau', (x, -12, z), (7, 5, 1.1), 'cuir', 3)                         # plateau de bois, tasse blanche a bande verte
    boule('tasse', (x - 1.4, -13, z + 4.8), (3.6, 3.6, 4), 'blanc', 4); tige('tasse', [(x + 1.6, -12, z + 7.4), (x + 5, -12, z + 7), (x + 6, -12, z + 4.6), (x + 4.8, -12, z + 2.6), (x + 1.6, -12, z + 2.6)], .9, 'blanc'); bloc('tasse', (x - 1.4, -17, z + 4), (7, .4, 2), 'd')
    boule('tasse', (x - 1.4, -14, z + 8.6), (3, 4, .8), 'cafe', 3)
    for k in (0, 1):
        u = P.a * T - k * 2.4; h = z + 10.6 + k * 1.4; tige(f'fumee{k}', [(x - .4 + k * 3.8 + 1.0 * math.sin(u - q * 1.1), -11, h + q * 2) for q in range(4)], [.9, 1.2, 1.15, .7], 'blanc', sub=3)
def dessin(P):
    b = P.bob; w = P.sin(1, 1.3); w2 = P.sin(2, 2)
    jambes(P, 'noir', 'cuir', 'basket', leve=3.2, epais=2.4)
    tissu('jupe', [(0, 19 + b, 5, 4.5), (0, 15 + b, 6.3, 5.4), (-.2 - w * .2, 6.6 + b, 7.6, 6.4)], ['d', 'a'], lambda a, t, x, z: 1 if abs(a) < 1.05 else 0, plis=7, ampl=.7)
    motif('jupe', ['.CCC.', 'CC...', 'CC...', 'CC...', '.CCC.'], 1, 15 + b, -9, {'C': 'd3'})
    cou(P)
    buste(P, ['d', 'a', 'blanc'], lambda a, t, x, z: 1 if abs(a) < .75 and t > .3 or .55 < abs(a) < .85 else 2 if t < .12 else 0, bas=17)
    tige('ceinture', [(-4.6, -5, 18.4 + b), (0, -7, 18 + b), (5, -5, 18.4 + b)], 1.05, 'a', sub=3); tige('ceinture', [(-4.8, -2, 18.4 + b), (-7.4 - w * .5, 0, 15 + b), (-8 - w, 0, 10.6 + b)], [1.4, 1.5, 1.1], 'a')
    X, Z = tete(P, 'grand', 'sourire', 'doux', oreille=True)
    tige('cheveux_dos', [(X - 8, 5, Z + 15), (X - 14, 6, Z + 13.5), (X - 17 - w * .5, 6, Z + 6), (X - 14.5 - w, 6, Z - 3), (X - 17.5 - w2, 6, Z - 11)], [2.4, 4.4, 5, 4, .8], 'h', bumps=.6, ridges=(3, 5)); tige('noue', [(X - 10.4, 3, Z + 17), (X - 11.6, 3, Z + 12)], 1.7, 'd', sub=1)
    # fichu vert noue sur le dessus
    fic = lambda x, y, z: 1 if 17.4 < z - .1 * x < 21.6 else 0
    cheveux(P, 'barista', [(-5, -9), (-5.4, 7), (-6, 12), (-4.6, 14), (-1, 16.6), (2, 15), (4, 14.2), (7, 16.4), (10, 14.6), (11.6, 11), (12, 6), (12, -9)], [[(-14, -3), (-14, 7), (-8, 6), (-6, 9), (-4, 6), (-4, -3)]], raies=6, raie=(-9, 16), mats2=['h', 'd'], peindre=fic)
    for dx in (0, 2.6): tige('noue', [(X - 11, 2, Z + 17), (X - 13.4 + dx - w * .3, 1, Z + 21.4 - dx * .4)], [1.2, 2], 'd', sub=2)
    meche(P, [(11, -6, 14), (12.2, -7, 8), (11.6 - w * .4, -7, 1)], [1.4, 1.7, .5]); meche(P, [(-6, -9, 12), (-6.8, -10, 7), (-6 - w * .4, -10, 1.5)], [1.4, 1.5, .5])
    bras(P, 'p', (-7.5 + (P.balance(.4, 3) if P.marche else 0), 18), 'd', manche=.5, revers=None)
    h = 21.5 + P.geste * 3 + (P.sin(.8, .4) if P.marche else 0); m = bras(P, 'l', (14.2, h), 'd', y=-10, manche=.5, grp='bras_c', sens=1); tasse(P, m.x + 1.6, m.z + 2.6)
finir('fille_barista', dessin, prio={'poche': 6.5, 'ceinture': 7, 'noue': 2, 'fichu': 14, 'bras_c': 9.5, 'tasse': 16, 'plateau': 15.5, 'fumee0': 17, 'fumee1': 18}, bob='calme', coeur=((-31, 40), (22, 47)))
