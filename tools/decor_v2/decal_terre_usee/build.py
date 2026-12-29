# Terre usee par les pas : herbe fatiguee au bord, terre tassee au milieu, comme tile_terre. 4 formes, vue du dessus.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '_planche_v3_sols'))
from commun3 import *
sk.new(px=144, palette=palette()); lots = []; F = [[(0, 0, 44, 27)], [(-20, 8, 27, 19), (17, -8, 30, 19)], [(0, 0, 28, 38)], [(-10, -5, 38, 19), (22, 14, 19, 14)]]
for v, f in enumerate(F):
    rnd = random.Random(50 + v); h = dk.Pile(['usee0', 'usee1', 'herbe5']); p = dk.Pile(['terre5', 'terre6', 'terre7', 'terre8', [[-1, 'pierre1'], [.0, 'pierre2'], [.3, 'terre8'], [.66, 'statue2'], [.93, 'statue3']]])
    d = lambda x, y: min(bosse(x - a, y - b, rx, ry, 3 + v * 7, 17, .36) for a, b, rx, ry in f)
    for _ in range(9000):
        x, y = rnd.uniform(-64, 64), rnd.uniform(-58, 58); q = d(x, y)
        if q < 1.2 and rnd.random() > (q - .85) * 2.2: brin(h, x, y - 3, rnd.uniform(5, 8), 3, rnd.gauss(0, .35), 1 + rnd.random() * .3, 0 if q > .9 else 1)
        if q < .86 and rnd.random() > (q - .66) * 3.5:
            n = dk.loop_noise(x + 300, y + 300, 600, 600, 19, v); cm.poly(p, galet(rnd, x, y, rnd.uniform(2, 3.6), .55, 6), 2 + (abs(n) > .25) * .5 + rnd.random() * .1, 1 if abs(n) < .25 else 2 if n > 0 else 0)
    for _ in range(16):                                    # brins survivants et cailloux
        x, y = rnd.uniform(-45, 45), rnd.uniform(-35, 35); q = d(x, y)
        if .35 < q < .95: touffe(h, rnd, x, y, .8, 5, 2, 1)
    for _ in range(12):
        x, y = rnd.uniform(-40, 40), rnd.uniform(-30, 30)
        if d(x, y) < .66: r = rnd.uniform(1.9, 3.4); cm.poly(p, galet(rnd, x - 1, y - 1.1, r + .8, .8), 4, 0); p.slab(galet(rnd, x, y, r, .8, 6), 4.2, 6, 1.3, 4)
    lots.append([h.build(f'bord{v}', 'sol'), p.build(f'terre{v}', 'sol')])
sk.variants(lots); sk.render(frames=range(1, 5), views=('sol',), min_island=6); sk.done('decal_terre_usee')
