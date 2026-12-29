# Runes blanches a teinter, 4 variantes : losange, croissant, croc, croix etoilee. Remplissent leur case.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '_planche_effets'))
from commun import *
sk.new(px=60, palette='decor'); im = []; T = lambda x0, y0, x1, y1, l=6.5: trait(x0, y0, x1, y1, l)
def croissant(R, d): return [nappe(f'step(1, .90, r) * step(.86, .98, sqrt(pow((x - {d}) / .82, 2) + pow(y / .82, 2)))', (2 * R, 2 * R))]
S = [[T(0, -23, 0, 23), T(0, 15, 14, 0), T(14, 0, 0, -15), T(0, -15, -14, 0), T(-14, 0, 0, 15), T(-21, 0, -14, 0, 5), T(21, 0, 14, 0, 5)],
     croissant(23, .42) + [T(6, 0, 18, 0, 5.5), T(12, 6, 12, -6, 5), T(-6, 25, -2, 21, 3)],
     [T(-15, -20, 0, 22), T(15, -20, 0, 22), T(-11, -7, 11, -7, 5.5), T(0, -7, 0, -21, 5)],
     [T(0, -23, 0, 23), T(-19, 5, 19, 5), T(-7, 16, 7, 16, 4.5), T(-10, -10, 10, 20, 3.5), T(10, -10, -10, 20, 3.5)]]
for s in S: im.append([lueur(0, 0, 29, .30, k=2.4)] + s)
bande(im, 'rune_volante', ms=300)
