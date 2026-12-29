# Cercle des noeuds rituels autour de l'autel, trois rangs : runique (4 pointes), majeur (8 petales), eclipse (8 fleches et 8 fleurons). Tourne : aucun cote eclaire.
import math, os, random, sys; sys.path[:0] = [os.environ['SPRITEKIT'], os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '_planche_sols')]
import spritekit as sk, decorkit as dk, commun as cm, autel as au
PI = math.pi; sk.new(px=112, palette=au.PAL); lots = []
TONS = [dict(f='sang0', a='sang2', b='sang4', c='or2'), dict(f='or0', a='or1', b='or2', c='ivoire'), dict(f='arcane0', a='arcane1', b='or2', c='arcane3')]      # runique (sang), majeur (or), eclipse (violet et or)
for rang, T in enumerate(TONS):
    p = dk.Pile([T['f'], T['a'], T['b'], T['c'], 'sang1', 'sang3']); R, Q = 41, 31.5
    if rang:
        for dec, c in ((0, 5 if rang == 2 else 1), (PI, 2)): o = au.onde((R + Q) / 2, 3.2, 8 if rang == 2 else 6, dec, 1.6); cm.trait(p, o, 1.6, 2 + (c == 2) * .3, c, True)
    cm.trait(p, cm.cercle(R), 4.4, 3, 0, True); cm.trait(p, cm.cercle(R), 2.2, 3.2, 1 if rang < 1 else 2, True); cm.trait(p, cm.cercle(Q), 3.2, 3, 0, True); cm.trait(p, cm.cercle(Q), 1.6, 3.2, 2 if rang < 1 else 1, True)
    n = (4, 8, 8)[rang]
    for k in range(n * (2 if rang != 1 else 1)):
        m = n * (2 if rang != 1 else 1); a = PI / 2 + 2 * PI * k / m; x, y = cm.pol(R, a); t = a - PI / 2
        if rang == 1: q = dk.arch(14, 12.5, spring=1.5, n=5); cm.trait(p, cm.place(q, x, y, t), 3.4, 4, 0, True); cm.trait(p, cm.place(q, x, y, t), 1.6, 4.2, 1, True); cm.disque(p, *cm.pol(R + 5, a), 1.7, 4.4, 3, 8)
        elif k % 2 == 0: cm.poly(p, cm.place(au.fleche(12, 14.5), x, y, t), 4, 0); cm.poly(p, cm.place(au.fleche(8.4, 12.5), x, y, t), 4.2, 1); cm.poly(p, cm.place([(-1.7, 1), (1.7, 1), (0, 10)], x, y, t), 4.4, 3)
        elif rang == 0:
            u, v = cm.pol((R + Q) / 2, a); q = [(0, -7), (5.4, 0), (0, 7), (-5.4, 0)]
            for s, c, h in ((1.15, 0, 4), (.86, 1, 4.2), (.45, 3, 4.4)): cm.poly(p, cm.place(q, u, v, t, s), h, c)
        else: cm.poly(p, cm.place([(-4, 0), (4, 0), (0, 9)], x, y, t), 4, 4); cm.poly(p, cm.place([(-2, 1), (2, 1), (0, 6)], x, y, t), 4.2, 5)
        if rang != 1 and k % 2 == 0: u, v = cm.pol(R, a); cm.disque(p, u, v, 3, 5, 0, 10); cm.disque(p, u, v, 1.8, 5.2, 3, 8)
    lots.append([p.build(f'noeud{rang}', 'sol')])
sk.variants(lots); sk.render(frames=range(1, 4), views=('sol',), edges='NSEW'); sk.done('autel_noeud')
