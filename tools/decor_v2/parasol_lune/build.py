# Parasol de la terrasse : toile a pans prune et creme, volants, croissant dore au sommet, pied de pierre.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "_planche_v3_campus"))
from commun import *
sk.new(px=112, palette='decor'); N, R0, Z0, Z1 = 10, 43, 60, 86; tour = math.radians(18 - 90)
dk.facet(sk.lathe('socle', [(12, 0), (12, 4), (9, 6), (4, 8)], 'pierre', 'socle', seg=8, rings=0)); sk.lathe('mat', [(2.3, 6), (2.3, 84)], BOIS, 'mat'); sk.lathe('bague', [(3.6, 30), (3.6, 33)], 'gold', 'mat')
def pan(k):
    """un pan de toile bombe entre deux baleines, avec son volant festonne"""
    v, f = [], []; A, B = 12, 8
    for i in range(B + 3):
        for j in range(A + 1):
            u = j / A; a = tour + 2 * math.pi * (k + u) / N; creux = math.sin(math.pi * u)
            if i <= B: t = i / B; r = R0 * t * (1 - .035 * creux * t); z = Z1 - (Z1 - Z0) * (t ** 1.35) - 1.6 * creux * t
            else: r = R0 * (1 - .035 * creux) + .6 * (i - B); z = Z0 - 1.6 * creux - (i - B) * (2.2 + 1.5 * creux)
            v.append((r * math.cos(a), r * math.sin(a), z))
    for i in range(B + 2): f += [(i * (A + 1) + j, (i + 1) * (A + 1) + j, (i + 1) * (A + 1) + j + 1, i * (A + 1) + j + 1) for j in range(A)]
    me = bpy.data.meshes.new('pan'); me.from_pydata(v, [], f); me.update(); o = bpy.data.objects.new('pan', me); bpy.context.scene.collection.objects.link(o)
    return sk._finish(o, f'pan{k}', f'pan{k % 2}', PANS[k % 2], None)
PANS = ([[[-1, 'tuile1'], [.1, 'tuile2'], [.42, 'tuile3'], [.86, 'tuile4']]], [[[-1, 'skin_d'], [.1, 'skin_m'], [.42, 'skin_s'], [.7, 'skin']]])
for k in range(N): pan(k)
sk.lathe('chapeau', [(6, 84.5), (4.5, 87.5), (2, 89), (2, 92)], 'gold', 'chapeau'); dk.plate('lune', croissant(0, 99, 8, .4, .5), 3, 'gold', 'lune', bevel=.8)
sk.render(); sk.done('parasol_lune')
