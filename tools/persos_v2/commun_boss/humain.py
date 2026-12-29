"""Copie de commun_ennemis/humain.py (jambes, manteau, tete, pelerine) pour les boss humains. Chasseur et chasseur d'elite : meme squelette, equipement different."""
from commun import *
PIED_X = [8, 4, 0, -4, -8, -6, 0, 6]; PIED_Z = [0, 0, 0, 0, 0, 4, 5, 3]; PIED_A = [-14, 0, 0, 0, 22, 34, 12, -12]   # 4 px par image au sol
REBOND = [-1, -2, 0, 1]

def jambe(G, hanche, x, z, a, mat, loin=False):
    ch = pied(x, z, a, 7, 4.6); mat2 = 'gant' if mat != 'or_' else 'soleil'; chev = ch.p(-1, 7); ge = genou(hanche, chev, 7.5, 7.5, 1)
    membre(W, G, 'gant', [hanche, ge, chev], [4.4, 4, 3.4])
    membre(ch, G, mat, [(-1, 9.5), (-.8, 3.5)], [4.3, 3.8], 1)                     # tige de la botte
    bombe(ch, G, mat, [(-4.6, .2), (-4.4, 4.5), (.5, 5.6), (5.2, 3.6), (7, 1.6), (6.6, .1), (1, 0)], 1, 4)

def arbalete(t, G, k=1, or_=False, tir=0):
    """Arbalete tournee vers +x, origine a la poignee. tir : taille de l'eclat sur la pointe."""
    q = R(0, 0, 0, k, t); m = 'gold' if or_ else 'argent'
    membre(q, G, 'bois', [(-11, -2.5), (-6, -1), (2, 0), (14, .4)], [3.4, 2.6, 2.1, 1.8], 4)
    plaque(q, G, 'bois1', [(-1, -2), (2, -2), (1, -6), (-1.5, -5.5)], 1)
    membre(q, G, 'white' if tir else 'argent2', [(8, 10, 1), (0, 1.6, 3), (8, -10, 1)], [.7, .7, .7], 1, 6)                 # corde
    membre(q, G, 'argent', [(7, 11.5, 2), (11.5, 8.5, 2), (14.5, 3, 2), (14.5, -3, 2), (11.5, -8.5, 2), (7, -11.5, 2)], [1.1, 1.9, 2.2, 2.2, 1.9, 1.1], 5)
    bille(q, G, m, 14, .4, 4, (2.6, 3, 2))
    membre(q, G, 'argent3', [(-1, 1.6, 5), (18, 1.6, 5)], [.9, .9], 1, 6)                                                  # carreau
    plaque(q, G, 'red', [(-4, 4), (1, 3), (1, .4), (-4, -.6)], 6)
    plaque(q, G, 'astral3', [(17, 4.4), (24, 1.6), (17, -1.2)], 7); plaque(q, G, 'astral1', [(17, 1.4), (23, 1.4), (17, -1.2)], 8)
    eclat(q, ('eclat', 41), 22.5, 1.6, tir)

def pieu(t, G, L=20):
    membre(t, G, 'bois', [(-L * .45, 0), (L * .3, 0)], [2.4, 2.1], 1); membre(t, G, 'croc_d', [(L * .3, 0), (L * .55, 0)], [2.1, .2], 1)
    membre(t, G, 'argent', [(L * .2, 0), (L * .32, 0)], [2.7, 2.6], 1)

def tete(t, elite, regard=0, vent=0, ph=0):
    """Chapeau, visage dans l'ombre, yeux, foulard. Origine : base du cou."""
    T = ('tete', 18); F = ('foulard', 35); C = ('chapeau', 40); B = ('bord', 39)
    for k, (dz, L) in enumerate(((0, 11), (-4, 8))):                                # pans du foulard, en retard sur le corps
        y = lambda u: 3 * sin(ph - u * .55 + k * .2) * u
        membre(t, ('pan%d' % k, 9 + k), 'red', [(-7, 3 + dz), (-7 - L * .4 - vent, 3.5 + dz * 1.3 + y(.4)), (-7 - L * .75 - vent * 1.6, 3 + dz * 1.7 + y(.75)), (-7 - L - vent * 2, 3 + dz * 2 + y(1))], [2.6, 2.8, 3, 1.4], 5, 10, .5)
    bombe(t, T, 'halo', [(-9.5, 18), (-10, 6), (-4, 1), (6, 1), (11, 6), (11, 18)], 0, 8)
    plaque(t, T, 'vide', [(-10.5, 18), (-10, 9.4), (-2, 7), (12, 7), (12, 18)], 9)                                 # ombre du chapeau
    membre(t, T, 'halo', [(-8, 9.5, 9), (-7.6, 5, 9)], [2, 2], 1, 8)
    e = 1.0 if regard else 0
    plaque(t, T, 'astral1', [(-2.4, 12.6 + e), (4.6, 9.8), (4.6, 6.8), (1, 7), (-1.6, 9.4)], 10); plaque(t, T, 'astral3' if e else 'astral2', [(.2, 10.9 + e), (4.2, 9.3), (4.2, 7.6), (1.6, 7.8)], 11)     # yeux : fentes en colere
    plaque(t, T, 'astral1', [(8, 9.6), (12.4, 12 + e), (12, 8.6), (10.6, 6.8), (8, 6.8)], 10); plaque(t, T, 'astral3' if e else 'astral2', [(8, 9), (10.8, 10.2 + e), (10.6, 7.8), (8, 7.6)], 11)
    bombe(t, F, 'red', [(-10.6, 6), (-12, 1.6), (-8, -2.2), (1, -3.8), (9, -2), (12.6, 2), (12, 6.4), (6, 4.8), (-3, 4.8)], 0, 10)
    membre(t, F, 'red_m', [(-11, 3, 5), (-2, -.6, 11), (6, -.2, 11), (12.6, 3.4, 5)], [.8, 1, 1, .7], 5)                # plis
    h = R(1.5, 17.5, 4, 1, t)                                                        # chapeau : bord tres large, calotte haute
    ail = 1.07 if elite else 1
    def bord(u, v):
        a = TAU * u; r = .42 + .58 * v; x = 23.6 * r * math.cos(a) * ail; y = math.sin(a)
        return x, -y * 3.7 * r - (abs(x) / 22) ** 2.2 * (1.6 if not elite else -3) + .3, y * 14 * r
    nappe(h, B, 'feutre', bord, 48, 8)
    membre(h, B, 'feutre1', [(bord(k / 28, 1)[0], bord(k / 28, 1)[1] - .3, bord(k / 28, 1)[2] + 1) for k in range(1, 14)], [.9] * 13, 2, 6)
    ht = 1.12 if elite else 1
    membre(h, C, 'feutre', [(0, -2), (.3, 3), (.5, 7 * ht), (.6, 9.6 * ht), (.6, 11 * ht), (.8, 11.8 * ht)], [11.8, 11, 9.8, 9.4, 8, 4], 4, 28, .8)
    plaque(h, C, 'feutre1', [(-7, 10.2 * ht), (0, 8.8 * ht), (7, 10.6 * ht), (0, 10.4 * ht)], 9)
    membre(h, C, 'gold' if elite else 'red', [(-11.6, 1.8, 0), (-6, 0, 9), (1, -.6, 11), (7, 0, 9), (11.8, 1.8, 0)], [1.9, 2, 2.1, 2, 1.8], 5, 10, .6)
    plaque(h, C, 'argent1' if not elite else 'red', [(2, 3), (8.4, 3.4), (8.4, -2.4), (2, -2.8)], 14); plaque(h, C, 'argent3' if not elite else 'gold_l', [(3, 2.2), (7.6, 2.6), (7.6, 0), (3, -.4)], 15)
    return h

def pelerine(t, G, mat, ph, ourlet=None, L=12, leve=0):
    """Courte cape d'epaules : elle porte la silhouette et cache les attaches des bras."""
    def F(u, v):
        w = -1 + 2 * u; x = w * (8.5 + 6.6 * v ** .8) - 1.2 * v; pli = math.sin(u * 19) * 1.3 * v
        return x, 16.5 - L * v ** 1.15 * (1 - .28 * w * w) + pli * .5 + .8 * sin(ph + u * .5) * v + (leve * v * (w + 1) / 2), max(0, 1 - w * w) ** .5 * (7 + 4 * v) + pli
    nappe(t, G, [mat] + ([ourlet] if ourlet else []), F, 40, 12, (lambda u, v: v > .8) if ourlet else None)

def manteau(t, ouv, ret, ph, mat='cuir', ourlet=None, larg=1.0):
    """Long manteau ouvert devant. t : hanches. ouv : ouverture des pans, ret : retard vers l'arriere."""
    def pan(u, v, a, b, avant):                      # u : de l'arriere vers l'avant, v : de la taille a l'ourlet
        w = a + (b - a) * u; fl = 1 + .75 * v * larg; x = w * 9.5 * fl - ret * v ** 1.6 + .9 * sin(ph - v * .5 + u * .3) * v; pli = math.sin(u * 15 + (3 if avant else 0)) * 1.8 * v
        return x + ouv * v * (1 if avant else -.35), 11 - 20.5 * v + pli * .35 + abs(w) * 2.2 * v + sin(ph + u * .6) * v, max(0, 1 - w * w) ** .5 * 8 * fl ** .5 + pli
    G1, G2 = ('manteau', 13), ('manteau2', 14); m = [mat] + ([ourlet] if ourlet else []); c = (lambda u, v: v > .8) if ourlet else None
    plaque(t, ('doublure', 7), 'wine', [(-9 - ret * .7, -7), (-8, 8), (8, 8), (11 + ouv * .7 - ret * .4, -6)], 0)
    nappe(t, G1, m, lambda u, v: pan(u, v, -1, .32, False), 34, 14, c); nappe(t, G2, m, lambda u, v: pan(u, v, .42, 1, True), 20, 14, c)

def torse(t, mat, elite):
    G = ('torse', 15)
    bombe(t, G, mat, [(-10.5, 0), (-11.6, 9), (-9.5, 15), (0, 17), (9, 15), (11.4, 9), (10, 0), (0, -2)], 0, 8, c=(0, 8))
    plaque(t, G, 'coat_d', [(1.5, -1.5), (0, 8), (3, 15), (8, 15), (8.4, 6), (6.5, -1.5)], 9)                      # gilet
    membre(t, G, 'bois', [(-10, 14.5, 6), (-2, 8, 10), (6, 1, 9)], [1.5, 1.6, 1.5], 4, 8, .5)                          # baudrier
    for u in (.25, .5, .75): x, z = -10 + 16 * u, 14.5 - 13.5 * u; membre(t, G, 'argent3', [(x - 1.2, z - 1.8, 11), (x + 1, z + 1.8, 11)], [.9, .7], 1, 6)      # carreaux
    membre(t, G, 'gant', [(-10.6, .4, 3), (0, -1.6, 10), (10, .4, 3)], [1.7, 1.9, 1.7], 5, 8, .6)
    plaque(t, G, 'gold' if elite else 'argent2', [(2, 1.4), (7.4, 1.6), (7.4, -3.4), (2, -3.6)], 14); plaque(t, G, 'gold_l' if elite else 'argent3', [(2.8, .8), (6.6, 1), (6.6, -1), (2.8, -1)], 15)

def bras(ep, main, mat, G, sens, l=(8, 8)):
    co = genou(ep, main, *l, sens); membre(W, G, mat, [ep, co, main], [4.6, 4, 3.4])
    q = R(main[0], main[1], math.degrees(math.atan2(-(main[1] - co[1]), main[0] - co[0])))
    membre(q, G, mat, [(-4, 0, 1), (-.6, 0, 1)], [4.2, 4.4], 1); bille(q, G, 'gant', 1.8, 0, 2, (3.4, 3.2, 3))

def personnage(pose, elite=False, equip=None):
    """b = (x, z, angle) du bassin, pieds = ((x, z, a), (x, z, a)), arb = (x, z, angle, k), pieu = (x, z, angle)."""
    p = dict(tete=(0, 0, 0), ouv=2, ret=2, ph=0, tir=0, regard=0, vent=0); p.update(pose); mat = 'cuir' if not elite else 'pourpre'
    b = R(p['b'][0], p['b'][1]); c = R(b.x, b.z, p['b'][2]); (xp, zp, ap), (xl, zl, al) = p['pieds']
    jambe(('jambe_loin', 4), b.p(3, 3), xl, zl + 1, al, 'feutre_loin'); jambe(('jambe', 6), b.p(-3, 3), xp, zp, ap, 'feutre')
    manteau(c, p['ouv'], p['ret'], p['ph'], mat, 'gold' if elite else None, p.get('larg', 1))
    torse(c, mat, elite); t = R(p['tete'][0] + 1, 15.5 + p['tete'][1], p['tete'][2], 1, c); h = tete(t, elite, p['regard'], p['vent'], p['ph'])
    k = p['arb'][3]; A_ = R(*p['arb'][:3]); vise = p.get('deux')
    bras(c.p(9, 12), A_.p(7 * k, -1) if p.get('deux') else A_.p(-1, -2), mat, ('bras_loin', 11), -1); arbalete(A_, ('arbalete', 36 if vise else 28), k, elite, p['tir'])
    pelerine(c, ('pelerine', 34), mat, p['ph'], 'gold' if elite else None, 12 if not elite else 14, p.get('leve', 0))
    if p.get('deux'): bras(c.p(-7, 12), A_.p(-4 * k, -3), mat, ('bras', 38), 1); pieu(R(-9, 6, 118, 1, c), ('pieu', 12), 22)
    else: m = p['pieu'][:2]; bras(c.p(-8, 12), m, mat, ('bras', 32), 1); pieu(R(m[0], m[1], p['pieu'][2]), ('pieu', 30), 25)
    if equip: equip(c, h, p)

def marche(i, _):
    f = lambda t, k: t[(i + k) % 8]; r = REBOND[i % 4]; r1 = REBOND[(i - 1) % 4]; bal = math.cos(TAU * i / 8); bal1 = math.cos(TAU * (i - 1) / 8)
    return dict(b=(-1, 15 + r, 6 + .8 * abs(bal)), pieds=((f(PIED_X, 4), f(PIED_Z, 4), f(PIED_A, 4)), (f(PIED_X, 0), f(PIED_Z, 0), f(PIED_A, 0))), tete=(0, (r1 - r) * .55, -3 + r1 - r),
                ouv=3 + 2.2 * abs(bal1), ret=3.6 + 1.2 * bal1, ph=i / 8, vent=1, arb=(7.2 + bal, 20 + r1, 24 + 3 * r1, .8), pieu=(-11.6 - 2.4 * bal, 16 + r1 + abs(bal), 114 + 10 * bal))
def attente(i, _):
    r = [0, .7, 1, .4][i]; return dict(b=(-1, 15 + r * .6, 3), pieds=((-6, 0, 0), (6, 0, 0)), tete=(0, r * .5, -2 + r), ouv=2.4, ret=1.6 + .8 * sin(i / 4), ph=i / 4, arb=(8.5, 19 + r, 28, .8), pieu=(-13.5, 15 + r, 116))
def attaque(i, _):
    s = [0, 1, .4, -.4][i]; return dict(b=(-4, 12.5, -5), pieds=((-12, 0, 0), (9, 0, 0)), tete=(2, -1.6, 8), ouv=6, ret=1 + .6 * sin(i / 4), ph=i / 4, vent=2.5, arb=(10 - s * .5, 25.5 + s * .4, -1, 1), deux=True, tir=[0, 4, 7, 4][i], leve=4, regard=[1, 2, 2, 1][i])
