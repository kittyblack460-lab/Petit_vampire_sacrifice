# Varehim, spectre amoureux : capuche en crochet, visage de nuit, griffes de sang. Il glisse, robe et griffes en retard.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'commun_boss'))
from commun import *

def capuche(t, ph, bout, colere=0, gueule=0):
    C = ('capuche', 34)
    bombe(t, C, 'spectre', [(-13, -3), (-16, 7), (-15, 18), (-9, 26.6), (0, 30), (9, 28), (14.6, 21), (15.6, 11), (12.6, 1), (5, -5), (-6, -6)], 0, 12, c=(-1, 13))
    dx, dz = bout; membre(t, C, 'spectre', [(-4, 21, -2), (-10, 28, -2), (-15.4 + dx * .4, 31.6 + dz * .4, -2), (-21 + dx * .8, 31 + dz * .8, -2), (-24 + dx, 26.6 + dz, -2)], [9.4, 7, 4.8, 3, .7], 5, 14)
    for pts in ([(-13, 18), (-9.4, 10), (-10, 0)], [(-10, 25), (-6.6, 19.6), (-6.8, 14)]): membre(t, C, 'spectre1', [(x, z, 12.6) for x, z in pts], [.4, 1, .4], 5, 6)
    f = [(-6.6, 18), (-1, 23.4), (6, 24), (12, 19), (13.4, 11), (11, 3), (5, -1.6), (-1.6, .4), (-6, 7)]; f = [tuple(p) for p in courbe(f, 5, True)]
    k = lambda e: [(3.6 + (x - 3.6) * e, 11.4 + (z - 11.4) * e) for x, z in f]
    plaque(t, C, 'sang1', k(1.14), 13); plaque(t, C, 'sang2', [(x + .5, z + .7) for x, z in k(1.06)], 14); plaque(t, C, 'vide', k(.98), 15)
    membre(t, C, 'spectre4', [(-3 + dx * .1, 31, 9), (4, 30, 12), (10.6, 26.6, 12), (14.6, 19, 9)], [.4, .8, .8, .4], 5, 6)                                  # lune sur le tissu
    e = colere
    motif(t, C, ['AA......', 'ABBA....', '.ABCCBA.', '..ABCCB.', '...ABBA.'], -5, 15 + (e > 0), dict(A='eclipse0', B='eclipse1', C='white' if e else 'eclipse3'), 16)
    motif(t, C, ['....AA', '..ABBA', '.BCCB.', 'ABCCA.', '.ABA..'], 5, 15 + (e > 0), dict(A='eclipse0', B='eclipse1', C='white' if e else 'eclipse3'), 16)
    if gueule: motif(t, C, ['C.......C', '.CC.C.CC.', '..C.C.C..'] if gueule == 1 else ['CCCCCCCCC', 'DCDCDCDCD', 'DDDDDDDDD', '.CDCDCDC.', '..CCCCC..'], -1, 6 + (gueule > 1), dict(C='eclipse1', D='eclipse0'), 16)

def corps(t, ret, ph, leve=0):
    """Robe en lambeaux : t au sol. ret : retard vers l'arriere."""
    Y = lambda v, w, k=1: 1.8 * k * sin(ph - v * .55 + w * .3) * v
    for k, (w, L, r, n) in enumerate(((-.95, 1.0, 4.4, 9), (-.55, .93, 5, 11), (-.12, 1.0, 5, 10), (.3, .9, 4.8, 11), (.7, .97, 4, 9))):        # lambeaux du bas, en queues
        P = []
        for i in range(6):
            v = .35 + .65 * i / 5; q = v * L; x = w * (9 + 6 * q) - ret * q ** 1.9 - max(0, -w) * 6 * q ** 2 + Y(q, w); P.append((x, max(1.2, 33 - 31.4 * q + leve * q * q * (1 - w) + .5 * Y(q, w + .4)), 0))
        membre(t, ('queue%d' % k, n), 'spectre' if n > 9 else 'spectre_loin', P, [r * 1.25, r * 1.25, r * 1.15, r * .9, r * .5, .5], 4, 12, .6)
    def F(u, v):
        w = -1 + 2 * u; f = v ** 1.2; q = v * .72; x = w * (7.6 + 6.6 * f) - ret * q ** 1.9 - max(0, -w) ** 2 * 4 * q ** 2 + Y(q, w); pli = math.sin(u * 21 + .4) * 1.6 * v
        return x, 35 - 25 * v + pli * .3 + leve * q * q * (1 - w) * .8 + 3.4 * abs(math.sin(u * 15 + .5)) * v ** 6, max(0, 1 - w * w) ** .5 * (7 + 5 * v) + pli
    nappe(t, ('robe', 14), 'spectre', F, 48, 24)
    a, b = F(.68, .1), F(.66, .97); membre(t, ('robe', 14), 'sang1', [(a[0], a[1], 14), ((a[0] + b[0]) / 2 + .6, (a[1] + b[1]) / 2, 16), (b[0], b[1], 14)], [1.4, 1.9, .4], 5, 8)      # fente cramoisie
    def P_(u, v):                                 # pelerine dechiree, bord cramoisi
        w = -1 + 2 * u; x = w * (8 + 7.4 * v ** .8) - 1.4 * v; return x, 36 - 12.6 * v * (1 - .22 * w * w) + 3 * abs(math.sin(u * 14)) * v ** 5 + .7 * Y(v, w), max(0, 1 - w * w) ** .5 * (8 + 4 * v) + math.sin(u * 19) * 1.2 * v
    nappe(t, ('camail', 24), ['spectre', 'sang1'], P_, 44, 14, lambda u, v: v > .86)

def griffe(ep, main, a, G, ouv=1.0, L=10, sens=-1, l=(11, 12), loin=False, ph=0):
    """Bras de sang : manche en lambeaux, poignet, quatre griffes. a : direction de la main ; ouv : ecart des doigts."""
    co = genou(ep, main, *l, sens); s = 'spectre_loin' if loin else 'spectre'; m = 'sang_loin' if loin else 'sang'
    membre(W, G, s, [ep, co, (co[0] * .45 + main[0] * .55, co[1] * .45 + main[1] * .55)], [4.6, 5, 5.6], 5, 12)
    mi = (co[0] * .55 + main[0] * .45, co[1] * .55 + main[1] * .45)
    for d, L_, dx in ((-3.4, 8, -3.4), (1.2, 6.4, -1.6)): membre(W, G, s, [(mi[0] + d, mi[1] - 1), (mi[0] + d + dx * .5, mi[1] - L_ * .6), (mi[0] + d + dx + 1.4 * sin(ph), mi[1] - L_)], [3.2, 2.4, .4], 4, 10, .6)          # manche dechiree
    H = (G[0] + '_m', G[1] + 1); q = R(main[0], main[1], a); membre(W, H, m, [(co[0] * .4 + main[0] * .6, co[1] * .4 + main[1] * .6), main], [2.2, 2.6], 1, 10); bille(q, H, m, 1, 0, 1, (3.6, 3.4, 3))
    for k, (b, e) in enumerate(((36, .82), (13, 1), (-11, 1), (-36, .84))):
        b *= ouv; c, z = math.cos(rad(b)), math.sin(rad(b)); n = 1 if k < 2 else -1; P = [(1.6 * c, 2.6 * z), (L * .5 * e * c, L * .55 * e * z + 2), (L * e * c, L * e * z - 1.4)]
        membre(q, H, m, [(x, z_, 2) for x, z_ in P], [1.6, 1.35, .3], 4, 8); x, z_ = P[-1]; plaque(q, H, 'sang4', [(x - 2.6, z_ + 1.6), (x + .6, z_), (x - 2.4, z_ - .4)], 5)
    membre(q, H, m, [(0, -2, 2), (1.6, -5, 2), (4.4, -6.2, 2)], [1.6, 1.3, .3], 4, 8)

def braises(n, f):
    for k in range(n):
        r = f(k, lambda j: hasard(31, k, j))
        if r and r[2] > .6: x, z, s, m = r; plaque(W, ('br%d' % (k % 6), 2), m, [(x, z + s * 1.4), (x + s, z), (x, z - s * 1.4), (x - s, z)], k * .1)

def varehim(b, a, tete, ret, ph, bout, g, d, colere=0, gueule=1, leve=0):
    """b : (x, z) ; a : inclinaison ; g et d : (x, z, angle, ecart) des mains proche et lointaine."""
    c = R(b[0], b[1], a); corps(c, ret, ph, leve); n = c.p(2, 32); t = R(round(n[0] + tete[0]), round(n[1] + tete[1]), 0, .86); capuche(t, ph, bout, colere, gueule)
    griffe(c.p(8, 30), d[:2], d[2], ('bras_l', 7), d[3], 13, d[4] if len(d) > 4 else -1, loin=True, ph=ph + .3); griffe(c.p(-3, 29), g[:2], g[2], ('bras_p', 28), g[3], 14.5, g[4] if len(g) > 4 else -1, ph=ph)

def marche(i, u):
    r = lambda lag: sin(u - lag); bz = round(1.5 * r(0)); b1 = 1.5 * r(.12)
    varehim((0, 1.6 + bz, ), 9, (0, 0), 7 + 1.6 * r(.3), u, (-1 - 1.6 * r(.25), 2.2 * r(.3)), (20 + 2.4 * r(.1), 17.5 + b1 + 1.5 * r(.35), 4 + 11 * r(.3), 1 + .22 * r(.4)), (22 - 2.4 * r(.1), 34 + b1 - 1.5 * r(.35), 2 - 11 * r(.3), 1 - .22 * r(.4)))
    def f(k, h):
        v = (h(1) + u) % 1; return -26 + 44 * h(2) - 6 * v, 4 + 30 * v, 1.9 * math.sin(math.pi * v), ('eclipse2', 'arcane2')[k % 2]
    braises(7, f)

def attaque(i, u):                               # il se cabre, fend l'air des deux griffes, puis revient
    p = [dict(b=(-2, 3), a=-4, tete=(-1, 0), ret=3, bout=(3, 2), g=(-22, 41, -112, 1.25, 1), d=(22, 42, -58, 1.25, -1), gueule=2, leve=2),
         dict(b=(1, 1.6), a=16, tete=(1, -1), ret=10, bout=(-4, 5), g=(24, 21, -8, 1.3, -1), d=(26, 34, 14, 1.3, -1), gueule=2, leve=5),
         dict(b=(1, 1.6), a=17, tete=(1, -1), ret=11, bout=(-3, 2), g=(23, 13, -26, 1.1, -1), d=(27, 24, -10, 1.1, -1), gueule=2, leve=4),
         dict(b=(0, 2), a=10, tete=(0, 0), ret=7, bout=(0, 0), g=(20, 18, 2, .95, -1), d=(22, 33, 4, .95, -1), gueule=1, leve=1)][i]
    varehim(ph=u, colere=1, **p)
    if i in (1, 2):                              # trois entailles de sang
        for k in range(3):
            r = 26 - 5.6 * k; o = (21, 27); a0, a1 = [(72, -30), (20, -58)][i - 1]; G = ('entaille%d' % k, 43); n = 10
            P = [(o[0] + r * math.cos(rad(a0 + (a1 - a0) * j / n)), o[1] + r * 1.12 * math.sin(rad(a0 + (a1 - a0) * j / n))) for j in range(n + 1)]
            w = [2.4, 1.7][i - 1]; membre(W, G, 'eclipse1', P, [max(.3, w * (j / n) ** .7 * (1 if j < n else .2)) for j in range(n + 1)], 2, 8, .4); membre(W, G, 'eclipse3', [(x, z, 3) for x, z in P[3:]], [max(.2, w * .45 * (j / n)) for j in range(3, n + 1)], 2, 6, .4)
    if i == 0: eclat(W, ('eclat', 43), -29, 57, 7, 'white', 'eclipse1'); eclat(W, ('eclat', 43), 31, 57, 7, 'white', 'eclipse1')
debut(112)
anim('marche', 8, marche); anim('attaque', 4, attaque, 110)
fin('varehim', ilot=2)
