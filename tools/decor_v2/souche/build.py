# Souche : coupe claire avec ses cernes, racines, petits champignons.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "_planche_v3_vegetation"))
from commun import *
neuf(84); rnd = random.Random(3)
dk.limb('tronc', [(0, 0, -2), (0, 0, 8), (0, 0, 16), (0, 0, 23)], [21, 17, 15.5, 16], 'tronc', 'souche', seg=56, bumps=1.4, ridges=(5, 8), twist=.12)
racines('souche', [(-30, -2, 5.5), (-15, -12, 5), (14, -12, 5), (31, -1, 5.5)], h=13)
sk.tube('coupe', (0, 0, 23.4), 15.4, 14.8, 1.6, ['bois3'], 'coupe')
for k, r in enumerate((11.2, 6.2)):
    p = dk.Pile(['bois2']); m = 40
    for i in range(m): a, b = 2 * math.pi * i / m, 2 * math.pi * (i + 1) / m; p.face([(r * math.cos(a), r * math.sin(a), 24.6), ((r + 2.2) * math.cos(a), (r + 2.2) * math.sin(a), 24.6), ((r + 2.2) * math.cos(b), (r + 2.2) * math.sin(b), 24.6), (r * math.cos(b), r * math.sin(b), 24.6)])
    p.build(f'cerne{k}', 'coupe')
sk.ball('moelle', (0, 0, 24.4), (2.6, 2.6, .6), ['bois2'], 'coupe')
for k, (x, y, z, r) in enumerate(((19, -13, 9, 5), (26, -13, 5, 3.6), (13, -16, 5, 3.4))):
    sk.tube(f'pied{k}', (x, y, z / 2), 1.8, 1.4, z, 'light', f'champi{k}'); sk.ball(f'chapeau{k}', (x, y, z), (r, r, r * .75), 'rose_v', f'champi{k}')
for k, (x, y, z, a, b, c) in enumerate(((-8, -13, 20.5, 5.5, 2.5, 2.4), (-13, -11, 14, 3, 2.5, 4.5))): touffes(f'mousse{k}', [(x, y, z, a, b, c)], 'buis', 'mousse', touffe=4.5, leaf=3.5, mix=.6, seed=k + 2, bruit=.03)
fin('souche')
