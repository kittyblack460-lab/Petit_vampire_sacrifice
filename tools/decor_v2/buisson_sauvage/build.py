# Buisson sauvage : trois masses rondes de feuilles pointues et quelques baies pales.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "_planche_v3_vegetation"))
from commun import *
neuf(84); rnd = random.Random(2)
for i, m in enumerate(((-13, 5, 16, 13, 10, 13), (14, 6, 14, 13, 10, 10), (1, -2, 20, 15, 11, 15))): touffes(f'm{i}', [m], 'buis', touffe=14, leaf=10, forme=LANCE, tourne=2.4, mix=.55, seed=i + 5, bruit=.05)
d = sk._axes('decor')[2]
for k, (x, z) in enumerate(((-15, 27), (-10, 23), (9, 35), (13, 31), (17, 22), (-3, 28))):                        # baies pales
    sk.ball(f'baie{k}', V((x, -8, z)) + d * 9, 2.4, 'lilas', f'baie{k}')
fin('buisson_sauvage')
