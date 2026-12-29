# Terrasse du cafe : gueridon rond a nappe claire, bougie allumee, deux chaises de fer tournees vers la table.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "_planche_v3_campus"))
from commun import *
sk.new(px=84, palette='decor')
def nappe(z0, z1, r):
    v, f, N, M = [], [], 96, 10
    for i in range(M + 1):
        t = i / M
        for k in range(N):
            a = 2 * math.pi * k / N; pli = math.cos(9 * a + .6); R = r + t * (1.2 + 1.5 * pli); z = z1 - t * (z1 - z0) - t * t * 1.8 * pli; v.append((R * math.cos(a), R * math.sin(a), z))
    for i in range(M): f += [(i * N + k, (i + 1) * N + k, (i + 1) * N + (k + 1) % N, i * N + (k + 1) % N) for k in range(N)]
    me = bpy.data.meshes.new('nappe'); me.from_pydata(v, [], f); me.update(); o = bpy.data.objects.new('nappe', me); bpy.context.scene.collection.objects.link(o)
    return sk._finish(o, 'nappe', 'nappe', [[[-1, 'skin_d'], [-.12, 'skin_m'], [.2, 'skin_s'], [.42, 'skin']]], None)
sk.lathe('pied', [(9, 0), (9, 1.5), (4, 4), (2, 7), (2, 20)], FERC, 'pied')
nappe(13, 27, 17); sk.lathe('dessus', [(17.2, 26.8), (17, 27.6), (0, 27.7)], [[[-1, 'skin']]], 'nappe'); sk.lathe('lisere', [(13.6, 27.9), (12.4, 27.9)], [[[-1, 'rosepale2']]], 'nappe')
sk.lathe('coupelle', [(0, 28), (4.2, 28), (4.6, 29.6), (3, 29.8)], 'gold', 'bougie'); sk.tube('cire', (0, 0, 33), 2.3, 2.1, 7, 'light', 'bougie')
dk.plate('flamme', [(-2.4, 38.4), (0, 36.8), (2.4, 38.4), (2.4, 41), (.5, 47), (-2, 42)], 1.5, 'flamme2', 'flamme', loc=(0, -1, 0)); dk.plate('coeur', [(-1.2, 38.8), (0, 37.8), (1.2, 38.8), (.2, 43.4)], 1, 'flamme4', 'flamme', loc=(0, -2.4, 0))
def chaise(s):
    p = sk.empty(f'ch{s}', (s * 29, 4, 0)); p.rotation_euler.z = s * math.radians(28); K = dict(parent=p); g = f'chaise{s}'     # dossier vers l'exterieur
    sk.lathe('assise', [(0, 16.5), (8, 16.5), (8.6, 17.6), (8, 18.8), (0, 19)], PRUNEC, g + 'a', **K)
    for a, b in ((-6, -5), (6, -5), (-6, 5), (6, 5)): barre('patte', (a * 1.15, b * 1.15, 0), (a * .8, b * .8, 17), 1.25, FERB, g, p)
    pts = [(math.cos(t) * 7.6, 7 + 1.2 * math.sin(t), 30 + 9 * math.sin(t)) for t in (math.pi * k / 8 for k in range(9))]
    dk.limb('dossier', [(8, 6, 17)] + pts + [(-8, 6, 17)], [1.45] * 11, FERB, g + 'd', p, seg=8, sub=3)
    dk.limb('coeur', [(0, 7, 18), (0, 7, 25), (3.2, 7, 30), (0, 7.4, 33.5), (-3.2, 7, 30), (0, 7, 25)], [1.1] * 6, FERB, g + 'd', p, seg=6, sub=3)
chaise(-1); chaise(1)
# flamme : 38 px (1,0 unite) au-dessus du pied, au milieu
sk.render(); sk.done('table_cafe')
