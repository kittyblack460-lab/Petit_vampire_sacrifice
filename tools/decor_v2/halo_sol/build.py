# Lumiere au sol sous une lampe, blanche, plate au centre puis tres douce.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '_planche_effets'))
from commun import *
sk.new(px=256, palette='decor')
nappe('.62 * pow(max(0, 1 - r * r), 2.2) + .30 * exp(-r * r * 9) * step(1, .6, r) + .06 * pow(max(0, 1 - r), 1.2)', (250, 250))
sk.render(views=('sol',), soft='white'); sk.done('halo_sol')
