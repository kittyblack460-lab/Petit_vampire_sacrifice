# Terre du cimetiere : brun gris violet, tassee, quelques cailloux et brins. Vue du dessus, raccord xy.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '_planche_v3_sols'))
from commun3 import *
P = 300; sk.new(px=P, palette=palette()); rnd = random.Random(8)
fond = dk.Pile(['terre6']); fond.face([(-160, -160, 0), (160, -160, 0), (160, 160, 0), (-160, 160, 0)]); fond.build('fond', 'sol')
nap = dk.Pile(['terre5', 'terre7'])
for _ in range(15000):                                     # nappes claires et sombres, faites de petites mottes couchees
    x, y = rnd.uniform(-P / 2, P / 2), rnd.uniform(-P / 2, P / 2); n = dk.loop_noise(x, y, P, P, 25, 6) + .55 * dk.loop_noise(x, y, P, P, 11, 17)
    if n > .28: cm.poly(nap, galet(rnd, x, y, rnd.uniform(2, 4), .55, 6), 1, 1)
    elif n < -.42: cm.poly(nap, galet(rnd, x, y, rnd.uniform(2, 3.6), .55, 6), 1.5, 0)
nap.build('nappe', 'sol')
det = dk.Pile(['terre5', 'terre8', [[-1, 'pierre1'], [.0, 'pierre2'], [.3, 'terre8'], [.66, 'statue2'], [.93, 'statue3']], 'herbe3', 'herbe5', 'herbe4', 'terre7']); pose = []
def libre(d):
    while True:
        x, y = rnd.uniform(-P / 2, P / 2), rnd.uniform(-P / 2, P / 2)
        if all(math.hypot((x - a + P / 2) % P - P / 2, (y - b + P / 2) % P - P / 2) > d for a, b in pose): pose.append((x, y)); return x, y
for k in range(20):                                        # cailloux enfonces : ombre au pied, reflet de lune
    x, y = libre(38); 
    for _ in range(rnd.choice((1, 1, 2))):
        r = rnd.uniform(2.6, 5.2); cm.poly(det, galet(rnd, x - 1, y - 1.2, r + .9, .8), 2, 0); det.slab(galet(rnd, x, y, r, .8, 6), 2.2, 4.6, 1.5, 2); x += rnd.uniform(6, 9); y += rnd.uniform(-5, 4)
for k in range(17): x, y = libre(30); touffe(det, rnd, x, y, rnd.uniform(.75, 1.05), 3, 4 if k % 3 == 0 else 5, 3 if k % 3 else 5, 0)
for k in range(52):                                        # petites mottes : grain discret
    x, y = libre(15); cm.poly(det, galet(rnd, x, y - 1, 2.3, .6, 6), 2, 0); cm.poly(det, galet(rnd, x, y, 2, .6, 6), 2.2, 1 if k % 4 == 0 else 6)
det.build('details', 'sol'); sk.render(views=('sol',), tile='xy'); sk.done('tile_terre')
