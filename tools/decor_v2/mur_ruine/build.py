# Trois pans de mur en ruine : ogive brisee, mur bas ecroule en escalier, angle avec contrefort. Lierre et pierres tombees.
import os, sys; sys.path[:0] = [os.environ['SPRITEKIT'], os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '_planche_v3_lumieres')]
from commun import *
import maconnerie as mc
neuf(144); R1 = [[-1, 'pierre1'], [-.1, 'pierre2'], [.25, 'pierre3'], [.75, 'pierre4']]; R2 = [[-1, 'pierre1'], [0, 'pierre2'], [.3, 'pierre3'], [.8, 'pierre4']]; RR = [[(a, b) for a, b in R1], [(a, b) for a, b in R2]]
def pan(n, profil, trou=None, y=0, ep=14, bw=20, bh=11, grp=None):
    """profil : [(x, hauteur), ...] = ligne de crete ; trou(x, z) = vrai dans l'ouverture"""
    xs = [p[0] for p in profil]; zmax = max(p[1] for p in profil); g = grp or n
    def h(x):
        for (a, u), (b, v) in zip(profil, profil[1:]):
            if a <= x <= b: return u + (v - u) * (x - a) / max(.01, b - a)
        return 0
    L = []; nb = round(zmax / bh); H = zmax / nb; rnd = random.Random(len(n) + int(zmax)); p = dk.Pile(RR + ['pierre1'])
    for j in range(nb):
        x = xs[0] - (j % 2) * bw * .45
        while x < xs[-1]:
            l = bw * rnd.uniform(.8, 1.25); a, b = max(x, xs[0]), min(x + l, xs[-1]); x += l
            if b - a < 5: continue
            c = (a + b) / 2; z0, z1 = j * H, (j + 1) * H
            if h(c) < z1 - H * .35: continue
            if trou and trou(c, (z0 + z1) / 2): continue
            t = rnd.choice((.45, .45, .5, .5, .5, .82, .12)); q = .7; e = 1.2; m = rnd.randrange(2); N = mc.ton((0, -1, 0), t); T = (0, .1, 1); a += q; b -= q; u0, u1 = z0 + q, z1 - q
            f = [(a + e, y - 1.4, u0 + e), (b - e, y - 1.4, u0 + e), (b - e, y - 1.4, u1 - e), (a + e, y - 1.4, u1 - e)]; k = [(a, y, u0), (b, y, u0), (b, y, u1), (a, y, u1)]
            p.face(f, m, N); p.face((k[0], k[1], f[1], f[0]), m, mc.ton((0, -1, 0), -.1)); p.face((k[3], k[0], f[0], f[3]), m, mc.ton((0, -1, 0), 0)); p.face((f[3], f[2], k[2], k[3]), m, mc.ton((0, 0, 1), .8)); p.face((f[1], k[1], k[2], f[2]), m, mc.ton((1, 0, 0), .8))
            p.face(((a, y, u1), (b, y, u1), (b, y + ep, u1), (a, y + ep, u1)), m, mc.ton(T, .85)); p.face(((b, y, u0), (b, y + ep, u0), (b, y + ep, u1), (b, y, u1)), m, mc.ton((1, 0, 0), .3)); p.face(((a, y, u0), (a, y, u1), (a, y + ep, u1), (a, y + ep, u0)), m, mc.ton((-1, 0, 0), -.3))
            p.face(((a - q, y + 1, z0), (b + q, y + 1, z0), (b + q, y + 1, z1 - .8), (a - q, y + 1, z1 - .8)), 2)      # fond des joints
    L.append(p.build(n, g)); return L
def tas(v, pts):
    r = []; rnd = random.Random(v * 7 + 1)
    for i, (x, y, s) in enumerate(pts): r.append(sk.box(f'tas{v}_{i}', (x, y, s * .36), (s * 1.35, s, s * .75), PIERRE, f'tas{v}_{i}', rot=(rnd.uniform(-.12, .12), rnd.uniform(-.14, .14), rnd.uniform(-.5, .5))))
    return r
def lierre(v, m, seed): return [dk.foliage(f'lierre{v}', m, 'feuille', leaf=6, cover=2.6, jitter=.32, shade=.7, seed=seed)] + [o for o in bpy.context.scene.objects if o.name.startswith(f'lierre{v}_core')]
# 1. ogive brisee
ogive = lambda x, z: 18 < z < 78 and abs(x + 6) < (17 if z < 52 else 17 * (1 - ((z - 52) / 26) ** 1.9))
A = pan('m0', [(-60, 30), (-52, 52), (-36, 78), (-22, 100), (0, 104), (12, 90), (24, 74), (40, 44), (60, 20)], ogive)
o = dk.arch(38, 64, spring=34, x=-6, z=17); i = dk.arch(30, 58, spring=33, x=-6, z=20); A.append(dk.plate('cadre', [q for q in o], 5, PIERRE, 'cadre', loc=(0, -3, 0), bevel=1, holes=[i]))
A += [dk.limb('meneau', [(-6, -3, 20), (-6, -3, 46), (-1.5, -3, 57), (4, -3, 62)], [1.8, 1.8, 1.6, 1.4], PIERRE, 'cadre', seg=8)] + tas(0, ((44, -12, 11), (57, -9, 7), (32, -14, 6), (-54, -11, 8)))
A += lierre(0, [(-52, -4, 9, 11, 5, 10), (-55, -4, 24, 7, 4, 13), (-47, -4, 33, 6, 4, 10), (-51, -3, 46, 7, 4, 9), (-41, -3, 57, 8, 4, 7), (-38, -3, 44, 3.5, 3, 7)], 3)
# 2. mur bas ecroule
B = pan('m1', [(-62, 56), (-46, 60), (-30, 48), (-14, 34), (4, 36), (20, 24), (38, 26), (62, 12)]) + tas(1, ((20, -13, 12), (34, -10, 9), (6, -14, 7), (54, -12, 8), (46, -15, 5)))
B += lierre(1, [(-50, 0, 57, 13, 6, 6), (-36, -1, 51, 9, 5, 5), (-57, -4, 44, 7, 4, 12), (-47, -4, 47, 6, 4, 9), (-38, -4, 44, 4, 3, 8), (-58, -5, 27, 4.5, 3, 10), (-25, -2, 45, 6, 4, 4)], 5)
# 3. angle avec contrefort et croix
C = pan('m2', [(-34, 80), (-20, 74), (-6, 58), (12, 52), (30, 38), (48, 40), (62, 22)]) + pan('m2c', [(-60, 88), (-50, 98), (-34, 92)], y=-9, ep=22, bw=15) + [sk.box('m2t', (-47, 2, 30), (32, 28, 4), PIERRE, 'm2t'), sk.box('m2s', (-47, 1, 3.5), (34, 28, 7), PIERRE, 'm2t')]
C += [dk.plate('niche3', dk.arch(13, 28, z=48, x=-47), 2, 'pierre1', 'niche3', loc=(0, -10.6, 0)), sk.box('cr1', (-47, -12.5, 59), (2.8, 2, 18), 'statue3', 'cr'), sk.box('cr2', (-47, -12.5, 63), (8.4, 2, 2.8), 'statue3', 'cr')] + tas(2, ((26, -13, 10), (40, -11, 8), (54, -13, 11), (12, -12, 6)))
C += lierre(2, [(45, -3, 38, 11, 5, 6), (32, -2, 40, 7, 4, 4), (55, -4, 28, 8, 5, 9), (44, -4, 28, 5, 4, 8), (59, -5, 13, 7, 4, 10), (50, -5, 8, 7, 4, 6)], 9)
sk.variants([A, B, C]); sk.render(frames=range(1, 4), ms=700); sk.done('mur_ruine')
