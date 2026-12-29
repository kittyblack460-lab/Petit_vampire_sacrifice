# Medaillons de pierre devant les batiments : livre (bibliotheque), croissant de lune (cafe), rose (sororite), etoile (observatoire). Meme pierre que la margelle de la place.
import math, os, random, sys; sys.path[:0] = [os.environ['SPRITEKIT'], os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '_planche_sols')]
import spritekit as sk, decorkit as dk, commun as cm, bords as bd, autel as au
PI = math.pi; sk.new(px=144, palette=au.PAL); lots = []
def bloc(m, pts, z, h, b, mat): m.slab(cm._haut(pts), z, z + h, b, mat)
for v in range(4):
    rnd = random.Random(50 + v); m = dk.Pile([bd.MARGE, bd.MARCHE, 'pave1', 'dalle_a', 'dalle_b', 'dalle_c', 'lie1', 'lie2', 'lie3', 'statue', 'pave2', 'statue1', 'statue2', 'statue3', 'tuile3'])
    cm.couronne(m, 0, 71, 0, 2); cm.couronne(m, 69, 66, 1, 0, z1=6); cm.couronne(m, 60, 66, 6, 0); cm.couronne(m, 60, 57.5, 6, 0, z1=1)
    for k in range(16): a = PI * (k + .5) / 8; cm.trait(m, [cm.pol(57, a), cm.pol(70, a)], 1.4, 7, 2)
    for k in range(12):                                    # rang de pierres a ogives
        a, e = PI / 2 + k * PI / 6, PI / 12; j = .8; bloc(m, cm.arc(55.5, a - e + j / 55, a + e - j / 55, pas=4) + cm.arc(38, a + e - j / 38, a - e + j / 38, pas=4), 1, 3.5, 1.5, rnd.choice((3, 4, 4, 5)))
        x, y = cm.pol(40.5, a); cm.sillon(m, cm.place(dk.arch(10, 12.5, spring=4, n=5), x, y, a - PI / 2), 2, 5, 1, True)
    cm.couronne(m, 0, 36, 1, 6); cm.trait(m, cm.cercle(35), 2.6, 2, 7, True); cm.sillon(m, cm.cercle(37.3), 2.4, 5, 0, True)
    if v == 0:                                             # livre ouvert : deux pages en pente, tranche, signet
        for s in (-1, 1):
            f = [(0, -15), (s * 12, -17.5), (s * 24, -14.5), (s * 24, 13.5), (s * 12, 16.5), (0, 14)]; cm.poly(m, cm.place(f, 0, 0, 0, 1.1), 3, 2); f = cm._haut(f); c = [(x, y, 6 + 2.6 * math.sin(abs(x) / 24 * PI)) for x, y in f]; m.face(c, 9)
            for t in (-8.5, -2.5, 3.5, 9): cm.trait(m, [(s * 5, t), (s * 12, t - 1.6 + .8), (s * 20, t + .4)], 1.7, 9, 1)
        cm.trait(m, [(0, -15), (0, 14)], 2, 9.5, 2); cm.poly(m, [(-1.8, -14), (1.8, -14), (1.8, -26), (0, -23), (-1.8, -26)], 9.6, 8)
    elif v == 1:
        e, i = au.croissant(3, 0, 23, PI / 5); L = cm._haut(e + i); cm.poly(m, dk.inset(L, -1.6), 3, 2); n = len(e)
        for k, c in ((0, 9),): 
            mid = [((e[j][0] + i[min(16, max(0, round((n - 1 - j) / (n - 1) * 16)))][0]) / 2, (e[j][1] + i[min(16, max(0, round((n - 1 - j) / (n - 1) * 16)))][1]) / 2) for j in range(n)]
            for j in range(n - 1):
                u, w = (i[min(16, max(0, round((n - 1 - q) / (n - 1) * 16)))] for q in (j, j + 1)); m.face(cm._haut([(*e[j], 4), (*e[j + 1], 4), (*mid[j + 1], 8.5), (*mid[j], 8.5)]), c); m.face(cm._haut([(*mid[j], 8.5), (*mid[j + 1], 8.5), (*w, 4), (*u, 4)]), c)
        for x, y, r in ((17, 12, 6.5), (24, -5, 4), (7, -1, 4)): f = [cm.pol(r if k % 2 == 0 else r * .34, PI / 2 + k * PI / 4, (x, y)) for k in range(8)]; cm.poly(m, f, 6, 9)
    elif v == 2:
        for k in range(5):                                 # rose : feuilles, puis petales
            a = -PI / 2 + k * 2 * PI / 5; q = [(-5.5, 16), (0, 14), (5.5, 16), (7, 24), (0, 32), (-7, 24)]; f = cm._haut(cm.place(q, 0, 0, a - PI / 2)); cm.poly(m, dk.inset(f, -1.2), 3, 2); m.slab(f, 3.2, 6, 2.6, 14)
        cm.disque(m, 0, 0, 24, 6.5, 2, 30); cm.rose(m, 0, 0, 25, 7, (11, 12, 13), PI / 2, ((1, 5, .62), (.6, 5, .6))); cm.disque(m, 0, 0, 4.4, 12, 11, 12); cm.disque(m, 0, 0, 2.8, 12.2, 8, 10)
    else:
        for tour, R, r in ((PI / 8, 22, 8), (0, 31, 7.5)):      # etoile a huit branches, facettes claires et sombres
            P = [cm.pol(R if k % 2 == 0 else r, PI / 2 + tour * 2 + k * PI / (4 if R == 31 else 4), (0, 0)) for k in range(8)]; z = 4 if R == 22 else 6; cm.poly(m, dk.inset(cm._haut(P), -1.5), z - .6, 2)
            for k in range(8): m.face(cm._haut([(*P[k], z), (*P[(k + 1) % 8], z), (0, 0, z + 8)]), 9)
        cm.disque(m, 0, 0, 3.6, 16, 7, 12); cm.disque(m, 0, 0, 2.2, 16.2, 8, 10)
    for _ in range(12): a, r = rnd.uniform(0, 2 * PI), rnd.choice((rnd.uniform(40, 54), rnd.uniform(60, 66))); cm.mousse(m, rnd, *cm.pol(r, a), rnd.uniform(1, 1.7), 8, 10)
    for _ in range(2): a = rnd.uniform(0, 2 * PI); cm.fissure(m, rnd, *cm.pol(39, a), a, 16, 6, 3)
    h = dk.Pile(['herbe2', 'herbe3', 'herbe5'])
    for _ in range(14): a = rnd.choice((1, 3.4, 5.1)) + rnd.gauss(0, .3); cm.mousse(h, rnd, *cm.pol(rnd.choice((69.5, 56.8)), a), rnd.uniform(1.2, 2.4), 9, rnd.choice((0, 1, 2)))
    lots.append([m.build(f'medaillon{v}', 'sol'), h.build(f'mousse{v}', 'sol')])
sk.variants(lots); sk.render(frames=range(1, 5), views=('sol',), edges='NSEW'); sk.done('medaillon')
