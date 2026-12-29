# Balancoire de la sororite : portique de bois, siege vide qui va et vient doucement (14 images, jouees en aller-retour), rosier sur un montant.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "_planche_v3_campus"))
from commun import *
sk.new(px=144, palette='decor'); W, Hh, L = 46, 98, 70
for s in (-1, 1):
    for y, g, b in ((-17, 'av', BOIS), (17, 'ar', BOIS_B)): barre(f'pied{g}{s}', (s * (W + 6 if y < 0 else W - 7), y, 0), (s * (W - 3), y * .1, Hh + 3), 3.3, b, f'pied{g}{s}', r2=2.8, seg=14)
    planche(f'entretoise{s}', (s * (W + 2.4), 0, 34), (4, 22, 4), BOIS, f'pieav{s}'); sk.ball(f'bout{s}', (s * (W + 8), 0, Hh), 3.7, BOIS, 'poutre')
o = sk.tube('poutre', (0, 0, Hh), 3.7, 3.7, 2 * W + 16, BOIS, 'poutre', rot=(0, math.pi / 2, 0))
dk.plate('lune', croissant(0, Hh + 1, 6, .4, .5), 2.4, 'gold', 'lune', loc=(0, -5, 0), bevel=.6)
ax = sk.empty('axe', (0, 0, Hh)); K = dict(parent=ax)
for s in (-1, 1): barre(f'corde{s}', (s * 15, 0, -2), (s * 15, 0, -L), 1.25, CREME, 'cordes', ax); sk.lathe(f'crochet{s}', [(4.4, -1.3), (4.4, 1.3)], FERC, 'crochet', loc=(s * 15, 0, Hh)).rotation_euler = (0, math.pi / 2, 0)
planche('siege', (0, 0, -L - 1), (36, 13, 3.6), BOIS, 'siege', **K)
for i, (s, t, r) in enumerate(((-1, .04, 9), (-1, .16, 7), (-1, .28, 5.5), (-1, .80, 6), (-1, .92, 8.5), (1, .04, 8), (1, .13, 5.5), (1, .95, 6.5))):
    x = s * (W + 5 - 8 * t) + (0 if t < .9 else -s * 4); dk.foliage(f'rosier{i}', [(x, -17 * (1 - t) - 4, t * Hh + 3, r * 1.1, 5, r)], 'feuille', 'rosier', leaf=7, cover=1.9, jitter=.2, shade=.6, seed=i + 2)
for i, (x, z, r, c) in enumerate(((-54, 9, 6.4, 0), (-46, 3, 5, 2), (-50, 21, 5.4, 1), (-46, 96, 6.4, 0), (-37, 91, 5, 2), (-47, 82, 4.8, 1), (51, 8, 6, 1), (45, 3, 4.6, 2), (43, 96, 5.6, 0))): rose(f'rose{i}', (x, -30 if z < 40 else -20, z - (3 if z < 40 else -3)), r, (ROSEP, ROSE, ROSEC)[c], f'rose{i % 3}', tour=i)
for k in range(14): sk.key(ax, k + 1, rotation_euler=(math.radians(-24 * math.cos(math.pi * k / 13)), 0, 0))
sk.render(frames=range(1, 15), ms=100, priority={f'rose{k}': 500 + k for k in range(3)}); sk.done('balancoire')
