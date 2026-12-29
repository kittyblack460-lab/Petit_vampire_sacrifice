# Onde de pluie dans une flaque, blanche, 6 images ; ovale, plus claire du cote de la lune.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '_planche_effets'))
from commun import *
sk.new(px=112, palette='decor'); im = []
for k, (R, l, a) in enumerate(((.13, .055, 1), (.27, .05, 1), (.43, .045, .92), (.59, .040, .74), (.75, .036, .50), (.90, .032, .26))):
    lune = '(.62 + .38 * (x * .5 + y * .85) / max(.05, r))'; anneau = lambda R: f'exp(-pow(abs(r - {R:.3f}) / {l}, 2))'
    o = [nappe(f'{a} * {lune} * {anneau(R)} * step(1, .97, r)', (104, 58))]
    if k > 1: o.append(nappe(f'{a * .6:.3f} * {lune} * {anneau(R * .52)}', (104, 58)))
    if k == 0: o.append(lueur(0, 0, 4, 1))
    im.append(o)
bande(im, 'onde_flaque', ms=80)
