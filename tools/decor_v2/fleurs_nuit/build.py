# Fleurs de nuit : 6 petits bouquets pales, blancs, mauves et bleus. Vue decor.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '_planche_v3_sols'))
from commun3 import *
F = dict(blanc0='8F88AC', blanc1='CFC9DF', blanc2='F1EDF7', mauve0='5E4A8A', mauve1='9A84C6', mauve2='C9B8E8', bleu0='34508A', bleu1='6A90CC', bleu2='A9C8EC', coeur='E3CF92')
sk.new(px=60, palette=palette(**F)); lots = []; M = ['herbe1', 'herbe5', 'feuille3', 'feuille4'] + list(F)
def feuillage(p, rnd, l, h, n):
    n = max(5, n - 3); [lame(p, t * l * .5, 3, h * .9, 4, t * .9, 0, t * .4) for t in (-.8, -.3, .3, .8)]
    for k in range(n): t = (k + .5) / n * 2 - 1; lame(p, t * l * .6, 2 - k % 2, h * rnd.uniform(.85, 1.15) * (1 - .3 * abs(t)), 3.6, t * 1.1, 1 + k % 2, t * .5)
def marguerite(p, x, z, y, c, r=2.0, n=5, d=2.7):
    rond(p, x, y + .5, z - .5, d + r + .5, 0, .92)
    for k in range(n): a = PI / 2 + 2 * PI * k / n; rond(p, x + d * math.cos(a), y, z + d * .85 * math.sin(a), r, c + (2 if math.sin(a + .6) > -.3 else 1))
    rond(p, x, y - .05, z, 1.35, 13)
def cloche(p, x, z, y, c, s=1):
    p.face([(x - 1.8 * s, y + .5, z + 1), (x + 1.8 * s, y + .5, z + 1), (x + 3.9 * s, y + .5, z - 6 * s), (x - 3.9 * s, y + .5, z - 6 * s)], 0)
    p.face([(x - 1.2 * s, y, z), (x + 1.2 * s, y, z), (x + 2.3 * s, y, z - 2.6 * s), (x + 2.8 * s, y, z - 5 * s), (x - 2.8 * s, y, z - 5 * s), (x - 2.3 * s, y, z - 2.6 * s)], c + 1); p.face([(x, y - .1, z), (x + 1.2 * s, y - .1, z), (x + 2.8 * s, y - .1, z - 5 * s), (x + .4 * s, y - .1, z - 5 * s)], c + 2)
def epi(p, x, z0, z1, y, c, pente=0):
    n = int((z1 - z0) / 2.4)
    for k in range(n + 1): t = k / n; rond(p, x + pente * t + .3, y + .8, z0 + (z1 - z0) * t - .4, 3.9 - 1.6 * t, 0)
    for k in range(n + 1): t = k / n; rond(p, x + pente * t + (1.2 if k % 2 else -1.2) * (1 - t), y - k * .01, z0 + (z1 - z0) * t, 2.0 - .8 * t, c + (2 if k % 2 or t > .7 else 1))
for v in range(6):
    rnd = random.Random(60 + v); p = dk.Pile(M); c = (4, 7, 10, 4, 7, 10)[v]; feuillage(p, rnd, (10, 8, 11, 8, 9, 10)[v], (9, 12, 8, 13, 10, 9)[v], (9, 8, 10, 8, 8, 9)[v])
    if v == 0: tiges = ((-9, 13), (1, 18), (10, 12))
    if v == 2: tiges = ((-11, 10), (-3, 16), (6, 12), (13, 8))
    if v in (0, 2):
        for i, (x, z) in enumerate(tiges): lame(p, x * .5, 1, math.hypot(x * .5, z), 2.2, math.atan2(x * .5, z), 1); marguerite(p, x, z, -1 - i * .1, c, 2.1 if v == 0 else 1.7, 5, 2.8 if v == 0 else 2.2)
    if v in (1, 3):                                        # campanules et perce-neige : tige courbe, clochettes pendantes
        for i, (x, z, s) in enumerate(((-7, 17, -1), (3, 22, 1), (9, 14, 1)) if v == 1 else ((-8, 15, -1), (1, 20, -1), (8, 17, 1))):
            X, Z = lame(p, x * .45, 1, z * 1.04, 2.2, math.atan2(x * .5, z), 1, s * .25); cloche(p, X + s * 1.2, Z, -1 - i * .2, c, 1 if v == 1 else .95)
            if v == 1 and i < 2: cloche(p, X - s * 3, Z - 7, -.9 - i * .2, c, .8)
    if v == 4:
        for i, (x, h, d) in enumerate(((-8, 17, -2), (-1, 23, 0), (7, 19, 2))): lame(p, x * .5, 1, h * .7, 2.2, x * .04, 1); epi(p, x, h * .42, h, -1 - i, c, d)
    if v == 5:                                             # myosotis : grappe de petites fleurs a 4 petales
        for i, (x, z) in enumerate(((-9, 9), (-4, 14), (2, 10), (6, 15), (11, 9), (0, 18))): lame(p, x * .4, 1, z, 2, math.atan2(x * .6, z), 1); marguerite(p, x, z, -1 - i * .1, c, 1.45, 4, 1.9)
    lots.append([p.build(f'fleurs{v}', 'fleurs')])
sk.variants(lots); sk.render(frames=range(1, 7), outline=None); sk.done('fleurs_nuit')
