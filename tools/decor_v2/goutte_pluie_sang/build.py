# Pluie de sang : goutte pleine et brillante en bas, etiree en fil par la chute (pivot a 5 px du bas). 3 tailles.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '_planche_effets'))
from commun import *
sk.new(px=60, palette='decor'); im = []; bas = -25
for L, l, a in ((25, 2.4, .9), (37, 3.2, 1), (50, 4.4, 1)):
    y = bas + L / 2; t = '((y + 1) / 2)'
    im.append([nappe(f'{a} * pow(max(0, 1 - {t}), .7) * step(0, .05, {t}) * step(1, .3, abs(x) / (.26 + .74 * pow(max(0, 1 - {t}), 1.6)))', (l, L), (0, y), 0, 'C4123A'),
               nappe(f'step(1, .5, r)', (l, l * 2.9), (0, bas + l * 1.55), 0, 'F0264E'),
               nappe(f'step(1, .2, r)', (l * .46, l * 1.5), (l * .12, bas + l * 1.7), 0, 'FFD3DA')])
bande(im, 'goutte_pluie_sang', soft='colour')
