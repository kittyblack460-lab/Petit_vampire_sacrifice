# Lisiere de foret pour le pourtour : trois bosquets sombres mais lisibles (cypres, pins, feuillus), masses larges et sous-bois.
import os, sys; sys.path[:0] = [os.environ['SPRITEKIT'], os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '_planche_v3_lumieres')]
from commun import *
CY, SA, FE = 'cypres_c', 'saule_c', 'feuille_c'         # memes couleurs que les rampes du pilote, seuils decales vers le clair (le jeu assombrit encore cette lisiere)
for n in ('cypres', 'saule', 'feuille'): PAL['ramps'][n + '_c'] = [[t, f'{n}{i}'] for i, t in enumerate((-1, -.45, -.02, .42, .9))]
neuf(256)
def feuillage(n, m, mat, g, leaf=10, seed=1, **k):
    av = set(bpy.data.objects.keys()); o = dk.foliage(n, m, mat, g, leaf=leaf, cover=2.4, jitter=.15, shade=.8, seed=seed, **k); return [o] + [x for x in bpy.data.objects if x.name not in av and x is not o]
def tronc(n, x, y, h, r, g='tronc'): return [dk.limb(n, [(x - 1, y, -1), (x + 1, y, h * .35), (x - 1, y, h * .7), (x + 1, y, h)], [r * 1.5, r, r * .85, r * .6], 'ecorce', g, seg=20, bumps=.8)]
def cypres(n, x, y, h, w, mat, s):
    m = [(x + math.sin(i * 2.3 + s) * 2, y, 22 + (h - 30) * u, max(5, w * (math.sin(PI * min(1, .3 + u * .55)) if u < .4 else (1 - (u - .4) / .6) ** .75) + 3), w * .7, h * .13) for i, u in enumerate((0, .14, .28, .42, .56, .7, .84, .97))]
    return tronc(n + 't', x, y, 26, 6) + feuillage(n, m, mat, n, 9, s)
def pin(n, x, y, h, w, mat, s):
    """etages de rameaux qui retombent : chaque rameau prend la lumiere du cone, avec un peu de desordre"""
    L = tronc(n + 't', x, y, 34, 6); rnd = random.Random(s); et = 8; z0 = 20; H = h - z0
    for i in range(et):
        u = i / et; r = w * (1 - u) ** .85 + 5; zb = z0 + H * u * .93; e = H / et * 2.1; p = dk.Pile([mat])
        sk_ = sk.lathe(f'{n}c{i}', [(r * .72, 4), (.1, e)], mat, f'{n}{i}', loc=(x, y, zb), seg=32); L.append(sk_)
        for rang, (k, z1) in enumerate(((.62, .52), (1, .3))):
            m = max(7, int(2 * PI * r * k / 6.5))
            for j in range(m):
                t = 2 * PI * (j + rnd.uniform(-.25, .25) + rang * .5) / m
                if math.sin(t) > .45: continue
                c, q = math.cos(t), math.sin(t); R1 = r * k * rnd.uniform(.88, 1.08); R0 = R1 * .42; dz = rnd.uniform(-2.5, 2); la = PI * 1.25 / m; zz = lambda R: zb + e * (1 - R / r) * .8 + dz
                P = lambda R, d, z: V((x + R * math.cos(t + d), y + R * math.sin(t + d), z)); N = V((c * .75, q * .75, .55)) + V([rnd.gauss(0, .16) for _ in range(3)]); hi = zz(R0) ; lo = zz(R1) - 6
                p.face([P(R0, -la * 1.3, hi), P(R1 * .8, -la * .95, (hi + lo) / 2 - 1), P(R1, 0, lo), P(R1 * .8, la * .95, (hi + lo) / 2 - 1), P(R0, la * 1.3, hi)], 0, N.normalized())
        L.append(p.build(f'{n}r{i}', f'{n}{i}'))
    return L
def feuillu(n, x, y, h, w, mat, s):
    m = [(x + 3, y + 4, h - w * .55, w * .66, w * .5, w * .52), (x - w * .5, y, h - w * .82, w * .5, w * .42, w * .42), (x + w * .62, y, h - w * .9, w * .48, w * .42, w * .42), (x - w * .72, y - 6, h - w * 1.22, w * .36, w * .3, w * .3), (x + w * .12, y - 12, h - w * 1.12, w * .56, w * .38, w * .4)]
    L = tronc(n + 't', x, y, h - w * 1.1, 9)
    for q, r in ((-1, 5), (1, 5)): L.append(dk.limb(f'{n}b{q}', [(x, y, h - w * 1.95), (x + q * w * .28, y - 2, h - w * 1.6), (x + q * w * .5, y - 2, h - w * 1.2)], [6, r, 3], 'ecorce', 'tronc', seg=14, bumps=.5))
    for i, q in enumerate(m): L += feuillage(f'{n}{i}', [q], mat, f'{n}{i}', 10, s + i)
    return L
def sousbois(n, s, mat=CY):
    rnd = random.Random(s); xs = [-104 + 26 * i + rnd.uniform(-5, 5) for i in range(9)]
    return feuillage(n, [(max(-104, min(104, x)), -8 + rnd.uniform(-1, 1), 7 + 2 * abs(math.sin(i * 1.9 + s)), 16, 7, 8 + 7 * abs(math.sin(i * 1.9 + s))) for i, x in enumerate(xs)], mat, n, 9, s)
A = cypres('a0', -6, 10, 208, 28, CY, 1) + cypres('a1', -68, 2, 164, 26, SA, 4) + cypres('a2', 60, 0, 182, 27, CY, 7) + sousbois('as', 2, FE)
B = pin('b0', -44, 6, 214, 52, CY, 1) + pin('b1', 54, 0, 172, 46, FE, 2) + sousbois('bs', 5)
C = feuillu('c0', -40, 8, 212, 66, CY, 1) + feuillu('c1', 60, 0, 164, 50, SA, 9) + sousbois('cs', 8, FE)
sk.variants([A, B, C]); sk.render(frames=range(1, 4), ms=700); sk.done('foret_fond')
