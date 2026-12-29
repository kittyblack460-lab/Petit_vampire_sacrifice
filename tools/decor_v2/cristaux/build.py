# Cristaux de lune : trois bouquets de prismes sur leur roche. Les prismes sortent dans le calque _lumiere.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), '_planche_v3_savoir'))
from savoir import *
sk.new(px=84, palette='decor')
AST = [[-1, 'astral0'], [-.12, 'astral1'], [.36, 'astral2'], [.72, 'astral3']]
def prisme(n, x, y, z, r, h, pen, av=0, tor=20):
    """prisme a six pans, pointe taillee ; pen : inclinaison vers la droite (degres), av : vers la camera"""
    o = sk.lathe(n, [(r * .8, -3), (r, h * .35), (r * .92, h * .74), (.3, h)], AST, n, loc=(x, y, z), seg=6, rings=0); dk.facet(o); o.rotation_mode = 'ZYX'; o.rotation_euler = (math.radians(av), math.radians(pen), math.radians(tor)); return o
def roche(n, L, seed):
    rnd = random.Random(seed)
    for i, (x, y, rx, ry, rz) in enumerate(L):
        o = sk.ball(f'{n}{i}', (x, y, rz * .3), (rx, ry, rz), CLAIRE if i % 2 else MUR_P, f'{n}{i}', seg=8, rot=(0, 0, rnd.uniform(0, 1)))
        for v in o.data.vertices: v.co *= rnd.uniform(.86, 1.1)
        dk.facet(o)
def grand():
    roche('ra', [(-11, 0, 13, 9, 8), (10, -2, 13, 9, 7), (0, -7, 11, 7, 5)], 2); prisme('a0', 0, 2, 5, 8.5, 54, 4); prisme('a1', -9, 0, 5, 6.4, 36, -22, 4, 40); prisme('a2', 10, -1, 4, 6.6, 33, 26, 6, 8); prisme('a3', -3, -6, 4, 5, 21, -8, 14, 30); brins('ab', [(-22, -8, .9)], seed=2)
def double():
    roche('rb', [(-10, 0, 14, 9, 7), (11, -1, 12, 8, 8), (2, -7, 10, 6, 5)], 5); prisme('b0', -7, 1, 4, 7.6, 41, -14); prisme('b1', 8, 0, 5, 7, 47, 13, 0, 35); prisme('b2', 1, -6, 3, 5, 20, 3, 12, 10); prisme('b3', 16, -4, 4, 4.4, 17, 32, 8, 25); brins('bb', [(-21, -8, .8)], seed=4)
def petit():
    roche('rc', [(-7, 0, 13, 9, 9), (9, -2, 11, 8, 6)], 8); prisme('c0', 3, 0, 4, 7, 32, 16, 0, 15); prisme('c1', -8, -1, 6, 5.6, 24, -18, 6, 40); prisme('c2', 11, -5, 4, 4.2, 15, 28, 10, 5); mousse('cm', [(-14, -7, 3, 5, 3, 3.4)], 3); brins('cb', [(17, -9, .9)], seed=6)
S = []
for f in (grand, double, petit): a = noms(); f(); S.append(objs_apres(a))
visibles(S); sk.render(frames=range(1, 4)); sk.done('cristaux')
