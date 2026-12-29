# Guirlande du Cafe Lunaire : deux fins poteaux de fer, un fil et 7 ampoules chaudes. 4 images : le fil respire, les ampoules scintillent.
import os, sys; sys.path[:0] = [os.environ['SPRITEKIT'], os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '_planche_v3_lumieres')]
from guirlande import *
neuf(256); poteaux(); lots = []
ECLAT = ((2, 1, 2, 2, 1, 2, 2), (2, 2, 1, 2, 2, 2, 1), (1, 2, 2, 1, 2, 2, 2), (2, 2, 2, 2, 1, 1, 2))      # 2 = vive, 1 = un peu plus douce
for f in range(4):
    L = [cable(f'fil{f}', f)]
    for i in range(7):
        u = (i - 3) / 3.62; x, y, z = fil(u, f); x += .8 * math.sin(f * PI / 2 - .7); v = ECLAT[f][i]
        L.append(sk.tube(f'culot{f}_{i}', (x, y - 1, z - 3), 2.5, 1.9, 5, 'ferb', f'culot{i}'))
        poire = [(1.8, 0), (4, -3), (4.9, -6.6), (3.9, -10), (1.6, -12), (.2, -12.4)]
        L.append(sk.lathe(f'ampoule{f}_{i}', [(r, h) for r, h in poire[::-1]], 'verre2' if v == 2 else 'verre1', f'ampoule{i}', loc=(x, y - 1, z - 5)))
        L.append(dk.plate(f'mi{f}_{i}', cercle(x, z - 11.2, 3.5, 16, 4.1), 1, 'verre3', f'ampoule{i}', loc=(0, y - 7, 0)))
        L.append(dk.plate(f'coeur{f}_{i}', cercle(x, z - 11, 2.1, 12, 2.6), 1, 'verre4' if v == 2 else 'verre3', f'ampoule{i}', loc=(0, y - 8, 0)))
    lots.append(L)
sk.variants(lots); notes(256, **{f'ampoule{i}': tuple(a + b for a, b in zip(fil((i - 3) / 3.62, 0), (0, 0, -11))) for i in range(7)})
sk.render(frames=range(1, 5), ms=330); sk.done('guirlande_cafe')
