# Fontaine gothique : bassin a huit pans et arcatures, vasque haute, pinacle au croissant. Seule l'eau bouge (boucle de 8 images).
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), '_planche_v3_savoir'))
from savoir import *
sk.new(px=144, palette='decor')
Y = 40; ZE = 23.4; ZH = 70.6
octo('marche', [(61, 0), (61, 5), (55, 5)], 'pierre', loc=(0, Y, 0)); octo('cuve', [(53.5, 4), (53.5, 20)], CLAIRE, loc=(0, Y, 0))
octo('margelle', [(54, 18.5), (58.5, 20.5), (58.5, 25), (49.5, 25), (49.5, 15)], CLAIRE, loc=(0, Y, 0))
AP = 53.5 * math.cos(math.pi / 8)
for k in range(-2, 3):                                    # arcatures aveugles, colonnette a chaque angle
    a = k * math.pi / 4; n = V((math.sin(a), -math.cos(a), 0)); t = V((math.cos(a), math.sin(a), 0))
    for i in (-1, 0, 1): dk.plate(f'arc{k}{i}', dk.arch(9, 12, 6, z=5.5), 1, 'statue1', 'arcs', loc=tuple(V((0, Y, 0)) + n * (AP + .7) + t * (i * 12.4)), rot=(0, 0, a))
for k in range(-2, 2): a = (k + .5) * math.pi / 4; sk.tube(f'col{k}', (53.8 * math.sin(a), Y - 53.8 * math.cos(a), 12), 2.4, 2.4, 15, CLAIRE, 'cuve')
dk.facet(sk.ball('rubis', (0, Y - 55.6, 22.6), (4.6, 1.6, 2.6), 'red', 'rubis', seg=8))
octo('pied', [(15, 20), (15, 27), (9, 31), (7, 36), (7, 48), (10, 51), (10, 54), (7, 55)], CLAIRE, loc=(0, Y, 0))
octo('vasque', [(7, 54), (15, 57), (25, 63), (28, 67), (30.5, 68), (30.5, 73), (26, 73), (26, 66)], CLAIRE, loc=(0, Y, 0))
octo('fleche', [(7, 68), (7, 76), (4.5, 78), (4.5, 87), (8, 89), (8, 92), (5.5, 93), (1.2, 108)], CLAIRE, loc=(0, Y, 0))
dk.plate('croissant', lune(0, 114.5, 6.6, tourne=math.pi / 2 - .5), 3, 'gold', 'croissant', loc=(0, Y, 0), bevel=.8)
for s in (-1, 1): sk.ball(f'crochet{s}', (s * 5, Y - 2, 97), (2, 2, 1.8), CLAIRE, 'fleche', seg=10)
SP = [(math.radians(a), 30.5) for a in (-128, -52, -180, 0, 128, 52)]      # six dégorgeoirs
def etat(k):
    av = noms(); f = k / 8; p = dk.Pile(['eau3', 'eau3', 'eau4', 'astral1', 'astral3', 'eau2', 'astral2'])
    disque(p, 0, Y, ZE, 52, 0, 8, a0=math.pi / 8, a1=2 * math.pi + math.pi / 8); disque(p, -3, Y - 1, ZE + .05, 24, 5, 24); disque(p, 0, Y, ZH, 26.5, 1, 8, a0=math.pi / 8, a1=2 * math.pi + math.pi / 8)
    for i, (a, r) in enumerate(SP):                       # ronds dans l'eau, sous chaque filet
        x, y = 38 * math.cos(a), Y + 38 * math.sin(a)
        for q in (0, .5): t = (f + q + i * .37) % 1; disque(p, x, y, ZE + .1 + .01 * i, 3 + 11 * t, 2 if t < .55 else 1, 26, r0=max(.2, 3 + 11 * t - 2.6 * (1.15 - t)))
        disque(p, x, y, ZE + .3, 3.4, 2, 14)
    for i, (x, dy, L) in enumerate(((13, -36, 13), (17, -31, 9), (11, -27, 11), (20, -23, 7), (-17, -33, 7), (-12, -28, 5))):      # reflet de lune qui tremble
        g = math.sin(2 * math.pi * (f + i * .31)); w = L * (.72 + .28 * g); cx = x + 1.6 * math.sin(2 * math.pi * (f + i * .23)); m = 4 if i < 3 else 3; p.face([(cx - w / 2, Y + dy - 2.2, ZE + .5), (cx + w / 2, Y + dy - 2.2, ZE + .5), (cx + w / 2, Y + dy + 2.2, ZE + .5), (cx - w / 2, Y + dy + 2.2, ZE + .5)], m, (0, 0, 1))
    for i in range(2): t = (f + i * .5) % 1; disque(p, 0, Y, ZH + .1, 8 + 17 * t, 2, 26, r0=8 + 17 * t - 2.6)
    p.build(f'eau{k}', 'eau'); p = dk.Pile(['eau3', 'eau4', 'astral2', 'eau2'])
    for i, (a, r) in enumerate(SP):                       # filets d'eau : des bandes claires descendent
        N = 16; pts = [((r - 2 + 9.5 * u) * math.cos(a), Y + (r - 2 + 9.5 * u) * math.sin(a), 72.5 + 3 * u - 52.3 * u * u) for u in [j / N for j in range(N + 1)]]
        ruban(p, pts, 5.4, [0] * N); ruban(p, [(x, y - .4, z) for x, y, z in pts], 2.8, [1 if (j / N * 2 - f * 1 + i * .29) % 1 < .6 else None for j in range(N)])
        if i < 4: ruban(p, [(x, y - .8, z) for x, y, z in pts], 2.8, [2 if (j / N * 1 - f * 1 + i * .41) % 1 < .13 else None for j in range(N)])
    p.build(f'filets{k}', 'filets'); return objs_apres(av)
visibles([etat(k) for k in range(8)])
sk.render(frames=range(1, 9), ms=110); sk.done('fontaine')
