# Chien de meute : levrier violet, collier rouge a pointes, oeil vert.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'commun_ennemis'))
from commun import *
ECH[0] = .9; V = 7 / .9                                   # 7 px par image pour un pied au sol
def foulee(i, dec):
    k = (i - dec) % 8
    if k < 3: return V - V * k, 0, [-8, 0, 20][k]
    q = (k - 2) / 6; s = q * q * (3 - 2 * q); return -V + 2 * V * s, 6.5 * math.sin(math.pi * q) ** .8, [40, 50, 30, 4, -14][k - 3]
def patte(G, h, x, z, a, m, ar, loin=False, al=0):
    p = pied(x, z, a, 5, 3); po = p.p(-1.6, 4.6)
    if ar:
        ta = p.p(-3, 6.5); ge = genou(h, ta, 7 + al, 6.6 + al, 1); membre(W, G, m, [h, ge, ta, p.p(-1, 2)], [5.6, 4, 2.4, 2.2], 5, 12)
    else: co = genou(h, po, 7 + al, 7 + al, -1); membre(W, G, m, [h, co, po, p.p(-.6, 2)], [4.6, 3.6, 2.5, 2.3], 5, 12)
    bombe(p, G, m, [(-3, .3), (-2.4, 3), (.6, 3.6), (3.4, 2.4), (4, .2)], 1, 3)
    for k in range(2): plaque(p, G, 'croc_d' if loin else 'croc', [(.2 + 2.4 * k, 1.9), (1.8 + 2.4 * k, 1.9), (2.6 + 2.4 * k, 0), (1.2 + 2.4 * k, 0)], 6)
def tete(t, g, ph, rage, couche=0):
    T = ('tete', 24); m = 'chien'
    bombe(t, ('oreille2', 20), m, [(2, 6), (3 - couche * 4, 15 - couche * 5), (7, 11 - couche * 2), (7.6, 6)], 0, 2, False)
    bombe(t, ('oreille', 26), m, [(-5.4, 4), (-8 - couche * 6, 15 - couche * 7), (-1.4 - couche, 11 - couche * 2), (1.4, 6)], 0, 2, False); plaque(t, ('oreille', 26), 'red_d', [(-4.2, 5), (-6.6 - couche * 5, 12.4 - couche * 6), (-2 - couche, 9.4 - couche * 2), (-.4, 6)], 3)
    dz = -5 * g
    bombe(t, T, m, [(-2, -4), (2, -5 + dz * .5), (9, -4 + dz), (15, -2.4 + dz * .9), (15.4, -.6 + dz * .7), (8, 0)], -1, 3)                       # machoire
    bombe(t, T, m, [(-7.4, 0), (-6, 5.6), (0, 8.2), (6, 6.4), (8, 1), (5, -4), (-3, -5)], 0, 7)
    plaque(t, T, 'gueule', [(3, -3), (10, -2.6), (17, -1.4), (14.6, -1.4 + dz * .8), (8, -2.4 + dz * .84), (4, -3 + dz * .4)], 7); plaque(t, T, 'red', [(6, -3 + dz * .3), (12, -2 + dz * .4), (13.4, -1.6 + dz * .75), (8, -2.6 + dz * .78)], 7.5)
    bombe(t, T, m, [(1, 4.4), (8, 5.4), (14, 4.6), (18.6, 2.6), (18.4, -.8), (13, -2.4), (6, -3), (1, -2.6)], 6, 4, c=(9, 1.4))                         # museau
    bombe(t, T, 'ink', [(15.6, 4.6), (18.6, 4.6), (19.8, 2.8), (18.4, 1.2), (16, 2)], 11, 2)
    for x, h in ((5.6, 2.2), (9.2, 2.2), (14.6, 4)): plaque(t, T, 'croc', [(x - 1.2, -1.6), (x + 1.2, -1.6), (x + .2, -1.8 - h * min(1, .5 + g * .5))], 12)
    plaque(t, T, 'croc', [(11.4, -2 + dz * .84), (13.6, -1.6 + dz * .8), (12.8, .8 + dz * .75)], 12)
    plaque(t, T, 'ink', [(-1.6, 8.2), (-.6, 2.6), (3, .6), (8, .8), (9, 3.4)], 12); plaque(t, T, 'vert', [(.4, 5.8), (1, 2.8), (3.6, 1.4), (7.2, 1.4), (7.4, 2.8)], 13); plaque(t, T, 'vert_l' if not rage else 'white', [(1.8, 4.4), (2.6, 2.6), (5, 1.8), (5, 3.2)], 14)
    if rage:                                             # trainee de l'oeil vert
        n = 3 * sin(ph); membre(t, ('trainee', 27), 'vert', [(2, 3.4), (-6, 5 + n * .3), (-14, 5.4 + n), (-21, 7 + n)], [1.2, 1.3, .9, .2], 5, 8, .4); membre(t, ('trainee', 27), 'vert_l', [(2, 3.4), (-6, 5 + n * .3), (-11, 5.4 + n * .7)], [.8, .8, .2], 5, 8, .8)
def collier(t, ph):
    G = ('collier', 22); membre(t, G, 'red', [(-3.6, 7.4, 0), (-.6, 2, 7), (1.6, -3, 7), (2.6, -7.4, 0)], [2.4, 2.7, 2.7, 2.3], 5, 12, .7)
    for x, z, a in ((-3, 6, 150), (-.4, 1.4, 178), (1.6, -3.6, 205)): q = R(x, z, -a, 1, t); plaque(q, G, 'argent3', [(0, 1.9), (0, -1.9), (5.6, 0)], 9); plaque(q, G, 'argent1', [(0, -.6), (0, -1.9), (5, 0)], 9.5)
    b = R(3 + sin(ph) * .8, -8, 0, 1, t); bille(b, G, 'gold', 0, -1, 6, 2.1)
def chien(p):
    q = dict(g=.6, ph=0, tete=(0, 0, 0), rage=0, couche=0, queue=150, etire=0); q.update(p); m = 'chien'; l = m + '_loin'; c = R(*q['corps']); e = q['etire']; ph = q['ph']; av, av2, ar, ar2 = q['pattes']
    patte(('ar2', 3), c.p(-13 - e, 0), *ar2, l, True, True, e * 1.6); patte(('av2', 5), c.p(10 + e, -1), *av2, l, False, True, e * 2.6)
    P = [(0, 0)]; x = z = 0
    for k in range(1, 5): a = rad(q['queue'] - 14 * k + 14 * sin(ph - k * .14)); x += math.cos(a) * 4.2; z += math.sin(a) * 4.2; P.append((x, z))
    membre(R(-17 - e, 4, 0, 1, c), ('queue', 7), m, P, [2.6, 2.4, 2, 1.6, .3], 5, 10)
    pointes(c, ('crete', 8), l, [(-12 - e, 5), (-6, 6), (0, 7), (6 + e, 8.6)], [6, 7, 8, 8], 2.6, lambda i: 128 - 4 * i + 7 * sin(ph - .1 * i))
    membre(c, ('corps', 10), m, [(-18 - e, 1), (-13 - e, 1.4), (-4, 1), (5 + e, -.4), (12 + e, 0), (15 + e, 2)], [3.6, 6.8, 5.4, 7.6, 7, 4], 5, 18)
    for k in range(3): membre(c, ('corps', 10), 'chien1', [(-1.6 + 3.2 * k, 3, 7), (-2.4 + 3.2 * k, -3.6, 6)], [.5, .7], 1, 6)            # cotes
    membre(c, ('cou', 12), m, [(8 + e, 2), (13 + e, 6), (17 + e + q['tete'][0], 9 + q['tete'][1])], [6.4, 6, 5], 5, 14)
    patte(('ar', 14), c.p(-13 - e, 1), *ar, m, True, False, e * 1.6); patte(('av', 16), c.p(7 + e, -1), *av, m, False, False, e * 2.6)
    n = R(17 + e + q['tete'][0], 10 + q['tete'][1], q['tete'][2], 1, R(c.x, c.z, c.a)); collier(R(-4.4, -3.4, 8, 1, n), ph); tete(R(2, 1, 0, 1, n), q['g'], ph, q['rage'], q['couche'])
def course(i, t):
    pit = -8 * math.cos(TAU * (i - 2) / 8); f = lambda dec, cx: (lambda r: (cx + r[0], r[1], r[2]))(foulee(i, dec))
    return dict(corps=(-5, 13.6 + 1.2 * math.cos(TAU * (i - 7.4) / 8), pit), pattes=(f(3, 4), f(4, 9), f(0, -17), f(1, -12)), tete=(0, -1.6 + .8 * math.cos(TAU * (i - 1) / 8), -pit * .8), g=.55 + .2 * sin(t), ph=t, queue=158 - pit)
def attente(i, _):
    r = [0, .7, 1, .4][i]; return dict(corps=(-5, 13 + r * .6, -2), pattes=((3, 0, 0), (9, 0, 0), (-19, 0, 0), (-13, 0, 0)), tete=(0, -1 + r * .6, 6 - r), g=.35 + .2 * r, ph=i / 4, queue=150)
def sprint(i, _):
    s = [0, 1, .3, -.6][i]; return dict(corps=(-5, 12.6 + s * .4, 1), pattes=((36 + s, 1.6 + s, -16), (43 - s, 6 - s, -30), (-39 - s, 1.6 + s * .5, 50), (-33 + s, 5 - s, 62)), tete=(1, -2.4 + s * .3, 0), g=1.25 + .1 * s, ph=i / 4, rage=1, couche=1, queue=196, etire=2.4)
debut(112)
anim('marche', 8, lambda i, t: chien(course(i, t)), 70); anim('attente', 4, lambda i, t: chien(attente(i, t)), 160); anim('attaque', 4, lambda i, t: chien(sprint(i, t)), 70)
fin('chien')
