# Arche de la roseraie : ogive de fer double, rosiers grimpants par touffes inegales, passage vide de plus de 70 px, croissant au sommet.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "_planche_v3_campus"))
from commun import *
sk.new(px=168, palette='decor'); X, S, H = 47.5, 74, 134; rnd = random.Random(8)
def og(t):
    """demi-ogive : t 0 = pied, 1 = sommet -> (x, z)"""
    L1 = S; L2 = 78; u = t * (L1 + L2)
    if u < L1: return X, u
    k = (u - L1) / L2; return X * (1 - k ** 1.8), S + (H - S) * (1 - (1 - k) ** 1.2)
for y, g in ((-6, 'avant'), (7, 'arriere')):
    for s in (-1, 1): dk.limb(f'{g}{s}', [(s * og(k / 14)[0], y, og(k / 14)[1]) for k in range(15)], [2.3] * 15, FERB if y < 0 else FERC, g, seg=10, sub=3)
for s in (-1, 1):
    for k in range(1, 14): x, z = og(k / 14); barre(f'tr{s}{k}', (s * x, -6, z), (s * x, 7, z), 1.3, FERC, 'avant')
    sk.box('dalle', (s * X, 0, 2), (17, 24, 4), 'pierre', 'dalle')
sk.tube('fleche', (0, -5, H + 4), 2.6, 1.6, 9, FERB, 'fleche'); dk.plate('lune', croissant(0, H + 15, 8, .4, .5), 3, 'gold', 'lune', loc=(0, -5, 0), bevel=.8)
# touffes : (cote, t, rayon, sortie) - le fer reste visible entre elles et a l'interieur
T = [(-1, .06, 11, 5), (-1, .15, 9, 4), (-1, .25, 7, 3), (-1, .40, 8.5, 4), (-1, .49, 10, 5), (-1, .60, 8, 3), (-1, .72, 9.5, 3), (-1, .83, 10.5, 3), (-1, .94, 8, 2),
     (1, .05, 12, 5), (1, .14, 9.5, 3), (1, .32, 6.5, 4), (1, .43, 9.5, 5), (1, .53, 8, 4), (1, .70, 7.5, 3), (1, .79, 9.5, 4), (1, .92, 9, 3)]
m = []
for s, t, r, d in T: x, z = og(t); x2, z2 = og(min(1, t + .02)); nx, nz = (z2 - z), -(x2 - x); l = math.hypot(nx, nz) or 1; m.append((s * (x + d * nx / l), -4, z + d * nz / l + 1, r * 1.05, 8, r))
dk.foliage('rosier', m, 'feuille', 'rosier', leaf=8, cover=1.9, jitter=.2, shade=.6, seed=4)
R0 = [(0, -3, 3, 7, 0), (1, 5, 0, 5.4, 2), (3, 0, 1, 6.4, 1), (4, 2, 4, 7.2, 0), (4, -6, -6, 5, 2), (6, 1, 1, 6.6, 1), (7, -2, 5, 7, 0), (7, 5, -4, 5, 2), (9, 3, 4, 7.2, 1), (10, -4, 2, 6, 0), (9, -7, -2, 5, 2), (11, 0, 1, 5.6, 0), (12, 3, 3, 7, 1), (12, -4, -5, 5.2, 2), (15, 0, 3, 7, 0), (16, 2, 3, 6, 1), (5, 0, 0, 5.4, 0), (13, 1, 0, 5.4, 2)]
for i, (k, dx, dz, r, c) in enumerate(R0): x, _, z, *_ = m[k]; rose(f'rose{i}', (x + dx, -15 - .4 * (i % 4), z + dz), r, (ROSEP, ROSE, ROSEC)[c], 'rose' + str(i % 6), tour=i)
sk.render(priority={f'rose{k}': 500 + k for k in range(6)}); sk.done('arche_roses')
