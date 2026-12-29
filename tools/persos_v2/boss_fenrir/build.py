# Fenrir, loup-garou roi de braise : poids lourd aux epaules enormes, criniere de feu, couronne d'or, fissures de lave.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'commun_boss'))
from loups import *
M, ML = 'fenrir', 'fenrir_loin'; ECH[0] = .84

def couronne(t):
    C = ('couronne', 32); base = lambda u: (-6.5 + 16 * u, 16 - 2 * math.sin(math.pi * u) - 1.4 * u)
    P = [base(0)]
    for k in range(5): a, b = base((k + .5) / 5), base((k + 1) / 5); h = (12, 0, 16, 0, 12)[k]; P += [(a[0] + (k - 2) * .8, a[1] + h), (b[0], b[1] + 6.4 if k < 4 else b[1])] if h else [(a[0], a[1] + 4.6)]
    bombe(t, C, 'gold', P + [base(u) for u in (.8, .6, .4, .2)], 12, 2.4, False, (1.5, 18))
    membre(t, C, 'gold_l', [(*base(u), 15) for u in (0, .25, .5, .75, 1)], [1.5] * 5, 4, 8)
    x, z = base(.5); bille(t, C, 'sang', x, z + 4.4, 15, (2.2, 3, 1.4))
    for u in (.1, .5, .9): x, z = base(u); bille(t, C, 'gold_l', x + (u - .5) * 3.4, z + (16.4 if u == .5 else 12.4), 13, 1.6)

def lave(t, G, pts, r=1.5, d=12):
    n = len(pts); membre(t, G, 'flamme0', [(*p, d) for p in pts], [r * (.6 if i in (0, n - 1) else 1.5) for i in range(n)], 1, 6, .3); membre(t, G, 'flamme2', [(*p, d + 1) for p in pts], [.3 if i in (0, n - 1) else r * .8 for i in range(n)], 1, 6, .3)

def fenrir(corps, pattes, ph, g=1, tete_=(0, 0, 0), ouv=0, vent=0, rage=0, feu=0, k=1.0):
    c = R(*corps); av, av2, ar, ar2 = pattes; H = lambda x, z, L, w, a, n, G: flamme(c, G, x, z, L * k, w, a + vent, ph, n)
    patte_ar(('ar2', 3), c.p(-14, -2), *ar2, ML, 1, True); patte_av(('av2', 5), c.p(17, 4), *av2, ML, 1.5, True, ouv)
    bout = R(*queue(R(-21, 6, 0, 1, c), ('queue', 7), M, ph, 128))
    for n in range(2): flamme(bout, ('feuq', 6), 2 - 3 * n, -3, 15 - 3 * n, 5, 98 + 26 * n, ph, 9 + n)
    for n, (x, z, L, w, a) in enumerate(((-20, 12, 16, 5.4, 132), (-14, 16, 22, 6.4, 122), (-7, 20, 27, 7, 114), (1, 23, 30, 7.4, 106), (9, 24, 29, 7, 96), (17, 24, 24, 6.4, 84), (25, 20, 19, 5.6, 64), (30, 13, 13, 5, 44))): H(x, z, L, w, a, n, ('feu%d' % (n % 2), 9 + n % 2))
    bombe(c, ('corps', 11), M, [(-27, 2), (-23, -8), (-10, -8), (6, -12), (19, -9), (24, 4), (19, 20), (6, 29), (-8, 24), (-21, 13)], 0, 7, c=(1, 5))
    bille(c, ('corps', 11), M, -15, 2, 0, (12, 11, 12)); bille(c, ('corps', 11), M, 7, 8, 0, (16, 17, 15)); lave(c, ('corps', 11), [(-20, 6), (-15, 3), (-16, -2), (-11, -5)], 1.5, 14)
    patte_ar(('ar', 14), c.p(-17, 0), *ar, M, 1)
    ep = c.p(1, 9); patte_av(('av', 22), ep, *av, M, 1.62, False, ouv); bille(R(*ep), ('av', 22), M, -1, 2, 0, (13, 12.6, 12))                       # epaule enorme
    lave(R(*ep), ('av', 22), [(-9, 7), (-4, 3), (-6, -2), (-1, -6), (-2, -10)], 1.6, 15); lave(R(*ep), ('av', 22), [(3, 9), (4, 4), (8, 1)], 1.4, 15)
    for n, (x, z, L, w, a) in enumerate(((4, 24, 21, 6.4, 124), (0, 16, 19, 6, 146), (1, 8, 17, 5.4, 172), (6, 1, 13, 5, 200))): flamme(c, ('col%d' % (n % 2), 24 + n % 2), x + 6, z, L, w, a + vent * .6, ph, n + 11)
    T = R(22 + tete_[0], 15 + tete_[1], tete_[2], .98, R(c.x, c.z, corps[2])); tete(T, M, True, g, ph, rage); couronne(R(-1, 1, -6, 1, T))
    for x, y in (av[:2], av2[:2]) if feu else (): [flamme(R(x, y), ('poing%d' % (x > 14), 23 if x == av[0] else 6), -5 + 5 * j, 6, feu, 3.6, 110 - 18 * j + (0 if not ouv else -10), ph, j) for j in range(3)]

def pas(i, dec, cx, v=4.6):                      # 5 images au sol (recul constant), 3 en l'air
    k = (i - dec) % 8
    if k < 5: return cx + v * (2 - k), 0, [-6, 0, 0, 6, 16][k]
    s = (k - 4) / 4; return cx - 2 * v + 5 * v * s * (3 - 2 * s) * s / 1.05, 7 * math.sin(math.pi * s), [26, 14, -8][k - 5]
def marche(i, u):
    h = -1.3 * math.cos(2 * TAU * u); fenrir((-4, 27 + h, 2.5 * sin(u)), (pas(i, 6, 0), pas(i, 2, 27), pas(i, 0, -20), pas(i, 4, -12)), u, 1 + .16 * sin(2 * u), (0, -h * .5 + .8 * sin(u - .2), 2 - 2.5 * sin(u)), vent=10 + 4 * sin(u - .2))

def arc(cx, cz, r, a0, a1, w, G=('arc', 43)):
    n = 14; P = [(cx + r * math.cos(rad(a0 + (a1 - a0) * j / n)), cz + r * .9 * math.sin(rad(a0 + (a1 - a0) * j / n))) for j in range(n + 1)]
    for m, e, d in (('flamme1', 1, 0), ('flamme2', .72, 4), ('flamme4', .36, 8)): membre(W, G, m, [(x, z, d) for x, z in P], [max(.2, w * e * math.sin(math.pi * min(1, (j / n) ** .6 * .97))) for j in range(n + 1)], 2, 8, .3)

def attaque(i, u):                               # il se dresse, abat ses deux poings, le sol s'embrase
    if i == 0: fenrir((-9, 32, -32), ((-24, 58, -112), (36, 58, -52), (-24, 0, 6), (-12, 0, 0)), u, 1.5, (-2, -5, 26), 10, 14, 1, 13, 1.1)
    if i == 1: fenrir((-3, 28, 4), ((23, 13, 30), (38, 20, 18), (-24, 0, 14), (-14, 0, 8)), u, 1.55, (-2, 2, -2), 8, 26, 1, 0, 1.1); arc(8, 24, 44, 88, -34, 7)
    if i == 2: fenrir((-3, 23, 9), ((10, 0, 0), (34, 0, 0), (-24, 0, 4), (-13, 0, 0)), u, 1.4, (0, -1, -4), 0, 20, 1, 0, 1.1)
    if i == 3: fenrir((-4, 25, 5), ((6, 0, 0), (30, 0, 0), (-22, 0, 0), (-13, 0, 0)), u, 1.15, (0, 0, -1), 0, 12, 0, 0)
    if i >= 2:
        for k in range(6): x = 2 + 11 * k; flamme(W, ('sol%d' % (k % 2), 44 if k % 2 else 4), x, 2, [18, 10][i - 2] * (.65 + .5 * math.sin(math.pi * (k + .6) / 6.4)), 4.2, 90 - (k - 2.5) * 7, u, k)
debut(144)
anim('marche', 8, marche); anim('attaque', 4, attaque, 110)
fin('boss_fenrir')
