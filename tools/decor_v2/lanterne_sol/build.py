# Petite lanterne posee au sol : la lanterne du lampadaire, avec une anse.
import os, sys; sys.path[:0] = [os.environ['SPRITEKIT'], os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '_planche_v3_lumieres')]
from commun import *
neuf(60); E = .82
dk.facet(sk.lathe('base', [(11.5, 0), (11.5, 2.5), (8, 4)], 'ferb', 'base', seg=6, rings=0)); f = lanterne('l', 0, 0, 1, E, croix=False)
dk.limb('anse', [(5.5 * math.cos(a), 0, 41.5 + 5.6 * math.sin(a)) for a in [PI * k / 8 - .35 for k in range(16)] + [2 * PI - .35]], [1.25] * 17, 'ferb', 'anse', seg=8, sub=2)
notes(60, flamme=f); sk.render(); sk.done('lanterne_sol')
