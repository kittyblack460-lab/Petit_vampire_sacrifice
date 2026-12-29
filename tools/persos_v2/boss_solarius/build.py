# Solarius, seigneur solaire : vieux roi trapu, couronne de rayons, barbe blanche, cape rouge, sceptre-soleil.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'commun_boss'))
from saints import *
CO_R = dict(CO_OR, P='hale1', O='hale1', N='hale0', S='ivoire1', B='hale3', W='ivoire2')

def couronne(t, ph):
    C = ('couronne', 27); base = lambda u: (-14 + 28 * u, 16.4 - 2.4 * math.sin(math.pi * u)); P = [base(0)]
    H = (10.5, 14, 19.5, 14, 10.5)
    for k, h in enumerate(H): a, b = base((k + .5) / 5), base((k + 1) / 5); P += [(a[0] + (k - 2) * 2, a[1] + h), (b[0] + (k - 1.5) * .4, b[1] + (5.4 if k < 4 else 0))]
    bombe(t, C, 'gold', P + [base(u) for u in (.8, .6, .4, .2)], 10, 3, False, (0, 19))
    for k, h in enumerate(H): a = base((k + .5) / 5); bille(t, C, 'gold_l', a[0] + (k - 2) * 2, a[1] + h, 11, 1.5)
    membre(t, C, 'gold', [(*base(u), 14) for u in (0, .25, .5, .75, 1)], [2.1] * 5, 4, 8); membre(t, C, 'gold_l', [(base(u)[0], base(u)[1] + 1, 16) for u in (.02, .25, .5, .75, .98)], [.7] * 5, 4, 6)
    for u, r in ((.2, 1.5), (.56, 2.5), (.88, 1.4)): x, z = base(u); bille(t, C, 'sang', x, z + (3.6 if r > 2 else 1.6), 17, (r, r * 1.25, 1))

def barbe(t, ph, vent=0):
    B = ('barbe', 24); w = vent
    bombe(t, B, 'ivoire', [(-12.6, 13), (-13, 5), (-10.6, -4), (-6 - w * .4, -10), (0 - w, -16.4 + .8 * sin(ph)), (5 - w * .5, -11), (10.6, -4), (13.4, 5), (13, 12), (10.6, 6.6), (6, 4.4), (1.4, 5.4), (-4, 4.4), (-9.6, 6.6)], 9, 4, True, (0, -2))
    for x0, x1, z1 in ((-6, -5, -8), (0, -1, -13), (6, 4, -8)): membre(t, B, 'ivoire1', [(x0, 1, 13.6), ((x0 + x1) / 2 + .6, (z1 + 1) / 2, 13.6), (x1 - w * .6, z1, 13)], [.4, .9, .3], 4, 6)
    M_ = ('moustache', 25); [membre(t, M_, 'ivoire', [(2 + s * .6, 6.2, 13), (2 + s * 5, 5.2, 14), (2 + s * 9, 1.8, 13)], [2.2, 2.2, .4], 5, 10, .5) for s in (-1, 1)]

def soleil(x, z, r, ph, G, k=1.0, n=8, dents=5):
    P = []
    for i in range(n * 2): a = TAU * (i / (2 * n) + ph / n); q = r + (dents if i % 4 == 0 else dents * .6 if i % 2 == 0 else 0); P.append((x + q * math.cos(a), z + q * math.sin(a)))
    plaque(W, G, 'flamme2', P, 0); disque(W, G, 'gold_l', x, z, r * .86, 1); disque(W, G, 'flamme1', x, z, r * .6, 2); disque(W, G, 'flamme4', x, z, r * .42 * k, 3)

def sceptre(t, r=6, ph=0, eclair=0, L=30):
    G = ('sceptre', 18); membre(t, G, 'gold', [(0, -26), (0, L - 4)], [1.8, 1.8], 1, 8)
    for z in (-24, -8, L - 9): bille(t, G, 'gold', 0, z, .5, (3, 2, 2.8))
    o = t.p(0, L + r * .8); soleil(o[0], o[1], r, ph, ('disque', 20))
    if eclair: eclat(W, ('eclat', 43), o[0], o[1], eclair, 'white', 'flamme3')
    return o

def solarius(b, pieds, sc, main, ph, ret=3, ouv=0, larg=24, r=6, eclair=0, exp='fixe', vent=0, tete=(0, 0), paume=None, ph_s=None):
    c = R(*b); (xp, zp, ap), (xl, zl, al) = pieds; T = 15
    cape(c, ('cape', 5), ret, ph, 32, larg, 'red', 'gold', bas=1, ouv=ouv)
    jambe(('jl', 8), R(b[0], b[1]).p(4, T), xl, zl + .8, al, 'pourpre_v_loin'); jambe(('jp', 10), R(b[0], b[1]).p(-4, T), xp, zp, ap, 'pourpre_v')
    A = ('armure', 14); bombe(c, A, 'soleil', [(-11, T - 1), (-13, T + 9), (-11, T + 16), (0, T + 18), (11, T + 16), (13, T + 9), (11, T - 1), (0, T - 4)], 0, 9, True, (0, T + 8))
    def J(u, v): w = -1 + 2 * u; return w * (11 + 4 * v) - ret * .5 * v, T + 1 - 10 * v + 1.4 * abs(w) * v + .8 * sin(ph + u) * v, max(0, 1 - w * w) ** .5 * 10 + math.sin(u * 20) * 1.4 * v
    nappe(c, ('jupe', 15), ['pourpre_v', 'gold'], J, 36, 10, lambda u, v: v > .78)
    plaque(c, ('tabard', 16), 'gold', [(-1.6, T), (7.4, T), (7.6 - ret * .7, 2.4), (3 - ret * .8, .4), (-1.4 - ret * .7, 2.4)], 12); plaque(c, ('tabard', 16), 'red', [(0, T), (5.8, T), (6 - ret * .7, 4), (3 - ret * .8, 2.4), (.2 - ret * .7, 4)], 13)
    membre(c, ('ceint', 17), 'gold', [(-11, T + 1, 3), (0, T - 1.4, 11), (11, T + 1, 3)], [1.9, 2.1, 1.9], 5, 8, .6); bille(c, ('ceint', 17), 'sang', 3, T - 1, 13, (2.6, 2.4, 1.4))
    n = c.p(1, T + 15.6); t = R(round(n[0] + tete[0]), round(n[1] + tete[1]))
    for s in (-1, 1):                                    # grand col rouge borde d'or
        K = [(s * 6, -4), (s * 13, -3), (s * 19.6, 15 + .6 * sin(ph)), (s * 13, 11), (s * 11, 4)]; bombe(t, ('col%d' % s, 6), 'red', K, 0, 3, False); membre(t, ('col%d' % s, 6), 'gold', [(*p, 4) for p in K[1:4]], [1, 1.2, .8], 1, 6)
    visage(t, exp, ('tete', 22), CO_R, 'P', 'hale'); barbe(R(0, -2, 0, 1, t), ph - .15, ret * .5); couronne(R(0, 2.6, 0, 1, t), ph)
    q = R(*sc); o = sceptre(q, r, ph if ph_s is None else ph_s, eclair)
    manche(c.p(11, T + 13), q.p(0, 0), ('m_d', 12), -1, (9, 9), .9, 4, None, ph, 'red', 'gold', 'gant'); bille(q, ('main_d', 21), 'gant', 0, 0, 3, (3.6, 3.2, 3))
    manche(c.p(-11, T + 13), main, ('m_g', 28), 1, (9, 9), .95, 4, paume, ph, 'red', 'gold', 'gant')
    for s, x, k in ((-1, -12, 1), (1, 12, .85)): e = c.p(x, T + 14.6); q = R(e[0], e[1], b[2], k); G = ('ep%d' % s, 30 if s < 0 else 13); bille(q, G, 'soleil', 0, 0, 0, (6.6, 5, 7), s * 16); membre(q, G, 'gold', [(-6, -2, 4), (0, -4.4, 7), (6, -2, 4)], [1.1, 1.3, 1.1], 5, 8)
    return c, t, o

def marche(i, u):
    f = lambda t, k: t[(i + k) % 8]; r = REBOND[i % 4]; r1 = REBOND[(i - 1) % 4]; b1 = math.cos(TAU * (i - 1) / 8)
    solarius((-1, 1.4 + r * .8, 2), ((f(PIED_X, 4), f(PIED_Z, 4), f(PIED_A, 4)), (f(PIED_X, 0), f(PIED_Z, 0), f(PIED_A, 0))), (23 + .8 * b1, 27.6 + r1 * .8, 3 + 2 * b1), (-19 - 1.6 * b1, 17 + r1), u, 3 + b1, ouv=1.5 * abs(b1), ph_s=u, tete=(0, round((r1 - r) * .5)))

def attaque(i, u):                               # le sceptre monte, le soleil gonfle puis explose
    P = ((-10, 0, 0), (10, 0, 0))
    if i == 0: solarius((-2, 0, -3), P, (23, 30, 4), (-22, 28), u, 0, 3, 26, 7, 9, 'fixe', paume='ouverte')
    if i == 1: solarius((-1, 1, -2), P, (23, 41, 6), (-24, 34), u, -1, 8, 29, 9.4, 14, 'feu', paume='ouverte')
    if i == 2: solarius((1, 0, 5), P, (24, 38, 12), (-23, 30), u, 3, 10, 31, 11, 19, 'feu', paume='ouverte')
    if i == 3: solarius((0, .6, 2), P, (23, 32, 6), (-21, 23), u, 3, 5, 27, 8, 10, 'fixe')
    if i in (0, 1, 2): x, z = [(-25, 36), (-28, 43), (-27, 39)][i]; flamme(W, ('paume', 40), x, z - 3, [9, 14, 11][i], [3.6, 4.8, 4][i], 90, u, 1)
    if i == 2:
        o = (24 + 34.8 * math.sin(rad(12)) + 1.8, 38 + 38.8 * math.cos(rad(12))); rayons(o[0], o[1], 19, 26, 12, .5, ('rayon', 41), 'flamme3', 1.7)
    if i >= 1:
        for k in range(4 if i == 2 else 3): flamme(W, ('sol%d' % (k % 2), 42 + k % 2), 20 + 11 * k, 1.6, [0, 11, 22, 11][i] * (1 - .13 * abs(k - 1.5)), 4.4, 90 - (k - 1.5) * 6, u, k * 3)
ECH[0] = .94
debut(144)
anim('marche', 8, marche); anim('attaque', 4, attaque, 110)
fin('boss_solarius')
