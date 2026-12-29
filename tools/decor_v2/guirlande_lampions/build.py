# Guirlande de lampions : memes poteaux et meme fil que guirlande_cafe, 5 lampions de papier roses et violets eclaires du dedans.
import os, sys; sys.path[:0] = [os.environ['SPRITEKIT'], os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '_planche_v3_lumieres')]
from guirlande import *
neuf(256); poteaux(); lots = []; ECLAT = ((2, 1, 2, 2, 2), (2, 2, 2, 1, 2), (1, 2, 2, 2, 1), (2, 2, 1, 2, 2))
for f in range(4):
    L = [cable(f'fil{f}', f)]
    for i in range(5):
        u = (i - 2) / 2.62; x, y, z = fil(u, f); x += 1.0 * math.sin(f * PI / 2 - .7); T = 'trose' if i % 2 == 0 else 'tviolet'; v = ECLAT[f][i]; g = f'lamp{i}'; o = dict(loc=(x, y - 4, z - 14))
        papier = [[(-1, T + '1'), (-.25, T + '2'), (.3, T + '3'), (.8, T + '4')]]
        L.append(dk.limb(f'attache{f}_{i}', [(x, y, z), (x, y - 2, z - 6)], [1, 1], 'ferb3', 'fil', seg=6, sub=1))
        L.append(sk.lathe(f'papier{f}_{i}', [(3.6, -10), (7.2, -8), (9.6, -4), (10.4, 0), (9.6, 4), (7.2, 8), (3.6, 10)], papier, g, **o))
        for h, r in ((-4.6, 9.6), (4.6, 9.6)): L.append(sk.lathe(f'cote{f}_{i}{h}', [(r, h - .75), (r + .25, h), (r, h + .75)], T + '2', g, **o))
        for s in (-1, 1): L.append(sk.lathe(f'cercle{f}_{i}{s}', [(4.4, s * 10 - 1.3), (4.4, s * 10 + 1.3)], 'ferb', g + 'c', **o))
        L.append(sk.tube(f'pompon{f}_{i}', (x, y - 4, z - 28), .8, 1.8, 5, T + '3', g + 'p'))
        L.append(dk.plate(f'lueur{f}_{i}', cercle(x, z - 12, 5.8, 20, 6.6), 1, 'verre2' if v == 2 else 'verre1', g, loc=(0, y - 15.5, 0)))
        L.append(dk.plate(f'mi{f}_{i}', cercle(x, z - 12.6, 4, 16, 5), 1, 'verre3' if v == 2 else 'verre2', g, loc=(0, y - 16.5, 0)))
        L.append(dk.plate(f'coeur{f}_{i}', cercle(x, z - 13.4, 2.3, 12, 3.1), 1, 'verre4' if v == 2 else 'verre3', g, loc=(0, y - 17.5, 0)))
    lots.append(L)
sk.variants(lots); notes(256, **{f'lampion{i}': tuple(a + b for a, b in zip(fil((i - 2) / 2.62, 0), (0, -14, -14))) for i in range(5)})
sk.render(frames=range(1, 5), ms=330); sk.done('guirlande_lampions')
