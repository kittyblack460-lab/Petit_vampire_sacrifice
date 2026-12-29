# Nappe de sang qui s'etale au sol pendant l'eclipse : bord irregulier, coeur sombre, reflets. Ovale (58 % de haut), couleurs cuites.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '_planche_effets'))
from commun import *
sk.new(px=256, palette='decor'); d = '(r + .30 * (noise(44, 2) - .5) + .10 * (noise(16, 6) - .5) + .035 * sin(a * 9))'; T = (250, 146)
nappe(f'.55 * step(1.0, .70, {d})', T, couleur='6A0F2A'); nappe(f'.88 * step(.86, .76, {d})', T, couleur='881337')
nappe(f'.90 * step(.76, .52, {d})', T, couleur='B0143C'); nappe(f'.65 * step(.55, .15, {d})', T, couleur='7A1034')
nappe(f'.85 * exp(-pow(({d} - .74) / .022, 2)) * step(-.3, .6, x * .6 + y * .8)', T, couleur='FF6B86')
nappe(f'.55 * step(.60, .70, noise(24, 9)) * step(.7, .4, {d}) * step(-.2, .7, x * .5 + y * .8)', T, couleur='F0466A')
sk.render(views=('sol',), soft='colour'); sk.done('nappe_sang')
