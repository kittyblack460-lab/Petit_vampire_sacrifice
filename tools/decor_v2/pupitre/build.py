# Pupitre des lecteurs : pied de pierre a pans, ecritoire de bois sombre, grand livre ouvert dont les pages prennent la lune.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), '_planche_v3_savoir'))
from savoir import *
sk.new(px=84, palette='decor')
octo('socle', [(17, 0), (17, 4.5), (12, 7), (9, 9)], CLAIRE); octo('fut', [(8, 8), (6.6, 12), (6.6, 25), (9, 28), (11, 31), (11, 34)], CLAIRE); octo('bague', [(8.2, 17.4), (8.2, 20.4)], 'gold')
E = sk.empty('ecritoire', (0, 0, 40)); E.rotation_euler = (math.radians(42), 0, 0)      # face vers la camera et le ciel
sk.box('planche', (0, 0, 0), (52, 32, 4), 'bois', 'planche', E); sk.box('rebord', (0, -15.5, 3.4), (52, 3.4, 5), 'bois', 'rebord', E)
for s in (-1, 1): dk.plate(f'joue{s}', [(s * 26 + a, b) for a, b in ((-2, -2), (2, -2), (2, 7), (0, 10), (-2, 7))], 32, 'bois', f'joue{s}', E); sk.ball(f'clou{s}', (s * 26, -17.4, 3.6), 2.2, 'gold', f'clou{s}', E, seg=12)
sk.box('reliure', (0, 1.5, 3), (46, 28, 2.4), 'wine', 'reliure', E)
PG = [[-1, 'skin_d'], [.2, 'shade'], [.55, 'skin'], [.93, 'white']]
for s in (-1, 1):                                         # pages bombees : une nappe courbe par cote
    p = dk.Pile([PG, 'skin_d']); N = 10; q = lambda u: (s * (1 + 20.5 * u), 4.6 + 3.8 * math.sin(math.pi * min(1, u * 1.12) ** .7) * (1 - .35 * u))
    for i in range(N):
        (x0, z0), (x1, z1) = q(i / N), q((i + 1) / N); f = [(x0, -11, z0), (x1, -11, z1), (x1, 14, z1), (x0, 14, z0)]; p.face(f if s > 0 else f[::-1], 0); g = [(x0, -11, 4), (x1, -11, 4), (x1, -11, z1), (x0, -11, z0)]; p.face(g if s > 0 else g[::-1], 1)
    p.build(f'page{s}', f'page{s}', E); p = dk.Pile(['shade2', 'red_m'])
    for j in range(4):
        if s > 0 and j < 2: continue
        L = (13, 14, 11, 8)[j]; y = 9.5 - 5.4 * j; p.face([(s * 11.5 - L / 2, y - 1.4, 9.4), (s * 11.5 + L / 2, y - 1.4, 9.4), (s * 11.5 + L / 2, y + 1.4, 9.4), (s * 11.5 - L / 2, y + 1.4, 9.4)], 0, (0, 0, 1))
    if s > 0: p.face([(x, y, 9.4) for x, y in lune(11.5, 7, 4.8, tourne=.4)], 1, (0, 0, 1))
    p.build(f'texte{s}', f'page{s}', E)
dk.limb('signet', [(0, 10, 9), (0, -10, 7.5), (0, -17, 7), (1, -20, 1), (0, -21, -6)], [1.6, 1.6, 1.6, 1.8, 2], 'red', 'signet', E, seg=8)
mousse('m', [(-13, -10, 3, 5, 3, 3.4), (-9, -10, 7, 3, 2, 3)], 3); brins('b', [(15, -11, .9)], seed=6)
sk.render(); sk.done('pupitre')
