"""Copie de commun_ennemis/loups.py (tete, pattes, queue) pour Fenrir. Loup-garou et alpha : meme squelette, l'alpha a une autre silhouette (criniere, epaules, oreille dechiree, cicatrices)."""
from commun import *
V = 8                                                    # px par image pour un pied au sol
def foulee(i, dec):
    """Patte au galop : 3 images au sol (recul constant), 5 en l'air. Renvoie x, z, angle du pied."""
    k = (i - dec) % 8
    if k < 3: return V - V * k, 0, [-6, 0, 16][k]
    q = (k - 2) / 6; s = q * q * (3 - 2 * q); return -V + 2 * V * s, 10 * math.sin(math.pi * q) ** .8, [30, 44, 26, 4, -10][k - 3]

def griffes(t, G, L=0, loin=False):
    """L = 0 : griffes au sol, trois dents nettes. L > 0 : main ouverte, longues griffes en eventail."""
    m = 'croc_d' if loin else 'croc'
    for k in range(3):
        if not L: x = -2.6 + 4 * k; z = 4 - .4 * k; plaque(t, G, m, [(x, z), (x + 2, z), (x + 3, 0), (x + 1.4, 0)], 8)
        else:
            a = rad(32 - 34 * k); x, z = 5.4 - .8 * abs(k - 1), 7 - 3.4 * k; c, q = math.cos(a), math.sin(a)
            plaque(t, G, m, [(x - q * 2, z + c * 2), (x + c * L * .6 - q * 1.6, z + q * L * .6 + c * 1.6), (x + c * L, z + q * L - 1.4), (x + c * L * .5 + q * 1.4, z + q * L * .5 - c * 1.4), (x + q * 2, z - c * 2)], 8)

def patte_av(G, ep, x, z, a, m, alpha, loin=False, ouv=0):
    """Patte avant : epaule, coude, poignet, main griffue."""
    kk = 1.2; p = pied(x, z, a, 8.5, 6) if not ouv else R(x, z, a); p = R(p.x, p.z, p.a, kk); po = p.p(-2, 5.5); al = 5 if ouv else 0; co = genou(ep, po, 12 + al, 12.5 + al, -1); e = alpha if alpha else 1
    membre(W, G, m, [ep, ((ep[0] + co[0]) / 2 - .5, (ep[1] + co[1]) / 2), co, ((co[0] + po[0]) / 2, (co[1] + po[1]) / 2), po], [9.6 * e, 8.6 * e, 6.6 * e, 6.4 * e, 5.2 * e], 4, 14)
    if not loin: pointes(W, G, m, [(co[0] - 3, co[1] + 1), (co[0] - 3, co[1] - 3)], 6, 2.8, lambda i: 200 + i * 18)
    bombe(p, G, m, [(-7, 1), (-6.4, 6.4), (0, 9), (5.6, 7), (7, 3), (5.4, .1), (-3, 0)], 1, 5); griffes(p, G, ouv, loin)

def patte_ar(G, ha, x, z, a, m, alpha, loin=False):
    p = pied(x, z, a, 8.5, 6); ta = p.p(-5, 9.5); ge = genou(ha, ta, 13, 12, 1)
    membre(W, G, m, [ha, ((ha[0] + ge[0]) / 2, (ha[1] + ge[1]) / 2 + .5), ge, ((ge[0] + ta[0]) / 2, (ge[1] + ta[1]) / 2), ta], [10, 9, 6.6, 4.8, 3.8], 4, 14)
    membre(W, G, m, [ta, p.p(-3, 5), p.p(0, 3)], [3.8, 3.6, 3.6], 3); bombe(p, G, m, [(-6, .6), (-5, 6), (1, 7.8), (5.4, 6.4), (6.8, 3), (5, .1), (-3, 0)], 1, 5); griffes(p, G, 0, loin)

def tete(t, m, alpha, g=1.0, ph=0, rage=0):
    """Tete de trois quarts, origine a la nuque. g : ouverture de la gueule."""
    T = ('tete', 28); O = ('oreille', 30); D = ('oreille2', 24); J = ('joue', 26)
    # oreilles
    bombe(t, D, m, [(3, 13), (9, 30), (13.6, 22), (15, 11)], 0, 3, False); plaque(t, D, 'red_d', [(7, 13), (9.6, 26), (12.2, 20), (13, 12)], 4)
    if alpha: bombe(t, O, m, [(-14, 9), (-15, 27), (-10.4, 23.4), (-10, 27.4), (-1, 14)], 0, 4, False); plaque(t, O, 'red', [(-11.6, 11), (-12.6, 23), (-9.6, 20.4), (-3.6, 13)], 5)
    else: bombe(t, O, m, [(-14, 9), (-15, 28), (-7, 23), (-1, 14)], 0, 4, False); plaque(t, O, 'red', [(-11.6, 11), (-12.8, 24), (-7.6, 20.6), (-3.6, 13)], 5)
    # joues en pointes, derriere le crane
    pointes(t, J, m + '_loin', [(-10, 8), (-12, 2), (-12, -4), (-9, -9), (-4, -12)], [9, 10, 10, 9, 8], 5, lambda i: 160 + i * 19, 0)
    # machoire du bas
    dz = -9 * g; bombe(t, T, m, [(-8, -2), (-7, -9), (-1, -11 + dz * .75), (8, -10.5 + dz), (16, -7 + dz * .9), (19, -3 + dz * .5), (12, 0)], -2, 6)
    bombe(t, T, m, [(-14, 3), (-13, 11), (-6, 16.6), (3, 16.4), (11, 13.6), (15.4, 7), (14, -2), (6, -6), (-6, -6), (-12, -3)], 0, 12, c=(-1, 5))
    # gueule
    ga = [(-4.6, -5), (2, -8), (11, -8), (19.6, -5.4), (17.4, -6.4 + dz * .72), (8.4, -8.6 + dz * .84), (0, -8.6 + dz * .56)]
    plaque(t, T, 'gueule', ga, 9, True); bombe(t, T, 'red', [(2, -8.4 + dz * .5), (7, -6.6 + dz * .36), (13, -6.6 + dz * .45), (13.4, -7.4 + dz * .68), (7.4, -8.8 + dz * .76)], 9.4, 1.5)
    # museau
    bombe(t, T, m, [(-5, 1), (2, 7), (10, 8.6), (18, 7), (23.6, 3), (23, -3.4), (17, -6.4), (9, -8.6), (1, -8.4), (-5.4, -4.6)], 10, 7, c=(10, 1))
    membre(t, T, m + '0', [(-5.6, -4.4, 12), (1, -8, 15), (10, -8.4, 17), (17.6, -6, 15), (22.6, -3.4, 13)], [.8] * 5, 4, 6)          # levre
    bombe(t, T, 'ink', [(16.6, 7.4), (21, 9), (25, 6.6), (24.6, 2.6), (20.4, 1.6), (17.4, 3.4)], 18, 3); plaque(t, T, 'moon', [(19, 7.8), (22.6, 7.6), (22, 6.2), (19.4, 6.2)], 22)
    for x0, x1, z in ((3, 9, 2.6), (4, 8.6, -.6)): membre(t, T, m + '1', [(x0, z, 17), ((x0 + x1) / 2, z + 1.4, 17.6), (x1, z + .6, 17.6)], [.4, .9, .4], 3, 6)   # plis du museau
    lo = 1.35 if alpha else 1                             # crocs
    for x, z, w, h in ((-.6, -7.6, 2.5, 7.4), (4.2, -8.8, 1.6, 2.2), (8.2, -9, 1.6, 2.2), (12.2, -8.4, 1.6, 2.2), (16.8, -6.8, 2.5, 7.4)):
        h *= min(1, .55 + .45 * g); plaque(t, T, 'croc', [(x - w, z + .8), (x + w, z + .8), (x + .3, z - h)], 19)
    for x, z, w, h in ((3.4, -8.2 + dz * .68, 2, 4.4 * lo), (12.8, -7.4 + dz * .78, 2, 4.6 * lo)):
        plaque(t, T, 'croc', [(x - w, z - .8), (x + w, z - .8), (x + .2, z + h * min(1, .4 + .6 * g))], 19)
    # yeux et sourcils
    plaque(t, T, 'ink', [(-10.6, 14.4), (-10, 6), (-3, 2.6), (2.6, 3.6), (3.6, 8.4)], 15); plaque(t, T, 'ambre', [(-8.4, 11), (-7.6, 6.4), (-2.6, 3.8), (1.4, 4.8), (1.6, 7)], 16); plaque(t, T, 'ambre_l' if not rage else 'white', [(-7.4, 9.8), (-6.8, 6.8), (-3.6, 5.2), (-3.2, 8)], 17)
    plaque(t, T, 'ink', [(-3, 8.4), (-.8, 7.4), (-.8, 4.6), (-3, 4.6)], 17.5)
    plaque(t, T, 'ink', [(7.4, 7.6), (7.2, 11), (15, 16), (16, 10), (13.4, 7)], 18); plaque(t, T, 'ambre', [(8.8, 8.4), (8.8, 10.2), (14.4, 13), (14.8, 9.8), (13, 7.8)], 19); plaque(t, T, 'ink', [(10.4, 11), (12.2, 11.8), (12.2, 8.2), (10.4, 8.2)], 20)

    pointes(t, T, m, [(-4, 15), (0, 16), (4, 15)], [7, 9, 7], 3.2, lambda i: 112 - i * 14 + 5 * sin(ph), 6)        # toupet
    if alpha: membre(t, T, 'ambre', [(-6.4, 2.4, 20), (-3.4, -1, 21), (-1, -4.8, 21)], [1, 1.2, .5], 3, 6); membre(t, T, 'ambre', [(12, 4.6, 21), (15.6, -.6, 21)], [.8, .8], 1, 6)

def queue(t, G, m, ph, a0=165, L=25):
    P = [(0, 0)]; x = z = 0
    for k in range(1, 5): a = rad(a0 - 16 * k + 11 * sin(ph - k * .13)); x += math.cos(a) * L / 4; z += math.sin(a) * L / 4; P.append((x, z))
    membre(t, G, m, P, [3.6, 5.6, 6.6, 5, .6], 5, 14); pointes(t, G, m, [P[2], P[3]], 8, 3.4, lambda i: a0 - 60 + 100 * i); return t.p(*P[-1])

def loup(p, alpha=False):
    """corps = (x, z, angle), pattes = 4 x (x, z, a) : avant proche, avant loin, arriere proche, arriere loin."""
    m = 'alpha' if alpha else 'loup'; l = m + '_loin'; q = dict(g=1, ph=0, tete=(0, 0, 0), ouv=0, vent=0, queue=165, rage=0, souffle=0); q.update(p)
    c = R(*q['corps']); av, av2, ar, ar2 = q['pattes']; s = q['souffle']; ph = q['ph']
    patte_ar(('ar2', 3), c.p(-14, -1), *ar2, l, alpha, True); patte_av(('av2', 5), c.p(14, 3), *av2, l, alpha, True, q['ouv'])
    queue(R(-24, 5, 0, 1, c), ('queue', 7), m, ph, q['queue'])
    k = 1.18 if alpha else 1
    bombe(c, ('corps', 10), m, [(-27, 3), (-24, -8), (-10, -9 - s), (6, -12 - s), (18, -8), (21, 4), (15, 18 * k), (4, 24 * k + s), (-8, 20 + s), (-21, 12)], 0, 6, c=(-2, 3))
    bille(c, ('corps', 10), m, -15, 2, 0, (12, 10.5, 12)); bille(c, ('corps', 10), m, 3, 5 + s, 0, (15, 15 * k, 14))
    pointes(c, ('corps', 10), m, [(-22, 9), (-16, 12)], 8, 3.6, lambda i: 150 - i * 8 + 5 * sin(ph))
    pointes(c, ('corps', 10), m, [(-6, -10), (0, -12), (6, -12)], 6, 3.2, 215)
    patte_ar(('ar', 14), c.p(-17, 1), *ar, m, alpha)
    # criniere : trois rangs qui se recouvrent, le dernier en retard
    ex = 1.32 if alpha else 1; on = lambda r: 6 * sin(ph - .12 * r)
    pointes(c, ('crin3', 9), l, [(-17, 12), (-8, 17), (1, 21)], [12 * ex, 15 * ex, 16 * ex], 5, lambda i: 146 - 12 * i + on(3) + q['vent'])
    pointes(c, ('crin2', 18), m, [(-1, 20), (-3, 11), (-1, 2)], [14 * ex, 15, 12], 6.4, lambda i: 140 + 30 * i + on(2) + q['vent'])
    if alpha: pointes(c, ('crin4', 8), m, [(-13, 14), (-4, 19), (5, 22)], [25, 32, 31], 5.8, lambda i: 138 - 11 * i + on(4) + q['vent'])
    patte_av(('av', 21), c.p(9, 4), *av, m, alpha, False, q['ouv'])
    pointes(c, ('crin1', 23), l, [(8, 20), (6, 13), (6, 5), (9, -2), (15, -7)], [14 * ex, 14, 13, 12, 10], 6.4, lambda i: 122 + 28 * i + on(1) + q['vent'])
    tete(R(18 + q['tete'][0] + 1.5 * alpha, 14 + q['tete'][1] - 3 * alpha, q['tete'][2], 1, R(c.x, c.z, q['corps'][2])), m, alpha, q['g'], ph, q['rage'])

def course(i, _):
    t = i / 8; pit = -9 * math.cos(TAU * (i - 2) / 8); hz = 1.8 * math.cos(TAU * (i - 7.4) / 8); et = 3 * math.cos(TAU * (i - 7) / 8)
    f = lambda dec, cx: (lambda r: (cx + r[0], r[1], r[2]))(foulee(i, dec))
    return dict(corps=(-4, 27 + hz, pit), pattes=(f(3, 11), f(4, 18), f(0, -21), f(1, -15)), tete=(0, .6 * math.cos(TAU * (i - 1) / 8), -pit * .7 + 2), g=1.15 + .2 * sin(t), ph=t, vent=4 * math.cos(TAU * (i - 1) / 8), queue=166 - pit)
def attente(i, _):
    r = [0, .7, 1, .4][i]; return dict(corps=(-4, 25 + r * .8, 1), pattes=((8, 0, 0), (17, 0, 0), (-20, 0, 0), (-13, 0, 0)), tete=(0, -2 + r * .6, 3 - r), g=.8 + .15 * r, ph=i / 4, queue=176, souffle=r * .7)
def bond(i, _):
    s = [0, 1, .3, -.6][i]; return dict(corps=(-4, 32 + s * .5, -27), pattes=((30 + s, 24 - s, -8 + 4 * s), (36 - s, 40 + s, -34 - 4 * s), (-22, 0, 12), (-13, 0, 4)), tete=(-3, -1 + s * .5, 20 + s), g=1.45 + .08 * s, ph=i / 4, ouv=8.5 + s, vent=10, queue=196, rage=i % 2)
