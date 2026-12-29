# Ardoise du cafe : chevalet de bois, tasse fumante et deux lignes a la craie.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "_planche_v3_campus"))
from commun import *
sk.new(px=60, palette='decor'); p = sk.empty('pan', (0, -3, 0)); p.rotation_euler.x = -.17; K = dict(parent=p); C = 'skin_s'
for s in (-1, 1): barre(f'arriere{s}', (s * 11, 15, 0), (s * 10, 7, 36), 1.7, BOIS_B, 'arriere'); planche(f'montant{s}', (s * 14, 0, 21.5), (4, 3.4, 43), BOIS, 'cadre', **K)
sk.box('ardoise', (0, .6, 25), (25, 1.6, 32), [[[-1, 'eau0'], [-.2, 'ardoise2']]], 'ardoise', **K)
planche('haut', (0, 0, 42), (32, 3.6, 4), BOIS, 'cadre', **K); planche('bas', (0, 0, 8.5), (25, 3.6, 3.6), BOIS, 'cadre', **K)
def craie(n, pts, holes=()): dk.plate(n, pts, .8, C, 'ardoise', p, loc=(0, -.6, 0), holes=holes)
craie('tasse', [(-6.5, 27), (5, 27), (4.6, 21.5), (2.6, 19), (-4.1, 19), (-6.1, 21.5)]); craie('anse', cercle(6, 23.8, 3.6, 12), [cercle(6, 23.8, 1.5, 10)]); craie('sous', [(-7.6, 16.2), (6.6, 16.2), (6.6, 17.8), (-7.6, 17.8)])
for x in (-3.6, 1.2): dk.limb(f'vap{x}', [(x, -.6, 29.4), (x + 1.4, -.6, 31.8), (x - .2, -.6, 34), (x + 1.2, -.6, 37)], [.95] * 4, C, 'ardoise', p, seg=6)
craie('ligne', [(-6, 12.2), (5, 12.2), (5, 13.8), (-6, 13.8)])
sk.render(min_island=3); sk.done('ardoise_menu')
