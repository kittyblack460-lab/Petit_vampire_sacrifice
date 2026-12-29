# Terrasse du cafe : petits octogones brun rose et cabochons prune, un vieux carrelage de bistrot. Vue du dessus, raccord xy.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '_planche_v3_sols'))
from commun3 import *
P, C = 300, 30; TONS = ('66484C', '6B4D50', '715356')
sk.new(px=P, palette=palette(joint='46303A', bas='523A40', haut='775A5C', reflet='836567', prune='4C2F49', prune2='573852', prune3='62415B', **{f'ton{i}': h for i, h in enumerate(TONS)})); rnd = random.Random(21)
ramp = lambda m: [[-1, 'joint'], [-.2, 'bas'], [.3, m], [.66, 'haut'], [.93, 'reflet']]
sol = dk.Pile(['joint']); sol.face([(-160, -160, 0), (160, -160, 0), (160, 160, 0), (-160, 160, 0)]); sol.build('joint', 'sol')
car = dk.Pile([ramp('ton0'), ramp('ton1'), ramp('ton2'), [[-1, 'joint'], [.3, 'prune'], [.66, 'prune2'], [.93, 'prune3']]]); us = dk.Pile(['bas', 'joint', 'herbe3', 'herbe5'])
for j in range(P // C):
    for i in range(P // C):
        x, y = i * C - P / 2 + C / 2, j * C - P / 2 + C / 2; q, c = C / 2 - .9, 6.8
        o = [(x + a + rnd.uniform(-.3, .3), y + b + rnd.uniform(-.3, .3)) for a, b in ((q, -q + c), (q, q - c), (q - c, q), (-q + c, q), (-q, q - c), (-q, -q + c), (-q + c, -q), (q - c, -q))]
        n = dk.loop_noise(x, y, P, P, 65, 5) + rnd.gauss(0, .33)
        car.slab(o, 0, 3, 1.7, 0 if n < -.3 else 1 if n < .45 else 2, (rnd.uniform(-.03, .03), rnd.uniform(-.03, .03)))
        k = 5.6; X, Y = x + C / 2, y + C / 2; car.slab([(X + k, Y), (X, Y + k), (X - k, Y), (X, Y - k)], 0, 2.6, 1.3, 3)
        if rnd.random() < .03:                             # carreau fendu
            cm.fissure(us, rnd, x + rnd.uniform(-4, 4), y - C * .42, PI / 2, C * .7, 5, 0, 1.7)
        if dk.loop_noise(x, y, P, P, 50, 12) > .45 and rnd.random() < .4:      # un peu de mousse au bord d'un cabochon
            for _ in range(4): cm.mousse(us, rnd, X + rnd.uniform(-7, 7), Y + rnd.choice((-6, 6)) + rnd.uniform(-2, 2), rnd.uniform(1.3, 2.4), 5, rnd.choice((2, 2, 3)))
car.build('carreaux', 'sol'); us.build('usure', 'sol'); sk.render(views=('sol',), tile='xy'); sk.done('tile_terrasse')
