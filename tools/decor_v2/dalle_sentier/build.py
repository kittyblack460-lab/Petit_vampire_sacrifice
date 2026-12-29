# Dalles de sentier : pierres plates irregulieres enfoncees dans l'herbe, 8 formes ; brins et mousse sur les bords.
import math, os, random, sys; sys.path[:0] = [os.environ['SPRITEKIT'], os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '_planche_sols')]
import spritekit as sk, decorkit as dk, commun as cm, bords as bd
PI = math.pi; sk.new(px=60, palette=bd.PAL); lots = []
def dalle(p, rnd, x, y, rx, ry, ton):
    n = rnd.choice((4, 5, 5, 6)); d = rnd.random() * 6; f = [(x + rx * rnd.uniform(.86, 1.08) * math.cos(t), y + ry * rnd.uniform(.86, 1.08) * math.sin(t)) for t in [d + 2 * PI * (k + rnd.uniform(-.16, .16)) / n for k in range(n)]]; g = []
    for i in range(n):                                     # coins emousses
        a, b, c = f[i - 1], f[i], f[(i + 1) % n]; g += [(b[0] + (a[0] - b[0]) * .13, b[1] + (a[1] - b[1]) * .13), (b[0] + (c[0] - b[0]) * .13, b[1] + (c[1] - b[1]) * .13)]
    cm.poly(p, dk.inset(g, -1.5), 0, 3); p.slab(g, .5, 4, 2.2, ton, (rnd.uniform(-.03, .03), rnd.uniform(-.03, .03))); return g
for v in range(8):
    rnd = random.Random(70 + v); p = dk.Pile(bd.PAVES + ['herbe2', 'pave1', 'pave3']); h = dk.Pile(['herbe2', 'herbe3', 'herbe4', 'herbe5'])
    if v < 5: g = dalle(p, rnd, 0, 0, rnd.uniform(22.5, 24.5), rnd.uniform(19, 21.5), (1, 2, 0, 2, 1)[v])
    elif v < 7: g = dalle(p, rnd, -7, 3, 14.5, 16, 1) + dalle(p, rnd, 13.5, -5, 9.5, 12, v % 2 * 2)      # dalle fendue en deux
    else: g = dalle(p, rnd, -8, -5, 16.5, 14.5, 2) + dalle(p, rnd, 12, 9, 12, 11, 1)
    if v in (0, 3): cm.fissure(p, rnd, -10, 15, -1.1, 24, 5, 1)
    for _ in range(1): cm.mousse(p, rnd, rnd.uniform(-10, 10), rnd.uniform(-8, 8), rnd.uniform(1, 1.8), 5, 5)
    for _ in range(26):                                    # l'herbe mord les bords, surtout en bas
        x, y = rnd.choice(g); 
        if y > 4 and rnd.random() < .5: continue
        bd.brin(h, rnd, x * 1.05 + rnd.uniform(-3, 3), y * 1.05 - 3 + rnd.uniform(-1.5, 1), rnd.uniform(4, 7), 2.7, rnd.gauss(0, .4), 6, rnd.choice((1, 1, 2, 2, 3)))
    lots.append([p.build(f'dalle{v}', 'sol'), h.build(f'herbe{v}', 'sol')])
sk.variants(lots); sk.render(frames=range(1, 9), views=('sol',)); sk.done('dalle_sentier')
