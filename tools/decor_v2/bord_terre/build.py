# Bords de la terre du cimetiere, manges par l'herbe. N S E O, limite au milieu de la case, repetition de 150 dans la longueur.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '_planche_v3_sols'))
from commun3 import *
sk.new(px=150, palette=palette()); lots = []
for i, (nom, d) in enumerate(COTES):
    hor = i < 2; lots.append(lisiere_terre('bord' + nom, d, lambda x, y, hor=hor: min(1, (75 - abs(x if hor else y)) / 20) if abs(x if hor else y) < 75 else 0, random.Random(140 + i), 75, (150, 0) if hor else (0, 150), i * 3))
sk.variants(lots); sk.render(frames=range(1, 5), views=('sol',), edges='NSEW', min_island=5); sk.done('bord_terre')
