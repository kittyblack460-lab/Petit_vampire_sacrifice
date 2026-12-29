# Avatar de l'aube, seraphin d'or et de rose : six ailes, masque serein, rosace de lumiere. Il plane, ses ailes battent en cascade.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'commun_boss'))
from saints import *
CO_A = dict(CO_OR, P='skin_m', O='skin_m', N='skin_m', B='rose_j', S='gold', W='ivoire2')

def rosace(x, z, r, ph, k=1.0):
    """Halo gothique : anneau d'or, huit pointes, petales roses, qui tourne d'une pointe par boucle."""
    G = ('rosace', 2)
    for j in range(8):
        a = TAU * (j + ph) / 8; L = (8.5 if j % 2 == 0 else 5.5) * k; c, s = math.cos(a), math.sin(a); e = 2.4
        plaque(W, G, 'gold_l', [(x + r * c - e * s, z + r * s + e * c), (x + (r + L) * c, z + (r + L) * s), (x + r * c + e * s, z + r * s - e * c)], 0)
    anneau(W, G, 'gold', x, z, r, 3.4, 1); anneau(W, G, 'flamme4', x, z, r + .3, 1.3, 2); disque(W, G, 'rosee1', x, z, r - 1.8, -1)
    for j in range(8): a = TAU * (j + .5 - ph) / 8; disque(W, G, 'rosee3', x + (r - 5) * math.cos(a), z + (r - 5) * math.sin(a), 2.7, 0, 12)

def casque(t, ph):
    C = ('casque', 26); bombe(t, C, 'soleil', [(-13.6, 9), (-14.6, 17), (-10, 25), (0, 29), (9.6, 25), (14.4, 17), (14, 9), (11.6, 16), (6, 18.6), (3, 15.4), (0, 18.6), (-7, 17)], 4, 9, False, (0, 20))
    for s in (-1, 1): bombe(t, ('ailette%d' % s, 27 if s < 0 else 25), 'ivoire', [(s * 11, 13), (s * 15, 19), (s * 20, 29 + sin(ph)), (s * 15.6, 25), (s * 12, 23), (s * 9.6, 18)], 6, 2, False)
    bombe(t, ('cimier', 28), 'flamme', [(1, 21), (-1.6, 26), (2, 42 + .8 * sin(ph)), (5.4, 26), (3.4, 21)], 14, 2, False); bille(t, ('cimier', 28), 'sang', 2.6, 22, 17, (2.2, 2.7, 1.2))

def avatar(z, ph, a1, a2, a3, L, mains, exp='clos', bras_l=(8, 8), k_halo=1.0, bat=5, ret=0, a=0, eclairs=0, tete=0, r=17.5):
    c = R(0, z, a)
    for s in (-1, 1):
        d = .06 if s > 0 else 0; x, y = c.p(s * 6, 25)
        ailes(x, y + 5, s, a1[0], a1[1], L * 1.25, ph + d, 4.1, 5, ('rosee', 'soleil'), 'ah', 7, 2, bat=bat); ailes(x, y, s, a2[0], a2[1], L * .98, ph + d - .12, 3.9, 4, ('rosee', 'soleil'), 'am', 5, 12, bat=bat); ailes(x - s * 1.5, y - 6, s, a3[0], a3[1], L, ph + d - .24, 3.9, 4, ('rosee', 'soleil'), 'ab', 3, 10, bat=bat)
    G = ('traine', 10)                                   # pointes de lumiere sous l'ourlet
    for x, h, w in ((-6, 8, 3), (0, 12, 3.6), (6, 8.4, 3)): bombe(c, G, 'flamme', [(x - w, 4), (x + w, 4), (x - ret * .6 + .8 * sin(ph + x * .1), 4 - h)], 0, 2, False)
    robe(c, ret, ph, .62, 'ivoire', 'gold', 'rosee'); q = c.p(2.4, 25); croix_pointue(R(*q), ('buste', 16), 'gold', 0, 0, 7.6, 12, 2.2); bille(R(*q), ('buste', 16), 'flamme', 0, 0, 14, 2.2)
    n = c.p(1, 29.5); t = R(round(n[0]), round(n[1] + tete)); rosace(t.x + .5, t.z + 16, r, ph, k_halo)
    visage(t, exp, ('tete', 22), CO_A, 'P'); motif(t, ('tete', 22), ['.r.', 'rrr', '.r.'], 1, 18, dict(r='levre'), 16); casque(t, ph)
    (x, y), (u, v) = mains
    manche(c.p(9, 29), c.p(u, v), ('m_d', 11), -1, bras_l, .8, 3, 'ouverte', ph, 'soleil', 'gold', 'ivoire'); manche(c.p(-9, 29), c.p(x, y), ('m_g', 29), 1, bras_l, .85, 3, 'ouverte', ph, 'soleil', 'gold', 'ivoire')
    if eclairs:
        for X, Y in (c.p(x, y + 8), c.p(u, v + 8)): bille(W, ('orbe', 40), 'flamme', X, Y, 0, 3.2); eclat(W, ('eclat', 41), X, Y, eclairs, 'white', 'flamme3')
    return c, t

def marche(i, u):
    z = round(1.6 * sin(u)); avatar(6 + z, u, (54, 22), (-4, -26), (-44, -74), 25, ((-15, 16 + .8 * sin(u - .2)), (16, 17 + .8 * sin(u - .25))), ret=1.6 + .6 * sin(u - .2), bat=8, k_halo=.8, r=17, a=2)
    etincelles(6, 21, lambda k, h: (-26 + 52 * h(1), 6 + 12 * ((h(2) + u) % 1), 1.7 * math.sin(math.pi * ((h(2) + u) % 1)), ('gold_l', 'rosee3')[k % 2]))

def attaque(i, u):                               # jugement : ailes grandes ouvertes, la rosace s'embrase, des rayons tombent
    if i == 0: avatar(5, 0, (56, 26), (2, -28), (-56, -88), 25, ((-9, 26), (11, 26)), 'clos', k_halo=.7, bat=0, r=16)
    if i == 1: avatar(9, .1, (84, 46), (24, -10), (-36, -72), 36, ((-22, 42), (23, 42)), 'feu', (9, 9), 1.2, 0, 0, 0, 9, r=20)
    if i == 2: avatar(10, .25, (87, 48), (27, -8), (-34, -72), 40, ((-23, 45), (24, 45)), 'feu', (9, 10), 1.6, 0, 0, 0, 13, r=22)
    if i == 3: avatar(7, .5, (76, 42), (18, -16), (-42, -76), 30, ((-18, 28), (19, 28)), 'clos', (8, 8), 1, 0, r=18)
    if i in (1, 2):                              # lances de lumiere plantees devant et derriere
        for k, x in enumerate((-49, 49)):
            h = 26 if i == 1 else 7 * (k // 2) + 1; G = ('jug%d' % k, 43)
            for m, e, d in (('flamme2', 1, 0), ('flamme4', .5, 3)): bombe(W, G, m, [(x, h), (x + 4.4 * e, h + 9), (x + 3.6 * e, h + 38), (x - 3.6 * e, h + 38), (x - 4.4 * e, h + 9)], d, 1, False)
            membre(W, G, 'gold', [(x - 8, h + 40, 4), (x, h + 37.6, 5), (x + 8, h + 40, 4)], [1, 2, 1], 4, 8); membre(W, G, 'gold', [(x, h + 38, 4), (x, h + 47, 4)], [1.7, 1.7], 1, 8); bille(W, G, 'sang', x, h + 48, 5, 2.4)
            if i == 2: rayons(x, 3, 4, 9, 6, .5, ('imp%d' % k, 44), 'flamme3', 1.4, 0, 180)
debut(144)
anim('marche', 8, marche); anim('attaque', 4, attaque, 110)
fin('boss_avatar', ilot=2)
