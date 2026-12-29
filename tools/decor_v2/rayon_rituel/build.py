# Colonne de lumiere du rituel, blanche, base au bas de l'image ; coeur vif, voile, filets qui montent. A teinter.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '_planche_effets'))
from commun import *
sk.new(px=256, palette='decor'); t = '((y + 1) / 2)'; w = f'(.17 + .13 * pow({t}, .85))'; q = f'(x / {w})'
v = f'step(0, .05, {t}) * (.16 + .84 * pow(max(0, (1 - {t}) / .94), .8)) * step(1, .80, {t})'
nappe(f'{v} * (.50 * pow(max(0, 1 - {q} * {q}), 1.7) * (.72 + .28 * sin({q} * 11 + 1 + 2.4 * {t})) + .56 * exp(-{q} * {q} * 11) + .22 * exp(-{q} * {q} * 2.2) * exp(-{t} * 5) )', (252, 254))
nappe(f'.62 * pow(max(0, 1 - r * r), 1.6)', (118, 34), (0, -110))
import random; rnd = random.Random(5)
for i in range(16):
    h = rnd.uniform(-100, 70); x = rnd.gauss(0, 13); L = rnd.uniform(10, 26); nappe(f'{.75 - .4 * (h + 100) / 170:.2f} * step(1, .3, abs(x)) * pow(max(0, 1 - abs(y)), .8)', (2.6, L), (x, h))
sk.render(views=('sol',), soft='white', edges='S'); sk.done('rayon_rituel')
