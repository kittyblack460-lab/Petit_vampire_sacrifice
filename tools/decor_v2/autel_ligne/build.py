# Ligne d'energie entre l'autel (a gauche) et un noeud (a droite) : ame d'or, deux brins de sang tresses, perles en losange. 150 x 25, etiree par le jeu.
import math, os, random, sys; sys.path[:0] = [os.environ['SPRITEKIT'], os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '_planche_sols')]
import spritekit as sk, decorkit as dk, commun as cm, autel as au
PI = math.pi; sk.new(px=(150, 25), palette=au.PAL); p = dk.Pile(['sang0', 'sang2', 'sang4', 'or1', 'or2', 'ivoire', 'arcane1'])
bout = lambda x: min(1, (75 - abs(x)) / 16) ** .7 if abs(x) < 75 else 0
for dec, c in ((0, 1), (PI, 6)):
    q = [(x, 6.4 * bout(x) * math.sin(2 * PI * x / 50 + dec)) for x in range(-75, 76, 2)]; cm.trait(p, q, 3.6, 1 if c == 1 else 1.4, 0); cm.trait(p, q, 1.8, 1.2 if c == 1 else 1.6, c)
cm.trait(p, [(-75, 0), (75, 0)], 3.8, 2, 0); cm.trait(p, [(-75, 0), (75, 0)], 2, 2.2, 3); cm.trait(p, [(-60, 0), (60, 0)], .9, 2.4, 4)
for i in range(6): x = -62.5 + 25 * i; k = 1 if i % 2 else .72; cm.poly(p, cm.place([(-8, 0), (0, -5.6), (8, 0), (0, 5.6)], x, 0, 0, k), 3, 0); cm.poly(p, cm.place([(-5.6, 0), (0, -3.6), (5.6, 0), (0, 3.6)], x, 0, 0, k), 3.2, 4); cm.disque(p, x, 0, 1.6 * k, 3.4, 5, 8)
p.build('ligne', 'sol'); sk.render(views=('sol',), edges='NSEW'); sk.done('autel_ligne')
