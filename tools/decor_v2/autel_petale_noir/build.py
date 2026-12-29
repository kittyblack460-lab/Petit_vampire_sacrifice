# Petales de rose noire au pied de l'autel et des noeuds, trois groupes. Poses sous tous les angles : aucun cote eclaire.
import math, os, random, sys; sys.path[:0] = [os.environ['SPRITEKIT'], os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '_planche_sols')]
import spritekit as sk, decorkit as dk, commun as cm, autel as au
PI = math.pi; sk.new(px=60, palette=au.PAL); lots = []
def petale(p, x, y, l, a, z):
    f = [(-.55, 0), (-.25, -.22), (.1, -.36), (.36, -.32), (.48, -.1), (.44, .12), (.5, .22), (.3, .36), (.05, .33), (-.28, .2)]      # coeur de petale, pointe a gauche
    for k, (s, m) in enumerate(((1.16, 0), (1, 2), (.8, 1))): cm.poly(p, cm.place(f, x, y, a, l * s), z + k * .1, m)
    cm.poly(p, cm.place([(.3, -.24), (.4, -.06), (.36, .1), (.38, .2), (.24, .1), (.24, -.08)], x, y, a, l), z + .4, 3)
for v, n in enumerate((5, 6, 4)):
    rnd = random.Random(31 + v); p = dk.Pile(['cape_d', 'cape', 'cape_e', 'sang2'])
    for i in range(n): a = 2 * PI * i / n + v; r = rnd.uniform(9, 19); petale(p, *cm.pol(r, a), rnd.uniform(12.5, 16.5), a + rnd.uniform(-1, 1), 1 + i)
    lots.append([p.build(f'petales{v}', 'sol')])
sk.variants(lots); sk.render(frames=range(1, 4), views=('sol',)); sk.done('autel_petale_noir')
