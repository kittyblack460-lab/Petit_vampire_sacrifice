# Etincelle, blanche a teinter, 6 variantes : etoiles a 4 et 8 branches. Remplit sa case.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '_planche_effets'))
from commun import *
sk.new(px=60, palette='decor'); im = []
def etoile(R, l, a=0, f=1): return [nappe(f'{f} * step(1, .5, abs(y) / max(.02, pow(max(0, 1 - abs(x)), 1.7))) * step(1, .9, abs(x))', (2 * R, l), (0, 0), a + b) for b in (0, 90)]
for R, l, a, R2, h in ((27, 13, 0, 0, 13), (20, 11, 45, 0, 11), (27, 11, 0, 14, 12), (24, 12, 22, 0, 12), (15, 12, 0, 0, 14), (26, 9, 0, 19, 10)):
    im.append([lueur(0, 0, 25, .38, k=3.4)] + (etoile(R2, 8, a + 45, .9) if R2 else []) + etoile(R, l, a) + [lueur(0, 0, h, 1, k=2.2)])
bande(im, 'etincelle', ms=90)
