# Coins d'allee : angles arrondis par l'herbe. Sortants NE NO SE SO (seul le quart oppose est pave), puis rentrants NE NO SE SO (seul ce quart est en herbe).
import math, os, random, sys; sys.path[:0] = [os.environ['SPRITEKIT'], os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '_planche_sols')]
import spritekit as sk, bords as bd
sk.new(px=84, palette=bd.PAL); lots = []; Q = (('NE', 1, 1), ('NO', -1, 1), ('SE', 1, -1), ('SO', -1, -1))
def sortant(x, y, r=17): return math.hypot(x + r, y + r) - r if x > -r and y > -r else max(x, y)
def rentrant(x, y, r=10): return r - math.hypot(r - x, r - y) if x < r and y < r else min(x, y)
for t, champ in ((0, sortant), (1, rentrant)):
    for i, (nom, sx, sy) in enumerate(Q):
        rnd = random.Random(80 + i + 10 * t); T = rnd.choice
        bras = lambda n: bd.decoupe(random.Random(n), -44, -14) if not t else bd.decoupe(random.Random(n), 12, 44)      # paves serres le long des deux bras, puis l'angle
        ps = [(a, b, l, h, c, e) for a, b, l, h, c, e in bras(200 + i + 10 * t) if b < 20] + [(b, a, h, l, c, e) for a, b, l, h, c, e in bras(300 + i + 10 * t) if b < 20]
        ps += [(-9, -8, 15, 14, 1, .3), (3, 2, 11, 10, 0, .8)] if not t else [(5, 5, 15, 14, 2, .35), (17, 15, 11, 9, 0, .8)]
        ps = [(x * sx, y * sy, l, h, c, e) for x, y, l, h, c, e in ps]
        lots.append(bd.lisiere(('coin' if not t else 'creux') + nom, lambda x, y, sx=sx, sy=sy: champ(x * sx, y * sy), (-48, -48, 48, 48), ps, rnd, None, 5 + i + 4 * t, [(26 * sx, 27 * sy)], 1.1))
sk.variants(lots); sk.render(frames=range(1, 9), views=('sol',), edges='NSEW'); sk.done('coin_allee')
