# Exorciste : grande capuche blanche, visage d'ombre, yeux bleus, etole d'or, livre et fiole d'eau benite.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'commun_ennemis'))
from humain import *

def capuche(t, ph, bout, colere):
    C = ('capuche', 34)
    bombe(t, C, 'robe', [(-13, 0), (-16.4, 9), (-16, 20), (-11, 29), (-2, 33.4), (8, 31.4), (15, 24), (17, 13), (14, 2), (6, -3), (-6, -3)], 0, 12, c=(-1, 15))
    dx, dz = bout                                            # pointe qui traine derriere
    membre(t, C, 'robe', [(-5, 25, -2), (-11, 30.5, -2), (-17 + dx * .5, 33.6 + dz * .5, -2), (-23 + dx, 34 + dz, -2)], [9, 6.4, 3.8, .6], 5, 14)
    for pts in ([(-13.6, 21), (-9.6, 13), (-10, 4)], [(-9, 27.6), (-6.4, 22), (-6.6, 17)]): membre(t, C, 'robe1', [(x, z, 12.6) for x, z in pts], [.4, .9, .4], 5, 6)     # plis
    el = lambda rx, rz, n=28: [(5.4 + rx * math.cos(TAU * k / n), 13.6 + rz * math.sin(TAU * k / n) * (1.08 if k < n / 2 else 1) - (.8 if k > n / 2 else 0)) for k in range(n)]
    plaque(t, C, 'robe1', el(12.6, 13.6), 14); plaque(t, C, 'robe_i0', el(11.2, 12.2), 15); plaque(t, C, 'vide', [(x + .7, z - .6) for x, z in el(10, 11)], 16)
    membre(t, C, 'robe3', [(5.4 + 12.2 * math.cos(a), 13.6 + 14 * math.sin(a), 16) for a in [math.pi * k / 10 for k in range(-1, 9)]], [.9] * 10, 2, 6)              # bord eclaire par la lune
    e = colere
    plaque(t, C, 'astral1', [(-4.4, 19.6 + e), (5.4, 14.6), (4.6, 10.4), (-1.6, 11), (-4.4, 14.4)], 17); plaque(t, C, 'astral2', [(-3, 17.4 + e), (4.4, 14), (3.8, 11.6), (-1, 12.2)], 18); plaque(t, C, 'astral3' if not e else 'white', [(-1.4, 15.4 + e * .7), (3.2, 13.6), (3, 12.4), (0, 12.8)], 19)
    plaque(t, C, 'astral1', [(8.6, 14.6), (15.4, 18.6 + e), (15.2, 13), (13, 10.8), (9, 10.4)], 17); plaque(t, C, 'astral2', [(9.4, 13.8), (14.2, 16.4 + e), (13.8, 12.4), (9.8, 11.6)], 18); plaque(t, C, 'astral3' if not e else 'white', [(10.2, 13.4), (12.8, 14.6 + e * .7), (12.6, 12.8), (10.4, 12.4)], 19)

def croix(t, G, m, x, z, h, d, w=1.1):
    plaque(t, G, m, [(x - w, z - h), (x + w, z - h), (x + w, z + h * .7), (x - w, z + h * .7)], d); plaque(t, G, m, [(x - h * .62, z - w + h * .15), (x + h * .62, z - w + h * .15), (x + h * .62, z + w + h * .15), (x - h * .62, z + w + h * .15)], d)

def robe(t, ret, ph, pas=0):
    G = ('robe', 14)
    def F(u, v):
        w = -1 + 2 * u; f = v ** 1.3; x = w * (9.6 + 7.4 * f) - ret * f + pas * f * max(0, w) + .8 * sin(ph - v * .4 + u * .4) * v; pli = math.sin(u * 23 + .8) * 1.9 * v
        return x, 29 - 25.5 * v + abs(w) ** 2 * 1.6 * v + pli * .35 + .9 * sin(ph + u * .7) * v, max(0, 1 - w * w) ** .5 * (8 + 5 * v) + pli
    nappe(t, G, ['robe', 'gold', 'red_m'], F, 46, 26, lambda u, v: 2 if v > .925 else 1 if v > .85 else 0)
    E = ('etole', 16)                                        # etole doree et sa croix
    bas = F(.62, .84); hau = F(.6, .12)
    bombe(t, E, 'gold', [(hau[0] - 3, hau[1]), (hau[0] + 3.6, hau[1]), (bas[0] + 5, bas[1]), (bas[0] - 4.6, bas[1] - .4)], 14, 3, False); q = R((hau[0] + bas[0]) / 2, (hau[1] + bas[1]) / 2 - 2, 0, 1, t)
    croix(q, E, 'bronze', .2, 0, 5.8, 20, 1.45); plaque(q, E, 'astral3', [(-.8, .8), (.4, 2), (1.6, .8), (.4, -.4)], 21)

def livre(t, ouvert=0, ph=0):
    G = ('livre', 37 if ouvert else 32)
    if not ouvert:
        bombe(t, G, 'bois', [(-6.4, -7), (6.4, -7), (6.4, 7), (-6.4, 7)], 0, 2, False); plaque(t, G, 'bois2', [(-5.6, -6.2), (5.4, -6.2), (5.4, 6.2), (-5.6, 6.2)], 3)
        plaque(t, G, 'croc', [(-5.6, -7.6), (6.4, -7.6), (6.4, -5.6), (-5.6, -5.6)], 4); croix(t, G, 'gold', .2, 0, 4.4, 5, 1.05)
        for x in (-5, 5): plaque(t, G, 'gold_l', [(x - 1.2, 4.4), (x + 1.2, 4.4), (x + 1.2, 6.6), (x - 1.2, 6.6)], 5)
        membre(t, G, 'red', [(-3, -7, 3), (-3.8, -9 - sin(ph), 3), (-5 - 1.4 * sin(ph), -11, 3)], [1.2, 1.2, 1.1], 4, 8)
    else:
        plaque(t, G, 'bois2', [(-12, 5), (0, -1.4), (12, 5), (12, -2), (0, -8.4), (-12, -2)], 0)
        for s in (-1, 1): plaque(t, G, 'croc' if s > 0 else 'shade', [(0, 1), (s * 6, 4.6), (s * 11, 6), (s * 11, 0), (s * 6, -1.8), (0, -6)], 2); [membre(t, G, 'robe1', [(s * 2.6, -.6 - k * 2.4, 3), (s * 8.6, 2.6 - k * 2.4, 3)], [.55, .55], 1, 6) for k in range(2)]
        h = 6 + 3 * sin(ph); membre(t, G, 'croc', [(0, 0, 3), (-1.6, h * .7, 3), (-6 * math.cos(TAU * ph) - .5, h + 2, 3)], [.8, .9, .8], 4, 8)              # page qui tourne

def fiole(t, k=1, lueur=0):
    G = ('fiole', 36); q = R(0, 0, 0, k, t)
    bille(q, G, 'astral', 0, 6, 0, (6, 5.8, 5)); membre(q, G, 'astral', [(0, 10, 0), (0, 14, 0)], [2.4, 2], 1); membre(q, G, 'gold', [(0, 13.6, 1), (0, 16.6, 1)], [2.8, 2.4], 1)
    plaque(q, G, 'white', [(-3.6, 6), (-2.4, 9), (-.8, 9.6), (-1.8, 5.8)], 6); croix(q, G, 'gold_l', 1.4, 5.6, 3.2, 7, .8)
    if lueur: eclat(q, ('eclat', 9), 0, 7, lueur * 1.3)

def manche(ep, main, G, sens, l=8.5):
    co = genou(ep, main, l, l, sens); a = math.degrees(math.atan2(-(main[1] - co[1]), main[0] - co[0])); q = R(main[0], main[1], a)
    membre(W, G, 'robe', [ep, co, q.p(-3, 0)], [4.8, 5, 6], 5, 14); membre(q, G, 'gold', [(-3.4, 0, .6), (-1.8, 0, .6)], [6.4, 6.5], 1, 14); plaque(q, G, 'robe_i0', [(-1.7, -4.4), (-1, 0), (-1.7, 4.4)], 5); bille(q, G, 'skin', 1, 0, 2, (3.2, 3, 3))

def pretre(p):
    q = dict(tete=(0, 0, 0), bout=(0, 0), ret=0, ph=0, pas=0, colere=0, lueur=0, ouvert=0); q.update(p); b = R(*q['b']); (xp, zp, ap), (xl, zl, al) = q['pieds']; ph = q['ph']
    jambe(('jambe_loin', 4), (b.x + 4, 14), xl, zl + 1, al, 'feutre_loin'); jambe(('jambe', 6), (b.x - 3, 14), xp, zp, ap, 'feutre')
    robe(b, q['ret'], ph, q['pas']); t = R(q['tete'][0], 31 + q['tete'][1], q['tete'][2], 1, b); capuche(t, ph, q['bout'], q['colere'])
    F_ = R(*q['fiole']); manche(b.p(9, 25), F_.p(0, 1), ('manche_loin', 12), -1, q.get('long', 8.5)); fiole(F_, 1, q['lueur'])
    L = R(*q['livre']); pelerine(R(0, 14.5, 0, 1.12, b), ('camail', 33), 'robe', ph, 'gold', 11)
    if q['ouvert']: manche(b.p(-8, 24), L.p(-5, -5), ('manche', 35), 1)
    else: manche(b.p(-9, 24), L.p(1, 6), ('manche', 30), 1)
    livre(L, q['ouvert'], ph)

def marche_p(i, _):
    f = lambda t, k: t[(i + k) % 8]; r = REBOND[i % 4]; r1 = REBOND[(i - 1) % 4]; b1 = math.cos(TAU * (i - 1) / 8); b0 = math.cos(TAU * i / 8)
    return dict(b=(0, r * .8, 4), pieds=((f(PIED_X, 4), f(PIED_Z, 4) * .7, f(PIED_A, 4)), (f(PIED_X, 0), f(PIED_Z, 0) * .7, f(PIED_A, 0))), tete=(0, (r1 - r) * .5, -1 + (r1 - r) * .8), bout=(-1.6 * b1 * b1, -3 * r1 + 1), ret=3 + 1.2 * b1, pas=3.4 * abs(b1), ph=i / 8,
                fiole=(21 + b0, 19 + r1, 6 + 6 * b1), livre=(-15 - 2.6 * b0, 14 + r1, -4 + 9 * b1))
def attente_p(i, _):
    r = [0, .7, 1, .4][i]; return dict(b=(0, r * .4, 1), pieds=((-5, 0, 0), (6, 0, 0)), tete=(0, r * .6, 1 - r), bout=(0, -1 + 2 * r), ret=.6 + .8 * sin(i / 4), ph=i / 4, fiole=(20, 18 + r, 4), livre=(-14, 14 + r, -4 + 2 * sin(i / 4)))
def attaque_p(i, _):
    s = [0, 1, .5, -.5][i]; return dict(b=(-2, 0, -4), pieds=((-9, 0, 0), (9, 0, 0)), tete=(-1, 0, -5), bout=(-2, -5 + 2 * s), ret=1 + sin(i / 4), pas=5, ph=i / 4, colere=1.4, lueur=[8, 10, 12, 10][i], ouvert=1, fiole=(24, 50 + s, 14 + 3 * s), long=15, livre=(-6, 18 + s * .6, 0))
debut(84)
anim('marche', 8, lambda i, t: pretre(marche_p(i, t))); anim('attente', 4, lambda i, t: pretre(attente_p(i, t)), 180); anim('attaque', 4, lambda i, t: pretre(attaque_p(i, t)), 110)
fin('exorciste', ilot=2)
