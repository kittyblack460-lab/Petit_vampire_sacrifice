# Seraphina, inquisitrice ailee : robe blanche et or, cape cramoisie, voile, croissant de lumiere, lance de feu sacre.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'commun_boss'))
from saints import *

def coiffe(t, ph):
    """Voile blanc borde d'or, bandeau a croix, meches blanches."""
    bombe(t, ('voile', 9), 'ivoire', [(-15, -14 + sin(ph)), (-17, 2), (-15.6, 16), (-9, 25), (1, 28), (10, 25), (15.6, 15), (16, 2), (15, -10 + sin(ph - .2))], 0, 6, True, (0, 8))
    for x, z, a, L, r, b, G in ((-12, 18, 266, 34, 3.8, 10, 'mg'), (13, 18, 273, 30, 3.2, -8, 'md')): meche(t, (G, 24), x, z, a, L, r, 1.5, ph - .1 - .2 * (x > 0), 4, b, 'ivoire')
    H = ('coiffe', 27); bombe(t, H, 'ivoire', [(-14, 16), (-13.4, 22), (-8, 27.4), (1, 29), (9, 27), (14, 21.4), (14.4, 16), (8, 15), (0, 14.4), (-8, 15)], 4, 10, False, (0, 19))
    membre(t, H, 'gold', [(-14, 16.4, 4), (-7, 14.8, 12), (1, 14.2, 15), (8, 14.8, 12), (14.4, 16.4, 4)], [2, 2.2, 2.3, 2.2, 2], 5, 10, .6)
    croix_pointue(t, ('croixc', 28), 'gold_l', 3, 20.4, 7, 18, 1.7); bille(t, ('croixc', 28), 'sang', 3, 19.4, 19, (1.6, 1.8, 1))

def halo(x, z, ph, k=1.0):
    """Croissant de lumiere au-dessus de la tete, ouvert vers le haut."""
    G = ('halo', 2); q = 13.5 * k; anneau(W, G, 'flamme2', x, z, (q, q * .36), 3.2, 0); anneau(W, G, 'flamme4', x, z, (q, q * .36), 1.7, 1); 
    for a, h in ((180, 5), (0, 5), (270, 0)):
        if h: X = x + q * math.cos(rad(a)); membre(W, G, 'flamme3', [(X, z), (X + (2 if a else -2) * -.4, z + h + .6 * sin(ph))], [1.6, .3], 1, 6)

def lance(t, eclair=0, L=30):
    G, H = ('lance', 17), ('fer_l', 19); membre(t, G, 'gold', [(0, -26), (0, L - 6)], [1.7, 1.7], 1, 8)
    for z in (-24, L - 9): bille(t, G, 'gold', 0, z, .5, (2.6, 2, 2.6))
    bombe(t, H, 'flamme', [(0, L + 14), (3.6, L + 4), (2.6, L - 2), (0, L - 5), (-2.6, L - 2), (-3.6, L + 4)], 1, 2, False); plaque(t, H, 'flamme4', [(0, L + 11), (1.7, L + 4), (0, L - 2), (-1.7, L + 4)], 4)
    membre(t, H, 'gold', [(-7, L - 1, 0), (-3, L - 4.6, 2), (0, L - 5.4, 3), (3, L - 4.6, 2), (7, L - 1, 0)], [.5, 1.5, 1.9, 1.5, .5], 4, 8)
    if eclair: eclat(t, ('eclat', 43), 0, L + 6, eclair, 'white', 'flamme2')
    return t.p(0, L + 6)

def seraphina(b, pieds, la, main, ph, a=(62, -58, 31), tete=(0, 0), ret=3, exp='fixe', eclair=0, k_halo=1.0, amp=.86, devant=False, main_g=None):
    """la : (x, z, angle) de la lance ; a : ouverture des ailes (haut, bas, longueur)."""
    c = R(*b); (xp, zp, ap), (xl, zl, al) = pieds
    for s in (-1, 1): ailes(b[0] + s * 7, b[1] + 26, s, a[0], a[1], a[2] * (1 if s < 0 else .94), ph + (.08 if s > 0 else 0), 3.6, 8, ('soleil', 'ivoire'), 'aile', 5, 14)
    cape(c, ('cape', 7), ret, ph, 30, 20, 'red', 'gold', bas=0)
    botte(('b_l', 8), xl, zl + .6, al, 'ivoire'); botte(('b_p', 10), xp, zp, ap, 'ivoire'); robe(c, ret, ph, amp, 'ivoire', 'gold', 'red'); croix_pointue(c, ('buste', 16), 'gold_l', 2.6, 24.4, 5.4, 12, 1.5)
    n = c.p(1, 29); t = R(round(n[0] + tete[0]), round(n[1] + tete[1]), 0); coiffe(R(0, 1.6, 0, 1, t), ph - .1); visage(t, exp, ('tete', 22), CO_OR, 'E' if 0 else 'P')
    halo(t.x + .5, t.z + 33.6 + .8 * sin(ph - .2), ph, k_halo); q = R(*la); o = lance(q, eclair)
    manche(c.p(8, 29), q.p(0, 0), ('m_d', 11 if not devant else 26), -1, (9, 9), .85, 4, None, ph, 'ivoire'); bille(q, ('main_d', 21), 'skin', 0, 0, 3, (3.2, 2.9, 3))
    g = q.p(0, -13) if main_g is None else main_g
    manche(c.p(-8, 29), g, ('m_g', 28), 1, (9, 9), .9, 4, None, ph, 'ivoire'); return c, t, o

def marche(i, u):
    f = lambda t, k: t[(i + k) % 8]; r = REBOND[i % 4]; r1 = REBOND[(i - 1) % 4]; b1 = math.cos(TAU * (i - 1) / 8)
    seraphina((-1, 4 + r * .8, 3), ((f(PIED_X, 4) * .9, f(PIED_Z, 4) * .7, f(PIED_A, 4)), (f(PIED_X, 0) * .9, f(PIED_Z, 0) * .7, f(PIED_A, 0))), (22 + .8 * b1, 27.6 + r1 * .8, 4 + 2 * b1), None, u, (66, -62, 25), (0, round((r1 - r) * .5)), 3.4 + b1, main_g=(-14 - 1.6 * b1, 18 + r1))

def attaque(i, u):                               # ailes deployees, la lance frappe en ligne : trait de lumiere et croix
    P = ((-10, 0, 0), (9, 0, 0))
    if i == 0: seraphina((-4, 3, -5), P, (13, 24, 58), None, u, (88, -34, 42), (0, 0), 1, 'fixe', 7, 1.1)
    if i == 1: seraphina((2, 2.6, 9), P, (25, 24, 83), None, u, (52, -66, 42), (1, 0), 7, 'feu', 0, 1.2, devant=True)
    if i == 2: seraphina((2, 2.6, 8), P, (24, 24, 83), None, u, (46, -70, 40), (1, 0), 7.6, 'feu', 12, 1.2, devant=True)
    if i == 3: seraphina((-1, 3, 3), P, (21, 25, 34), None, u, (60, -62, 34), (0, 0), 4, 'fixe', 0, 1.05)
    if i in (1, 2):
        if i == 1:
            for m, e, d in (('flamme2', 1.7, 0), ('flamme3', 1.35, 3), ('flamme4', .95, 5)): bombe(W, ('trait', 16), m, [(28, 28), (46, 28 + 7.4 * e), (56, 28 + 6 * e), (66 + 2 * e, 27.4), (56, 27 - 6 * e), (46, 27 - 7.4 * e)], d, 1, False)
        else: rayons(59.6, 28.4, 9, 12, 8, .5, ('gerbe', 42), 'flamme3', 1.3)
debut(144)
anim('marche', 8, marche); anim('attaque', 4, attaque, 110)
fin('boss_seraphina')
