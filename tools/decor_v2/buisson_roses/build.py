# Buisson de roses : dome de feuilles sombres, sept grosses roses.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "_planche_v3_vegetation"))
from commun import *
neuf(84); rnd = random.Random(2)
for i, m in enumerate(((-14, 3, 16, 16, 12, 14), (14, 4, 15, 16, 12, 13), (0, -2, 22, 18, 12, 17))): touffes(f'm{i}', [m], 'buis_ombre', 'vert', touffe=13, leaf=7, mix=.55, seed=i + 5, bruit=.05)
def rose(k, x, y, z, r):
    """coeur en boule et petales en spirale, tournes vers nous"""
    g = f'rose{k}'; d = V((0, -.8, .6))
    x, y, z = V((x, y, z)) + sk._axes('decor')[2] * 7; sk.ball(g, (x, y, z), (r, r, r * .9), 'rose_v', g)
    q = V((x, y, z)) + d * r * .75; sk.ball(g + 'c', q, (r * .5, r * .5, r * .45), [[(-1, 'rose_v1'), (.45, 'rose_v2')]], g); sk.ball(g + 'e', q + V((-.8, 0, -.9)) + d * r * .22, (r * .3, r * .3, r * .3), [[(-1, 'rose_v3'), (.5, 'rose_v4')]], g)
for k, (x, y, z, r) in enumerate(((1, -14, 29, 6), (-14, -12, 21, 5.6), (16, -12, 22, 5.6), (2, -16, 11, 5.4), (-25, -8, 9, 4.6), (27, -8, 10, 4.6), (-10, -2, 34, 5), (13, -2, 34, 4.6))): rose(k, x, y, z, r)
fin('buisson_roses')
