# Rayon de clair de lune, vertical, blanc, base en bas (pivot a 16 px du bas). 3 variantes, a croiser en fondu.
# Il se dissout vers le sol et reste ouvert en haut : dans le jeu, le sommet est toujours hors de l'ecran.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '_planche_effets'))
from commun import *
sk.new(px=256, palette='decor')
im = []
for f1, f2, p1, p2 in ((3.1, 6.4, .4, 2.1), (3.9, 5.6, 2.6, .3), (2.7, 7.3, 4.4, 1.2)):
    t = '((y + 1) / 2)'; w = f'(.80 - .44 * {t})'; q = f'(x / {w})'            # se resserre vers la lune
    corps = f'pow(max(0, 1 - {q} * {q}), 1.5)'                                  # bords tres doux
    stries = f'(.70 + .22 * sin({q} * {f1} + {p1}) + .12 * sin({q} * {f2} + {p2}))'
    im.append([nappe(f'.92 * {corps} * {stries} * step(.04, .22, {t}) * step(1, .95, {t})', (252, 252))])
bande(im, 'rayon_lune', ms=600)
