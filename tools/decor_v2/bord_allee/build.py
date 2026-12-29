# Bords d'allee : l'herbe mange les paves, quelques pierres se perdent dans la pelouse. N S E O, repetition de 150 dans la longueur.
import math, os, random, sys; sys.path[:0] = [os.environ['SPRITEKIT'], os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '_planche_sols')]
import spritekit as sk, decorkit as dk, commun as cm, bords as bd
P = 150; sk.new(px=P, palette=bd.PAL); lots = []
for i, (nom, d) in enumerate((('N', lambda x, y: y), ('S', lambda x, y: -y), ('E', lambda x, y: x), ('O', lambda x, y: -x))):
    rnd = random.Random(60 + i); hor = i < 2; sg = 1 if i in (0, 2) else -1; ps = bd.decoupe(rnd, -75, 75)
    ps = [(a, b * sg, l, h, c, e) if hor else (b * sg, a, h, l, c, e) for a, b, l, h, c, e in ps]
    tf = [(rnd.uniform(-70, 70), rnd.uniform(9, 16) * sg) for _ in range(3)]; tf = tf if hor else [(b, a) for a, b in tf]
    lots.append(bd.lisiere('bord' + nom, d, (-80, -24, 80, 16) if i == 0 else (-80, -16, 80, 24) if i == 1 else (-24, -80, 16, 80) if i == 2 else (-16, -80, 24, 80), ps, rnd, (P, 0) if hor else (0, P), i, tf, 1.1))
sk.variants(lots); sk.render(frames=range(1, 5), views=('sol',), edges='NSEW'); sk.done('bord_allee')
