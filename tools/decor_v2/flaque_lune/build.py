# Flaque de clair de lune au sol, blanche, tachetee par le feuillage et les nuages. Le jeu l'aplatit et la teinte.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '_planche_effets'))
from commun import *
sk.new(px=256, palette='decor')
bord = 'pow(max(0, 1 - r * r), 1.35)'
taches = '(.42 + .58 * step(.36, .60, noise(30, 3)) * step(.25, .55, noise(70, 8)))'
nappe(f'{bord} * ({taches} * .72 + .28 * exp(-r * r * 5))', (250, 250))
sk.render(views=('sol',), soft='white'); sk.done('flaque_lune')
