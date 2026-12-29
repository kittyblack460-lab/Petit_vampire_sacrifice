# Sceau de l'autel, qui tourne : deux cercles, couronne de runes, etoile a cinq branches entrelacee, rose au centre. Aucun cote eclaire. Image 0 = calme, 1 = rituel.
import math, os, sys; sys.path[:0] = [os.environ['SPRITEKIT'], os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '_planche_sols')]
import spritekit as sk, decorkit as dk, commun as cm, autel as au
PI = math.pi; sk.new(px=300, palette=au.PAL); lots = []
for rituel in (0, 1):
    p = dk.Pile(['sol0', 'sang1', 'sang2', 'sang3', 'sang4', 'lie0'] if not rituel else ['sang0', 'sang2', 'sang3', 'or2', 'ivoire', 'sang0']); cadre = ferme = None
    def ligne(pts, l, z, ferme=False, vif=0):               # trait grave : fond sombre, rouge, filet clair
        cm.trait(p, pts, l + 2.6, z, 0, ferme); cm.trait(p, pts, l, z + .3, 2 if not vif else 3, ferme); 
        if l > 3: cm.trait(p, pts, l * .34, z + .5, 3 if not vif else 4, ferme)
    ligne(cm.cercle(91), 4, 1, True); ligne(cm.cercle(70), 3, 1, True)
    S = [cm.pol(70, PI / 2 + k * 4 * PI / 5) for k in range(5)]
    for k in range(5):                                     # branches entrelacees : dessus, dessous
        a, b = S[k], S[(k + 1) % 5]; L = lambda t: (a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t)
        for i, (t0, t1) in enumerate(((0, .5), (.5, 1))): ligne([L(t0), L(t1)], 5, 3 + 2 * i)
    n = 15
    for k in range(n):                                     # runes entre les deux cercles
        a = PI / 2 + 2 * PI * (k + .5) / n; x, y = cm.pol(80.5, a)
        if k % 3 == 1: cm.poly(p, cm.place([(0, -6), (3.6, 0), (0, 6), (-3.6, 0)], x, y, a - PI / 2), 2, 0); cm.poly(p, cm.place([(0, -4.4), (2.4, 0), (0, 4.4), (-2.4, 0)], x, y, a - PI / 2), 2.2, 4 if rituel else 3)
        else:
            for t in cm.rune(k * 5, x, y, a - PI / 2, 5.6): cm.trait(p, t, 3.6, 2, 0); cm.trait(p, t, 1.9, 2.3, 3 if rituel else 2)
    for k in range(5):                                     # rubis aux cinq pointes
        a = PI / 2 + k * 2 * PI / 5; x, y = cm.pol(70, a)
        for r, c in ((8.2, 0), (6.6, 2), (4.2, 3), (2, 4)): cm.disque(p, x, y, r, 9 + (9 - r) * .1, c, 8 if r > 3 else 6)
        x, y = cm.pol(91, a + PI / 5)                      # pointes vers l'exterieur
        cm.poly(p, cm.place([(-6.5, 1), (0, -3), (6.5, 1), (0, 14)], x, y, a + PI / 5 - PI / 2), 2.5, 0); cm.poly(p, cm.place([(-4, 1.6), (0, -.5), (4, 1.6), (0, 10.5)], x, y, a + PI / 5 - PI / 2), 2.7, 2); cm.poly(p, cm.place([(-1.5, 2), (1.5, 2), (0, 7)], x, y, a + PI / 5 - PI / 2), 2.9, 4 if rituel else 3)
    cm.disque(p, 0, 0, 25, 9, 0, 40); cm.trait(p, cm.cercle(23.2), 1.8, 9.3, 2, True)
    cm.rose(p, 0, 0, 21, 10, (5, 1, 2) if not rituel else (0, 1, 2), PI / 2, ((1, 5, .64), (.6, 5, .62))); cm.disque(p, 0, 0, 4.6, 13.5, 5 if not rituel else 0, 12); cm.disque(p, 0, 0, 3, 14, 4 if rituel else 3, 8)
    lots.append([p.build(f'sceau{rituel}', 'sol')])
sk.variants(lots); sk.render(frames=range(1, 3), views=('sol',), edges='NSEW'); sk.done('autel_sceau')
