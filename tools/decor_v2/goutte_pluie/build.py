# Pluie d'eau : trait fin, pointe claire en bas (pivot a 5 px du bas). 3 tailles : lointaine, normale, proche.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '_planche_effets'))
from commun import *
sk.new(px=60, palette='decor'); im = []; bas = -25
for L, l, a in ((24, 2.0, .80), (36, 2.6, .92), (49, 3.4, 1)):
    y = bas + L / 2; t = '((y + 1) / 2)'
    im.append([nappe(f'{a} * pow(max(0, 1 - {t}), .85) * step(0, .05, {t}) * step(1, .35, abs(x) / (.35 + .65 * (1 - {t})))', (l, L), (0, y), 0, '9CC4F0'),
               nappe(f'{a} * step(1, .4, r)', (l * .92, l * 2.6), (0, bas + l * 1.5), 0, 'F2F9FF')])
bande(im, 'goutte_pluie', soft='colour')
