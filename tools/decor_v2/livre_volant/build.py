# Livre volant : couverture violette, pages qui battent comme des ailes (boucle de 8 images). Centre de la case = pivot.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), '_planche_v3_savoir'))
from savoir import *
sk.new(px=60, palette='decor')
# vue du dessus : l'image montre le livre penche vers nous ; axe du dos = Y de l'image
PG = [[-1, 'skin_d'], [-.8, 'skin_m'], [-.6, 'skin_s'], [-.36, 'skin'], [.05, 'white']]; CO = [[-1, 'hair_m'], [-.5, 'hair_l'], [.1, 'moon']]
E = sk.empty('livre', (0, 0, 0))
def aile(p, s, ang, L, y0, y1, h, mat, tran=None, courbe=.5, ep=1.6):
    """une page ou un plat : bande courbe qui part du dos. ang : angle du bord (degres), courbe : retard du bout"""
    N = 8; pts = [(0, h)]
    for i in range(N): a = math.radians(ang) * (1 - courbe * (1 - (i + 1) / N)); x, z = pts[-1]; pts.append((x + L / N * math.cos(a), z + L / N * math.sin(a)))
    for (x0, z0), (x1, z1) in zip(pts, pts[1:]):
        f = [(s * x0, y0, z0), (s * x1, y0, z1), (s * x1, y1, z1), (s * x0, y1, z0)]; p.face(f if s > 0 else f[::-1], mat)
        if tran is not None: f = [(s * x0, y0, z0 - ep), (s * x1, y0, z1 - ep), (s * x1, y0, z1), (s * x0, y0, z0)]; p.face(f if s > 0 else f[::-1], tran)
    return pts
def etat(k):
    av = noms(); f = 2 * math.pi * k / 8; b = 18 + 44 * math.sin(f); c = 8 + 38 * math.sin(f - .7); dz = -2.6 * math.sin(f - .5)
    for s in (-1, 1):
        p = dk.Pile([CO, 'gold']); aile(p, s, c, 21, -14, 14, -2, 0); o = p.build(f'plat{k}{s}', f'plat{s}', E)
        p = dk.Pile([PG, 'skin_d']); aile(p, s, (b + c) / 2, 18.5, -12, 12, 0, 0, 1, ep=2.4); p.build(f'pageb{k}{s}', f'pageb{s}', E)
        p = dk.Pile([PG, 'skin_d', 'shade2']); pts = aile(p, s, b, 18.5, -12, 12, 2, 0, 1)
        for j in range(3): (x0, z0), (x1, z1) = pts[2], pts[(7, 7, 5)[j]]; y = 6.5 - 6 * j; q = [(s * x0, y - 1.3, z0 + 1.6), (s * x1, y - 1.3, z1 + 1.6), (s * x1, y + 1.3, z1 + 1.6), (s * x0, y + 1.3, z0 + 1.6)]; p.face(q if s > 0 else q[::-1], 2)
        p.build(f'pageh{k}{s}', f'pageh{s}', E)
    dk.limb(f'dos{k}', [(0, -14.4, -1.4), (0, 14.4, -1.4)], [2.2, 2.2], 'moon', 'dos', E, seg=10, sub=1); g = math.sin(f - 1.6); dk.limb(f'signet{k}', [(0, -11, 3), (.6 * g, -15, 1), (2 * g, -19, 0), (4.4 * g, -25, -3)], [1.2, 1.2, 1.2, 1.2], 'red', 'signet', E, seg=8)
    r = objs_apres(av)
    for o in r: o.location = (0, 0, 0); o['dz'] = dz
    return r
E.rotation_euler = (math.radians(54), 0, 0)
S = [etat(k) for k in range(8)]; visibles(S)
for k in range(8): sk.key(E, k + 1, location=(0, 3 - 2 * math.sin(2 * math.pi * k / 8 - .6), 0))
sk.render(frames=range(1, 9), views=('sol',), outline='ink', ms=95); sk.done('livre_volant')
