# Trois piles de vieux livres : la haute, la penchee, celle au livre ouvert.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), '_planche_v3_savoir'))
from savoir import *
sk.new(px=60, palette='decor')
VIO = rampe('hair_m', 'hair_l', 'moon', 'moon', 'shade2'); CRA = rampe('cape', 'cape_e', 'red_d', 'red_m', 'red'); BLE = rampe('eau0', 'eau1', 'eau2', 'eau3', 'eau4'); VER = rampe('feuille0', 'feuille1', 'vertdegris2', 'vertdegris3', 'vertdegris4'); BRU = rampe('bois0', 'bois2', 'bois3', 'bois4', 'cuivre4'); PAGE = rampe('skin_d', 'skin_d', 'skin_m', 'skin_s', 'skin')
def livre(n, x, y, z, w, h, d, a, c, dos=True, or_=True):
    """livre couche : tranche vers la camera, ou dos bombe a nerfs dores"""
    e = sk.empty('e' + n, (x, y, z)); e.rotation_euler = (0, 0, math.radians(a)); g = n
    sk.box(n + 'p', (0, 0, h / 2), (w - 3, d - 3, h - 2), PAGE, g, e)
    for k, q in (('b', 1), ('h', h - 1)): sk.box(n + k, (0, 0, q), (w, d, 2.2), c, g, e)
    if dos:
        sk.box(n + 'd', (0, -d / 2 + .6, h / 2), (w, 2.4, h), c, g, e)
        if or_: [sk.box(f'{n}n{s}', (s * w * .32, -d / 2 - .4, h / 2), (2.4, 2, h + .2), 'gold', g, e) for s in (-1, 1)]
def haute():
    livre('a1', 0, 0, 0, 38, 8, 26, 3, VIO); livre('a2', 1, 0, 8, 34, 7, 24, -6, CRA, or_=False); livre('a3', -1, 0, 15, 36, 9, 25, 5, BLE, dos=False); livre('a4', 1, 0, 24, 30, 7, 22, -4, VER); livre('a5', 0, 0, 31, 26, 6, 19, 8, BRU, or_=False)
    dk.limb('a_s', [(8, -11, 33), (9, -12.6, 29), (8, -13, 24)], [1.4, 1.4, 1.6], 'red', 'a_s', seg=8)
def penchee():
    livre('b1', -4, 0, 0, 36, 8, 26, -4, BLE); livre('b2', -3, 0, 8, 31, 7, 23, 6, VIO, dos=False); livre('b3', -5, 0, 15, 28, 6, 21, -5, CRA)
    e = sk.empty('eb', (17.5, -2, 0)); e.rotation_euler = (0, math.radians(-20), 0); sk.box('b4p', (0, 0, 14), (5, 17, 25), PAGE, 'b4', e); [sk.box(f'b4{s}', (s * 3.4, 0, 14), (2.2, 19, 28), VER, 'b4', e) for s in (-1, 1)]; sk.box('b4d', (0, -9, 14), (8.6, 2.2, 28), VER, 'b4', e); [sk.box(f'b4n{z}', (0, -10, z), (8.8, 1.6, 2.4), 'gold', 'b4', e) for z in (7, 21)]
def ouverte():
    livre('c1', 0, 0, 0, 40, 9, 27, -3, CRA); livre('c2', 0, 0, 9, 35, 7, 24, 5, VER, dos=False); livre('c3', 0, 0, 16, 32, 7, 22, -4, VIO)
    e = sk.empty('ec', (0, -1, 25)); e.rotation_euler = (math.radians(24), 0, 0); sk.box('c4r', (0, 0, 0), (38, 21, 2), BLE, 'c4', e)
    for s in (-1, 1):
        p = dk.Pile([[[-1, 'skin_d'], [.2, 'shade'], [.5, 'skin'], [.93, 'white']], 'skin_d', 'shade2']); N = 8; q = lambda u: (s * (.6 + 17 * u), 1.6 + 3.6 * math.sin(math.pi * min(1, u * 1.12) ** .7) * (1 - .35 * u))
        for i in range(N): (x0, z0), (x1, z1) = q(i / N), q((i + 1) / N); f = [(x0, -9, z0), (x1, -9, z1), (x1, 9.6, z1), (x0, 9.6, z0)]; p.face(f if s > 0 else f[::-1], 0); f = [(x0, -9, 1), (x1, -9, 1), (x1, -9, z1), (x0, -9, z0)]; p.face(f if s > 0 else f[::-1], 1)
        for j in range(3): L = (10, 11, 7)[j]; y = 5.6 - 5.4 * j; p.face([(s * 9 - L / 2, y - 1.3, 6), (s * 9 + L / 2, y - 1.3, 6), (s * 9 + L / 2, y + 1.3, 6), (s * 9 - L / 2, y + 1.3, 6)], 2, (0, 0, 1))
        p.build(f'c_page{s}', f'c_page{s}', e)
S = []
for f in (haute, penchee, ouverte): a = noms(); f(); S.append([o for o in objs_apres(a) if o.type == 'MESH'])
visibles(S); sk.render(frames=range(1, 4)); sk.done('pile_livres')
