# Fissures des paves : fente fine a branches, levre claire du cote eclaire, eclats. 4 formes, vue du dessus.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '_planche_v3_sols'))
from commun3 import *
sk.new(px=84, palette=palette()); lots = []
def fente(b, n, rnd, x, y, a, lon, l, der=.45):
    """Fente qui s'affine ; b : levre claire, n : creux sombre."""
    P = [(x, y)]; c = a
    while len(P) * 5.5 < lon: c = a + (.62 if len(P) % 2 else -.62) * rnd.uniform(.25, 1.25); P.append((P[-1][0] + 5.5 * math.cos(c), P[-1][1] + 5.5 * math.sin(c)))
    for i in range(len(P) - 1):
        e = l * (1 - der * i / len(P)); s = P[i:i + 2]; cm.trait(n, s, e, 2, 0); cm.disque(n, *P[i], e / 2, 2, 0, 8); cm.trait(b, [(u - .8, w - .8) for u, w in s], e * .8, 1, 0)
    return P
for v in range(4):
    rnd = random.Random(90 + v); n = dk.Pile(['pave1', 'pave2', 'pave3']); b = dk.Pile(['pave7']); a = (.5, 2.3, -.25, 1.2)[v]; L = (62, 52, 58, 46)[v]
    P = fente(b, n, rnd, -L * .5 * math.cos(a), -L * .5 * math.sin(a), a, L, 2.2)
    for k, s in ((.35, 1), (.62, -1), (.78, 1))[:(3, 2, 3, 2)[v]]:
        x, y = P[int(k * len(P))]; fente(b, n, rnd, x, y, a + s * rnd.uniform(.7, 1.1), rnd.uniform(12, 20), 1.7, .2)
    lots.append([b.build(f'levre{v}', 'sol'), n.build(f'fente{v}', 'sol')])
sk.variants(lots); sk.render(frames=range(1, 5), views=('sol',), min_island=5); sk.done('decal_fissure')
