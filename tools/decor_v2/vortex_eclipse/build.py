# Tourbillon d'eclipse au sol : bras noirs et indigo, bord violet et or. Le jeu le fait tourner : aucune lumiere orientee.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '_planche_effets'))
from commun import *
sk.new(px=256, palette='decor'); bord = 'step(1, .90, r)'
nappe(f'{bord} * step(.10, .42, r) * .80 + .30 * exp(-r * r * 5)', (252, 252), couleur='0A0418')
for n, ph, k, coul, f in ((5, 0, 7.5, '2C1358', .85), (5, 1.2, 7.5, '5B21B6', .55), (3, .6, 5.5, '12082E', .9)):
    nappe(f'{f} * {bord} * step(.14, .46, r) * pow(.5 + .5 * sin(a * {n} + {k} * pow(r, .7) * 2 + {ph}), 3)', (252, 252), couleur=coul)
nappe('.9 * exp(-pow((r - .86) / .040, 2)) * step(1, .96, r)', (252, 252), couleur='A855F7')
nappe('exp(-pow((r - .88) / .016, 2)) * (.45 + .55 * pow(.5 + .5 * sin(a * 5 + 1.4), 2))', (252, 252), couleur='FBBF24')
nappe('.8 * exp(-pow((r - .70) / .009, 2)) * pow(.5 + .5 * sin(a * 5 - .6), 3)', (252, 252), couleur='CE9BFF')
import random; rnd = random.Random(3)
for i in range(26):
    r = rnd.uniform(.3, .8) * 126; a = rnd.uniform(0, 6.28); lueur(r * math.cos(a), r * math.sin(a), rnd.uniform(2.5, 4.5), .9, ('F3E8FF', 'FBBF24', 'CE9BFF')[i % 3], 2.5)
sk.render(views=('sol',), soft='colour'); sk.done('vortex_eclipse')
