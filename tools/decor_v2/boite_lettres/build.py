# Boite aux lettres gothique : coffre rouge en ogive, fente, enveloppe creme cachetee, pied de fer.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "_planche_v3_campus"))
from commun import *
sk.new(px=60, palette='decor'); RG = [[[-1, 'cape_d'], [-.35, 'wine'], [.1, 'red_d'], [.6, 'red_m'], [.89, 'red']]]
dk.facet(sk.lathe('socle', [(9, 0), (9, 3), (6, 5), (3, 6)], FERC, 'socle', seg=8, rings=0)); sk.lathe('pied', [(3, 5), (3, 15)], FERC, 'socle')
CO = sk.empty('haut', (0, 0, -6)); avant = set(bpy.context.scene.objects)
dk.plate('coffre', dk.arch(24, 32, 17, z=20), 18, RG, 'coffre', loc=(0, 2, 0), bevel=1.6); dk.plate('porte', dk.arch(17.6, 26, 13, z=22), 2, r5('cape_d', 'cape_l', 'wine', 'red_d', 'red_m'), 'porte', loc=(0, -7.4, 0), bevel=.6)
planche('base', (0, 1, 20), (27, 20, 3.4), FERC, 'base'); planche('levre', (0, -9.4, 39), (12, 3, 4), 'gold', 'fente'); sk.box('fente', (0, -11.2, 38.8), (8.4, .6, 2), 'ink', 'fente')
dk.plate('env', [(-6.6, 24), (6.6, 24), (6.6, 33), (-6.6, 33)], 1.2, 'skin', 'env', loc=(0, -9.4, 0)); 
for s in (-1, 1): dk.limb('pli', [(s * 6.2, -10.4, 32.4), (0, -10.4, 28.6)], [.8, .8], 'skin_d', 'env', seg=6, sub=1)
sk.ball('cachet', (0, -10.4, 28.2), 1.9, 'red', 'env'); sk.tube('fl', (0, 2, 53), 2.6, 1.8, 4, 'gold', 'fleuron'); sk.tube('fleuron', (0, 2, 57), 2, .5, 5, 'gold', 'fleuron')
for o in set(bpy.context.scene.objects) - avant: o.parent = o.parent or CO
sk.render(); sk.done('boite_lettres')
