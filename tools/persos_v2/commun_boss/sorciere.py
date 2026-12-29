"""Morgana, reine des sorcieres : chapeau, visage, cheveux, robe, baton. Pied au sol z = 0 ; elle flotte 4 px au-dessus."""
from commun import *

YEUX = {   # contour et couleurs au pixel ; x de gauche a droite, tournee de trois quarts vers la droite
 'calme': (['K.......', 'KKKKKKKK', '.KKKKKKK', '.WWDRRW.', '..WDRCW.', '..WRRRW.', '...OOO..'], ['.KKKKK', 'KKKKKK', 'WDRRW.', 'WDRCW.', 'WRRRW.', '.OOO..']),
 'fixe':  (['KK......', 'KKKKK...', '.KKKKKKK', '.WWDRRKK', '..WDRCW.', '..WRRRW.', '...OOO..'], ['....KK', '.KKKKK', 'KKDRRK', 'WDRCW.', 'WRRRW.', '.OOO..']),
 'feu':   (['KK......', 'KKKKKK..', '.KKGGKKK', '.KGEEGKK', '.KGEEGGK', '..KGGGK.', '...KKK..'], ['....KK', '.KKKKK', 'KKGGKK', 'KGEEGK', 'KGEGGK', '.KGGK.', '..KK..']),
 'rit':   (['..KKKK..', '.KKKKKK.', 'KKK..KKK', 'K......K', '........', '.BBBB...'], ['.KKKK.', 'KKKKKK', 'KK..KK', '......', '......', '.BBB..']),
 'mal':   (['KK......', '.KKKK...', '...KKKK.', '.KKKK...', 'KK......'], ['....KK', '.KKKK.', 'KKKK..', '.KKKK.', '....KK']),
 'clos':  (['........', '........', '........', 'K......K', 'KKKKKKKK', '.K.KK.K.'], ['......', '......', '......', 'K....K', 'KKKKKK', '.K.K..']),
}
CO = dict(G='eclipse1', K='cil', W='sclere', R='iris_r', D='iris_d', C='iris_c', E='white', O='peau_o', B='rose_j', S='sourcil', L='levre', M='levre_d', T='white', N='nez', P='skin_m')
BOUCHE = {'calme': ['......L', 'LL...LL', '.LLLLL.', '...N...'], 'fixe': ['MMMMM', '.LLL.'], 'feu': ['MMMMMMM', 'MTMMMTM', '.LLLLL.'], 'rit': ['LMMMMMML', '.MTTTTM.', '.MMMMMM.', '..LLLL..'], 'mal': ['.LLLL.', 'LMMMML'], 'clos': ['L....L', '.LLLL.']}

def visage(t, exp, G, CO=CO, ombre='P', peau='skin'):
    bombe(t, G, peau, [(-12, 24), (-12.4, 12), (-10.6, 6), (-5, 1), (1, -1.6), (5.6, -1), (10.6, 4), (12.8, 9), (13, 24)], 0, 9, c=(1, 12))
    motif(t, G, [ombre * 26, ombre * 26, '.' + ombre * 24], -12, 20, CO, 11)                                       # ombre du chapeau
    motif(t, G, YEUX[exp][0], -8, 14, CO, 12); motif(t, G, YEUX[exp][1], 5, 14, CO, 12)
    s = {'calme': (['SSSS..', '...SSS'], ['..SSS', 'SSS..']), 'rit': (['..SSS.', 'SSS.SS'], ['.SSS.', 'SS.SS']), 'mal': (['....SS', '.SSSS.', 'SS....'], ['SS...', '.SSS.', '...SS'])}.get(exp, (['SS.....', '.SSSS..', '...SSSS'], ['....SS', '.SSSS.', 'SSS...']))
    s = {'clos': (['...SSS', 'SSSS..'], ['SSS..', '..SSS'])}.get(exp, s); motif(t, G, s[0], -8, 17, CO, 13); motif(t, G, s[1], 5, 17, CO, 13)
    motif(t, G, ['BBB', 'BBB'], -9, 7, CO, 12); motif(t, G, ['BB', 'BB'], 10, 7, CO, 12); motif(t, G, ['.N', 'NN'], 3, 8, CO, 12)
    motif(t, G, BOUCHE[exp], 0, 4 + (exp == 'rit'), CO, 12)

def meche(t, G, x, z, a, L, r, onde=3, ph=0, d=0, boucle=0, mat='mauve'):
    """Grosse meche en crochet. a : direction (0 = droite, 90 = haut) ; boucle : courbure vers la pointe, en degres."""
    P = []; A = a; n = 6
    for i in range(n + 1):
        u = i / n; w = onde * sin(ph - u * .7) * u; P.append((x - math.sin(rad(A)) * w, z + math.cos(rad(A)) * w, d)); A += boucle / n; x += math.cos(rad(A)) * L / n; z += math.sin(rad(A)) * L / n
    return membre(t, G, mat, P, [r * k for k in (.75, 1, 1.05, .98, .8, .5, .06)], 4, 12, .7)

def rose(t, G, x, z, r, d=0):
    bille(t, G, 'red', x, z, d, r)
    for k in range(3): a = TAU * k / 3 + .5; anneau(t, G, 'red_l' if k == 0 else 'wine', x + .28 * r * math.cos(a), z + .28 * r * math.sin(a), r * .52, 1.05, d + r + 1 + k * .1, k / 3 - .02, k / 3 + .34, 12)
    bille(t, G, 'wine', x, z, d + r + .6, (r * .22, r * .22, .4))

def chapeau(t, ph, plie=0):
    """t : repere au bas de la calotte. La pointe retombe vers l'avant, un croissant d'or y pend."""
    B, C, K = ('bord', 32), ('calotte', 33), ('ruban', 34)
    def bord(u, v):
        a = TAU * u; r = .4 + .6 * v; x = 25 * r * math.cos(a); y = math.sin(a); q = x / 25
        return x, -y * 4.8 * r - 3.4 * abs(q) ** 2.4 + (1.6 * abs(q) ** 6 if x > 0 else 1.2 * abs(q) ** 6) + 1.2 * sin(ph + .1) * q ** 3, y * 14 * r
    nappe(t, B, 'violet_loin', bord, 56, 9)
    membre(t, B, 'violet4', [(bord(k / 40, 1)[0], bord(k / 40, 1)[1] + .5, 15) for k in range(21, 40)], [.62] * 19, 2, 6)                 # bord eclaire
    y = sin(ph); p = plie
    membre(t, C, 'violet', [(0, -2.5), (-1, 5), (-2.6 - p * .3, 12), (-3 - p * .7, 19), (-.6 - p, 25.4), (3.6 - p, 29.4 + y * .4), (9 - p, 30 + y), (13 - p, 26.8 + y * 1.6)], [14, 11.6, 9.4, 7.6, 6, 4.4, 2.8, 1], 5, 28, .8)
    for pts, r in (([(-9, 8, 7), (-3, 6.6, 11), (4, 8.8, 9)], .8), ([(-9, 16.6, 5), (-4, 14.4, 9), (2, 16, 8)], .8), ([(-6.6 - p, 23.6, 5), (-2 - p, 21, 7), (3 - p, 22.4, 6)], .7)):
        membre(t, C, 'violet1', pts, [.3, r, .3], 5, 6)                                                                                  # plis du feutre
    membre(t, K, 'pourpre', [(-13.4, 1.4, 0), (-7, -.6, 9), (1, -1.2, 12), (8, -.6, 9), (13.6, 1.4, 0)], [3, 3.3, 3.4, 3.3, 3], 5, 10, .6)
    membre(t, K, 'gold', [(-13.2, 5, 2), (-7, 3.1, 11), (1, 2.4, 14), (8, 3.1, 11), (13.2, 5, 2)], [.8] * 5, 5, 8)
    croissant(t, ('boucle', 36), 'gold_l', 4.6, 0, 5.4, .22, 22, 16)
    rose(t, ('rose', 35), -9, 1.4, 4.4, 12)
    for a, x, z in ((205, -13.4, -.6), (120, -10.4, 6)): q = R(x, z, -a, 1, t); bombe(q, ('feuille', 34), 'violet', [(-1, 0), (2, 1.8), (5, 0), (2, -1.8)], 14, 1)
    X, Z = 12.6 - p + .5 * y, 24.4 + y * 1.6; membre(t, C, 'gold_l', [(12.4 - p, 28 + y * 1.6, 3), (X, Z - 6, 3)], [.9, .9], 1, 6); croissant(t, ('charme', 34), 'gold', X, Z - 3.4, 3.6, .25, 80 + 20 * y, 4, ep=2)

def cheveux(t, ph, ang=0, vol=0, avant=0):
    """ang : la masse arriere se souleve ; vol : elle s'ecarte ; avant : les meches de devant decollent."""
    for k, (x, z, a, L, r, b) in enumerate(((-5, 12, 272, 35, 6.4, -78), (-7, 14, 262, 33, 6.2, -86), (-9, 15, 250, 29, 5.6, -88), (-10, 17, 238, 24, 4.8, -86), (6, 14, 276, 30, 4.6, 20))):
        s = -1 if k < 4 else .6; meche(t, ('arr%d' % k, (7, 6, 5, 4, 5)[k]), x, z, a + s * ang * (.6 + .25 * k if k < 4 else 1) - vol * k * 2, L, r, 2.4, ph - k * .13, 0, b)
    for G, x, z, a, L, r, b, w in (('mec_g', -13, 22, 264 - max(avant, -3), 34, 3.9, 14, 1), ('mec_g2', -14.4, 21, 256 - max(avant, -3) * 1.3, 27, 3.4, -34, 1.2), ('mec_d', 14, 22, 274 + max(avant, 0), 30, 3.3, -10, 1)):
        meche(t, (G, 24 if G != 'mec_g2' else 23), x, z, a, L, r, w * 1.3, ph - .1 - (.3 if G == 'mec_d' else 0), 4, b)
    F = ('frange', 25)                                                                                      # frange balayee sous le chapeau
    for x0, x1, z1, r in ((-5, -12.6, 11, 2.6), (0, -8, 16.4, 2.2), (4, 9, 16.8, 2), (8, 13.4, 12, 2)): membre(t, F, 'mauve', [(x0, 23, 11), ((x0 + x1) / 2 + (1 if x1 > 0 else -1), 20, 13), (x1, z1, 12)], [r, r * .9, .3], 5, 10, .5)

def robe(c, ret, ph, amp=1.0, V='violet', O='gold', RO='red'):
    """Corps : jupe ouverte sur un panneau cramoisi, buste, ceinture. c : ourlet au milieu, taille a z = 19."""
    T = 19
    def F(u, v, a, b, k=1.0):
        w = a + (b - a) * u; f = v ** 1.35; x = w * (6.2 + 10.2 * amp * f) * k - ret * v ** 1.7 - max(0, -w) ** 2 * 6.5 * v ** 2.2 + .9 * sin(ph - v * .45 + w * .25) * v
        pli = math.sin(w * 11 + .6) * 1.7 * v; return x, T - T * v ** .96 + pli * .3 + abs(w) ** 2 * 1.2 * v + 1.1 * sin(ph + w * .35) * v * v + (1.5 * abs(math.sin(w * 8)) * v ** 7), max(0, 1 - w * w) ** .5 * (6 + 6 * v) * k + pli
    D, G1, G2 = ('jupon', 12), ('pan_g', 13), ('pan_d', 14)
    nappe(c, D, [RO, O], lambda u, v: F(u, v, -.6, .8, .93), 30, 22, lambda u, v: v > .9)
    nappe(c, G1, [V, O], lambda u, v: F(u, v, -1, -.02 - .1 * v), 44, 26, lambda u, v: v > .88 or u > .94)
    nappe(c, G2, [V, O], lambda u, v: F(u, v, .5 + .12 * v, 1), 18, 26, lambda u, v: v > .88 or u < .15)
    B = ('buste', 16)
    bombe(c, B, V, [(-6.4, T - 2), (-6, T + 2), (-8.4, T + 8), (-7.6, T + 12), (0, T + 14), (7.4, T + 12), (8, T + 8), (5.8, T + 2), (6.2, T - 2), (0, T - 3)], 0, 7)
    plaque(c, B, O, [(.4, T - 1), (-2.4, T + 13), (6.4, T + 13), (4.8, T - 1)], 8); plaque(c, B, RO, [(1.3, T - 1), (-1, T + 13), (5.2, T + 13), (4, T - 1)], 9)
    membre(c, B, O, [(-6.4, T, 3), (0, T - 1.6, 10), (6.2, T, 3)], [1.5, 1.6, 1.4], 5, 8, .6); bille(c, B, 'sang', 2.8, T - 1.2, 12, (2.1, 2.3, 1))
    for s in (-1, 1): bombe(c, ('epaule%d' % s, 17 if s < 0 else 15), V, [(s * 5, T + 7), (s * 11.4, T + 6.4), (s * 11.8, T + 10), (s * 8, T + 13.4), (s * 4, T + 13)], 2, 4)

def manche(ep, main, G, sens, l=(8.5, 8.5), larg=1.0, chute=5, paume=None, ph=0, V='violet', O='gold', peau='skin'):
    """Manche evasee bordee d'or, main gantee de lune. G : (nom, calque)."""
    co = genou(ep, main, *l, sens); a = math.degrees(math.atan2(-(main[1] - co[1]), main[0] - co[0])); q = R(main[0], main[1], a); po = q.p(-3.6, 0); e = 5.4 * larg
    pend = R(po[0], po[1]); cx = 1.5 * sin(ph)
    dir_ = (main[0] - co[0]) / (math.hypot(main[0] - co[0], main[1] - co[1]) or 1)
    membre(W, G, V, [ep, co, q.p(-7, 0), po], [3.6, 3.9, 4.4 * larg, e], 5, 14)
    bombe(pend, G, V, [(-4.5, 2), (3.4, 2), (3.8 + cx * .6, -chute * .7), (cx - dir_ * 2, -chute - 3.4), (-5 + cx * .4, -chute * .55)], -2, 4, True)      # tombant de la manche
    membre(q, G, O, [(-4.1, 0, .6), (-2.5, 0, .6)], [e + .7, e + 1.1], 1, 16); disque(q, G, 'wine' if V == 'red' else V + '0', -2.4, 0, (1, e - .8), 7)
    M = (G[0] + '_m', G[1] + 1); bille(q, M, peau, 1.4, 0, 3, (3.4, 3, 3))
    if paume == 'ouverte':
        sg = 1 if q.c >= 0 else -1
        for b in (-24, 6, 36): membre(q, M, peau, [(2, 0, 3), (6.4 * math.cos(rad(b)) + 1, sg * 6.4 * math.sin(rad(b)), 3)], [1.5, 1], 1, 8)
        membre(q, M, peau, [(0, sg, 3), (-.6, 5.4 * sg, 3)], [1.3, .9], 1, 8)
    elif paume == 'doigt': membre(q, M, peau, [(2, .6, 4), (7.4, 1, 4)], [1.4, .9], 1, 8)
    return q

def baton(t, mat='arcane', r=5.2, eclair=0, ph=0, halo=0):
    """t : repere a la poignee, tige vers +z."""
    G, H, O = ('tige', 18), ('monture', 19), ('orbe', 20)
    membre(t, G, 'baton', [(0, -25), (.3, -8), (-.2, 12), (0, 33)], [1.5, 2, 1.9, 2.2], 4, 10)
    for z in (-10, 14, 30): membre(t, G, 'gold', [(0, z - 1, .4), (0, z + 1, .4)], [2.7, 2.7], 1, 10)
    croissant(t, H, 'gold', 0, 40, 8.6, .22, 90, -1, ep=2.4); membre(t, H, 'gold', [(0, 30.6), (0, 33.6)], [2, 3.2], 1, 10)
    bille(t, O, mat, 0, 40.6, 2, r); m = mat + '3'; plaque(t, O, 'white', [(-r * .45, 40.6 + r * .2), (-r * .1, 40.6 + r * .62), (r * .12, 40.6 + r * .3), (-r * .2, 40.6 + r * .02)], r + 3)
    if halo: anneau(t, ('halo_orbe', 3), mat + '2', 0, 40.6, r + halo, 1.4, 0); anneau(t, ('halo_orbe', 3), mat + '3', 0, 40.6, r + halo, 1.4, 1, ph, ph + .3)
    if eclair: eclat(t, ('eclair', 40), 0, 40.6, eclair, 'white', mat + ('2' if mat == 'arcane' else '1'), 4)
    return t.p(0, 40.6)

def etincelles(n, graine, f):
    """f(k, h) -> (x, z, taille, couleur) ; h(j) : nombre fixe propre a l'etincelle."""
    for k in range(n):
        r = f(k, lambda j: hasard(graine, k, j))
        if r and r[2] > 0: x, z, s, m = r; plaque(W, ('etin%d' % (k % 6), 42), m, [(x, z + s * 1.5), (x + s, z), (x, z - s * 1.5), (x - s, z)], k * .1)

def morgana(b=(0, 4, 0), tete=(0, 0, 0), ret=2, ph=0, amp=1.0, exp='calme', chev=(0, 0, 0), plie=0, bat=(25, 31, 3), orbe=None, main=(-17, 27), sens_g=1, paume='ouverte', long_=(8.5, 8.5), sens_d=-1, bras_g=28, bat_devant=False, larg=1.0, chute=5):
    """Une image de Morgana. Rend le repere du corps, la position de la main libre et celle de l'orbe."""
    c = R(b[0], b[1], b[2]); robe(c, ret, ph, amp); n = c.p(1, 29.5); t = R(round(n[0] + tete[0]), round(n[1] + tete[1]))
    cheveux(t, ph - .15, *chev); visage(t, exp, ('tete', 22)); chapeau(R(1, 23.5, tete[2], 1, t), ph - .2, plie)
    B = R(*bat); o = baton(B, **(orbe or {})); manche(c.p(9, 29.5), B.p(0, 0), ('manche_d', 11 if not bat_devant else 26), sens_d, long_, larg, chute, None, ph)
    bille(B, ('main_d', 21), 'skin', 0, 0, 3, (3.4, 3, 3))
    manche(c.p(-9, 29.5), main, ('manche_g', bras_g), sens_g, long_, larg, chute, paume, ph); return c, t, o

# ---------- grands signes de magie ----------
def aile(t, G, s, mat, env, h, ph, bord='gold', nerf='violet1', n=4, bas=10):
    """Pan de cape en aile de chauve-souris. s : cote ; env : envergure ; h : hauteur de la pointe."""
    y = 1.6 * sin(ph); hx, hz = s * env, h + y; ep = (s * 6, 33); P = [ep, (s * env * .5, 33 + (h - 33) * .85 + 2), (hx, hz)]; bouts = []
    for k in range(1, n + 1):
        u = k / n; e = (s * (env * (1 - .16 * u) - 13 * u * u), h - (h - bas) * u ** .9 + y * (1 - u)); d = P[-1]
        P += [((d[0] + e[0]) / 2 - s * 4.4, (d[1] + e[1]) / 2 + 1.6), e]; bouts.append(e)
    P += [(s * 5, bas + 6)]; o = bombe(t, G, mat, P, 0, 5, False, (s * 10, 27))
    for e in [(hx, hz)] + bouts[:-1]: membre(t, G, nerf, [(s * 7, 32, 6), ((s * 7 + e[0]) / 2, (32 + e[1]) / 2 + 2.4, 6), (e[0], e[1], 4)], [1.1, 1, .7], 4, 6)
    for a, b in zip(P[2:-1], P[3:-1]): membre(t, G, bord, [(*a, 5), (*b, 5)], [.95, .95], 1, 6)
    membre(t, G, bord, [(*P[0], 5), (*P[1], 5), (*P[2], 5)], [1, 1.1, .8], 4, 8)

def eclipse(x, z, r, ph, pointes_=12):
    """Lune noire, couronne rouge et or qui tourne d'un douzieme de tour par boucle."""
    G = ('eclipse', 1); P = []; Q = []
    for k in range(pointes_ * 4):
        a = TAU * (k / (pointes_ * 4) + ph / pointes_); m = (k % 4); L = (0, 2.4, 6.4 if (k // 4) % 2 else 9.6, 2.4)[m]; P.append((x + (r + L) * math.cos(a), z + (r + L) * math.sin(a))); Q.append((x + (r - .6 + L * .5) * math.cos(a), z + (r - .6 + L * .5) * math.sin(a)))
    plaque(W, G, 'eclipse1', P, 0); plaque(W, G, 'eclipse2', Q, 1); disque(W, G, 'gold_l', x, z, r, 2); disque(W, G, 'violet0', x + .8, z + .6, r - 1.8, 3); anneau(W, G, 'violet2', x + .8, z + .6, r - 4.4, 1.1, 4, ph * .25, ph * .25 + .2)

def cercle(x, z, rx, rz, ph, mat='arcane'):
    """Cercle magique vu de profil, en deux moities : derriere et devant l'orbe."""
    for G, a0 in ((('cercle_ar', 2), .25), (('cercle_av', 41), -.25)):
        anneau(W, G, mat + '1', x, z, (rx, rz), 3, 0, a0, a0 + .5, 24); anneau(W, G, mat + '3', x, z, (rx, rz), 1.3, 1, a0, a0 + .5, 24)
        for k in range(6):
            a = (k + ph) / 6
            if (math.cos(TAU * a) > 0) == (a0 < 0): X, Z = x + rx * math.cos(TAU * a), z + rz * math.sin(TAU * a); plaque(W, G, mat + '3', [(X, Z + 2.6), (X + 1.8, Z), (X, Z - 2.6), (X - 1.8, Z)], 2)

def petale(x, z, r, a, mat='red', G=('petale', 43), d=0):
    q = R(x, z, a); plaque(q, G, mat, [(-r, 0), (-r * .2, r * .62), (r, r * .1), (r * .1, -r * .55)], d)

def pleine_lune(x, z, r):
    G = ('lune', 1); disque(W, G, 'gold', x, z, r + 1.6, 0); disque(W, G, 'lune_o', x, z, r, 1); disque(W, G, 'lune', x + 1.6, z + 1.6, r - 2.2, 2)
    for dx, dz, q in ((-.62, .3, .16), (-.4, -.2, .1), (.66, .34, .13), (.52, -.12, .09), (-.3, .68, .11), (.3, .74, .08)): disque(W, G, 'lune_o', x + dx * r, z + dz * r, q * r, 3)
