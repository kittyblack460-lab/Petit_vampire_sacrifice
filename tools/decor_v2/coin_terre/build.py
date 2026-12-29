# Coins de la terre du cimetiere, arrondis par l'herbe. Sortants NE NO SE SO, centres sur l'angle du rectangle.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '_planche_v3_sols'))
from commun3 import *
sk.new(px=84, palette=palette()); lots = []; r = 30
def champ(x, y): return math.hypot(x + r, y + r) - r if x > -r and y > -r else max(x, y)
for i, (nom, sx, sy) in enumerate(COINS):
    lots.append(lisiere_terre('coin' + nom, lambda x, y, sx=sx, sy=sy: champ(x * sx, y * sy), lambda x, y: max(0, min(1, (42 - max(abs(x), abs(y))) / 16)) * .45, random.Random(160 + i), 42, None, 20 + i * 3))
sk.variants(lots); sk.render(frames=range(1, 5), views=('sol',), edges='NSEW', min_island=5); sk.done('coin_terre')
