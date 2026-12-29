# Lunette de laiton sur trepied de bois, pointee vers la lune, en haut a droite.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), '_planche_v3_savoir'))
from savoir import *
sk.new(px=112, palette='decor')
H = 50; LAITON = rampe('cuivre1', 'cuivre2', 'cuivre3', 'cuivre4', 'gold_l')
for k, (x, y) in enumerate(((-24, -8), (22, -9), (2, 18))): dk.limb(f'jambe{k}', [(0, 0, H - 2), (x * .55, y * .55, H * .46), (x, y, 1.4)], [3.2, 2.8, 2.4], 'bois', f'jambe{k}', seg=6, sub=1); sk.ball(f'sabot{k}', (x, y, 2), (3, 3, 2.4), 'gold', f'jambe{k}', seg=12)
dk.limb('entretoise', [(-13.6, -4.6, 21), (0, -3, 19.6), (12.6, -5, 21)], [1.4] * 3, 'cuivre', 'entre', seg=8)
sk.lathe('tete', [(5, H - 6), (6.5, H - 3), (6.5, H), (4, H + 2), (3.4, H + 6)], 'cuivre', 'tete', rings=1); dk.facet(sk.ball('rubis', (0, -7, H - 2), (2.8, 1.4, 2.8), 'red', 'rubis', seg=8))
el = math.radians(40); d = V((math.cos(el), -.12, math.sin(el))).normalized(); C = V((2, 0, H + 11)); q = lambda t: tuple(C + d * t)
def tub(n, a, b, r0, r1, m, g): return dk.limb(n, [q(a), q(b)], [r0, r1], m, g, seg=28, sub=1)
tub('oculaire', -45, -39, 5, 4, 'fer', 'oc'); tub('t1', -40, -24, 4, 4, LAITON, 't1'); tub('t2', -25, 4, 6, 6, LAITON, 't2'); tub('t3', 2, 34, 8, 8, LAITON, 't3'); tub('t4', 32, 41, 10.4, 10.4, 'gold', 't4')
tub('b1', -27, -23.6, 7.4, 7.4, 'gold', 'b1'); tub('b2', 0, 4, 9.6, 9.6, 'gold', 'b2'); tub('lentille', 40.4, 41.6, 8, 8, [[-1, 'eau3'], [.4, 'eau4']], 'lentille')
n = V((-d.z, 0, d.x)).normalized(); w = lambda t, h: tuple(C + d * t + n * h); dk.limb('chercheur', [w(-22, 11), w(-2, 11)], [2.4, 2.8], 'gold', 'cherch', seg=12, sub=1); [dk.limb(f'c{t}', [w(t, 5), w(t, 10)], [1.4, 1.4], 'cuivre', 'cherch', seg=8, sub=1) for t in (-18, -8)]
sk.render(); sk.done('telescope')
