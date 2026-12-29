# Projectiles des ennemis, case 60, centres, pointe vers la droite.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'))
from commun import *
import humain
debut(60); G = ('trait', 10); T = ('pointe', 12); Q = ('plumes', 8)
def fut(L, r, m='bois', x0=0): membre(W, G, m, [(x0 - L / 2, 0), (x0 + L / 2, 0)], [r, r], 1, 12)
def plumes(x, m, L=8, h=5.4):
    bombe(W, Q, m, [(x, .4), (x + L, .4), (x + L - 3.4, h), (x - 3, h)], 0, 2, False); bombe(W, Q, m, [(x, -.4), (x + L, -.4), (x + L - 3.4, -h), (x - 3, -h)], 0, 2, False)
def fer(x, L, h, m='argent'): bombe(W, T, m, [(x, -h * .3), (x - 2.4, -h), (x + L, 0), (x - 2.4, h), (x, h * .3)], 0, 3, False, c=(x + 2, 0))
def carreau(i, t):
    fut(24, 1.8, x0=-6); plumes(-20, 'red', 9, 6); fer(6, 17, 7.4); plaque(W, T, 'astral2', [(7, 0), (10, 1.6), (18, 0), (10, -1.6)], 8); membre(W, G, 'argent', [(0, 0, 1), (5, 0, 1)], [2.9, 2.9], 1)
    if i: eclat(W, ('eclat', 14), 21, 0, 7)
def jet(i, t):                                           # goutte de tete, corps torsade, eclaboussures qui filent vers l'arriere
    o = lambda x, k=0: 2.1 * sin(t + x / 26 + k) * min(1, (14 - x) / 20)
    membre(W, G, 'astral', [(-24, o(-24)), (-16, o(-16)), (-7, o(-7)), (3, o(3)), (11, 0), (17.5, 0)], [.4, 2.6, 4.2, 5.6, 6.6, 1.2], 6, 16)
    membre(W, G, 'astral3', [(-18, o(-18) + 1, 6), (-8, o(-8) + 1.6, 8), (4, o(4) + 2.4, 9), (11, 2, 9)], [.5, 1, 1.4, .8], 6, 8)
    for k in range(4): u = (t + k / 4) % 1; x = 6 - 30 * u; z = (1 if k % 2 else -1) * (5 + 6 * math.sin(math.pi * u * .9)); s = 2.9 * (1 - u) + .9; plaque(W, ('goutte%d' % k, 13), 'astral2' if k % 2 else 'astral3', [(x + 1.3 * s, z), (x, z + s * .8), (x - 1.8 * s, z), (x, z - s * .8)])
def fleche(i, t): fut(36, 1.6, x0=-2); plumes(-22, 'light', 8, 4.8); fer(15, 9, 4.6); membre(W, G, 'red', [(9, 0, 1), (12, 0, 1)], [2.3, 2.3], 1)
def lance(i, t):
    fut(40, 2.2, x0=-5); bombe(W, T, 'croc_d', [(14, -2.6), (17, -3.4), (27, 0), (17, 3.4), (14, 2.6)], 0, 3, False, c=(18, 0)); membre(W, G, 'argent', [(11.6, 0, 1), (15, 0, 1)], [3.2, 3], 1)
    for x in (-22, -19): membre(W, G, 'gant', [(x, 0, 1), (x + 1.8, 0, 1)], [2.8, 2.8], 1)
    membre(W, ('ruban', 9), 'red', [(12, -2), (7, -6), (1, -5.4), (-4, -8)], [1.6, 2.2, 2, .4], 5, 10, .5)
anim('carreau_argent', 2, carreau, 80); anim('jet_eau_benite', 4, jet, 70); anim('fleche_bois', 1, fleche); anim('lance_bois', 1, lance)
for c, fr, ms in CLIPS: sk.render(c, frames=fr, ms=ms, priority=dict(ORDRE), min_island=2, target=(0, 0, 0))
sk.done('projectiles')
