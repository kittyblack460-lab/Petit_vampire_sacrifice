# Petale de sakura qui tourne en tombant, 6 images, 12 px, taille reelle.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '_planche_effets'))
from commun import *
sk.new(px=60, palette='decor'); im = []
S = [(0, -6), (3.2, -3.6), (4.6, .2), (4.0, 3.6), (1.6, 5.4), (0, 4.0), (-1.6, 5.4), (-4.0, 3.6), (-4.6, .2), (-3.2, -3.6)]      # petale echancre
for k, (tan, pli, rz) in enumerate(((0, .10, 20), (45, .5, 38), (78, .9, 62), (115, .6, 85), (160, .15, 118), (215, .5, 150))):
    p = dk.Pile(['sakura', 'sakura5']); c = (0, -.4)
    pt = lambda q: (q[0], q[1], pli * 3 * (abs(q[0]) / 4.6) ** 1.5)
    for i in range(len(S)): p.face([pt(c), pt(S[i]), pt(S[(i + 1) % len(S)])], 1 if 3 <= i <= 6 else 0)
    o = p.build(f'petale{k}'); o.rotation_euler = (math.radians(tan), math.radians(12 * k), math.radians(rz)); im.append([o])
bande(im, 'petale', soft=None, ms=90, min_island=2, target=(0, 0, 0))
