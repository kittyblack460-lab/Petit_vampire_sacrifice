# Socle octogonal de l'autel : marche basse, margelle a ogives gravees, plancher rayonnant et rigoles. Image 0 = froid et eteint, 1 = eveille, le sang coule. Sans bougies.
import math, os, random, sys; sys.path[:0] = [os.environ['SPRITEKIT'], os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '_planche_sols')]
import spritekit as sk, decorkit as dk, commun as cm, bords as bd, autel as au
PI = math.pi; sk.new(px=300, palette=au.PAL); lots = []
def cote(k): a = PI / 2 + k * PI / 4; return lambda s, t: (t * math.cos(a) + s * math.sin(a), t * math.sin(a) - s * math.cos(a))     # t vers l'exterieur, s le long du cote
for eveil in (0, 1):
    rnd = random.Random(3); o = cm.octo
    m = dk.Pile([bd.MARGE, bd.MARCHE, 'pave1', 'ink', *au.SOL]); g = dk.Pile([bd.MARGE, 'pave1', 'pave2', *(('sang1', 'sang2', 'sang3', 'sang4', 'sang0', 'or1') if eveil else ('froid1', 'froid2', 'marge1', 'marge3', 'froid0', 'marge2')), au.SOL[2]])
    for d0, z0, d1, z1, c in ((149, 0, 147.4, 0, 3), (147.4, 1, 145, 4, 1), (145, 4, 131.5, 4, 1), (131.5, 0, 130, 0, 2), (130, 5, 126, 11, 0), (126, 11, 103, 11, 0), (103, 11, 98.5, 5, 0), (98.5, 1, 96.5, 1, 2)): cm.bande(m, o(d0), o(d1), z0, z1, c)
    cm.poly(m, o(96.5), .5, 2)
    for k in range(8):
        f = cote(k); p = bd.Pose(m.mats, f); q = bd.Pose(g.mats, f); T8 = math.tan(PI / 8)
        for s in (-24, 24): p.face([(s - .7, 131, 12), (s + .7, 131, 12), (s + .7, 147, 12), (s - .7, 147, 12)], 2)            # marche : trois pierres par cote
        for s in (-.5, .5): p.face([(2 * s * 132 * T8 - .8, 131, 12), (2 * s * 132 * T8 + .8, 131, 12), (2 * s * 147 * T8 + .8, 147, 12), (2 * s * 147 * T8 - .8, 147, 12)], 2)
        z = 11.5                                           # margelle : rose gravee au milieu, ogives, filets
        for t, w in ((106, 34), (123, 41)): cm.sillon(q, [(-w, t), (w, t)], 2, z)
        for s in (-27, -15, 15, 27): cm.sillon(q, [(s + a, 109 + b) for a, b in dk.arch(9.5, 11.5, spring=4, n=5)], 2, z, 0, True)
        cm.disque(q, 0, 114.5, 7.6, z, 1, 20); cm.disque(q, 0, 114.5, 6.6, z + .1, 7, 20); cm.rose(q, 0, 114.5, 7.6, z + .2, (7, 3, 4), PI / 2, ((1, 5, .56),)); cm.disque(q, 0, 114.5, 1.5, z + 3, 8, 8)
        for s in (-39.5, 39.5): p.face([(s - .7, 103.5, z), (s + .7, 103.5, z), (s * 1.16 + .7, 126, z), (s * 1.16 - .7, 126, z)], 2)
        for a, b in ((p, m), (q, g)):
            for i, fc in enumerate(a.f): b.face([a.v[j] for j in fc], a.m[i])
    for k in range(8):                                     # plancher : dalles rayonnantes, trois rangs
        a0, a1 = PI / 8 + k * PI / 4, PI / 8 + (k + 1) * PI / 4; am = (a0 + a1) / 2
        for r0, r1, c in ((34, 62, k % 2), (63, 94, 1 + k % 2)):
            for b0, b1 in ((a0, am), (am, a1)):
                R = lambda r, a: cm.pol(r / math.cos(a - am), a); j = .7
                f = [R(r1, b0 + j / r1), R(r1, b1 - j / r1), R(r0, b1 - j / r0), R(r0, b0 + j / r0)]; m.slab(cm._haut(f), 1, 4, 1.5, 4 + rnd.choice((c, c, (c + 1) % 3)))
    m.slab(cm.octo(33), 1, 4, 1.6, 5)
    for a in au.ANGLES:                                    # rigoles vers les 8 angles, et socle de chaque bougie
        pts = [cm.pol(r, a + s) for r, s in ((38, 0), (55, .05), (70, -.03), (84, .03), (99, 0))]; cm.trait(g, pts, 5, 5.5, 1); cm.trait(g, pts, 3.2, 5.7, 7); cm.trait(g, pts, 1.7, 5.9, 4)
        x, y = cm.pol(au.BOUGIE, a); cm.disque(m, x, y, 15.2, 12, 2, 8); 
        e = [[cm.pol(r, a + PI / 8 + PI / 4 * i, (x, y)) for i in range(8)] for r in (14, 11, 8)]; cm.bande(m, e[0], e[1], 12.2, 16, 0); cm.poly(m, e[1], 16, 0); cm.sillon(g, e[2], 2, 16.5, 0, True); cm.disque(g, x, y, 5.4, 16.6, 7, 12); cm.disque(g, x, y, 3.8, 16.7, 3, 12)
        v = cm.pol(139.5 / math.cos(PI / 8), a); q = cm.place([(0, -5.5), (5, 0), (0, 5.5), (-5, 0)], *v, a - PI / 2); cm.poly(g, cm.place([(0, -7), (6.4, 0), (0, 7), (-6.4, 0)], *v, a - PI / 2), 12, 1); cm.poly(g, q, 12.1, 3); cm.poly(g, cm.place([(0, 0), (2.4, 0), (0, 3.2), (-2.4, 0)], *v, a - PI / 2), 12.2, 5)
    for r, l in ((36, 4.4), (93.5, 3.6)):                   # deux cercles de rigole
        cm.trait(g, cm.cercle(r) if r < 40 else cm.octo(r - 1), l + 1.4, 5.4, 1, True); cm.trait(g, cm.cercle(r) if r < 40 else cm.octo(r - 1), l, 5.6, 7, True); cm.trait(g, cm.cercle(r) if r < 40 else cm.octo(r - 1), l * .45, 5.8, 4, True)
    for _ in range(26): a, r = rnd.uniform(0, 2 * PI), rnd.choice((rnd.uniform(42, 90), rnd.uniform(134, 143))); cm.mousse(g, rnd, *cm.pol(r, a), rnd.uniform(1, 1.8), 12, 2)
    lots.append([m.build(f'socle{eveil}', 'sol'), g.build(f'gravure{eveil}', 'sol')])
sk.variants(lots); sk.render(frames=range(1, 3), views=('sol',), edges='NSEW'); sk.done('autel_socle')
