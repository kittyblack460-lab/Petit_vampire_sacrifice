# Flaques d'eau de nuit : bord net et mouille, reflet de lune brise par les rides. 3 formes, vue du dessus.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '_planche_v3_sols'))
from commun3 import *
sk.new(px=112, palette=palette(rive='16202C', nuit='182A47', nuit2='20395A', nuit3='2A5684', lune='7FAFD0', lune2='CFE4F0')); lots = []
def forme(blobs, g, k=0):
    """Contour lisse d'une reunion de ronds (rayon cherche depuis le centre), avec petite irregularite."""
    out = []
    for i in range(64):
        a = 2 * PI * i / 64; r = 0
        for q in range(1, 110):
            x, y = q * .5 * math.cos(a), q * .5 * math.sin(a)
            if sum(math.exp(-(((x - c) / s) ** 2 + ((y - d) / (s * .72)) ** 2)) for c, d, s in blobs) > .42: r = q * .5
        r += 1.6 * math.sin(3 * a + g) + 1.1 * math.sin(5 * a + 2 * g) + k; out.append((r * math.cos(a), r * math.sin(a)))
    return out
F = [[(-14, 3, 28), (18, -4, 26)], [(0, 0, 26), (-22, -7, 15), (20, 9, 17)], [(0, 4, 21), (13, -7, 17)]]
def ride(p, x, y, l, z, m, e=2.2):
    cm.poly(p, [(x - l / 2, y), (x - l * .2, y - e / 2), (x + l * .25, y - e / 2), (x + l / 2, y), (x + l * .2, y + e / 2), (x - l * .25, y + e / 2)], z, m)
for v, b in enumerate(F):
    rnd = random.Random(9 + v); p = dk.Pile(['rive', 'nuit', 'nuit2', 'nuit3', 'lune', 'lune2', 'pave6']); f = forme(b, v * 1.7)
    cm.poly(p, dk.inset(f, -1.8), 1, 0); cm.poly(p, f, 2, 1); cm.poly(p, [(x * .8 + 2, y * .74 + 2.5) for x, y in f], 3, 2)
    haut = [(x, y) for x, y in f if math.atan2(y, x) > .15 and math.atan2(y, x) < 2.0]; cm.trait(p, [(x * .965, y * .95) for x, y in haut], 1.7, 4, 3)      # lisere du cote de la lune
    lx, ly = ((13, 4), (4, 3), (3, 3))[v]
    if v == 0:                                             # croissant de lune reflete, avec une ride dessous
        r = 9; n = 16; ext = [cm.pol(r, a, (lx, ly)) for a in [PI * .45 + PI * 1.2 * i / n for i in range(n + 1)]]; A, B = ext[0], ext[-1]
        inte = []
        for i in range(n + 1): t = i / n; e = math.sin(PI * t) * r * .5; mx, my = A[0] + (B[0] - A[0]) * t, A[1] + (B[1] - A[1]) * t; inte.append((mx + e * math.cos(PI * 1.05), my + e * math.sin(PI * 1.05)))
        for i in range(n): cm.poly(p, [ext[i], ext[i + 1], inte[i + 1], inte[i]], 5, 5)
        ride(p, lx - 1, ly - 13, 14, 5, 4); ride(p, lx + 3, ly - 17, 8, 5, 3)
    else:                                                  # colonne de lumiere brisee par les rides
        for k, (l, m) in enumerate(((8, 4), (15, 5), (12, 5), (9, 4), (6, 3))[:5 if v == 1 else 4]): ride(p, lx + (-1.5, 1, -1, 2, 0)[k] , ly + 8 - k * 4.2, l, 5, m, 2.3)
    for x, y, l in (((-20, 6, 15), (-24, -4, 10), (-9, -11, 12)), ((-16, 2, 11), (22, 11, 9), (-24, -8, 8)), ((-11, 1, 8), (15, -11, 8)))[v]: ride(p, x, y, l, 5, 3)
    lots.append([p.build(f'flaque{v}', 'sol')])
sk.variants(lots); sk.render(frames=range(1, 4), views=('sol',)); sk.done('decal_flaque')
