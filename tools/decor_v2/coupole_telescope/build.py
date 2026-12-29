# Coupole de l'observatoire qui suit la lune : elle tourne lentement de gauche a droite puis revient (16 images sur 2 lignes, jouees en aller-retour).
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), '_planche_batiments'))
from commun import *; from coupole import *
sk.new(px=256, palette='decor')
ax = coupole(0, RC + 6, 4, 0)
for k in range(16): sk.key(ax, k + 1, rotation_euler=(0, 0, math.radians(47 - 24 * math.cos(math.pi * k / 15))))
sk.render(frames=range(1, 17), ms=200, foot=7); json.dump({'pied': 'point avant de la base de la coupole, a 7 px du bas, au centre'}, open(os.path.join(sk.OUT, 'accroches.json'), 'w')); sk.done('coupole_telescope')
