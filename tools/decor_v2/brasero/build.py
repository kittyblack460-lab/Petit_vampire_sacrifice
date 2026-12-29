# Brasero des coins de l'autel : fut de pierre a pans, vasque cerclee de fer, feu en boucle de 8 images.
import os, sys; sys.path[:0] = [os.environ['SPRITEKIT'], os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '_planche_v3_lumieres')]
from commun import *
neuf(112)
dk.facet(sk.lathe('socle', [(20, 0), (20, 5), (16, 7), (15, 11), (11, 14)], PIERRE, 'socle', seg=8, rings=0)); dk.facet(sk.lathe('fut', [(10, 13), (9, 26), (11, 30)], PIERRE, 'fut', seg=8, rings=0))
dk.facet(sk.lathe('vasque', [(9, 29), (14, 31), (20, 37), (22, 43), (22, 46)], PIERRE, 'vasque', seg=8, rings=0))
sk.lathe('cercle', [(22.4, 43.5), (24, 45), (24, 48.5), (21, 49.5)], 'ferb', 'cercle')
sk.tube('braises', (0, 0, 48.6), 20.5, 19, 1.5, 'flamme0', 'feu')
for i, (x, r) in enumerate(((-11, 4), (-4, 4.6), (4, 4.2), (11.5, 4))): sk.ball(f'tison{i}', (x, -11 + abs(x) * .4, 49), (r, r, 2.6), [[(-1, 'fer1'), (.2, 'flamme1')]], 'feu')
for k in range(4):                                        # pointes de fer aux angles, comme le toit du lampadaire
    a = PI / 4 + PI / 2 * k; pointe(f'pic{k}', 23 * math.cos(a), 23 * math.sin(a), 48, 9, 2.6)
dk.plate('losange', [(0, 15.5), (3.6, 21), (0, 26.5), (-3.6, 21)], 2, 'red', 'losange', loc=(0, -10.6, 0), bevel=1)
lots = []
for f in range(8):
    t = f / 8; L = []
    L += feu(f'g{f}', -10.5, -3, 47, 7, 24, t + .35, 1.1, 2.4, ech=(1, .8, .56), tons=('flamme0', 'flamme1', 'flamme2')); L += feu(f'd{f}', 10.5, -3, 47, 7, 27, t + .7, 2.6, 2.4, ech=(1, .8, .56), tons=('flamme0', 'flamme1', 'flamme2'))
    L += feu(f'c{f}', 0, -8, 46, 13, 45, t, 0, 4.6)
    for i, (x, d) in enumerate(((7, .1), (-8, .6))):       # etincelles : elles montent et disparaissent
        u = (t + d) % 1
        if u < .62: L.append(dk.plate(f'et{f}{i}', cercle(x + 3 * math.sin(6 * u + i), 70 + 26 * u, 1.9, 8), 1, 'flamme3' if u < .3 else 'flamme2', f'et{i}', loc=(0, -6, 0)))
    lots.append(L)
sk.variants(lots); notes(112, flamme=(0, -8, 60)); sk.render(frames=range(1, 9), ms=100, min_island=5); sk.done('brasero')
