# Couronne interieure : deux cercles fins, huit croissants de lune et seize petits signes. Tourne en sens inverse. Interieur vide.
import math, os, random, sys; sys.path[:0] = [os.environ['SPRITEKIT'], os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '_planche_sols')]
import spritekit as sk, decorkit as dk, commun as cm, autel as au
PI = math.pi; sk.new(px=300, palette=au.PAL); p = dk.Pile(['arcane0', 'arcane1', 'arcane2', 'or0', 'or1', 'or2', 'sang1', 'sang4', 'ivoire'])
for r, a, b in ((116.5, 6, 5),): cm.trait(p, cm.cercle(r), 3.8, 1, a, True); cm.trait(p, cm.cercle(r), 1.9, 1.2, b, True)
for k in range(24):
    a = PI / 2 + k * PI / 12; x, y = cm.pol(126.5, a); t = a - PI / 2
    if k % 3 == 0: au.lune(p, x, y, 7, a, 2, [(1.3, 3), (0, 5)])
    elif k % 3 == 1:
        e = [cm.pol(6 if i % 2 == 0 else 1.9, i * PI / 4, (0, 0)) for i in range(8)]; cm.poly(p, cm.place(e, x, y, t, 1.25), 2, 0); cm.poly(p, cm.place(e, x, y, t, .92), 2.2, 2)
    else:
        for tr in cm.rune(k // 3 * 5 + 2, x, y, t, 4.6): cm.trait(p, tr, 3.2, 2, 6); cm.trait(p, tr, 1.7, 2.2, 7)
p.build('couronne', 'sol'); sk.render(views=('sol',), edges='NSEW'); sk.done('autel_couronne_int')
