# Deux tonneaux cercles de fer et une caisse de bouteilles, derriere le comptoir du cafe.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "_planche_v3_campus"))
from commun import *
sk.new(px=84, palette='decor')
def tonneau(n, x, y, h, r, d):
    def douve(px, py, pz):
        if pz > h - .1: return 0
        a = (math.atan2(py, px) + d) / (2 * math.pi) * 18; return 2 if a % 1 < .13 else int(math.floor(a)) % 2
    sk.lathe(n, [(r * .84, 0), (r * .95, h * .22), (r, h * .5), (r * .95, h * .78), (r * .84, h), (r * .74, h), (r * .74, h - 2)], [BOIS[0], r5('bois0', 'bois1', 'bois3', 'bois3', 'bois4')[0], 'bois1'], n, loc=(x, y, 0), paint=douve, seg=144)
    sk.lathe(n + 'f', [(r * .74, h - 2), (0, h - 2)], BOIS_B, n, loc=(x, y, 0))
    for z in (.09, .3, .7, .91): q = r * (.84 + .16 * math.sin(math.pi * z)) + .7; sk.lathe(f'{n}c{z}', [(q, h * z - 1.3), (q, h * z + 1.3)], FERC, n + 'cercle', loc=(x, y, 0))
tonneau('t1', -20, 10, 38, 15.5, .2); tonneau('t2', 9, 13, 34, 14, .5)
x, y, w, p, h = 24, -4, 26, 17, 18; sk.box('caisse', (x, y, h / 2), (w - 3, p - 3, h - 2), 'bois1', 'caisse')
for i, z in enumerate((3.2, 9.2, 15.2)): planche(f'latte{i}', (x, y - p / 2, z), (w, 2, 5), BOIS, f'latte{i}'); planche(f'cote{i}', (x + w / 2, y, z), (2, p, 5), BOIS, f'latte{i}'); planche(f'arr{i}', (x, y + p / 2, z), (w, 2, 5), BOIS_B, f'latte{i}')
for s in (-1, 1): planche(f'coin{s}', (x + s * (w / 2 - 1.6), y - p / 2 - 1.4, h / 2), (4, 1.6, h + 1), BOIS, f'coin{s}')
for i, (a, b, c) in enumerate(((-7, 1, 'vertdegris'), (0, -1, 'tuile'), (7, 1, 'vertdegris'))): sk.lathe(f'b{i}', [(3, 10), (3, 18), (1.5, 21), (1.5, 25.5)], c, f'bout{i}', loc=(x + a, y + b, 0)); sk.lathe(f'bc{i}', [(1.8, 25), (1.8, 27), (0, 27.4)], 'gold' if i == 1 else 'skin_m', f'bout{i}', loc=(x + a, y + b, 0))
sk.render(); sk.done('tonneaux')
