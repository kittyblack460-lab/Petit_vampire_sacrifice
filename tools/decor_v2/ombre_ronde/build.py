# Ombre etalee des objets larges, blanche, a teinter en sombre.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '_planche_effets'))
from commun import *
sk.new(px=128, palette='decor')
nappe('.95 * pow(max(0, 1 - r * r), 1.15)', (122, 122)); sk.render(views=('sol',), soft='white'); sk.done('ombre_ronde')
