# Chat noir assis, tourne vers la droite, yeux jaunes : la queue bat, un clignement par boucle. Le corps ne bouge pas.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "_planche_v3_campus"))
from commun import *
sk.new(px=60, palette='decor'); P = [[[-1, 'hair_d'], [-.05, 'hair'], [.34, 'hair_m'], [.6, 'hair_l'], [.8, 'moon']]]
sk.ball('croupe', (-3, 2, 8), (9.5, 8, 8.4), P, 'corps'); sk.ball('buste', (1.5, -1, 13), (7, 6.4, 10), P, 'corps', rot=(0, .16, 0)); sk.ball('cuisse', (-4.5, -4, 5.6), (6.4, 4, 5.4), P, 'cuisse')
for i, x in enumerate((1.6, 6)): dk.limb(f'patte{i}', [(x - .4, -5 + i, 12), (x, -6 + i, 6), (x + .6, -6.4 + i, 1.8)], [2.6, 2.2, 2.3], P, f'patte{i}', seg=12); sk.ball(f'pied{i}', (x + 1.2, -7 + i, 1.6), (3, 2.8, 1.8), P, f'patte{i}')
T = (3.4, -3, 26); sk.ball('tete', T, (9.4, 7.4, 7.6), P, 'tete'); sk.ball('museau', (T[0] + 1.8, T[1] - 6.4, T[2] - 2.6), (3.6, 2.4, 2.4), P, 'tete')
for s in (-1, 1):
    x = T[0] + s * 5.6; dk.plate(f'oreille{s}', [(x - 4.2, 30), (x + 4.2, 30), (x + s * 2.8, 40.6)], 4, P, 'tete', loc=(0, -2, 0), bevel=1); dk.plate(f'or{s}', [(x - 1.7, 31.6), (x + 1.9, 31.6), (x + s * 1.9, 37)], 1, 'tuile3', 'tete', loc=(0, -4.6, 0))
sk.box('nez', (T[0] + 1.8, T[1] - 9, T[2] - 1.6), (2.2, 1, 1.4), 'rosepale2', 'tete'); sk.lathe('collier', [(5.6, 18), (6, 19.4), (5.8, 20.6)], 'wine', 'collier', loc=(2.6, -2, 0)); sk.ball('grelot', (4.4, -8.6, 17.6), 1.8, 'gold', 'collier')
ouverts, clos, sets = [], [], []
for s in (-1, 1):
    x = 4.706 + s * 4.118; ouverts += [dk.plate(f'oeil{s}', cercle(x, 27, 2.75, 14, 2.75), 1, 'gold_l', 'yeux', loc=(0, -11.4, 0)), sk.box(f'pup{s}', (x, -12.2, 27), (1.1, .6, 3.6), 'ink', 'yeux')]; clos.append(sk.box(f'clos{s}', (x, -11.4, 26), (4.6, 1, 1.3), 'gold', 'yeux'))
for k in range(8):
    a = math.sin(2 * math.pi * k / 8); b = math.sin(2 * math.pi * k / 8 - 1.1)
    q = dk.limb(f'queue{k}', [(-9, 4, 4), (-15, 2, 3.4), (-19.5 - a, 0, 8), (-19.5 - 3 * a, 0, 15), (-18 - 5.4 * b, 0, 21.5), (-14.5 - 7 * b, 0, 24.5 - 1.4 * b)], [2.6, 2.5, 2.4, 2.4, 2.4, 1.9], P, 'queue', seg=12); sets.append([q] + (clos if k == 5 else []))
for o in ouverts:
    for f in range(1, 9): o.hide_render = f == 6; o.keyframe_insert('hide_render', frame=f)
for o in clos:
    for f in range(1, 9): o.hide_render = f != 6; o.keyframe_insert('hide_render', frame=f)
racine = sk.empty('racine')
for o in list(bpy.context.scene.objects): o.parent = racine if o is not racine else None
racine.scale = (.85,) * 3
sk.variants([[s[0]] for s in sets]); sk.render(frames=range(1, 9), ms=[190, 190, 190, 190, 190, 130, 190, 190], min_island=3); sk.done('chat_noir')
