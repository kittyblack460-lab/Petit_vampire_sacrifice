# Le meme banc vu de cote, assise tournee vers la droite (le jeu peut le retourner). Avant du banc = pied.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "_planche_v3_campus"))
from commun import *
sk.new(px=84, palette='decor')
from commun_banc import banc
p = banc(101, rosace=False, dos=.42, bras=False); p.rotation_euler.z = math.pi / 2; p.location = (3, 39, 0)
sk.render(); sk.done('banc_cote')
