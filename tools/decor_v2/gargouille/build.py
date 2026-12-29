# Gargouille accroupie sur son socle, ailes de chauve-souris ouvertes, tournee vers la droite, deux petits yeux rubis.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), '_planche_v3_savoir'))
from savoir import *
sk.new(px=112, palette='decor')
sk.box('s0', (0, 0, 3), (44, 28, 6), 'pierre', 's0'); sk.box('s1', (0, 0, 15), (34, 21, 18), MUR_C, 's1'); sk.box('s2', (0, 0, 26.5), (42, 26, 5), CLAIRE, 's2'); dk.plate('niche', dk.arch(18, 14, 7, z=7.5), 1, 'statue1', 'niche', loc=(0, -11, 0)); dk.plate('lune', lune(0, 13.4, 4.2, tourne=.5), 1.6, 'statue5', 'lune', loc=(0, -12, 0))
Z = 29; G = CLAIRE
# corps voute, cuisses ramassees, bras poses devant
dk.limb('dos', [(-9, 2, Z + 8), (-10, 1, Z + 18), (-4, 0, Z + 28), (5, -2, Z + 34)], [11, 11.5, 10, 7], G, 'corps', seg=20); sk.ball('ventre', (1, -4, Z + 17), (9, 7, 11), G, 'corps')
for s, y in ((-1, 9), (1, -9)):
    g = f'jambe{s}'; sk.ball(f'cuisse{s}', (-6, y, Z + 9), (10.5, 5.6, 9), G, g); dk.limb(f'pied{s}', [(-9, y - 1, Z + 3), (0, y - 1.6, Z + 2.6), (7, y - 2, Z + 2)], [3.4, 3.4, 2.6], G, g, seg=10)
    g = f'bras{s}'; dk.limb(f'bras{s}', [(4, y * .8, Z + 29), (11, y * 1.05, Z + 20), (12, y * 1.05, Z + 10), (13.5, y * 1.05, Z + 3)], [5, 4.4, 3.4, 3.6], G, g, seg=12)
    for k in (-1, 0, 1): dk.limb(f'griffe{s}{k}', [(14, y * 1.05 + k * 2.4, Z + 3), (18.5, y * 1.05 + k * 3, Z + 1), (19, y * 1.05 + k * 3, Z - 2)], [2, 1.6, .8], 'statue5', g, seg=8)
# tete : museau court, cornes, oreilles
T = sk.empty('tete', (12, -5, Z + 39)); T.rotation_euler = (0, 0, math.radians(-28))
sk.ball('crane', (0, 0, 0), (9.6, 9, 8.8), G, 'tete', T); sk.ball('museau', (7.4, 0, -3), (6.4, 6, 4.8), G, 'tete', T); sk.box('gueule', (9, 0, -5.4), (10, 11, 1.8), 'statue0', 'tete', T)
sk.ball('machoire', (6.6, 0, -7.4), (5.6, 5.4, 2.6), G, 'tete', T)
for s in (-1, 1):
    dk.limb(f'corne{s}', [(-1, s * 5, 6), (-4, s * 8, 11), (-10, s * 9, 13), (-14, s * 8, 17)], [3, 2.6, 2, .7], 'statue_ombre', f'corne{s}', T, seg=10); dk.limb(f'oreille{s}', [(-3, s * 7.6, 1), (-7, s * 12, 4), (-11, s * 15, 6)], [3, 2.6, .6], G, f'oreille{s}', T, seg=8)
    dk.limb(f'sourcil{s}', [(8.6, s * 1.6, 3.4), (7.4, s * 5, 5), (4, s * 8, 5)], [1.7, 1.8, 1.2], G, 'tete', T, seg=8); sk.ball(f'oeil{s}', (8.2, s * 4.4, 1.4), (1.5, 1.6, 1.4), 'red', f'oeil{s}', T, seg=12); dk.facet(sk.tube(f'croc{s}', (12, s * 2.8, -6.8), .4, 1.3, 3.6, 'statue5', 'tete', T))
# ailes de chauve-souris : membrane plus sombre, doigts clairs
for s in (-1, 1):
    B = V((-8 if s < 0 else -2, 0, Z + 30)); W = [(s * 13, 24), (s * 33, 32), (s * 42, 12), (s * 35, -10), (s * 16, -13)]; y = 9; k = 1.0 if s < 0 else .92; P3 = lambda q: (B.x + q[0] * k, B.z + q[1])
    m = [P3((0, 0)), P3(W[0])]; 
    for a, b in zip(W, W[1:]): c = P3(((a[0] + b[0]) * .5 * .84, (a[1] + b[1]) * .5 * .84 - (2 if a is not W[0] else -1))); m += [c, P3(b)] if a is not W[0] else [P3(b)]
    dk.plate(f'memb{s}', m if s > 0 else m[::-1], 2, rampe('statue0', 'statue1', 'statue1', 'statue2', 'statue3'), f'memb{s}', loc=(0, y, 0)); o = P3(W[0])
    for i, q in enumerate(W[1:]): e = P3(q); dk.limb(f'doigt{s}{i}', [(o[0], y - 2, o[1]), ((o[0] + e[0]) / 2 + s * 1.5, y - 2, (o[1] + e[1]) / 2 + 1), (e[0], y - 2, e[1])], [2, 1.7, 1], G, f'doigt{s}', seg=8)
    dk.limb(f'os{s}', [(B.x, y - 3, B.z - 2), ((B.x + o[0]) / 2 + s * 3, y - 3, (B.z + o[1]) / 2 - 2), (o[0], y - 2, o[1])], [3.6, 3, 2.6], G, f'doigt{s}', seg=10); dk.limb(f'ergot{s}', [(o[0], y - 2, o[1]), (o[0] - s * 1, y - 2, o[1] + 6)], [2, .6], 'statue5', f'doigt{s}', seg=8, sub=1)
dk.limb('queue', [(-14, 0, Z + 5), (-20, -6, Z + 3), (-20, -13, Z + 1), (-18.6, -14.6, Z - 8), (-22, -15, Z - 13)], [3.4, 3, 2.4, 2, 1], G, 'queue', seg=10); mousse('m', [(18, -11, 4, 6, 4, 4)], 3); brins('b', [(-24, -11, .9)], seed=2)
sk.render(); sk.done('gargouille')
