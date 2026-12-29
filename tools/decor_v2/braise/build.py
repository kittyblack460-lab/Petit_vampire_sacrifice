# Braise volante, blanche a teinter, 4 variantes. Remplit sa case : le jeu la reduit a une demi-unite.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '_planche_effets'))
from commun import *
sk.new(px=60, palette='decor'); im = []
for a, (L, l, pts) in enumerate(((40, 26, 1), (32, 20, 2), (46, 17, 1), (24, 24, 3))):
    g = [30, -25, 60, 10][a]; o = [lueur(0, 0, 28, .50, k=3.2), nappe('step(1, .45, abs(x) + abs(y))', (L, l), (0, 0), g), nappe('step(1, .3, abs(x) + abs(y))', (L * .5, l * .5), (1, 1), g)]
    if pts > 1: o += [nappe('step(1, .4, abs(x) + abs(y))', (8, 8), (15 - 6 * i, -13 + 24 * i)) for i in range(pts - 1)]
    im.append(o)
bande(im, 'braise', ms=120)
