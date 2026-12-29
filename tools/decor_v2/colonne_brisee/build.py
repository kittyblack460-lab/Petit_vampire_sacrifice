# Colonnes brisees : 1 debout, cassee en biais, chapiteau tombe ; 2 couchee, tambours au sol.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), '_planche_v3_savoir'))
from savoir import *
sk.new(px=112, palette='decor')
def fut(n, h, r=11, casse=None, loc=(0, 0, 0), rot=(0, 0, 0), g=None, m=CLAIRE):
    """fut cannele ; casse(angle) -> hauteur ajoutee au bord casse. Vertical, puis tourne par rot"""
    K = 10; seg = K * 8; rows = 10; v = []; f = []; mt = []
    for j in range(rows + 1):
        for i in range(seg):
            a = 2 * math.pi * i / seg; q = r - 1.7 * abs(math.sin(K * a / 2)) ** .7 * -1 - 1.7; z = (h + (casse(a) if casse else 0)) * j / rows; v.append((q * math.cos(a), q * math.sin(a), z))
    for j in range(rows): f += [(j * seg + i, j * seg + (i + 1) % seg, (j + 1) * seg + (i + 1) % seg, (j + 1) * seg + i) for i in range(seg)]
    c = len(v); v.append((0, 0, h + (min(casse(a / 3) for a in range(19)) * .4 if casse else 0))); f += [(rows * seg + i, rows * seg + (i + 1) % seg, c) for i in range(seg)]; f.append(tuple(range(seg))[::-1])
    me = bpy.data.meshes.new(n); me.from_pydata(v, [], f); me.update(); o = bpy.data.objects.new(n, me); bpy.context.scene.collection.objects.link(o); sk._finish(o, n, g or n, [m, 'statue2'], None, smooth=False); o.location = loc; o.rotation_euler = rot
    for k in range(rows * seg, rows * seg + seg): me.polygons[k].material_index = 0
    return o
def debout():
    sk.box('a_pl', (-10, 0, 3), (36, 30, 6), 'pierre', 'a_pl'); sk.lathe('a_b', [(15, 6), (16, 8), (16, 10), (13.5, 11.5), (14.5, 13), (14.5, 15), (12, 16)], CLAIRE, 'a_b', loc=(-10, 0, 0), rings=1)
    fut('a_f', 52, 11.6, lambda a: 9 * math.cos(a - 2.7) + 2.6 * math.sin(3 * a + 1) + 1.6 * math.sin(7 * a), (-10, 0, 15)); lierre('a_l', [[(-19, 12), (-17, 20), (-9, 32), (-6, 46), (-10, 60)]], -13, seed=6, ampleur=5, densite=1.1)
    e = sk.empty('a_e', (23, -4, 10)); e.rotation_euler = (math.radians(6), math.radians(17), math.radians(-14)); sk.lathe('a_c', [(8, -9), (8.6, -5), (9.6, -1), (12, 3), (13, 4)], CLAIRE, 'a_c', e, rings=1); sk.box('a_t', (0, 0, 6.4), (25, 25, 5), MUR_C, 'a_t', e); sk.tube('a_mort', (0, 0, 9), 4.4, 4.4, .4, 'statue1', 'a_t', e)
    for s in (0, 1, 2, 3): a = s * math.pi / 2 + math.pi / 4; sk.ball(f'a_v{s}', (13 * math.cos(a), 13 * math.sin(a), 0), 4.4, CLAIRE, 'a_v', e, seg=14)
    dk.facet(sk.ball('a_p', (8, -14, 2), (5, 4, 3.4), CLAIRE, 'a_p', seg=8)); brins('a_br', [(-27, -10, 1), (34, -11, .9)], seed=3)
def couchee():
    fut('b_f', 46, 11.4, lambda a: 5 * math.cos(a - 1) + 2 * math.sin(3 * a), (-36, 2, 10.6), (0, math.radians(90), math.radians(4))); fut('b_g', 17, 11.4, lambda a: 2 * math.sin(3 * a + 2), (21, -4, 10.6), (0, math.radians(90), math.radians(-24)))
    sk.lathe('b_b', [(15.5, 0), (15.5, 3), (13, 5), (14, 7), (11.6, 9)], CLAIRE, 'b_b', loc=(-38.6, 2.4, 11), rings=1).rotation_euler = (0, math.radians(90), math.radians(4))
    dk.facet(sk.ball('b_p', (12, -13, 2.4), (5, 4, 3.6), CLAIRE, 'b_p', seg=8)); dk.facet(sk.ball('b_p2', (41, -7, 2), (4.4, 4, 3), MUR_P, 'b_p2', seg=8)); mousse('b_m', [(-20, -8, 3, 8, 3, 3.6), (-10, -2, 21, 7, 5, 3)], 4); brins('b_br', [(-6, -12, 1.1), (33, -14, .9), (-40, -11, .9)], seed=5)
S = []
for f in (debout, couchee): a = noms(); f(); S.append([o for o in objs_apres(a) if o.type == 'MESH'])
visibles(S); sk.render(frames=(1, 2)); sk.done('colonne_brisee')
