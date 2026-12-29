# Morgana, sorciere lunaire et antagoniste principale : 8 animations. Le jeu les fait boucler a 6 images par seconde
# (sauf prepare, qui suit la charge du tir). Corps a la meme place partout ; seuls baton, bras, cape et magie debordent.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'commun_boss'))
from sorciere import *

def lunette(x, z, r, a=60):
    """Petit croissant de magie au-dessus de la paume."""
    croissant(W, ('lunette_o', 40), 'arcane1', x, z, r + 1.2, .5, a, 0); croissant(W, ('lunette_o', 40), 'arcane3', x, z, r - .2, .3, a, 1)

def vol(i, u):                                   # attente en l'air : elle respire, tout suit en retard
    z = [0, 1, 2, 1][i]
    morgana(b=(0, 4 + z, 0), ret=3 + sin(u - .2), ph=u, bat=(24, 28 + [0, 0, 1, 1][i], 3), orbe=dict(r=5.2 + .5 * sin(u), eclair=[0, 5, 9, 5][i]), main=(-18, 24 + z), chev=(4 * sin(u - .3), 0, 1.5 * sin(u - .3)))
    lunette(-23, 34 + z + sin(u + .25), 4.4 + .3 * sin(u))

def sort(i, u):                                  # le baton part vers l'avant, l'orbe eclate dans un cercle magique
    a = [14, 29, 27, 21][i]; x = [21, 19.5, 19.5, 20][i]; z = [34, 32, 32, 33][i]
    c, t, o = morgana(b=(-1, 5, [0, 5, 5, 3][i]), tete=([0, 1, 1, 1][i], 0, [-4, 3, 2, 0][i]), ret=[3, 7, 6.4, 5][i], ph=u, amp=1.1, exp='feu' if i in (1, 2) else 'fixe', chev=([8, 26, 22, 14][i], 1, [2, 7, 6, 4][i]), plie=[0, 3, 3, 2][i],
                      bat=(x, z, a), orbe=dict(r=[5.4, 6.6, 6, 5.6][i], eclair=[8, 15, 12, 9][i]), main=([-20, -23, -23, -21][i], [30, 27, 28, 29][i]))
    r = [0, 1, 1.12, 1.16][i]
    if i: cercle(o[0], o[1], 7 * r, 15 * r, u)
    etincelles(9, 5, lambda k, h: (o[0] + math.cos(TAU * (k / 9 + .05 * i)) * (10 + 3.4 * ((i + k) % 4)) * .62, o[1] + math.sin(TAU * (k / 9 + .05 * i)) * (12 + 3 * ((i + k) % 4)), 1.5 - .25 * ((i + k) % 4), 'arcane3' if k % 2 else 'eclipse2'))

def prepare(i, u):                               # charge : l'energie rouge converge et l'orbe grossit
    r = [5, 6.4, 7.8, 9][i]; hz = [36, 40, 43, 44][i]
    c, t, o = morgana(b=([0, -1, -1, -1][i], [3, 3, 5, 6][i], [0, -2, -3, -4][i]), tete=(0, 0, [0, -3, -5, -7][i]), ret=[3, 2, 1, 0][i], ph=.25 * i, amp=[1, 1.05, 1.15, 1.25][i], exp='fixe' if i < 2 else 'feu', chev=([0, 14, 34, 52][i], [0, 1, 2, 3][i], [0, 3, 6, 9][i]),
                      bat=(24, hz, [5, 7, 8, 8][i]), orbe=dict(mat='eclipse', r=r, eclair=[0, 9, 14, 19][i]), main=([-19, -21, -22, -22][i], [26, 32, 38, 42][i]), chute=6)
    anneau(W, ('charge', 3), 'eclipse1', o[0], o[1], [17, 15, 13, 14.5][i], [1.6, 2, 2.6, 3][i], 0); anneau(W, ('charge', 3), 'eclipse3', o[0], o[1], [17, 15, 13, 14.5][i], [.8, .9, 1.2, 1.4][i], 1, u, u + [.3, .5, .75, 1][i])
    for k in range([4, 6, 8, 8][i]):             # traits de lumiere aspires par l'orbe
        a = TAU * (k / 8 * (2 if i == 0 else 1) + .06 + .03 * i); d0 = [23, 21, 19, 17][i] + 3 * (k % 2); L = [4, 6, 7, 5][i]
        P = [(min(52, max(-52, o[0] + math.cos(a) * d)), min(102, o[1] + math.sin(a) * d)) for d in (d0 + L + 2, d0)]
        if o[1] + math.sin(a) * (d0 + L) < 102 and o[0] + math.cos(a) * (d0 + L) < 53: membre(W, ('trait%d' % k, 4), 'eclipse2' if k % 2 else 'gold_l', P, [.5, 1.7], 1, 6)
    if i: x, z = -28 + [0, 1, 1, 1][i], [0, 36, 43, 47][i]; bille(W, ('braise_m', 41), 'eclipse', x, z, 0, [0, 2.6, 3.4, 4.2][i]); eclat(W, ('braise_e', 42), x, z, [0, 4, 6, 8][i], 'white', 'eclipse3')

def eveil(i, u):                                 # phase 3 : bras leves devant l'eclipse, ailes d'ombre
    z = [0, 1, 2, 1][i]
    c, t, o = morgana(b=(0, 6 + z, 0), ret=1.5 + sin(u), ph=u, amp=1.25, exp='feu', chev=(54 + 6 * sin(u - .2), 2, 8 + 2 * sin(u - .2)), bat=(26, 41 + [0, 0, 1, 1][i], 7), orbe=dict(r=6 + .5 * sin(u), eclair=[7, 10, 12, 10][i]), main=(-24, 44 + z), chute=7, larg=1.1)
    eclipse(0, 71 + z // 2, 23, u); C = R(0, 4 + z)
    for s in (-1, 1): aile(C, ('aile%d' % s, 2), s, 'pourpre', 43, 43, u + (.1 if s > 0 else 0), 'sang2', 'pourpre3', 4, 11)
    x, y = -29, 54 + z; bille(W, ('feu_m', 41), 'eclipse', x, y, 0, 4.6 + .5 * sin(u + .5)); eclat(W, ('feu_e', 42), x, y, [11, 9, 7, 9][i], 'white', 'eclipse3')
    etincelles(10, 9, lambda k, h: ((-1 if k % 2 else 1) * (30 + 18 * h(1)), 10 + (h(2) * 60 + 15 * u * 4) % 60, 1.5 * math.sin(math.pi * min(1, ((h(2) * 60 + 60 * u) % 60) / 60)) + .4, ('eclipse2', 'gold_l', 'arcane2')[k % 3]))

def touchee(i, u):                               # recul, chapeau de travers, eclat rouge
    c, t, o = morgana(b=([-4, -3][i], [6, 5][i], [-9, -6][i]), tete=([-1, 0][i], [1, 0][i], [-13, -8][i]), ret=[-4, -2][i], ph=.3 + .3 * i, amp=1.15, exp='mal', chev=([-16, -8][i], 0, [-15, -9][i]), plie=[-4, -2][i], bat=([23, 23][i], [31, 30][i], [17, 12][i]), orbe=dict(r=4.6), main=([-22, -20][i], [36, 32][i]))
    eclat(W, ('choc', 43), 6, 27, [15, 10][i], 'white', 'eclipse2', 4)
    if not i: eclat(R(6, 27, 45), ('choc', 43), 0, 0, 9, 'white', 'eclipse3', 3)
    etincelles(8, 3, lambda k, h: None if k in (2, 3) else (6 + math.cos(TAU * k / 8 + .1) * (22 + 6 * i + 5 * h(1)), 27 + math.sin(TAU * k / 8 + .1) * (17 + 6 * i + 4 * h(2)), [2.1, 1.5][i], ('eclipse2', 'white', 'gold_l')[k % 3]))

def arrivee(i, u):                               # descente, cape ouverte devant un croissant d'or
    z = [1, 0, 1, 2][i]
    c, t, o = morgana(b=(0, 5 + z, 0), ret=0, ph=u, amp=.95, exp='calme', chev=(30 + 5 * sin(u), 1, 7 + 2 * sin(u)), bat=(24, 29 + z, 4), orbe=dict(r=5.6 + .5 * sin(u), eclair=[8, 11, 8, 5][i]), main=(-20, 30 + z))
    C = R(0, 4 + z)
    for s in (-1, 1): aile(C, ('aile%d' % s, 2), s, 'red', 43, 45, u + (.12 if s > 0 else 0), 'gold', 'wine', 3, 9)
    pleine_lune(0, 68 + z // 2, 27)
    for k in range(9):
        a = rad(-14 + 208 * k / 8); L = 35 + 2.4 * ((k + i) % 2); x, y = math.cos(a), math.sin(a)
        if 68 + L * y < 102: membre(W, ('rayon%d' % k, 0), 'gold_l', [(28 * x, 68 + z // 2 + 28 * y), (L * x, 68 + L * y)], [1.5, .6], 1, 6)

def moquerie(i, u):                              # elle rit et effeuille une rose
    z = [0, 1, 0, 1][i]
    c, t, o = morgana(b=(0, 4 + z, -2), tete=(-1, z, -7 + 3 * z), ret=2.4 + z, ph=u, exp='rit', chev=(4 + 5 * z, 0, 2 * z), plie=-1.5 * z, bat=(24, 28, 5), orbe=dict(r=5.2, eclair=[0, 5, 0, 5][i]), main=(-21, 38 + z), paume=None)
    X, Z = -28, 50 + z; membre(W, ('tige_r', 40), 'vert_d', [(-19, 34 + z), (-23, 41 + z), (X, Z - 2)], [1, 1.1, 1.1], 4, 6); rose(W, ('rose_m', 41), X, Z, 5.4)
    for k in range(4): v = ((i + k * 1.0) % 4) / 4; petale(-31 - 6 * math.sin(TAU * v + k) - 3 * (k % 2), 45 - 36 * v, 2.6, 60 * i + 80 * k, ('red', 'red_l')[k % 2], ('petale%d' % k, 43))

def defaite(i, u):                               # elle s'efface en petales et en eclats de lune, du bas vers le haut
    c, t, o = morgana(b=(0, [4, 5, 7, 9][i], [0, -2, -3, -4][i]), tete=(0, [0, 0, 0, 1][i], [-3, -5, -7, -9][i]), ret=[2, 0, -1, -2][i], ph=.25 * i, amp=1.05, exp='mal' if i == 0 else 'clos', chev=([6, 18, 32, 46][i], [0, 1, 2, 3][i], [2, 5, 9, 12][i]), bat=([24, 25, 27, 29][i], [29, 30, 33, 36][i], [6, 10, 15, 20][i]), orbe=dict(r=[4.6, 4, 3.2, 2.4][i], eclair=[0, 6, 9, 12][i]), main=([-20, -21, -22, -23][i], [30, 34, 38, 42][i]))
    s = [8, 20, 31, 60][i]; trous(lambda x, z: z < s + 6 * math.sin(x * .19 + i) + [18, 18, 14, 20][i] * (hasard(int(x // 3) + 90, int(z // 3)) - .5), 3)
    for k in range([14, 26, 36, 40][i]):         # colonne de petales qui tourne et monte
        h = lambda j: hasard(17, k, j); v = (k + .5) / 40 if i == 3 else (k + .5) / [14, 26, 36, 40][i]; a = TAU * (v * 2.6 + .25 * i + .12 * h(1)); z = 6 + v * (s + [10, 14, 20, 30][i]) + 4 * h(2); x = (17 + 9 * h(3)) * math.cos(a) * (1.1 - .3 * v); m = ('red', 'red_l', 'red', 'arcane2', 'gold_l')[k % 5]
        if z > 99 or (i < 3 and abs(x - 1) < 14 and s < z < 60): continue
        G = ('pet%d' % (k % 10), 45 if math.sin(a) < 0 else 46)
        petale(x, z, 2.7 + 1.5 * h(5), 360 * h(6) + 70 * i, m, G) if k % 5 != 3 else eclat(W, ('ecl%d' % (k % 8), 45), x, z, 5, 'white', 'arcane2')
ECH[0] = .97
debut(112)
for n, k, f, ms in (('vol', 4, vol, 166), ('sort', 4, sort, 120), ('prepare', 4, prepare, 170), ('eveil', 4, eveil, 166), ('touchee', 2, touchee, 120), ('arrivee', 4, arrivee, 166), ('moquerie', 4, moquerie, 166), ('defaite', 4, defaite, 240)): anim(n, k, f, ms)
fin('morgana', ilot=2)
