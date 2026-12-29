# Nappe de brume rasante, blanche, 4 variantes ; large et basse, bords nuls.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '_planche_effets'))
from commun import *
sk.new(px=256, palette='decor'); im = []
for s in range(4):
    env = f'pow(max(0, 1 - (x * x + pow(abs(y + .04 * sin(x * 4 + {s * 1.7})) / .40, 2))), 1.25)'
    volutes = f'(.22 + .78 * step(.32, .66, .55 * noise(84, {s + 2}) + .45 * noise(40, {s + 11})))'
    im.append([nappe(f'.92 * {env} * {volutes}', (250, 250))])
bande(im, 'brume', ms=700)
