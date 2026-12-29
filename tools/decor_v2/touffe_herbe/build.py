# Touffes d'herbe : 6 formes, basses a hautes, dans les verts du sol. Vue decor.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '_planche_v3_sols'))
from commun3 import *
sk.new(px=60, palette=palette(epi='64735C', epi2='8D9882', herbe6='41755E', pointe='419275')); lots = []; M = ['herbe2', 'herbe4', 'herbe5', 'feuille2', 'feuille3', 'epi', 'epi2']
def touf(p, rnd, x, y, h, l, n, ecart=.9):
    """n brins bien separes en eventail ; derriere, quelques brins sombres ; les plus hauts au milieu."""
    h *= 1.28
    for k in range(n - 1): t = (k + 1) / n * 2 - 1; lame(p, x + t * l * .8, y + 2, h * .8 * (1 - .4 * abs(t)), 4, t * ecart, 0, t * .5)
    for k in range(n):
        t = (k + .5) / n * 2 - 1 + rnd.uniform(-.08, .08); haut = h * (1 - .45 * abs(t)) * rnd.uniform(.85, 1.12); clair = (k + n) % 2 == 0
        lame(p, x + t * l, y - (.6 if clair else 0), haut, 3.6, t * ecart, 3 if clair else 2, t * .55, 0, 8 if clair else 7)
S = [((0, 0, 19, 5, 6),), ((-6, 1, 23, 3.5, 5), (9, -1, 13, 3, 4)), ((0, 0, 12, 9, 7),), ((0, 0, 25, 4, 6),), ((-10, 1, 13, 3.5, 4), (6, 0, 18, 4.5, 5)), ((1, 0, 16, 7, 7),)]
for v, s in enumerate(S):
    rnd = random.Random(40 + v); p = dk.Pile(M + ['herbe6', 'pointe'])
    for q in s: touf(p, rnd, *q)
    if v in (3, 5):                                        # epis fins et pales
        for a, h in ((-.5, 27), (.15, 33), (.75, 25)) if v == 3 else ((-.7, 22), (.6, 25)):
            x, z = lame(p, a * 5, 3, h * 1.12, 2.6, a * .45, 2, a * .3); lame(p, x - a * 1.5, -3, 8, 4, a * .8, 5, 0, z - 5, 6)
    lots.append([p.build(f'touffe{v}', 'herbe')])
sk.variants(lots); sk.render(frames=range(1, 7), outline=None); sk.done('touffe_herbe')
