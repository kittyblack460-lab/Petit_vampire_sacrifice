# Topiaire : buis taille en spirale sur un socle de pierre.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "_planche_v3_vegetation"))
from commun import *
neuf(84); rnd = random.Random(2)
sk.box('dalle', (0, 0, 2), (28, 18, 4), 'pierre', 'dalle')          # urne de pierre
sk.lathe('urne', [(8, 4), (7, 6), (5.5, 7.5), (8, 9.5), (12, 13), (13.5, 16.5)], 'statue_ombre', 'urne'); sk.lathe('levre', [(14.5, 16), (15, 17.5), (14.5, 19.5), (12, 19.5)], 'statue_ombre', 'levre')
T = 2.6; N = 64
sk.lathe('coeur', [(10, 19), (9, 30), (5, 52), (1, 66)], 'buis_ombre', 'coeur', rings=1)
for i in range(N):                                        # un boudin de feuillage qui monte en tournant ; changement de groupe derriere, a chaque tour
    t = i / (N - 1); a = 2 * math.pi * T * t - 2.2; r = 11.5 * (1 - t) ** .9; z = 25 + 43 * t; q = 7.2 * (1 - t) + 3.2 * t; c = V((math.cos(a) * r, math.sin(a) * r * .8, z)); g = f'tour{math.floor((a - math.pi / 2) / (2 * math.pi))}'
    p = dk.Pile(['buis'])
    for k in range(26):
        l = V([rnd.gauss(0, 1) for _ in range(3)]).normalized()
        if l.dot(sk._axes('decor')[2]) < -.2: continue
        feuille(p, c + l * q, (l + V([rnd.gauss(0, .04) for _ in range(3)])).normalized(), 4.5, sk._axes('decor')[:2], RONDE, rnd.random() * 6)
    p.build(f'f{i}', g); sk.ball(f'b{i}', c, q * .95, 'buis', g)
sk.ball('pointe', (0, 0, 70), (3.2, 3.2, 4), 'buis', g); fin('topiaire')
