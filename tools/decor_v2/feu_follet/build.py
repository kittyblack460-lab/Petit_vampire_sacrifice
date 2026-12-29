# Feu follet : flamme spectrale bleue avec deux yeux sombres, 8 images en boucle, flotte (centre = coeur).
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '_planche_effets'))
from commun import *
sk.new(px=60, palette='decor'); im = []
def flamme(L, l, y, p, coul, force, amp):
    """Goutte pointue vers le haut, la pointe ondule."""
    t = '((y + 1) / 2)'; ax = f'(x - {amp} * pow({t}, 1.6) * sin({t} * 4.2 - {p:.4f}))'; w = f'(.94 * pow(max(0, 1 - {t}), .72) * pow(min(1, {t} * 3.4 + .02), .5))'
    return nappe(f'{force} * step(1, .55, abs({ax}) / max(.03, {w})) * step(0, .04, {t}) * step(1, .9, {t})', (l, L), (0, y), 0, coul)
for k in range(8):
    p = 2 * math.pi * k / 8; h = 1.5 * math.sin(p)
    im.append([lueur(0, -4, 26, .42 + .06 * math.sin(p), '4F8CEB', 3.2), flamme(38 + 2 * h, 20, 3 + h * .5, p, '4F6FE0', .8, .55), flamme(29 + 2 * h, 14.5, 0 + h * .5, p + .5, '7DD3FC', .95, .45), flamme(18 + h, 9, -3.4, p + .9, 'F2FBFF', 1, .3),
               nappe('step(1, .5, r)', (3.0, 4.2), (-2.5, -6), 0, '1B2A6B'), nappe('step(1, .5, r)', (3.0, 4.2), (2.5, -6), 0, '1B2A6B'),
               lueur(9 * math.sin(p + 1), 14 + 4 * math.cos(p), 2.4, .8, 'BFE6FF', 2), lueur(-8 * math.sin(p), 9 + 6 * math.sin(p + 2), 1.9, .7, 'BFE6FF', 2)])
bande(im, 'feu_follet', soft='colour', ms=125)
