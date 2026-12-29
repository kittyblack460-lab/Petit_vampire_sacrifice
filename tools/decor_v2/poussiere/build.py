# Poussiere qui brille dans un rayon : 6 images d'un scintillement (naissance, eclat, extinction). Blanche, taille reelle au centre.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '_planche_effets'))
from commun import *
sk.new(px=60, palette='decor'); im = []
for coeur, bras, a in ((1.6, 0, .55), (2.0, 3, .8), (2.4, 6, 1), (2.6, 9, 1), (2.2, 5, .85), (1.7, 0, .5)):
    l = [lueur(0, 0, coeur * 3.2, .42 * a), lueur(0, 0, coeur, a, k=1.3)]
    if bras: l += [nappe(f'{a} * pow(max(0, 1 - abs(x)), 1.4) * step(1, .3, abs(y))' if s[0] > s[1] else f'{a} * pow(max(0, 1 - abs(y)), 1.4) * step(1, .3, abs(x))', s) for s in ((bras * 2, 2), (2, bras * 2))]
    im.append(l)
bande(im, 'poussiere', ms=110)
