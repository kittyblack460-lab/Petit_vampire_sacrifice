# Pilier de l'enceinte : pierres de taille, croissant de fer au sommet qui porte un petit rubis allume.
import os, sys; sys.path[:0] = [os.environ['SPRITEKIT'], os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '_planche_v3_lumieres')]
from commun import *
neuf(112); z = pilier('p', 0, 25, 62, 4, 22)
dk.facet(sk.lathe('toit', [(17 * .95, 0), (9, 4), (5, 6), (3.4, 9)], PIERRE, 'toit', seg=4, rings=0, loc=(0, 0, z))).rotation_euler.z = PI / 4
dk.plate('croissant', croissant(0, z + 20, 13, .2, PI / 2, ouv=36), 5, 'ferb3', 'croissant', loc=(0, -2, 0))
c = z + 21; r = dk.facet(sk.ball('rubis', (0, -4, c), (5.2, 3, 6.6), [[(-1, 'flamme0'), (.45, 'red')]], 'rubis', seg=8)); sk.box('eclat', (1.8, -8, c + 2.4), (2.2, 1, 2.6), 'red_l', 'rubis')
dk.plate('niche', dk.arch(11, 26, z=22), 2, 'pierre1', 'niche', loc=(0, -11.2, 0)); sk.box('cx', (0, -13, 33), (2.6, 2, 17), 'ferb3', 'croix'); sk.box('cx2', (0, -13, 36), (8, 2, 2.6), 'ferb3', 'croix')
notes(112, rubis=(0, -6, c)); sk.render(); sk.done('pilier_lune')
