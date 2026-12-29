# Contour du parvis : margelle de pierre taillee en relief, petite marche de chaque cote, ogives et roses gravees ; angles en de de pierre. Cotes N S E O puis angles NE NO SE SO.
import math, os, random, sys; sys.path[:0] = [os.environ['SPRITEKIT'], os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '_planche_sols')]
import spritekit as sk, decorkit as dk, commun as cm, bords as bd
P = 84; sk.new(px=P, palette=bd.PAL); lots = []
for k, nom in ((0, 'N'), (2, 'S'), (3, 'E'), (1, 'O')):     # quart de tour qui amene t vers l'exterieur
    f = bd.tourne(k); rnd = random.Random(20 + k); m = bd.pile_marge(f); bd.droit(m, -60, 60)
    for s in (-63, -21, 21, 63): bd.panneau(m, s)
    for s in (-42, 0, 42): bd.joint(m, s)
    bd.eclats(m, rnd, -38, -4, 3); bd.eclats(m, rnd, 4, 38, 3)
    lots.append([m.build('marge' + nom, 'sol'), bd.herbe_au_pied('pied' + nom, f, rnd, [(s + rnd.uniform(-4, 4), 27) for s in (-34, -12, 4, 26)], P)])
for k, nom in ((0, 'NE'), (1, 'NO'), (3, 'SE'), (2, 'SO')):
    f = bd.tourne(k); rnd = random.Random(40 + k); m = bd.pile_marge(f)
    bd.profil(m, lambda a, za, b, zb, c: (m.face([(-60, a, za), (a, a, za), (b, b, zb), (-60, b, zb)], c), m.face([(a, -60, za), (b, -60, zb), (b, b, zb), (a, a, za)], c)))
    g = bd.pile_marge(lambda x, y, f=f: f(y, x))            # l'autre bras, en miroir
    for q in (m, g): bd.joint(q, -42.6); bd.ogive(q, -33, bd.T[3] + 6.2, 10, 15, 9.2); bd.eclats(q, rnd, -40, -26, 1)
    bd.des(m, 0, 0); lots.append([m.build('angle' + nom, 'sol'), g.build('bras' + nom, 'sol'), bd.herbe_au_pied('pied' + nom, f, rnd, [(-36, 27), (-20, 27), (27, -30), (27, -12), (24, 25)])])
sk.variants(lots); sk.render(frames=range(1, 9), views=('sol',), edges='NSEW'); sk.done('bordure_parvis')
