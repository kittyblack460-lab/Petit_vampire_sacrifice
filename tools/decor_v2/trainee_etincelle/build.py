# Trainee d'etincelle blanche, tete a droite, a teinter. Remplit la largeur de sa case.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '_planche_effets'))
from commun import *
sk.new(px=60, palette='decor'); t = '((x + 1) / 2)'
nappe(f'.45 * pow({t}, 1.4) * step(1, .86, {t}) * exp(-pow(y / .5, 2)) * step(1, .7, abs(y))', (56, 24))
nappe(f'pow({t}, 1.1) * step(1, .90, {t}) * step(1, .35, abs(y) / max(.04, .15 + .85 * pow({t}, 1.8)))', (56, 11))
lueur(17, 0, 10, 1, k=2.6); sk.render(views=('sol',), soft='white'); sk.done('trainee_etincelle')
