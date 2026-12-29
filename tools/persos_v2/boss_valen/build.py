# Valen, chasseur-chef masque : chapeau immense, manteau d'acier, deux grandes lames d'argent trempees de lune.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'commun_boss'))
from humain import *
ECH[0] = 1.13

def lame(t, G, L=30, lueur=0):
    """Sabre d'argent, poignee a l'origine, pointe vers +x, tranchant vers le bas."""
    bombe(t, G, 'acier', [(4, 3), (L * .55, 4.2), (L * .86, 3), (L, -2.4), (L * .8, -3), (L * .5, -3.4), (4, -2.8)], 0, 2, False)
    plaque(t, G, 'astral2', [(5, -1), (L * .5, -1.4), (L * .82, -1), (L, -2.4), (L * .8, -3.2), (L * .5, -3.6), (4, -3)], 3); membre(t, G, 'white', [(6, 2.6, 4), (L * .55, 3.4, 4), (L * .84, 2.2, 4)], [.7, .8, .5], 4, 6)
    membre(t, G, 'gold', [(3.4, 5.4, 2), (3, 0, 3), (3.4, -5, 2)], [1.2, 1.8, 1.2], 4, 8); bille(t, G, 'astral', 3, 0, 5, 1.7); membre(t, G, 'cuir', [(-5, 0), (2.4, 0)], [1.5, 1.5], 1, 8); bille(t, G, 'gold', -5.6, 0, 0, 1.9)
    if lueur: eclat(t, ('eclat', 43), L - 1, -1, lueur, 'white', 'astral2')

def epauliere(t, s, G):
    bille(t, G, 'acier', 0, 0, 0, (7.4, 6.2, 7), s * 14); membre(t, G, 'gold', [(-6.4, -2.6, 4), (0, -5.2, 7), (6.4, -2.6, 4)], [1.1, 1.3, 1.1], 5, 8); pointes(t, G, 'acier', [(s * 2, 4), (s * 5, 2)], [6, 5], 2.6, lambda i: 90 - s * (24 + 26 * i))

def masque(t):
    """Masque d'argent grave d'une croix, sous le chapeau."""
    T = ('tete', 18); bombe(t, T, 'acier', [(-11, 18), (-11, 6), (-7, -1), (4, -3), (11, 1), (13, 7), (13, 18)], 6, 8, False, (2, 8))
    plaque(t, T, 'acier0', [(-11, 18), (-11, 13.6), (13, 13.6), (13, 18)], 15); plaque(t, T, 'acier1', [(-11, 13.8), (-11, 12.6), (13, 12.6), (13, 13.8)], 15)
    plaque(t, T, 'vide', [(-9, 14.6), (-8, 7.4), (-3, 5.4), (2, 6.4), (2.8, 14.6)], 16); plaque(t, T, 'vide', [(5.4, 14.6), (5.8, 6.4), (9, 5.6), (12, 7.4), (12.6, 14.6)], 16)
    co = dict(A='astral1', B='astral2', C='astral3', V='ink')
    motif(t, T, ['AA......', 'ABBA....', '.ACCBAA.', '..ACCCBA', '...AAAA.'], -7.4, 13.4, co, 17); motif(t, T, ['....AA', '..ABBA', 'AACCBA', 'BCCCA.', '.AAA..'], 5.8, 13.4, co, 17)

def valen(b, pieds, g, d, ph, tete_=(0, 0, 0), ouv=3, ret=3, vent=1, regard=0, L=30, lueurs=(0, 0), leve=0, dg=32):
    """g, d : mains proche et lointaine (x, z, angle de la lame)."""
    c = R(b[0], b[1], b[2]); (xp, zp, ap), (xl, zl, al) = pieds
    jambe(('jambe_loin', 4), R(b[0], b[1]).p(3, 3), xl, zl + 1, al, 'acier_loin'); jambe(('jambe', 6), R(b[0], b[1]).p(-3, 3), xp, zp, ap, 'acier')
    manteau(c, ouv, ret, ph, 'acier', 'gold', 1.15); torse(c, 'acier', True); plaque(c, ('tabard', 16), 'red', [(1, 0), (6.6, 0), (7.6 - ret * .5, -12), (4 - ret * .6, -12.6 + .6 * sin(ph)), (-.4 - ret * .6, -12)], 14)
    t = R(tete_[0] + 1, 15.5 + tete_[1], tete_[2], 1, c); tete(t, True, regard, vent, ph); masque(t)
    D, N = R(*d), R(*g); lame(D, ('lame_l', 10), L, lueurs[1]); bras(c.p(9, 12), D.p(0, 0), 'acier', ('bras_l', 12), -1); epauliere(c.p(0, 0) and R(11.4, 14, 0, .84, c), 1, ('ep_l', 17))
    lame(N, ('lame', 30), L, lueurs[0]); bras(c.p(-8, 12), N.p(0, 0), 'acier', ('bras', dg), 1); epauliere(R(-9.6, 13.4, 0, 1, c), -1, ('ep', dg + 1))

def marche(i, _):
    f = lambda t, k: t[(i + k) % 8]; r = REBOND[i % 4]; r1 = REBOND[(i - 1) % 4]; bal = math.cos(TAU * i / 8); b1 = math.cos(TAU * (i - 1) / 8)
    valen((-1, 15 + r, 6 + .8 * abs(bal)), ((f(PIED_X, 4), f(PIED_Z, 4), f(PIED_A, 4)), (f(PIED_X, 0), f(PIED_Z, 0), f(PIED_A, 0))), (-16.6 - 1.6 * bal, 12.6 + r1, -113 + 6 * b1), (18 + 1.2 * bal, 17 + r1, -64 - 6 * b1), i / 8, (0, (r1 - r) * .55, -3 + r1 - r), 3 + 2 * abs(b1), 4.5 + 1.2 * b1, L=25)

def attaque(i, _):                               # les lames se croisent en arriere, puis fauchent en croissant de lune
    P = ((-13, 0, 0), (10, 0, 0))
    if i == 0: valen((-4, 13, -7), P, (-15, 32, -128), (12, 36, -112), 0, (0, -.5, -2), 6, 0, 1, 1, 30, (7, 7), 3, 38)
    if i == 1: valen((0, 12.5, 11), P, (20, 21, 12), (22, 31, -22), .25, (1, -1.6, 0), 8, 7, 4, 1, 26, (0, 0), 4, 38)
    if i == 2: valen((0, 12.5, 12), P, (19, 15, 16), (23, 24, -2), .5, (1, -1.6, 0), 8, 8, 3.4, 1, 26, (5, 8), 4, 38)
    if i == 3: valen((-2, 14, 5), ((-10, 0, 0), (9, 0, 0)), (-16, 13, -108), (20, 19, -30), .75, (0, -.5, 0), 5, 5, 2, 0, 24, (0, 0), 1, 38)
    if i in (1, 2):
        n = 14
        for q, (r, a0, a1, w) in enumerate(((44, 92, -36, 4.4), (35, 74, -50, 2.8)) if i == 1 else ((44, 10, -46, 3), (35, -4, -58, 2))):
            Q = [(7 + r * math.cos(rad(a0 + (a1 - a0) * j / n)), 26 + r * .82 * math.sin(rad(a0 + (a1 - a0) * j / n))) for j in range(n + 1)]
            for m, e, h in (('astral1', 1, 0), ('astral2', .7, 4), ('white', .36, 8)): membre(W, ('arc%d' % q, 42 + q), m, [(x, z, h) for x, z in Q], [max(.2, w * e * math.sin(math.pi * min(1, (j / n) ** .6 * .97))) for j in range(n + 1)], 2, 8, .3)
debut(144)
anim('marche', 8, marche); anim('attaque', 4, attaque, 110)
fin('boss_valen')
