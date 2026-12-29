# Reflets de lune qui glissent sur l'eau, blancs, 4 images en boucle ; ovale de 70 x 38 px.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '_planche_effets'))
from commun import *
sk.new(px=112, palette='decor'); im = []
for k in range(4):
    f = k * math.pi / 2; env = 'pow(max(0, 1 - r * r), .8)'
    vagues = f'pow(max(0, .5 + .5 * sin(y * 13 + 1.1 * sin(x * 6 + {f:.4f}) + {f:.4f})), 7)'
    trous = f'step(.40, .60, noise(9, 4) + .10 * sin(x * 9 - {f:.4f}))'
    im.append([nappe(f'{env} * {vagues} * {trous} * (.55 + .45 * step(-.6, .7, x * .6 + y * .8))', (78, 42))])
bande(im, 'reflet_eau', ms=220)
