# Astrolabe : sphere armillaire de laiton sur un socle a pans. Le grand anneau tourne, le petit tourne a l'envers, une etoile brille au centre.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), '_planche_v3_savoir'))
from savoir import *
sk.new(px=112, palette='decor')
octo('socle', [(26, 0), (26, 5), (20, 8), (17.5, 10), (17.5, 20), (21.5, 22), (21.5, 26), (8, 27)], CLAIRE)
dk.plate('astre', etoile(0, 14.6, 6.4, 1.9), 2, 'gold', 'astre', loc=(0, -17, 0), bevel=.5)
sk.lathe('tige', [(9, 26), (9, 28), (4, 30), (3, 33), (5, 34), (5, 36), (3, 37)], 'cuivre', 'tige', rings=0, seg=20)
Z = 62; A = sk.empty('axe', (0, 0, Z)); A.rotation_euler = (0, math.radians(20), 0)
for k in range(3): a = math.radians(90 * k); c, s = math.cos(a), math.sin(a); dk.limb(f'bras{k}', [(3 * c, 3 * s, 34), (22 * c, 22 * s, 38), (34 * c, 34 * s, 49), (37 * c, 37 * s, Z - 1)], [2.2, 2.2, 2, 1.8], 'cuivre', 'bras', seg=10)
jante('horizon', 40, 5, 3.4, 'cuivre', 'horizon', loc=(0, 0, Z)); p = dk.Pile('cuivre0')
for k in range(24): a = 2 * math.pi * k / 24; t = V((-math.sin(a), math.cos(a), 0)) * .9; n = V((math.cos(a), math.sin(a), 0)); c = V((0, 0, Z + 1.9)); p.face((c + n * 36 - t, c + n * 38.6 - t, c + n * 38.6 + t, c + n * 36 + t))
p.build('grades', 'horizon')
g = sk.empty('tour1', (0, 0, 0), A); jante('grand', 34, 3, 6, 'gold', 'grand', g, rot=(math.pi / 2, 0, 0))
h = sk.empty('tour2', (0, 0, 0), A); jante('petit', 23, 2.6, 4.4, 'cuivre', 'petit', h, rot=(math.pi / 2, 0, 0))
for s in (-1, 1): sk.ball(f'pole{s}', (0, 0, s * 35), 3, 'gold', 'poles', A, seg=16); sk.ball(f'astre{s}', (s * 23, 0, 0), 3.6, 'eau' if s < 0 else CLAIRE, f'astre{s}', h, seg=16)
e = sk.empty('coeur', (0, 0, Z)); dk.plate('etoile', etoile(0, 0, 13, 3.4), 3, 'astral1', 'etoile', e); dk.plate('etoile2', etoile(0, 0, 9.5, 3, a0=math.pi / 4), 2.4, 'astral0', 'etoile', e); dk.plate('etoile3', etoile(0, 0, 9, 2.8), 4, 'astral2', 'etoile', e, loc=(0, -1, 0)); sk.ball('etoile4', (0, -4, 0), 3, 'astral3', 'etoile', e, seg=16)
for k in range(18):                                       # demi-tour en 18 images : l'anneau est symetrique, la boucle se referme
    sk.key(g, k + 1, rotation_euler=(0, 0, math.radians(12 + 10 * k))); sk.key(h, k + 1, rotation_euler=(0, 0, math.radians(70 - 20 * k))); q = 1 + .1 * math.sin(2 * math.pi * k / 18); sk.key(e, k + 1, scale=(q, 1, q))
sk.render(frames=range(1, 19), ms=130); sk.done('astrolabe')
