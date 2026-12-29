# Etudiante geek : casque audio lumineux, lunettes carrees, gros sac a dos, console tenue a deux mains. Pas trainant, dos un peu vouté.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "commun_filles"))
from fille import *
import fille
debut(cheveux='6b3e26', robe=dict(base='0f766e', teintes=['0E2E3E', '10484F', '0F5F60', '12857B', '4CC2AE']), accent='38bdf8', peau='ffe0cc', iris='1F9E94', jean='4C64B0', sac=dict(base='F08A3C', sombre='5A1230'))
fille.PAL['colors']['monture']['hex'] = '2B5F94'
def dessin(P):
    b = P.bob; w = P.sin(1, .8); P.tx = 2
    jambes(P, 'jean', 'blanc', 'basket', semelle='a', leve=2.4, epais=2.7)
    # sac a dos
    boule('dos', (-10.5, 5, 21.5 + b - w * .3), (6.6, 6, 9), 'sac', 3.2); boule('dos2', (-13.4, 0, 18 + b - w * .3), (4, 3, 4.4), 'sac', 3); tige('dos', [(-13, 3, 30 + b), (-10, 3, 32.4 + b), (-7, 3, 30 + b)], 1, 'cuir'); tige('dos2', [(-16.6, -3, 15 + b), (-17.4 - w * .6, -3, 11.4 + b)], .8, 'argent', sub=1); boule('dos2', (-17.6 - w * .9, -3, 9.6 + b), 2.1, 'or')
    cou(P)
    buste(P, ['d', 'a'], lambda a, t, x, z: 1 if t > .92 else 0, r=(5.6, 6.6, 7, 7.2), bas=12.5, taille=17, creux=1.1)
    tissu('col', [(.6, 33 + b, 5.8, 5), (.4, 29 + b, 7.6, 6)], ['d'], plis=4, ampl=.4, creux=1.6); 
    for x in (1.6, 4.6): tige('cordon', [(x, -9, 28.4 + b), (x + .2, -9, 24.6 + b - w * .2)], .9, 'blanc', sub=1)
    tige('bretelle', [(-3.4, -5, 29.4 + b), (-4.6, -6.6, 25 + b), (-6, -4, 19 + b)], 1.3, 'sac')
    X, Z = P.tx, P.tz; tige('cheveux_dos', [(X - 6, 5, Z + 14), (X - 8, 6, Z + 5), (X - 8 - w * .5, 6, Z - 1), (X - 10.4 - w, 6, Z - 4)], [5, 5.6, 4.4, .8], 'h', bumps=.6)
    tete(P, 'grand', 'sage', None, lunettes='carrees')
    cheveux(P, 'geek', [(-6, -9), (-6.4, 7), (-6, 13), (-3.6, 14.4), (-2.6, 13.4), (0, 15), (2, 13.4), (4.4, 15), (6, 13.6), (8.4, 15), (10.8, 13), (11.4, 6), (11.4, -9)], raies=7)
    meche(P, [(-8, -8, 12), (-9, -9, 5), (-8 - w * .3, -9, -.5), (-10 - w * .5, -9, -4)], [2.4, 2.8, 2.2, .6]); meche(P, [(11, -6, 14), (12.4, -7, 7), (11.6 - w * .3, -7, 1), (12.6 - w * .5, -7, -2)], [1.4, 1.8, 1.4, .5]); meche(P, [(-1, 0, 23), (-3, 0, 26.4), (-6.4, 0, 27)], [1.8, 1.2, .5])
    # casque
    tige('casque', [(X - 8.4, -6, Z + 11), (X - 10.4, -4, Z + 19), (X - 5.4, -4, Z + 25), (X + 2, -4, Z + 26.2), (X + 9, -4, Z + 24), (X + 13, -3, Z + 18), (X + 12.8, -3, Z + 13)], 1.35, 'blanc'); boule('casque2', (X - 8.6, -11, Z + 9.6), (4, 2.4, 5), 'blanc', 2.4); boule('casque2', (X - 8.4, -13.4, Z + 9.6), (2.5, 1, 3.3), 'a', 2.4); boule('casque3', (X + 13.2, -4, Z + 10), (2, 2.4, 4.2), 'a', 2.6)
    # console
    k = .8 * (P.i % 2) if P.clip == 'attente' else 0; z = 21.4 + P.geste * 1.5 + b
    bloc('console', (8.4, -13, z), (13, 2, 7.6), 'blanc', (0, math.radians(-6), 0)); motif('console', ['SSSSSS', 'SESSCS', 'SSCCSS', 'SCSSSS'], 5, round(z) + 2, -16, {'S': 'a2', 'E': 'eclat', 'C': 'a4'}); motif('console', ['B'], 3, round(z), -16, {'B': 'coeur'}); motif('console', ['B'], 13, round(z) + 1, -16, {'B': 'coeur'})
    bras(P, 'p', (2.6, z - b - 1 + k), 'd', y=-15, r=(3.1, 2.9, 2.6), revers='d'); bras(P, 'l', (13.6, z - b - 1.6 - k), 'd', y=-9, r=(3, 2.8, 2.4), revers='d', sens=1, grp='bras_c'); boule('pouce', (14, -17, z - .8 - k), (1.7, 1, 1.7), 's')
finir('fille_geek', dessin, menton=29, prio={'dos': -1, 'dos2': 0, 'cordon': 9.4, 'bretelle': 8, 'casque': 13, 'casque2': 14, 'casque3': 5, 'console': 15, 'bras_p': 16, 'bras_c': 9.6, 'pouce': 17}, bob='lourd', coeur=((-29, 41), (19, 45)))
