# Allee gothique : paves violets uses, de tailles variees, chacun est un vrai bloc biseaute et un peu penche. Vue du dessus, raccord.
import math, os, random, sys; sys.path.insert(0, os.environ['SPRITEKIT'])
import spritekit as sk, decorkit as dk
P, C = 300, 12; PAL = sk._palette('decor'); PAL['colors'].update(herbe3={'hex': '23453A'}, herbe5={'hex': '34624E'}); PAL['colors'].update({n: {'hex': h} for n, h in (('paveA', '3B3250'), ('paveB', '443958'), ('paveC', '4B3F62'), ('paveH', '6A5C88'))}); sk.new(px=P, palette=PAL); rnd = random.Random(11)
pierre = lambda plat, haut: [[-1, 'pave1'], [-.2, 'pave3'], [.3, plat], [.62, 'pave6' if haut == 'pave7' else 'pave7'], [.9, haut]]      # paves eclaircis d'un ton, reflet de lune plus net
fond = dk.Pile(['pave1']); fond.face([(-160, -160, 0), (160, -160, 0), (160, 160, 0), (-160, 160, 0)]); fond.build('joint', 'sol')

paves = dk.Pile([pierre('paveA', 'pave7'), pierre('paveB', 'pave7'), pierre('paveC', 'paveH'), 'pave1', 'pave2']); eclats = dk.Pile(['pave1', 'pave2', 'pave6']); mousse = dk.Pile(['herbe3', 'herbe5', 'herbe5'])
blocs = dk.pack(25, 25, [(3, 2, 5), (4, 2, 5), (2, 2, 3), (4, 3, 3), (3, 3, 3), (5, 3, 1.5), (2, 3, 2), (2, 1, .4), (1, 2, .3), (3, 1, .3), (1, 1, .05)], rnd)
for x, y, w, h in blocs:
    X, Y, W, H = x * C - P / 2, y * C - P / 2, w * C, h * C; n = dk.loop_noise(X + W / 2, Y + H / 2, P, P, 60, 5) + rnd.gauss(0, .3)
    forme = dk.rough_rect(X + 1.1, Y + 1.1, W - 2.2, H - 2.2, 3.5, 1.2, rnd)
    paves.slab(forme, 0, 4, 2.2, 0 if n < -.2 else 1 if n < .35 else 2, (rnd.uniform(-.03, .03), rnd.uniform(-.03, .03)))
    cx, cy = X + W / 2, Y + H / 2
    if w * h >= 6 and rnd.random() < .2:                  # fissure : fine rainure brisee
        a = rnd.uniform(.5, 2.6); q = (cx + rnd.uniform(-5, 5), cy - H * .36)
        for k in range(3):
            l = H * rnd.uniform(.2, .3); b = a + rnd.uniform(-.7, .7); r = (q[0] + l * math.cos(b), q[1] + l * math.sin(b)); u = (-math.sin(b) * .8, math.cos(b) * .8)
            eclats.face([(q[0] - u[0], q[1] - u[1], 6), (r[0] - u[0], r[1] - u[1], 6), (r[0] + u[0], r[1] + u[1], 6), (q[0] + u[0], q[1] + u[1], 6)], 1); q = r
    for _ in range(rnd.choice((0, 0, 0, 1)) if w * h > 3 else 0):      # creux d'usure
        s = rnd.uniform(1.4, 2.4); ox, oy = cx + rnd.uniform(-.32, .32) * W, cy + rnd.uniform(-.3, .3) * H
        eclats.face([(ox + s * 1.3 * math.cos(t * 1.047), oy + s * .8 * math.sin(t * 1.047), 6) for t in range(6)], 1)
    if dk.loop_noise(X, Y, P, P, 48, 8) > .12:            # mousse dans les joints, par zones
        for _ in range(rnd.randint(5, 11)):
            t = rnd.random(); ox, oy = (X + t * W, Y) if rnd.random() < .6 else (X, Y + t * H); s = rnd.uniform(1.5, 3.4)
            mousse.face([(ox + s * math.cos(k * 1.047 + t), oy + s * .8 * math.sin(k * 1.047 + t), 6.5 + t) for k in range(6)], rnd.choice((0, 0, 1)))
paves.build('paves', 'sol'); eclats.build('eclats', 'sol'); mousse.build('mousse', 'sol')
sk.render(views=('sol',), tile='xy'); sk.done('tile_allee')
