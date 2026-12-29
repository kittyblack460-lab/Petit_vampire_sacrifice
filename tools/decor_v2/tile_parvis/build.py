# Parvis de l'autel : grandes dalles nobles et usees, deux losanges cramoisis en quinconce. Vue du dessus, raccord.
import math, os, random, sys; sys.path[:0] = [os.environ['SPRITEKIT'], os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '_planche_sols')]
import spritekit as sk, decorkit as dk, commun as cm
P, C = 300, 25; sk.new(px=P, palette=cm.palette()); rnd = random.Random(5)
fond = dk.Pile(['pave2']); fond.face([(-160, -160, 0), (160, -160, 0), (160, 160, 0), (-160, 160, 0)]); fond.build('joint', 'sol')
dalles = dk.Pile(['dalle_a', 'dalle_b', 'dalle_c']); grav = dk.Pile(['dalle_b', 'pave1', 'pave3', 'dalle3']); rouge = dk.Pile(['lie1', 'lie2', 'lie3', 'lie0']); vert = dk.Pile(['herbe2', 'herbe3', 'herbe4'])
LOS = [(1, 2, 3, 3), (7, 8, 3, 3)]
blocs = cm.opus(12, 12, [(3, 3, 1.2), (3, 2, 5), (2, 3, 5), (2, 2, 5), (2, 1, 1.6), (1, 2, 1.6), (1, 1, .15)], LOS, rnd)
for k, (x, y, w, h) in enumerate(blocs):
    X, Y, W, H = x * C - P / 2, y * C - P / 2, w * C, h * C; cx, cy = X + W / 2, Y + H / 2; los = k < len(LOS)
    n = dk.loop_noise(cx, cy, P, P, 75, 3) + rnd.gauss(0, .32); f = dk.rough_rect(X + .9, Y + .9, W - 1.8, H - 1.8, 2.2, .7, rnd)
    if not los and rnd.random() < .3:                     # coin epaufre
        s = rnd.uniform(5, 9); q = rnd.randrange(4); ox, oy = X + W * (q in (0, 1)), Y + H * (q in (1, 2)); f = [p for p in f if abs(p[0] - ox) + abs(p[1] - oy) > s * 1.6] 
        a, b = (ox + (-s if ox > cx else s), oy), (ox, oy + (-s if oy > cy else s)); m = (ox + (-s if ox > cx else s) * .55, oy + (-s if oy > cy else s) * .6)
        f = sorted(f + [(a[0], a[1] + (-1 if oy > cy else 1)), (b[0] + (-1 if ox > cx else 1), b[1]), m], key=lambda p: math.atan2(p[1] - cy, p[0] - cx))
    dalles.slab(f, 0, 4, 1.9, 1 if los else 0 if n < -.25 else 1 if n < .3 else 2, (rnd.uniform(-.02, .02), rnd.uniform(-.02, .02)))
    if los:                                               # losange incruste : pierre lie-de-vin, filet grave, rose ou croix pointue
        r = 29; L = [(cx, cy - r), (cx + r, cy), (cx, cy + r), (cx - r, cy)]; cm.poly(rouge, L, 6, 0); cm.sillon(grav, L, 2.6, 6.2, 0, True)
        l = [(cx, cy - r + 7), (cx + r - 7, cy), (cx, cy + r - 7), (cx - r + 7, cy)]; cm.trait(rouge, l, 1.6, 6.3, 1, True)
        if k == 0: cm.rose(rouge, cx, cy, 16, 7, (3, 1, 2), math.pi / 2, ((1, 5, .6),))
        else:
            for a in range(4):
                t = a * math.pi / 2; cm.poly(rouge, cm.place([(0, 0), (3.2, 5), (1.6, 7), (0, 13), (-1.6, 7), (-3.2, 5)], cx, cy, t), 7, 1)
            cm.disque(rouge, cx, cy, 2.4, 8, 3, 8)
        for a in range(4): t = a * math.pi / 2 + math.pi / 4; q = cm.pol(41, t, (cx, cy)); cm.sillon(grav, cm.place([(-7, -3), (-3, -1), (0, 5), (3, -1), (7, -3)], *q, t - math.pi / 2), 2, 6, 0)
        cm.fissure(grav, rnd, cx - 20, cy + 26, -1.2, 26, 8, 0) if k else None
    elif w * h >= 4 and rnd.random() < .33: cm.fissure(grav, rnd, X + W * rnd.uniform(.25, .75), Y + H, -math.pi / 2 + rnd.uniform(-.3, .3), H * rnd.uniform(.45, .9), 6, 0)
    for _ in range(rnd.choice((0, 1, 1, 2)) if w * h > 2 and not los else 0):      # eclats et creux d'usure
        cm.mousse(grav, rnd, cx + rnd.uniform(-.36, .36) * W, cy + rnd.uniform(-.34, .34) * H, rnd.uniform(1.2, 2.1), 6, 2)
    if dk.loop_noise(X, Y, P, P, 60, 8) > .22:            # mousse, par endroits, dans les joints
        for _ in range(rnd.randint(4, 9)):
            t = rnd.random() ** 1.5; q = (X + t * W, Y) if rnd.random() < .6 else (X, Y + t * H); cm.mousse(vert, rnd, *q, rnd.uniform(1.2, 2.8), 7, rnd.choice((0, 1, 1, 2)))
for n, p in (('dalles', dalles), ('gravures', grav), ('losanges', rouge), ('mousse', vert)): p.build(n, 'sol')
sk.render(views=('sol',), tile='xy'); sk.done('tile_parvis')
