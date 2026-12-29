# Faille du chateau (fin du jeu) : sol eventre, lueur cramoisie, dalles soulevees. Basse au milieu, pour laisser voir la porte et le tapis.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), '_planche_batiments'))
from commun import *
sk.new(px=(720, 96), palette='decor'); rnd = random.Random(11); W = 326
def bord(k, amp, y0, seed):                               # contour dechire, plus fin aux deux bouts
    q = random.Random(seed); n = 46; h = lambda x: y0 * (1 - (abs(x) / W) ** 4) * (.42 + .58 * min(1, (abs(x) / 90) ** 2)) * k
    bas = [(x, -h(x) - q.uniform(0, amp) * (.4 if abs(x) < 60 else 1 - (x / W) ** 4)) for x in [-W + 2 * W * i / n for i in range(n + 1)]]; return bas + [(x, h(x) + q.uniform(0, amp) * (.4 if abs(x) < 60 else 1 - (x / W) ** 4)) for x in [W - 2 * W * i / n for i in range(n + 1)]]
for i, (k, a, c) in enumerate(((1, 9, 'pierre0'), (.7, 8, 'flamme0'), (.2, 8, 'flamme1'), (-.02, 6, 'flamme2'))):
    p = dk.Pile([c]); q = [(x, y * (.1 if i > 1 and abs(x) < 64 else 1)) for x, y in bord(k, a, 26, 5 + i)]; n = len(q) // 2
    for j in range(n - 1): p.face([(*q[j], .3 * i), (*q[j + 1], .3 * i), (*q[-j - 2], .3 * i), (*q[-j - 1], .3 * i)], 0, (0, 0, 1)) if q[j][1] < q[-j - 1][1] and q[j + 1][1] < q[-j - 2][1] else None
    p.build(f'trou{i}', 'trou')
for i in range(9):                                         # fissures qui partent vers l'avant
    x = -W + 30 + i * (2 * W - 60) / 8 + rnd.uniform(-14, 14); y = -26; pts = [(x, y)]
    for j in range(3): x += rnd.uniform(-20, 20); y -= rnd.uniform(9, 16); pts.append((x, y))
    if abs(pts[0][0]) < 40: continue
    p = dk.Pile(['pierre0', 'flamme0'])
    for m, e in ((0, 5), (1, 2.4)):
        for j, (a, b) in enumerate(zip(pts, pts[1:])): u, v = e * (1 - j / 3), e * (1 - (j + 1) / 3); p.face([(a[0] - u, a[1], m * .3), (a[0] + u, a[1], m * .3), (b[0] + v + .2, b[1], m * .3), (b[0] - v - .2, b[1], m * .3)], m, (0, 0, 1))
    p.build(f'fis{i}', 'trou')
DALLE = rampe('pave1', 'pave4', 'pave6', 'pierre3', 'pierre4')
def bloc(nom, x, y, z, w, d, h, rot, g):                   # gravat
    p = dk.Pile([DALLE]); p.slab(dk.rough_rect(-w / 2, -d / 2, w, d, 2, 1.6, rnd), -h / 2, h / 2, 1.5, 0); o = p.build(nom, g); o.location = (x, y, z); o.rotation_euler = rot
def eclat(nom, x, y, w, h, penche, avant):                 # dalle brisee, dressee en pointe
    k = rnd.uniform(-.3, .3); q = [(-w / 2, -6), (w / 2, -6), (w * rnd.uniform(.36, .5), h * rnd.uniform(.35, .6)), (w * (k + .14), h * rnd.uniform(.86, .96)), (w * k, h), (-w * rnd.uniform(.36, .5), h * rnd.uniform(.3, .6))]
    dk.plate(nom, q, rnd.uniform(8, 11), DALLE, nom, loc=(x, y, 0), rot=(avant, penche, rnd.uniform(-.3, .3)), bevel=2)
n = 0
for Y, H, pas, vide in ((15, 25, 33, 66), (-15, 14, 47, 60)):
    x = -W + rnd.uniform(0, 12)
    while x < W:
        if abs(x) > vide:
            e = .7 + .5 * (abs(x) / W); eclat(f'e{n}', x, Y + rnd.uniform(-4, 4), rnd.uniform(19, 32), H * e * rnd.uniform(.65, 1.3), rnd.uniform(.12, .5) * (1 if x > 0 else -1) * rnd.choice((1, 1, -.5)), rnd.uniform(-.1, .35)); n += 1
        x += pas * rnd.uniform(.75, 1.35)
for i in range(26):
    x = rnd.uniform(-W, W); e = rnd.uniform(5, 10)
    if abs(x) > 46: bloc(f'g{i}', x, rnd.choice((-34, -46, -4)) + rnd.uniform(-8, 6), 2, e, e, e * .7, (rnd.uniform(-.3, .3), rnd.uniform(-.3, .3), rnd.uniform(0, 3)), f'g{i}')
sk.render(on_view=eclairage(), foot=30, min_island=6); sk.done('chateau_faille')
