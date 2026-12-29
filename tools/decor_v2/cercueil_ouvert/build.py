# Cercueil dresse contre une dalle de pierre, ouvert sur son capiton cramoisi ; le couvercle a croix pointue est pose a cote.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), '_planche_v3_savoir'))
from savoir import *
sk.new(px=112, palette='decor')
def boite(x, z, k, e=0): return [(x + a * k * (1 + e), z + b * k + (b - 34) * k * e) for a, b in ((-10, 0), (10, 0), (18, 50), (11, 70), (-11, 70), (-18, 50))]
BO = rampe('bois1', 'bois2', 'bois3', 'bois4', 'cuivre4')
sk.box('socle', (0, 0, 2.5), (70, 26, 5), 'pierre', 'socle'); sk.box('socle2', (-4, 3, 7), (54, 18, 4), CLAIRE, 'socle2')
dk.plate('dalle', dk.arch(50, 86, 62, x=-10, z=8), 7, CLAIRE, 'dalle', loc=(0, 9, 0), bevel=1.6)
C = boite(-10, 9, 1); I = boite(-10, 12, .82); dk.plate('caisse', C, 13, BO, 'caisse', loc=(0, -1, 0), bevel=1.4, holes=[I]); dk.plate('fond', boite(-10, 11, .86), 1, 'cape_l', 'fond', loc=(0, -2, 0))
p = dk.Pile([[[-1, 'cape_d'], [-.2, 'cape_e'], [.2, 'wine'], [.5, 'red_d'], [.85, 'red_m']]])      # capiton en losanges
for j in range(10):
    for i in range(-3, 4):
        cx, cz = -10 + i * 8 + (j % 2) * 4, 16 + j * 5.8; q = coupe_convexe([(cx, cz - 5.8), (cx + 4, cz), (cx, cz + 5.8), (cx - 4, cz)], I)
        if len(q) < 3: continue
        for a, b in zip(q, q[1:] + q[:1]): p.face([(a[0], -3, a[1]), (b[0], -3, b[1]), (cx, -5.4, cz)] if (cx - a[0]) * (b[1] - a[1]) - (cz - a[1]) * (b[0] - a[0]) < 0 else [(b[0], -3, b[1]), (a[0], -3, a[1]), (cx, -5.4, cz)], 0)
p.build('capiton', 'capiton'); sk.ball('coussin', (-10, -6, 65), (8, 3.4, 4.6), 'rosepale', 'coussin', seg=24)
t = lambda q: tourne(q, -.2, (28, 4)); K = boite(28, 4, .92); dk.plate('couvercle', t(K), 5, BO, 'couvercle', loc=(0, -10, 0), bevel=1.6); dk.plate('couv2', t(boite(28, 9, .76)), 1.6, 'bois2', 'couv2', loc=(0, -12.8, 0)); dk.plate('croix', t([(28 + a * 1.75, 44 + b * 1.75) for a, b in CROIX(0, 0)]), 2, 'gold', 'croix', loc=(0, -14, 0), bevel=.6)
for z in (24, 58): sk.ball(f'gond{z}', (-26.6 if z == 58 else -21.5, -7.4, z), (2.6, 1.6, 2.6), 'gold', 'gonds', seg=12)
mousse('m', [(-32, -8, 4, 6, 4, 4)], 4); brins('b', [(-20, -14, 1), (10, -15, .9)], seed=4); sk.render(); sk.done('cercueil_ouvert')
