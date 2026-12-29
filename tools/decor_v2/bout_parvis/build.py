# Fin de la bordure du parvis la ou une allee s'ouvre : de de pierre, debut du seuil, puis bord d'herbe de l'allee.
# NE NO SE SO = quart en herbe, d'abord pour les cotes N et S de la place, puis pour les cotes E et O.
import math, os, random, sys; sys.path[:0] = [os.environ['SPRITEKIT'], os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '_planche_sols')]
import spritekit as sk, commun as cm, bords as bd
sk.new(px=84, palette=bd.PAL); lots = []
for v in (0, 1):
    for i, (nom, sx, sy) in enumerate((('NE', 1, 1), ('NO', -1, 1), ('SE', 1, -1), ('SO', -1, -1))):
        rnd = random.Random(120 + i + 10 * v); f = (lambda s, t, a=sx, b=sy: (s * a, t * b)) if not v else (lambda s, t, a=sx, b=sy: (t * a, s * b)); nom += 'NS'[0] if not v else 'E'
        m = bd.pile_marge(f); bd.droit(m, 0, 60); bd.joint(m, 42.6); bd.ogive(m, 33, bd.T[3] + 6.2, 10, 15, 9.2); bd.eclats(m, rnd, 26, 40, 1)
        bd.seuil(m, -60, 0); bd.seuil_dalle(m, -63, rnd); bd.seuil_dalle(m, -42, rnd) if False else None
        m.face([(-42.75, -14.5, 4), (-41.25, -14.5, 4), (-41.25, 14.5, 4), (-42.75, 14.5, 4)], 2)
        for t in (-8.5, 8.5): cm.sillon(m, [(-38, t), (-20, t)], 1.8, 4, 1)
        bd.des(m, 0, 0); ps = [(3, 33, 15, 13, 1), (17, 36, 10, 9, 0)]; ps = [(x * sx, y * sy, l, h, c) if not v else (y * sx, x * sy, h, l, c) for x, y, l, h, c in ps]
        d = (lambda x, y, a=sx, b=sy: x * a if y * b > 14 else 99) if not v else (lambda x, y, a=sx, b=sy: y * b if x * a > 14 else 99)
        lots.append([m.build('bout' + nom, 'sol'), bd.herbe_au_pied('pied' + nom, f, rnd, [(36, 27), (27, 25)])] + bd.lisiere('bord' + nom, d, (-48, -48, 48, 48), ps, rnd, None, 15 + i + 4 * v))
sk.variants(lots); sk.render(frames=range(1, 9), views=('sol',), edges='NSEW'); sk.done('bout_parvis')
