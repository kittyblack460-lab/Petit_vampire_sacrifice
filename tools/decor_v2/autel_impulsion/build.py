# Impulsion : comete d'energie, tete brillante a droite, trainee a gauche.
import math, os, random, sys; sys.path[:0] = [os.environ['SPRITEKIT'], os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '_planche_sols')]
import spritekit as sk, decorkit as dk, commun as cm, autel as au
PI = math.pi; sk.new(px=60, palette=au.PAL); p = dk.Pile(['sang1', 'sang3', 'or1', 'or2', 'ivoire'])
def goutte(x0, x1, r, z, m): cm.poly(p, [(x0, 0)] + [(x1 + r * math.cos(t), r * math.sin(t)) for t in [-PI / 2 + PI * i / 12 for i in range(13)]], z, m)
for x0, x1, r, m in ((-28, 13, 9, 0), (-23, 13.5, 7, 1), (-15, 14, 5.2, 2), (-6, 14.5, 3.6, 3), (3, 15, 2.2, 4)): goutte(x0, x1, r, 1 + m, m)
for a, l in ((0, 13), (PI / 2, 12), (-PI / 2, 12)): cm.poly(p, cm.place([(0, -1.5), (l, 0), (0, 1.5)], 14.5, 0, a), 7, 3); cm.poly(p, cm.place([(0, -.9), (l * .6, 0), (0, .9)], 14.5, 0, a), 7.5, 4)
for x, y, r in ((-20, 6, 1.6), (-13, -7, 1.6), (-26, -4, 1.3)): cm.disque(p, x, y, r, 2, 1, 6)
p.build('impulsion', 'sol'); sk.render(views=('sol',), min_island=2); sk.done('autel_impulsion')
