# Candelabre sur pied : trois branches, trois bougies, flammes en boucle de 8 images.
import os, sys; sys.path[:0] = [os.environ['SPRITEKIT'], os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '_planche_v3_lumieres')]
from commun import *
neuf(84); CIRE = [[(-1, 'rosepale1'), (-.3, 'rosepale2'), (.1, 'rosepale3'), (.55, 'rosepale4')]]; F = 'ferb'
for s in (-1, 1): dk.limb(f'patte{s}', [(0, 0, 12), (s * 7, -1, 9), (s * 11, -2, 3.5), (s * 15, -3, 1.4), (s * 16.5, -3, 4)], [2.2, 2, 1.8, 1.6, 1.3], F, 'pattes', seg=8)
dk.limb('patte0', [(0, 0, 12), (0, -5, 9), (0, -7, 3), (0, -9, 1.5)], [2.2, 2, 1.8, 1.6], F, 'patte0', seg=8)
sk.lathe('fut', [(2.6, 9), (2.2, 20), (4.4, 22), (4.4, 25), (2.2, 27), (2.1, 40), (3, 42), (2.2, 44)], F, 'fut'); sk.lathe('bague', [(4.8, 22.4), (4.8, 24.8)], 'gold', 'bague')
B = ((0, 47), (-17, 38), (17, 38))
for s in (-1, 1): dk.limb(f'bras{s}', [(0, -1, 32), (s * 6, -1, 28), (s * 14, -1, 29), (s * 17, -1, 38)], [1.7, 1.7, 1.7, 1.7], F, 'bras', seg=8)
for i, (x, z) in enumerate(B):
    sk.lathe(f'coupe{i}', [(1.8, 0), (5.4, 2), (5.8, 4), (4, 3.6)], F, f'coupe{i}', loc=(x, -1, z - 4)); sk.lathe(f'cire{i}', [(3, 0), (2.9, 9), (2, 10), (.1, 9.6)], CIRE, f'cire{i}', loc=(x, -1, z - 1))
lots = [[p for i, (x, z) in enumerate(B) for p in feu(f'f{f}_{i}', x, -3, z + 9, 4, 16, f / 8 + i * .37, i * 1.3, 1.5, tons=('flamme1', 'flamme2', 'flamme3', 'flamme4'), ech=(1, .8, .58, .34), grp=f'feu{i}')] for f in range(8)]
sk.variants(lots); notes(84, **{f'flamme{i}': (x, -4, z + 15) for i, (x, z) in enumerate(B)}); sk.render(frames=range(1, 9), ms=100, min_island=4); sk.done('candelabre')
