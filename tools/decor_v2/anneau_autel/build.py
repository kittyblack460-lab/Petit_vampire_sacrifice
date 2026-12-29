# Grand anneau de pierre autour de l'autel : dalles rayonnantes, rigole de sang, couronne de runes gravees, moulure. Quarts NE NO SE SO, l'autel au coin interieur.
import math, os, random, sys; sys.path[:0] = [os.environ['SPRITEKIT'], os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '_planche_sols')]
import spritekit as sk, decorkit as dk, commun as cm, bords as bd
sk.new(px=256, palette=bd.PAL); rnd = random.Random(8); PI = math.pi; tout = sk.empty('ANNEAU')
def voussoir(p, r0, r1, a0, a1, z, mat, jeu=.8, b=1.6, bouts=1): p.slab(cm.arc(r1, a0 + jeu / r1, a1 - jeu / r1, pas=4) + cm.arc(r0, a1 - jeu / r0, a0 + jeu / r0, pas=4), z, z + 3.5, b, mat, (rnd.uniform(-.015, .015), rnd.uniform(-.015, .015)))
fond = dk.Pile(['pave2', 'lie0', 'lie1']); cm.couronne(fond, 0, 249, 0, 0); cm.couronne(fond, 196, 206, .5, 1); cm.couronne(fond, 199, 202.5, .8, 2)
d = dk.Pile(['dalle_a', 'dalle_b', 'dalle_c', bd.MARCHE, bd.MARGE]); g = dk.Pile(['dalle_b', 'pave1', 'pave3', 'lie1', 'lie2', 'lie3', bd.MARCHE, 'marge3'])
N = 32
for k in range(N):                                         # dalles rayonnantes : deux rangs a joints croises
    a = 2 * PI * k / N; e = 2 * PI / N
    voussoir(d, 138, 172, a - e / 2, a + e / 2, 1, rnd.choice((0, 1, 1, 2))); voussoir(d, 173.5, 195, a, a + e, 1, rnd.choice((0, 0, 1, 2)))
n = 24; e = 2 * PI / n
for k in range(n):                                         # couronne de runes ; aux 8 directions, une cle a losange
    a = PI / 2 + e * k; cle = k % 3 == 0; voussoir(d, 206, 234, a - e / 2, a + e / 2, 3, 3)
    x, y = cm.pol(220, a); t = a - PI / 2; z = 7.5
    if cle:
        cm.poly(g, cm.place([(0, -10), (7, 0), (0, 10), (-7, 0)], x, y, t), z, 3); cm.sillon(g, cm.place([(0, -10), (7, 0), (0, 10), (-7, 0)], x, y, t), 2.4, z + .2, 6, True); cm.poly(g, cm.place([(0, -4.5), (3, 0), (0, 4.5), (-3, 0)], x, y, t), z + .3, 5)
        for s in (-1, 1): cm.sillon(g, cm.place(dk.arch(9, 17, spring=5, n=5), *cm.pol(212.5, a + s * 17 / 220), t), 2, z, 6, True)
    else:
        for tr in cm.rune(k * 7 // 3, x, y, t, 7.5): cm.sillon(g, tr, 4.2, z, 6); cm.trait(g, tr, 1.9, z + 3, 5)
        for s in (-1, 1): cm.disque(g, *cm.pol(220, a + s * 17 / 220), 1.5, z, 2, 8)
for r0, r1, z0, z1 in ((235, 238, 3, 8), (238, 243.5, 8, 8), (243.5, 247, 8, 2)):
    cm.couronne(d, r0, r1, z0, 4, z1=z1, n=240)
for k in range(48):
    a = 2 * PI * (k + .5) / 48; cm.trait(g, [cm.pol(235, a), cm.pol(247, a)], 1.4, 9, 1)
for _ in range(60):                                        # usure
    a, r = rnd.uniform(0, 2 * PI), rnd.choice((rnd.uniform(152, 194), rnd.uniform(208, 232))); cm.mousse(g, rnd, *cm.pol(r, a), rnd.uniform(1, 2), 6.5, 2)
for _ in range(9): a = rnd.uniform(0, 2 * PI); cm.fissure(g, rnd, *cm.pol(rnd.uniform(160, 176), a), a + rnd.uniform(-.4, .4), rnd.uniform(14, 24), 6, 0)
v = dk.Pile(['herbe2', 'herbe3', 'herbe4'])
for _ in range(46): a = rnd.choice((.5, 2.2, 3.7, 5.2)) + rnd.gauss(0, .28); cm.mousse(v, rnd, *cm.pol(rnd.choice((248.5, 248.5, 234.5, 172.5)), a), rnd.uniform(1.2, 2.6), 10, rnd.choice((0, 1, 2)))
for nom, p in (('fond', fond), ('dalles', d), ('gravures', g), ('mousse', v)): p.build(nom, 'sol', tout)
for f, (x, y) in enumerate(((-128, -128), (128, -128), (-128, 128), (128, 128)), 1): sk.key(tout, f, location=(x, y, 0))
sk.render(frames=range(1, 5), views=('sol',), edges='NSEW'); sk.done('anneau_autel')
