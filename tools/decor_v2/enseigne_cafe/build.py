# Enseigne du Cafe Lunaire : planche en ecusson pendue a deux chaines, croissant de lune et tasse. Balancement en 10 images, jouees en aller-retour.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), '_planche_batiments'))
from commun import *
sk.new(px=112, palette='decor'); H0 = 68                  # hauteur du crochet au-dessus du pied
ax = sk.empty('crochet', (0, 0, H0)); K = dict(parent=ax)
sk.ball('anneau', (0, 0, 0), 2.6, 'gold', 'anneau', **K); sk.box('barre', (0, 0, -9), (34, 3.4, 3), 'fer', 'barre', **K)
for s in (-1, 1):
    dk.limb(f'suspente{s}', [(0, 0, -1), (s * 14, 0, -9)], [1.3, 1.3], 'fer', 'barre', ax, seg=8, sub=1); sk.ball(f'bout{s}', (s * 17.5, 0, -9), 2.4, 'gold', 'barre', **K)
    for i in range(2): dk.limb(f'chaine{s}{i}', [(s * 13, 0, -10 - 3.5 * i), (s * 13, 0, -13.5 - 3.5 * i)], [1.7, 1.2], 'fer', 'chaine', ax, seg=8, sub=1)
Z = -39                                                  # medaillon rond : la tasse est nichee dans le croissant
dk.plate('cadre', cercle(0, Z, 24, 32), 6, 'gold', 'cadre', ax, bevel=1.6); dk.plate('fond', cercle(0, Z, 20.4, 32), 4, 'cape', 'fond', ax, loc=(0, -2.6, 0), bevel=1)
dk.plate('lune', croissant(-1.5, Z, 18, creux=.36, tourne=.35), 3, 'gold', 'lune', ax, loc=(0, -5.4, 0), bevel=1.2); e = .74; q = lambda pts: [(3.2 + a * e, Z - 9 + b * e) for a, b in pts]
dk.plate('t1', q([(-8, 0), (6, 0), (10, 5), (11, 14), (-13, 14), (-12, 5)]), 3, 'rosepale', 'tasse', ax, loc=(0, -8.4, 0), bevel=.6); dk.plate('t2', q([(-14, -4.4), (12, -4.4), (15, -1), (-17, -1)]), 3, 'rosepale', 'tasse', ax, loc=(0, -8.4, 0))
dk.plate('t3', q(cercle(12.5, 8, 6.6, 14)), 2, 'rosepale', 'tasse', ax, loc=(0, -8.2, 0), holes=[q(cercle(12.8, 8, 3.7, 12))])
for k in (0,): dk.limb(f'vap{k}', [(2.5, -8, Z + 4), (4.6, -8, Z + 7), (1.6, -8, Z + 10.5), (4, -8, Z + 14.5)], [1.2, 1.4, 1.4, 1], 'shade', 'vap', ax, seg=6)
sk.ball('rubis', (0, -1, -65), 2.4, 'red', 'rubis', **K)
for k in range(10): sk.key(ax, k + 1, rotation_euler=(0, math.radians(-6 * math.cos(math.pi * k / 9)), 0))
sk.render(frames=range(1, 11), ms=120, foot=7); json.dump({'crochet': ecran((0, 0, H0)), 'note': 'depuis le pied de la case (centre, 7 px du bas)'}, open(os.path.join(sk.OUT, 'accroches.json'), 'w')); sk.done('enseigne_cafe')
