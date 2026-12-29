# Tableau d'affichage du campus : poteaux de bois, petit toit d'ardoise pointu, cinq affiches dessinees sans texte lisible.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), '_planche_v3_savoir'))
from savoir import *
sk.new(px=84, palette='decor')
for s in (-1, 1): octo(f'pied{s}', [(6, 0), (6, 4), (3.6, 6)], CLAIRE, loc=(s * 25, 0, 0)); sk.box(f'poteau{s}', (s * 25, 0, 30), (5, 5, 56), 'bois', 'poteaux')
sk.box('fond', (0, .6, 35), (47, 3, 34), 'cuivre3', 'fond'); sk.box('haut', (0, -1, 53), (50, 5, 4), 'bois', 'cadre'); sk.box('bas', (0, -1, 17.4), (50, 5, 4), 'bois', 'cadre')
AF = [(-13.5, 42.5, 14, 17, .06, 'skin', 'lune'), (1.5, 44, 12, 14, -.05, 'sakura4', 'fleur'), (15, 41.5, 12.5, 18, .07, 'eau4', 'etoile'), (-11.5, 25.5, 16, 12, -.05, 'cuivre4', 'tasse'), (6, 27, 13.5, 16, .05, 'vertdegris4', 'livre')]
for i, (x, z, w, h, a, c, m) in enumerate(AF):
    y = -1.6 - 1.6 * (i > 2); T = lambda q: tourne([(x + u, z + v) for u, v in q], a, (x, z)); R4 = lambda u, v, w, h: T([(u - w / 2, v - h / 2), (u + w / 2, v - h / 2), (u + w / 2, v + h / 2), (u - w / 2, v + h / 2)]); P = lambda k, q, c: dk.plate(f'm{i}{k}', q, .5, c, f'aff{i}', loc=(0, y - .5 - .4 * 'abc'.index(k), 0))
    dk.plate(f'aff{i}', R4(0, 0, w, h), .8, c, f'aff{i}', loc=(0, y, 0)); dk.plate(f'punaise{i}', cercle(x, z + h / 2 - 1.6, 1.4, 10), 1, 'red', f'aff{i}', loc=(0, y - 1, 0))
    if m == 'lune': P('a', R4(0, 1, 10, 9), 'hair_l'); P('b', T(cercle(0, 1.4, 3, 12)), 'gold_l'); P('c', R4(0, -6, 8, 2), 'shade2')
    if m == 'fleur': P('a', T(cercle(0, .6, 3.8, 12)), 'skin'); P('b', T(cercle(0, .6, 1.6, 8)), 'red_m'); P('c', R4(0, -4.8, 7, 2), 'red_m')
    if m == 'etoile': P('a', T(etoile(0, 1.6, 5.4, 1.9)), 'eau1'); P('c', R4(0, -5.6, 8, 2), 'eau2')
    if m == 'tasse': P('a', T([(-3.6, -3), (1.6, -3), (3, 1.6), (-5, 1.6)]), 'bois1'); P('b', R4(4, 0, 3, 2), 'bois1'); P('c', R4(-1, -4.4, 9, 1.6), 'bois1')
    if m == 'livre': P('a', T([(-5, -2), (0, -3.6), (5, -2), (5, 4), (0, 2.4), (-5, 4)]), 'cypres1'); P('b', R4(0, -.4, 1.4, 5.6), 'vertdegris4'); P('c', R4(0, -5.8, 7, 1.8), 'cypres2')
# toit : deux pans d'ardoise, pignon a croissant
dk.plate('pignon', [(-25, 55), (25, 55), (0, 74)], 5, 'bois', 'pignon', loc=(0, 0, 0)); dk.plate('emb', lune(0, 61.6, 4.4, tourne=.5), 2, 'gold', 'emb', loc=(0, -4, 0))
for s in (-1, 1):
    q = [(0, 73), (s * 31, 50), (s * 31, 54.6), (0, 78.4)]; dk.plate(f'rive{s}', q if s < 0 else q[::-1], 13, 'ardoise4' if s > 0 else 'ardoise3', f'rive{s}', loc=(0, -1, 0))
    dk.plate(f'rive_b{s}', [(a, b - 2.4) for a, b in (q if s < 0 else q[::-1])], 12, 'ardoise1', f'rive{s}', loc=(0, -.4, 0))
sk.ball('pomme', (0, -2, 79), (2.8, 2.8, 3), 'gold', 'pomme', seg=14)
brins('b', [(-20, -8, .9), (21, -8, .8)], seed=3); sk.render(); sk.done('panneau_affichage')
