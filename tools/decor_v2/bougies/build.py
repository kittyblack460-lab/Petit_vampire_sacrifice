# Quatre groupes de bougies posees au sol : trio, grande bougie, quatre lumignons, deux bougies sur une pile de livres.
import os, sys; sys.path[:0] = [os.environ['SPRITEKIT'], os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '_planche_v3_lumieres')]
from commun import *
neuf(60); CIRE = [[(-1, 'rosepale1'), (-.3, 'rosepale2'), (.1, 'rosepale3'), (.55, 'rosepale4')]]; pts = {}
def bougie(v, i, x, y, h, r=4.2, z=0, fl=1.0, coul=True):
    g = f'b{v}_{i}'; L = [sk.lathe(g, [(r, 0), (r * .95, h - 1.5), (r * .8, h), (r * .5, h - .4), (.1, h - .6)], CIRE, g, loc=(x, y, z))]
    if coul:
        for a, l in ((-2.2, .5), (-.9, .35)): L.append(dk.limb(f'{g}c{a}', [(x + r * .8 * math.cos(a), y + r * .8 * math.sin(a), z + h - .5), (x + r * math.cos(a), y + r * math.sin(a), z + h * (1 - l * .6)), (x + r * math.cos(a), y + r * math.sin(a), z + h * (1 - l))], [1.3, 1.3, 1.7], CIRE, g, seg=8, sub=3))
    L.append(sk.tube(g + 'm', (x, y, z + h + .6), .8, .8, 2, 'ink', g)); zz = z + h + .8
    for k, (c, e) in enumerate((('flamme2', 1.05), ('flamme3', .74), ('flamme4', .46))): L.append(dk.plate(f'{g}f{k}', goutte(e * fl, zz + k * .5, x), 1, c, g + 'f', loc=(0, y - 2 - k, 0)))
    pts[f'v{v}_{i}'] = (x, y - 3, zz + 5 * fl); return L
def coupelle(v, i, x, y, r): return [sk.lathe(f'cp{v}_{i}', [(r * .7, 0), (r, 1.6), (r, 3), (r * .8, 2.4), (.1, 2.2)], 'ferb', f'cp{v}_{i}', loc=(x, y, 0))]
A = coupelle(0, 0, 0, 0, 17) + bougie(0, 0, 0, 3, 24, 4.6, 2) + bougie(0, 1, -10, -2, 12, 4.2, 2) + bougie(0, 2, 10, -3, 16, 4.2, 2)
B = coupelle(1, 0, -4, 0, 12) + bougie(1, 0, -4, 0, 30, 6, 2, 1.15) + bougie(1, 1, 13, -5, 9, 4.2)
C = [q for i, (x, y, h) in enumerate(((-17, -1, 9), (-6, -7, 6), (6, -7, 11), (17, -1, 7))) for q in bougie(2, i, x, y, h, 4, 0, .9)]
D = []
for i, (z, w, d, t, a) in enumerate(((0, 32, 20, 6.5, .04), (6.5, 27, 18, 5.5, -.08))):
    c = ('tviolet', 'tcram')[i]; D += [sk.box(f'couv{i}', (0, 0, z + t / 2), (w, d, t), c, f'livre{i}', rot=(0, 0, a)), sk.box(f'pages{i}', (1.6, -1, z + t / 2), (w - 1, d - .6, t - 3), 'shade', f'livre{i}', rot=(0, 0, a))]
D += bougie(3, 0, -5, 0, 15, 4.6, 12) + bougie(3, 1, 7, -2, 8, 4.2, 12)
sk.variants([A, B, C, D]); notes(60, **pts); sk.render(frames=range(1, 5), ms=700); sk.done('bougies')
