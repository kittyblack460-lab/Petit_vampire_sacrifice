# Parterre : margelle de pierre en ovale, coussins verts et deux rangs de fleurs.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "_planche_v3_vegetation"))
from commun import *
neuf(112); rnd = random.Random(6); A, B = 45, 22
sk.ball('terre', (0, 0, 3), (A - 1, B - 1, 6), 'terre', 'terre')
for k in range(18):                                       # blocs de margelle
    a0, a1 = 2 * math.pi * (k + .04) / 18, 2 * math.pi * (k + .96) / 18; p = dk.Pile(['pierre']); e = lambda a, s: (math.cos(a) * (A + s), math.sin(a) * (B + s))
    p.slab([e(a0, 5), e((a0 + a1) / 2, 5), e(a1, 5), e(a1, -3), e((a0 + a1) / 2, -3), e(a0, -3)], 0, 8, bevel=1.4); p.build(f'bloc{k}', f'bloc{k}' if k % 2 else 'blocs')
for i, m in enumerate(((-24, 6, 11, 17, 11, 9), (24, 6, 11, 17, 11, 9), (0, 9, 14, 20, 11, 11), (-13, -7, 8, 17, 9, 7), (15, -7, 8, 17, 9, 7))): touffes(f'v{i}', [m], 'buis', 'vert', touffe=9, leaf=6, mix=.5, seed=i + 5, bruit=.05)
def fleur(k, x, y, z, r, mat):
    g = f'fl{k}'; R, U, d, _ = sk._axes('decor'); c = V((x, y, z)) + d * 7
    for j in range(5): a = math.pi / 2 + 2 * math.pi * j / 5; q = c + (R * math.cos(a) + U * math.sin(a)) * r * .62; sk.ball(f'{g}p{j}', q, (r * .55, r * .4, r * .55), mat, g)
    sk.ball(g + 'c', c + d * r * .5, r * .3, 'gold', g)
for k, (x, y, z, r, m) in enumerate(((-26, 4, 22, 5.4, 'rose_v'), (-9, 8, 29, 5.4, 'rose_v'), (9, 8, 29, 5.4, 'rose_v'), (26, 4, 22, 5.4, 'rose_v'), (-35, -5, 16, 4.8, 'lilas'), (-17, -10, 18, 4.8, 'lilas'), (0, -12, 19, 5, 'lilas'), (17, -10, 18, 4.8, 'lilas'), (35, -5, 16, 4.8, 'lilas'))): fleur(k, x, y, z, r, m)
fin('parterre_fleurs')
