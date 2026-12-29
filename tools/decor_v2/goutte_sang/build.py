# Goutte de sang du rituel : 0 larme verticale, 1 goutte etiree tete a droite, 2 perle. Remplit sa case, lissee.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '_planche_effets'))
from commun import *
sk.new(px=60, palette='decor'); im = []; R = [[(-1, 'wine'), (-.25, 'red_m'), (.30, 'red'), (.86, 'red_l')]]
def larme(ang, L, r, y=0):
    N = 22; prof = [(r * math.sin(math.pi * t) ** .55 * (1 - t) ** .75 * 1.62 if 0 < t < 1 else .01, L * (t - .42)) for t in (i / N for i in range(N + 1))]
    for ramp, k in (('ink', 1.0), (R, .84)): 
        o = sk.lathe('larme' if isinstance(ramp, list) else 'larme_bord', [(a * k + (0 if k < 1 else .4), b * (k + .03)) for a, b in prof], ramp, 'g'); o.rotation_euler = (0, 0, 0); o.rotation_euler.x = -math.pi / 2; yield o, k
def pose(l, ang, h): 
    e = sk.empty('pivot'); r = []
    for o, k in l: o.parent = e; o.location.z = 0 if k == 1 else 12; r.append(o)
    e.rotation_euler.z = math.radians(ang); return r
g = lambda x, y, a, b, rot: nappe('step(1, .5, r)', (a, b), (x, y), rot, 'FFF1F2')
def haut(o): o.location.z = 40; return o
im.append(pose(larme(0, 44, 13), 0, 0) + [haut(g(4.5, -7, 6, 10, -15))])
im.append(pose(larme(0, 47, 10.5), 90, 0) + [haut(g(9, 3.6, 12, 4.5, 0))])
b = sk.ball('bord', (0, 0, 0), 19, 'ink', 'g'), sk.ball('perle', (0, 0, 20), 16, R, 'g'); im.append(list(b) + [haut(g(5.5, 6, 9, 7, 40))])
bande(im, 'goutte_sang', soft='colour', ms=300)
