# Mousse : petits coussins serres, bords en miettes. 4 formes, pour pave, terre et herbe. Vue du dessus.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '_planche_v3_sols'))
from commun3 import *
sk.new(px=112, palette=palette()); lots = []; F = [[(0, 0, 30, 19)], [(-13, 5, 20, 15), (14, -6, 17, 12)], [(0, 0, 17, 25)], [(-17, -4, 12, 9), (4, 6, 16, 11), (21, -7, 9, 7)]]
COUS = [[-1, 'herbe2'], [.1, 'herbe3'], [.5, 'herbe4']]; CLAIR = [[-1, 'herbe3'], [.1, 'herbe4'], [.5, 'herbe5']]
for v, f in enumerate(F):
    rnd = random.Random(20 + v); p = dk.Pile(['herbe1', 'herbe2', COUS, CLAIR, 'herbe5'])
    d = lambda x, y: min(bosse(x - a, y - b, rx, ry, 5 + v * 9, 13, .34) for a, b, rx, ry in f)
    pris = []
    for _ in range(5200):
        x, y = rnd.uniform(-44, 44), rnd.uniform(-38, 38); q = d(x, y)
        if q > 1.12 or (q > .8 and rnd.random() < (q - .8) * 3): continue
        r = rnd.uniform(3.2, 5) * (1 if q < .7 else .72 if q < .95 else .5)
        if any(math.hypot(x - a, y - b) < (r + s) * .72 for a, b, s in pris): continue
        pris.append((x, y, r))
    for x, y, r in sorted(pris, key=lambda t: -t[1]):      # coussin : dome a deux etages, ombre dessous
        g = galet(rnd, x, y, r, .86, 8, .12); cm.poly(p, [(a - .4, b - .8) for a, b in g], .5, 1); m = 3 if dk.loop_noise(x + 200, y + 200, 400, 400, 20, v) > .12 else 2; p.slab(g, 1, 1 + r * .3, r * .4, m)
    lots.append([p.build(f'mousse{v}', 'sol')])
sk.variants(lots); sk.render(frames=range(1, 5), views=('sol',), min_island=5); sk.done('decal_mousse')
