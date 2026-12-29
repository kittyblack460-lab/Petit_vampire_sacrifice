# Lumiere d'une fenetre en ogive projetee au sol, blanche. Fenetre a 85 % de la hauteur, la lumiere descend et s'elargit.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '_planche_effets'))
from commun import *
sk.new(px=256, palette='decor')
t = '((1 - y) / 2)'; w = f'(.34 + .40 * {t})'; q = f'(x / {w})'                 # t = 0 a la fenetre, 1 au bout
pointe = f'step(1.02, .84, {t} + .34 * pow(abs({q}), 1.7))'                       # bout en ogive
meneaux = f'(1 - .55 * exp(-pow({q} / .085, 2))) * (1 - .42 * exp(-pow(({t} - .42) / .035, 2)))'
nappe(f'.9 * step(1, .62, abs({q})) * {pointe} * {meneaux} * pow(max(0, 1 - {t}), .8) * step(0, .10, {t})', (236, 206), (0, -13))
nappe('.30 * pow(max(0, 1 - r * r), 2)', (240, 170), (0, 20))
sk.render(views=('sol',), soft='white'); sk.done('lueur_fenetre')
