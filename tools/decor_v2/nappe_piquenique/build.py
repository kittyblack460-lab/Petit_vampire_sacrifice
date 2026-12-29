# Nappe de pique-nique : vichy rose pale, panier d'osier, livre ouvert. Vue du dessus.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '_planche_v3_sols'))
from commun3 import *
sk.new(px=112, palette=palette(vichy0='C9B5B9', vichy1='B78693', vichy2='935A6D', ourlet='D9CBCE', revers='A87A87', ombre='6E4657', page='D8D0DE', page2='BDB3C9', encre='7D7192', couv='5A3A86')); rnd = random.Random(2); A = math.radians(-9); T = lambda q, s=0: cm.place(q, 0, 0, A)
n = dk.Pile(['vichy0', 'vichy1', 'vichy2', 'ourlet', 'revers', 'ombre', 'herbe1', 'herbe4', 'herbe5']); C = 7; X, Y = 6 * C, 5 * C
onde = lambda x, y: (x + 1.1 * math.sin(y * .16 + 1) * (abs(x) / X) ** 3, y + 1.3 * math.sin(x * .13) * (abs(y) / Y) ** 3)      # bords un peu ondules
bord = [(-X, -Y + 2 * k) for k in range(Y, 0, -1)] + [(-X + 2 * k, -Y) for k in range(X)] + [(X, -Y + 2 * k) for k in range(Y)] + [(X - 2 * k, Y) for k in range(X)]
tour = lambda e: T([(onde(x, y)[0] * (1 + e / X), onde(x, y)[1] * (1 + e / Y)) for x, y in bord]); cm.poly(n, [(x - 1.2, y - 1.8) for x, y in tour(2)], 0, 6); cm.poly(n, tour(1.6), 1, 3)
for i in range(-6, 6):
    for j in range(-5, 5):
        for a in range(2):                                 # carreaux coupes en deux pour suivre l'ondulation
            q = [onde(x, y) for x, y in ((i * C + a * C / 2, j * C), (i * C + (a + 1) * C / 2, j * C), (i * C + (a + 1) * C / 2, j * C + C), (i * C + a * C / 2, j * C + C))]; cm.poly(n, T(q), 2, (i % 2) + (j % 2))
cm.poly(n, T([(X - 17, -Y - 1), (X + 1, -Y + 16), (X - 13, -Y + 13)]), 4, 4); cm.trait(n, T([(X - 17, -Y - 1), (X - 13, -Y + 13), (X + 1, -Y + 16)]), 1.4, 4.5, 3)      # coin replie
nap = n.build('nappe', 'nappe')
# panier : vannerie ovale, anse, pommes et pain
px, py = -17, 8; o = dk.Pile(['ombre']); cm.poly(o, [(px - 2.4 + 18.5 * math.cos(t / 4), py - 3 + 14 * math.sin(t / 4)) for t in range(25)], 5, 0)
v = dk.Pile(['bois1', 'bois2', 'bois3', 'bois4']); N = 26
for k in range(N):
    for r, m in ((1.0, 2), (.86, 3), (.74, 1)):
        a, b = 2 * PI * k / N, 2 * PI * (k + 1) / N; m = m if (k + int(r * 10)) % 2 else max(0, m - 1); s = r - .15; cm.poly(v, [(px + 17.5 * u * math.cos(t), py + 13 * u * math.sin(t)) for u, t in ((s, a), (r, a), (r, b), (s, b))], 8 + r, m)
cm.poly(v, [(px + 11 * math.cos(t / 4), py + 8 * math.sin(t / 4)) for t in range(25)], 7, 0); pan = v.build('panier', 'panier')
pom = [sk.ball('pomme0', (px - 5, py + 2, 10), 3.9, [[[-1, 'tuile2'], [.2, 'tuile3'], [.8, 'tuile4']]], 'panier'), sk.ball('pomme1', (px + 5.5, py - 2, 10), 3.7, [[[-1, 'feuille1'], [.2, 'feuille3'], [.8, 'feuille4']]], 'panier'), sk.ball('pain', (px + 2, py + 4.5, 9), (6.5, 3, 3), [[[-1, 'bois2'], [.2, 'bois4'], [.8, 'cuivre4']]], 'panier', rot=(0, 0, .3))]
anse = dk.limb('anse', [(px + 1, py - 13, 9), (px + .4, py - 6, 17), (px, py, 19), (px + .4, py + 6, 17), (px + 1, py + 13, 9)], [1.6] * 5, 'bois', 'anse')
# livre ouvert, un peu tourne
B = lambda q: cm.place(q, 20, -7, math.radians(14)); l = dk.Pile(['ombre', 'couv', 'page', 'page2', 'encre'])
cm.poly(l, [(x - 1.6, y - 2.4) for x, y in B([(-15, -10.5), (15, -10.5), (15, 10.5), (-15, 10.5)])], 5, 0); cm.poly(l, B([(-15, -10.5), (15, -10.5), (15, 10.5), (-15, 10.5)]), 6, 1)
for s in (-1, 1): cm.poly(l, B([(0, -9), (s * 7, -9.6), (s * 13.4, -8.8), (s * 13.4, 8.8), (s * 7, 9.2), (0, 9)]), 7, 2); cm.poly(l, B([(0, -9), (s * 2.6, -9.2), (s * 2.6, 9.1), (0, 9)]), 7.5, 3 if s < 0 else 2)
cm.trait(l, B([(0, -9), (0, 9)]), 1.5, 8, 4)
for s in (-1, 1):
    for k in range(4 if s < 0 else 2): cm.trait(l, B([(s * 4.4, 5.6 - k * 3.7), (s * (11.4 if k % 3 else 9.6), 5.6 - k * 3.7)]), 1.3, 8, 3)
cr = [cm.pol(3.1, t, (8.2, -4)) for t in [PI * .4 + PI * 1.25 * i / 10 for i in range(11)]]; cm.poly(l, B(cr + [cm.pol(2.7, t, (9.6, -3.6)) for t in [PI * 1.5 - PI * .95 * i / 8 for i in range(9)]]), 8, 4); liv = l.build('livre', 'livre'); o.build('ombres', 'nappe')
h = dk.Pile(['herbe3', 'herbe4', 'herbe5'])
for _ in range(46): x, y = rnd.choice(tour(2)); brin(h, x, y - 4 if y < 0 else y - 6, rnd.uniform(4, 7), 2.7, rnd.gauss(0, .4), 4.8 if y < 0 else .5, rnd.choice((0, 1, 1, 2)))
h.build('herbe', 'nappe'); sk.render(views=('sol',)); sk.done('nappe_piquenique')
