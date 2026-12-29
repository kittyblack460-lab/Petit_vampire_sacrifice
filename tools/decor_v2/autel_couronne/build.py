# Couronne d'eclipse : deux cercles, entrelacs d'ogives, huit fleches de cathedrale et huit fleurons. Tourne : aucun cote eclaire. Interieur vide.
import math, os, random, sys; sys.path[:0] = [os.environ['SPRITEKIT'], os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '_planche_sols')]
import spritekit as sk, decorkit as dk, commun as cm, autel as au
PI = math.pi; sk.new(px=320, palette=au.PAL); p = dk.Pile(['arcane0', 'arcane1', 'arcane2', 'or0', 'or1', 'or2', 'sang1', 'sang3', 'ivoire'])
R, Q = 141, 130
for dec, c in ((0, 7), (PI, 4)):                           # deux rubans qui s'entrecroisent
    o = au.onde((R + Q) / 2, 3.6, 8, dec); cm.trait(p, o, 3.4, 2 if c == 7 else 2.6, 0, True); cm.trait(p, o, 1.7, 2.2 if c == 7 else 2.8, c, True)
cm.trait(p, cm.cercle(R), 5, 3, 3, True); cm.trait(p, cm.cercle(R), 3, 3.2, 4, True); cm.trait(p, cm.cercle(R), 1.2, 3.4, 5, True)
cm.trait(p, cm.cercle(Q), 3.8, 3, 0, True); cm.trait(p, cm.cercle(Q), 1.9, 3.2, 2, True)
for k in range(16):
    a = PI / 2 + k * PI / 8; x, y = cm.pol(R, a); t = a - PI / 2
    if k % 2 == 0:                                         # fleche : hampe violette, pointe d'or, deux volutes
        cm.poly(p, cm.place(au.fleche(17, 17), x, y, t), 4, 3); cm.poly(p, cm.place(au.fleche(12, 15), x, y, t), 4.2, 1); cm.poly(p, cm.place([(-2.4, 5), (2.4, 5), (0, 14.5)], x, y, t), 4.4, 5); cm.poly(p, cm.place([(-2.6, 1), (0, -2), (2.6, 1), (0, 5)], x, y, t), 4.5, 8)
        u, v = cm.pol((R + Q) / 2, a); cm.poly(p, cm.place([(0, -6), (4.4, 0), (0, 6), (-4.4, 0)], u, v, t), 5, 3); cm.poly(p, cm.place([(0, -4), (2.8, 0), (0, 4), (-2.8, 0)], u, v, t), 5.2, 5)
    else:
        cm.poly(p, cm.place([(-5.5, 0), (5.5, 0), (3.6, 4.5), (0, 12), (-3.6, 4.5)], x, y, t), 4, 6); cm.poly(p, cm.place([(-3.3, 1), (3.3, 1), (2, 4), (0, 9), (-2, 4)], x, y, t), 4.2, 7); cm.disque(p, *cm.pol(R + 3, a), 1.4, 4.4, 8, 8)
        cm.disque(p, *cm.pol(Q, a), 4, 5, 0, 12); cm.disque(p, *cm.pol(Q, a), 2.6, 5.2, 2, 10)
p.build('couronne', 'sol'); sk.render(views=('sol',), edges='NSEW'); sk.done('autel_couronne')
