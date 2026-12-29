# Grand portail ouvert : deux piliers de pierre a lanterne, arc de fer forge avec croissant et rubis, vantaux rabattus. Passage libre : 152 px.
import os, sys; sys.path[:0] = [os.environ['SPRITEKIT'], os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '_planche_v3_lumieres')]
from commun import *
neuf(320); X = 113; pts = {}
for s in (-1, 1):
    g = f'pil{s}'; z = pilier(g, s * X, 38, 112, 7, 30)
    dk.facet(sk.lathe(g + 'toit', [(24, 0), (14, 5), (8, 8), (6, 13)], PIERRE, g + 'toit', seg=4, rings=0, loc=(s * X, 0, z))).rotation_euler.z = PI / 4
    sk.ball(g + 'boule', (s * X, 0, z + 18), 7, PIERRE, g + 'boule'); pointe(g + 'pic', s * X, 0, z + 23, 13, 3.6)
    dk.plate(g + 'niche', dk.arch(25, 62, z=36), 2, 'pierre1', g + 'n', loc=(s * X, -15.2, 0))
    dk.limb(g + 'potence', [(s * X, -15, 92), (s * X, -25, 96), (s * X, -30, 93)], [2, 2, 1.8], 'ferb', g + 'pot', seg=8)
    pts['lanterne_g' if s < 0 else 'lanterne_d'] = lanterne(g + 'l', s * X, -30, 52, .86, croix=False)
    # vantail rabattu vers l'interieur du campus
    P = lambda t: (s * (93 - 15 * t), 2 + 52 * t)
    for zz in (12, 46, 80): a, b = P(0), P(1); dk.limb(f'{g}lisse{zz}', [(*a, zz), (*b, zz)], [1.6, 1.6], 'ferb', g + 'vant', seg=8, sub=1)
    for i in range(3): x, y = P(.1 + i * .44); sk.tube(f'{g}bar{i}', (x, y, 46), 1.6, 1.6, 84, 'ferb', g + f'bar{i}'); pointe(f'{g}lan{i}', x, y - 1, 86, 12, 3, g + f'bar{i}')
arc = lambda r, z0, h, n=12: [(-r * math.cos(PI * k / n), 0, z0 + h * math.sin(PI * k / n) ** .8) for k in range(n + 1)]
dk.limb('arc1', arc(94, 116, 54), [2.6] * 13, 'ferb', 'arc', seg=10, sub=5); dk.limb('arc2', arc(94, 102, 50), [1.8] * 13, 'ferb', 'arc', seg=10, sub=5)
for k in (2, 3, 4, 8, 9, 10): a, b = arc(94, 116, 54)[k], arc(94, 102, 50)[k]; dk.limb(f'lien{k}', [a, b], [1.5, 1.5], 'ferb', 'arc', seg=8, sub=1); pointe(f'pique{k}', a[0], -1, a[2] + 1, 12, 3.2, 'piques')
dk.plate('medaille', cercle(0, 163, 17, 32), 4, POINTE, 'medaille', loc=(0, -3, 0), bevel=1.4, holes=[cercle(0, 163, 13.4, 28)]); dk.plate('fond', cercle(0, 163, 14.4, 28), 2, 'ferb0', 'fond', loc=(0, -2, 0))
dk.plate('lune', croissant(-.5, 163, 10.5, .28, .5, ouv=36), 2, [[(-1, 'shade2'), (0, 'shade'), (.4, 'statue5')]], 'lune', loc=(0, -6, 0), bevel=.8); pointe('sommet', 0, -3, 179, 15, 4.4)
notes(320, **pts); sk.render(); sk.done('portail')
