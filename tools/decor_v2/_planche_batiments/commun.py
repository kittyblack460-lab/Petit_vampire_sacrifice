"""Pieces communes aux quatre batiments : maconnerie, toits, fenetres habitees, pinacles, lierre, vraies ombres portees.
Repere : 1 unite = 1 px, x a droite, -Y vers la camera, z en haut. (0, 0, 0) = pied (rang 7 du bas).
Clarte : le jeu multiplie l'image par 0,7 la nuit. Murs et toits en teintes moyennes, noir reserve aux creux."""
import json, math, os, random, sys
sys.path.insert(0, os.environ['SPRITEKIT'])
import bpy
from mathutils import Vector as V
import spritekit as sk, decorkit as dk
C20, S20 = math.cos(math.radians(20)), math.sin(math.radians(20))
R = random.Random(3)
ACC = {}
_fin = sk._finish                                         # une rampe ecrite en liste vaut une seule matiere
def _finish(o, name, grp, mats, parent, smooth=True): return _fin(o, name, grp, [mats] if isinstance(mats, list) and mats and isinstance(mats[0], (list, tuple)) and len(mats[0]) == 2 and isinstance(mats[0][0], (int, float)) else mats, parent, smooth)
sk._finish = _finish

def ecran(p): return [round(p[0], 1), round(p[2] * C20 + p[1] * S20, 1)]
def acc(cle, p, **k):
    d = dict(zip('xy', ecran(p)), **k); ACC.setdefault(cle, []).append(d); return d

# ---------- tons ----------
def rampe(*c): return [[t, n] for t, n in zip((-1, -.3, .15, .6, .88), c)]
def ton(n, t):
    """normale proche de n dont l'eclairage vaut t : choisit la teinte d'une pierre"""
    L = sk.light_dir('decor'); n = V(n).normalized(); o = n - L * n.dot(L); o = o.normalized() if o.length > 1e-4 else L.orthogonal().normalized()
    return L * t + o * math.sqrt(max(0, 1 - t * t))

# ---------- reperes de surface : f(u, v, h) -> point, h = saillie ----------
def face(x0, y, z0): return (lambda u, v, h: V((x0 + u, y - h, z0 + v))), (0, -1, 0)
def pente(x0, y0, z0, dy, dz):
    """toit : u le long de x, v le long de la pente (px)"""
    l = math.hypot(dy, dz); a, b = dy / l, dz / l
    return (lambda u, v, h: V((x0 + u, y0 + a * v - b * h, z0 + b * v + a * h))), (0, -b, a)

def briques(p, f, n, w, h, bw, bh, mats=(0,), clair=.12, sombre=.13, joint=1.6, bosse=1.4, trous=(), dans=None, usure=.015, droite=0, rnd=R):
    """assises de pierres bosselees. trous : zones (u0, v0, u1, v1) laissees vides ; droite : part de pierres claires en plus a droite"""
    rows = max(1, round(h / bh)); H = h / rows
    for j in range(rows):
        u = -(j % 2) * bw * .5 - rnd.uniform(0, bw * .15)
        while u < w:
            L = bw * rnd.uniform(.78, 1.22); a, b = max(0, u), min(w, u + L); u += L
            if b - a < 5: continue
            z0, z1 = j * H, (j + 1) * H; c = ((a + b) / 2, (z0 + z1) / 2)
            if dans and not dans(*c): continue
            for t in trous:
                if t[0] < b and t[2] > a and t[1] < z1 - 2 and t[3] > z0 + 2: a, b = (a, t[0]) if t[0] - a > b - t[2] else (t[2], b)
            if b - a < 4: continue
            if rnd.random() < usure: continue
            g = joint / 2; a += g; b -= g; z0 += g; z1 -= g; r = rnd.random(); lum = clair + droite * c[0] / w
            t = .68 if r < lum else .02 if r > 1 - sombre else .4
            q = [f(a, z0, 0), f(b, z0, 0), f(b, z1, 0), f(a, z1, 0)]; e = 1.2; s = [f(a + e, z0 + e, bosse), f(b - e, z0 + e, bosse), f(b - e, z1 - e, bosse), f(a + e, z1 - e, bosse)]
            m = rnd.choice(mats); nn = ton(n, t)
            for i in range(4): k = (i + 1) % 4; p.face((q[i], q[k], s[k], s[i]), m, ton(n, max(-.25, t - .3)) if i in (0, 3) else nn)
            p.face(s, m, nn)

def mur(nom, x0, x1, z0, z1, y, ramp, bw=34, bh=15, fond='pierre0', trous=(), grp=None, dans=None, epais=30, **k):
    """mur de face. trous en coordonnees du monde (x0, z0, x1, z1)"""
    if dans is None: sk.box(nom + '_f', ((x0 + x1) / 2, y + epais / 2, (z0 + z1) / 2), (x1 - x0, epais, z1 - z0), fond, grp or nom)
    p = dk.Pile(list(ramp)); f, n = face(x0, y, z0)
    briques(p, f, n, x1 - x0, z1 - z0, bw, bh, range(len(p.mats)), trous=[(a - x0, b - z0, c - x0, d - z0) for a, b, c, d in trous], dans=(lambda u, v: dans(u + x0, v + z0)) if dans else None, **k)
    return p.build(nom, grp or nom)

def tuiles(nom, f, n, bords, longueur, ramp, tw=15, th=11, rond=False, grp=None, clair=.13, sombre=.14, droite=0, lev=2.2, base=0, rnd=R):
    """rangs de tuiles qui se recouvrent. bords(v) -> (u min, u max)"""
    p = dk.Pile(list(ramp)); rows = max(1, round(longueur / th)); H = longueur / rows; nz = n if callable(n) else lambda u: n
    for j in range(rows):
        v0, v1 = j * H, (j + 1) * H; lo, hi = bords(v0); lo1, hi1 = bords(v1); u = lo - tw * (.5 if j % 2 else 0) - rnd.uniform(0, 1.5)
        while u < hi:
            L = tw * (1 if rond else rnd.uniform(.8, 1.2)); a, b = max(lo, u), min(hi, u + L); u += L
            if b - a < 2.5: continue
            c = (a + b) / 2; r = rnd.random(); t = min(.97, base + (.93 if r < clair + droite * (c - lo) / max(1, hi - lo) else .4 if r > 1 - sombre else .74)); m = rnd.randrange(len(p.mats)); nn = ton(nz(c), t)
            a2, b2 = a + .6, b - .6; at, bt = max(lo1, a2), min(hi1, b2)
            low = [(a2, v0 + (3.6 if rond else 0)), (a2 + (b2 - a2) * .22, v0 + (1 if rond else 0)), ((a2 + b2) / 2, v0), (b2 - (b2 - a2) * .22, v0 + (1 if rond else 0)), (b2, v0 + (3.6 if rond else 0))]
            if bt - at < 1: at = bt = min(max(c, lo1), hi1)
            p.face([f(x, z, lev) for x, z in low] + [f(bt, v1 + 1.5, .4), f(at, v1 + 1.5, .4)], m, nn)
            for q, s in zip(low, low[1:]): p.face((f(*q, 0), f(*s, 0), f(*s, lev), f(*q, lev)), m, ton(nz(c), -.2))
    return p.build(nom, grp or nom)

def toit(nom, x0, x1, y0, z0, dy, dz, ramp, fond='ardoise0', coupe=(0, 0), **k):
    """pan de toit face camera, de l'egout (y0, z0) au faitage ; coupe : recul du faitage a gauche et a droite (croupes)"""
    l = math.hypot(dy, dz); f, n = pente(x0, y0, z0, dy, dz); w = x1 - x0; b = lambda v: (coupe[0] * v / l, w - coupe[1] * v / l)
    p = dk.Pile(fond); p.face((f(0, 0, -1), f(w, 0, -1), f(w - coupe[1], l, -1), f(coupe[0], l, -1))); g = k.pop('grp', nom); p.build(nom + '_f', g)
    return tuiles(nom, f, n, b, l, ramp, grp=g, **k)

def facette(nom, A, B, S, ramp, base=0, fond='ardoise0', grp=None, T=None, **k):
    """pan de toit triangulaire (base A-B, sommet S) ou trapeze (T = coin haut droit). base : plus clair (+) ou plus sombre (-)"""
    A, B, S = V(A), V(B), V(S); T = V(T) if T else S; U = (B - A).normalized(); w = (B - A).length; N = U.cross(S - A).normalized(); W = N.cross(U); l = (S - A).dot(W); s0, s1 = (S - A).dot(U), (T - A).dot(U); g = grp or nom
    f = lambda u, v, h: A + U * u + W * v + N * h; p = dk.Pile(fond); p.face([f(0, 0, -1), f(w, 0, -1), f(s1, l, -1), f(s0, l, -1)]); p.build(nom + '_f', g)
    return tuiles(nom, f, tuple(N), lambda v: (s0 * v / l, w + (s1 - w) * v / l), l, ramp, grp=g, base=base, **k)

def cone(nom, x, y, z, r, h, ramp, fond='ardoise0', evase=.18, tw=11, th=9, rond=True, haut=0, **k):
    """toit pointu de tourelle, un peu evase en bas. haut : rayon au sommet"""
    prof = lambda v: haut + (r - haut) * ((1 - v) * (1 - evase) + evase * (1 - v) ** 4)
    l = math.hypot(r, h); g = k.pop('grp', nom)
    sk.lathe(nom + '_f', [(max(.1, prof(i / 10) - 1.5), h * i / 10) for i in range(11)], fond, g, loc=(x, y, z), rings=0, seg=48)
    def f(u, v, e): t = min(1, v / l); q = prof(t) + e * .8; a = -math.pi / 2 + u / r; return V((x + q * math.cos(a), y + q * math.sin(a), z + h * t + e * .4))
    nn = lambda u: (math.cos(-math.pi / 2 + u / r) * h / l, math.sin(-math.pi / 2 + u / r) * h / l, r / l)
    p = dk.Pile(list(ramp)); rows = max(1, round(l / th)); L0 = sk.light_dir('decor'); rnd = R
    for j in range(rows):
        v0, v1 = l * j / rows, l * (j + 1) / rows; q = prof(v0 / l); num = max(5, round(2 * math.pi * q / tw))
        for i in range(num):
            a = 2 * math.pi * (i + (j % 2) * .5) / num - math.pi; e = math.pi / num * .93
            if abs(a) > 1.75: continue
            A = lambda s, v, lv: f((a + s * e) * r, v, lv); base = V(nn(a * r)).normalized().dot(L0); t = base + .1 + rnd.choice((-.18, 0, 0, 0, .14)); N = ton(nn(a * r), max(-.9, min(.97, t)))
            low = [(-1, v0 + 3.2), (-.5, v0 + .8), (0, v0), (.5, v0 + .8), (1, v0 + 3.2)] if rond else [(-1, v0), (0, v0), (1, v0)]; m = rnd.randrange(len(p.mats))
            p.face([A(s, v, 2) for s, v in low] + [A(1, min(l, v1 + 1.5), .3), A(-1, min(l, v1 + 1.5), .3)], m, N)
            for s, w in zip(low, low[1:]): p.face((A(*s, 0), A(*w, 0), A(*w, 2), A(*s, 2)), m, ton(nn(a * r), -.4))
    return p.build(nom, g)

def tour(nom, x, y, z0, z1, r, ramp, fond='pierre0', bw=22, bh=13, grp=None):
    """tourelle ronde en pierres : la rondeur donne l'ombre a gauche et la lune a droite"""
    g = grp or nom; sk.tube(nom + '_f', (x, y, (z0 + z1) / 2), r, r, z1 - z0, fond, g); p = dk.Pile(list(ramp)); L0 = sk.light_dir('decor'); rows = max(1, round((z1 - z0) / bh)); H = (z1 - z0) / rows; num = max(6, round(2 * math.pi * r / bw))
    for j in range(rows):
        for i in range(num):
            a0 = 2 * math.pi * (i + .5 * (j % 2)) / num; a1 = a0 + 2 * math.pi / num; mid = (a0 + a1) / 2
            if math.sin(mid) > .35 or R.random() < .015: continue
            b0, b1, c0, c1 = a0 + .9 / r, a1 - .9 / r, z0 + j * H + .8, z0 + (j + 1) * H - .8; q = r + 1.3; t0 = R.choice((-.16, 0, 0, 0, .12)); mt = R.randrange(len(p.mats))
            for s in range(3):
                u, v = b0 + (b1 - b0) * s / 3, b0 + (b1 - b0) * (s + 1) / 3; k = V((math.cos((u + v) / 2), math.sin((u + v) / 2), 0)); t = k.dot(L0) * 1.25 + t0 + .14
                p.face([(x + q * math.cos(w), y + q * math.sin(w), z) for w, z in ((u, c0), (v, c0), (v, c1), (u, c1))], mt, ton(k, max(-.9, min(.95, t))))
    return p.build(nom, g)

def anneau(nom, x, y, z, r, h, ramp='statue_ombre', dr=4, grp=None):
    return sk.lathe(nom, [(r, 0), (r + dr * .5, h * .25), (r + dr, h * .55), (r + dr, h), (r, h)], ramp, grp or nom, loc=(x, y, z), rings=0, seg=48)

# ---------- vitres ----------
def coupe_convexe(poly, clip):
    """partie de poly dans le contour convexe clip (sens direct)"""
    for i in range(len(clip)):
        a, b = clip[i], clip[(i + 1) % len(clip)]; cote = lambda p: (b[0] - a[0]) * (p[1] - a[1]) - (b[1] - a[1]) * (p[0] - a[0]); r = []
        for k in range(len(poly)):
            p, q = poly[k - 1], poly[k]; s, t = cote(p), cote(q)
            if (s >= 0) != (t >= 0): m = s / (s - t); r.append((p[0] + (q[0] - p[0]) * m, p[1] + (q[1] - p[1]) * m))
            if t >= 0: r.append(q)
        poly = r
        if len(poly) < 3: return []
    return poly

CHAUD = ('verre0', 'verre1', 'verre2', 'verre3', 'verre4'); BLEU = ('astral0', 'astral0', 'astral1', 'astral2', 'astral3'); ROSE = ('flamme0', 'flamme0', 'flamme1', 'verre3', 'verre4')
NUIT = ('saule1', 'saule2', 'saule3', 'saule4')
def vitrage(nom, contour, y, lampe=None, gamme=CHAUD, force=1, carreau=8, losange=True, grp=None, portee=70):
    """petits carreaux au plomb. lampe (x, z) : point le plus clair ; None = piece eteinte, avec un reflet de lune en biais"""
    xs, zs = [p[0] for p in contour], [p[1] for p in contour]; x0, x1, z0, z1 = min(xs), max(xs), min(zs), max(zs); p = dk.Pile(list(gamme) if lampe else list(NUIT)); c = carreau
    for j in range(-1, int((z1 - z0) / c * (2 if losange else 1)) + 2):
        for i in range(-1, int((x1 - x0) / c) + 2):
            if losange: X, Z = x0 + (i + .5 * (j % 2)) * c, z0 + j * c * .65; q = [(X, Z - c * .65), (X + c / 2, Z), (X, Z + c * .65), (X - c / 2, Z)]
            else: X, Z = x0 + (i + .5) * c, z0 + (j + .5) * c; e = c / 2; q = [(X - e, Z - e), (X + e, Z - e), (X + e, Z + e), (X - e, Z + e)]
            q = coupe_convexe(q, contour)
            if len(q) < 3: continue
            if lampe: d = math.hypot((X - lampe[0]) * 1.2, Z - lampe[1]) / portee; m = 3.6 * force - 2.6 * d + R.uniform(-.45, .45) * (1 if losange else .55); m = max(0, min(4, round(m)))
            else: k = ((X - x0) + (Z - z0) * .55) % 46; m = 3 if 16 < k < 21 else 2 if 12 < k < 27 else 1 if R.random() < .6 else 0
            p.face([(a, y, b) for a, b in q], m)
    if p.v: return p.build(nom, grp or nom)

def cercle(x, z, r, n=20, rz=None): return [(x + r * math.cos(2 * math.pi * i / n), z + (rz or r) * math.sin(2 * math.pi * i / n)) for i in range(n)]
def rect(x, z, w, h): return [(x - w / 2, z), (x + w / 2, z), (x + w / 2, z + h), (x - w / 2, z + h)]
def cintre(w, h, x=0, z=0, n=12):
    r = w / 2; return [(x - r, z), (x + r, z)] + [(x + r * math.cos(math.pi * i / n), z + h - r * .55 + r * .55 * math.sin(math.pi * i / n)) for i in range(n + 1)]

def silhouette(nom, genre, x, y, z, s=1, sens=1, c='ecorce0', grp=None):
    """ombres chinoises derriere une vitre, pied du buste en (x, z)"""
    g = grp or nom; P = lambda pts, k='': dk.plate(nom + k, [(x + sens * a * s, z + b * s) for a, b in (pts if sens > 0 else pts[::-1])], 1, c, g, loc=(0, y, 0))
    E = lambda a, b, r, k, rz=None: dk.plate(nom + k, cercle(x + sens * a * s, z + b * s, r * s, 14, (rz or r) * s), 1, c, g, loc=(0, y, 0))
    if genre == 'lecteur':
        P([(-10, 0), (9, 0), (9, 10), (6, 17), (2, 20), (-3, 20), (-8, 17), (-10, 10)]); E(0, 26, 6.5, 't', 7); E(-5, 31, 3.6, 'c'); P([(7, 9), (17, 13), (17, 24), (15, 24), (6, 19)], 'l'); P([(2, 8), (9, 8), (13, 13), (11, 16), (2, 13)], 'b')
    elif genre == 'debout':                               # jeune femme de profil, une bougie a la main
        P([(-7, 0), (6, 0), (4, 12), (4.5, 20), (2, 23.5), (-3, 23.5), (-6, 20), (-4.5, 12)]); P([(-2, 22), (1.5, 22), (1.5, 27), (-2, 27)], 'n'); E(.5, 31, 5, 't', 5.6); P([(4.5, 29), (7, 30), (4.5, 32)], 'z'); E(-5, 34, 3.6, 'c'); P([(-6, 33), (-3, 27), (-5.5, 19), (-9, 25)], 'q')
        P([(2, 20), (3, 16), (11, 15), (12, 18), (5, 20)], 'b'); P([(10, 17), (12.4, 17), (12.4, 24), (10, 24)], 'g')
    elif genre == 'tasse':                                # cliente attablee, tasse levee
        P([(-10, 0), (7, 0), (6, 13), (3, 18), (-4, 18), (-9, 14)]); P([(-3, 16), (1, 16), (1, 21), (-3, 21)], 'n'); E(-.5, 25, 5.4, 't', 6); P([(4, 23), (7, 24), (4, 26.5)], 'z'); P([(-5, 20), (-2, 31), (-6.5, 30), (-9, 24), (-9.5, 16)], 'c'); P([(2, 13), (3, 8), (12, 12), (12, 16)], 'b'); P([(9.5, 15), (14.5, 15), (15.5, 20), (8.5, 20)], 'l')
    elif genre == 'chat':
        P([(-7, 0), (6, 0), (6, 6), (4, 11), (-3, 11), (-7, 5)]); E(3, 14, 5, 't'); P([(-1, 15), (2, 18), (0, 22)], 'o'); P([(4, 18), (7, 15), (6.5, 22)], 'o2'); P([(-7, 0), (-7, 3), (-14, 4), (-14, 1)][::-1], 'q')
    elif genre == 'plante':
        P([(-5, 0), (5, 0), (6, 8), (-6, 8)])
        for i, (a, b) in enumerate(((-9, 17), (-4, 22), (2, 24), (7, 20), (11, 14), (-12, 11))): P([(-1.2, 7), (1.2, 7), (a + 2.5, b - 3), (a, b), (a - 2.5, b - 3)], f'f{i}')
    elif genre == 'lampe':
        P([(-5, 0), (5, 0), (1.3, 3), (1.3, 12), (-1.3, 12), (-1.3, 3)])
    elif genre == 'lunette':                              # astronome a sa lunette
        P([(-12, 0), (2, 0), (2, 14), (-1, 19), (-8, 19), (-12, 14)]); E(-4, 25, 6.2, 't', 7); P([(-1, 21), (20, 31), (18, 37), (-3, 26)], 'l'); P([(9, 0), (11, 0), (12, 27), (9, 27)], 'p')

def livres(nom, contour, y, z0, z1, pas=17, c=('ecorce1', 'wine', 'verre0', 'bois3', 'eau2'), plein=.8, grp=None):
    """rayonnages vus a contre-jour : planches et dos de livres"""
    xs = [p[0] for p in contour]; p = dk.Pile(list(c)); z = z0
    while z < z1:
        q = coupe_convexe([(min(xs), z), (max(xs), z), (max(xs), z + 2.4), (min(xs), z + 2.4)], contour)
        if len(q) > 2: p.face([(a, y, b) for a, b in q], 0)
        x = min(xs) + 1
        while x < max(xs) - 2:
            w = R.choice((3, 3, 4, 5)); h = R.uniform(.45, .75) * pas
            if R.random() < plein:
                q = coupe_convexe([(x, z + 2), (x + w, z + 2), (x + w, z + 2 + h), (x, z + 2 + h)], contour)
                if len(q) > 2: p.face([(a, y + .2, b) for a, b in q], R.choice((0, 1, 1, 2, 2, 3, 4)))
            x += w + R.choice((0, .3, 1.8))
        z += pas
    return p.build(nom, grp or nom)

def rideaux(nom, x, y, z, w, h, ramp='red', ouvert=.34, noue=True, grp=None):
    """deux pans plisses, noues a mi-hauteur"""
    p = dk.Pile([ramp if isinstance(ramp, str) else list(ramp)]); g = grp or nom
    for s in (-1, 1):
        n = 5; rows = 10
        for j in range(rows):
            for i in range(n):
                def X(i, j): t = j / rows; k = ouvert * (.62 + .38 * abs(t - .38) / .62 if noue else 1); return x + s * (w / 2 - w * k * i / n)
                q = [(X(i, j), y, z + h * j / rows), (X(i + 1, j), y, z + h * j / rows), (X(i + 1, j + 1), y, z + h * (j + 1) / rows), (X(i, j + 1), y, z + h * (j + 1) / rows)]
                p.face(q if s < 0 else q[::-1], 0, ton((0, -1, 0), (.5, -.1, -.5)[i % 3]))
    return p.build(nom, g)

# ---------- fenetres ----------
def fenetre(nom, x, y, z, w, h, genre='lampe', forme='ogive', trim='statue_ombre', bord=5, saillie=7, gamme=CHAUD, meneaux=1, traverses=(.33, .62), remplage=True, appui=True, rideau=None, sil=None, losange=True, portee=None, carreau=8, larmier=True, fer='fer'):
    """fenetre complete posee sur un mur en y. genre : lampe, faible, veille, livres, eteinte. sil : (genre, dx, dz, echelle, sens)"""
    F = {'ogive': dk.arch, 'rect': lambda w, h, x=0, z=0: rect(x, z, w, h), 'cintre': cintre}[forme]; c = F(w, h, x=x, z=z); g = nom
    dk.plate(nom + '_cadre', F(w + 2 * bord, h + bord * 1.5, x=x, z=z - bord * .5), saillie, trim, g + '_cadre', loc=(0, y - saillie / 2 + .5, 0), bevel=2, holes=[c])
    if larmier and forme == 'ogive':                      # moulure en saillie au-dessus de l'arc
        o = dk.arch(w + 2 * bord + 6, h + bord * 1.5 + 4, x=x, z=z - bord * .5); i = dk.arch(w + 2 * bord, h + bord * 1.5, x=x, z=z - bord * .5); zc = z + h - w * .95
        cut = lambda pts, k: [q for q in pts if q[1] > zc + 1] + [(pts[0][0], zc + k), (pts[1][0], zc + k)]
        oo, ii = cut(o, 0), cut(i, 0); d, e = [q for q in oo if q[0] >= x], [q for q in ii if q[0] >= x]; haut = lambda q: q[1]
        for s in (1, -1):                                 # deux demi-arcs, joints a la pointe
            ext = sorted(d, key=haut); inn = sorted(e, key=haut, reverse=True); pts = [(x + s * (a - x), b) for a, b in ext + inn]; dk.plate(f'{nom}_larmier{s}', pts if s > 0 else pts[::-1], 11, trim, g + '_larmier', loc=(0, y - 5, 0))
    large = F(w + 3, h + 2, x=x, z=z - 1); lit = genre != 'eteinte'
    vitrage(nom + '_vitre', large, y - 1.5, None if not lit else (x + R.uniform(-.2, .2) * w, z + h * R.uniform(.25, .5)), gamme, portee=portee or h * .75, losange=losange, carreau=carreau, grp=g + '_vitre', force={'faible': .55, 'veille': .3}.get(genre, 1))
    if genre == 'livres': livres(nom + '_livres', large, y - 2, z + 2, z + h * .72, grp=g + '_vitre')
    if sil: silhouette(nom + '_sil', sil[0], x + sil[1], y - 2.6, z + sil[2], sil[3], sil[4], grp=g + '_sil')
    if rideau: rideaux(nom + '_rideau', x, y - 3, z, w + 2, h * (.94 if forme == 'rect' else .8), rideau, grp=g + '_rideau')
    for i in range(meneaux): sk.box(f'{nom}_m{i}', (x - w / 2 + w * (i + 1) / (meneaux + 1), y - 4, z + h * .48), (2.6, 3, h * .96), fer, g + '_plomb')
    for t in traverses: sk.box(f'{nom}_t{t}', (x, y - 4, z + h * t), (w + 1, 3, 2.4), fer, g + '_plomb')
    if remplage and forme == 'ogive' and w >= 26 and not (sil and sil[0] == 'debout'):         # rose dans la pointe de l'ogive
        r = w * .2; q = z + h - w * .52; dk.plate(nom + '_rose', cercle(x, q, r + 2.4), 4, fer, g + '_plomb', loc=(0, y - 4.4, 0), holes=[cercle(x, q, r)])
    if appui: dk.plate(nom + '_appui', [(x - w / 2 - bord - 4, z - bord - 2), (x + w / 2 + bord + 4, z - bord - 2), (x + w / 2 + bord + 4, z - bord * .2), (x - w / 2 - bord - 4, z - bord * .2)], 14, trim, g + '_appui', loc=(0, y - 7, 0), bevel=1)
    if sil: acc('fenetres_silhouette', (x, y, z + h * .45), genre=sil[0], largeur=w, hauteur=round(h * C20))

# ---------- porte, lanterne ----------
def porte(nom, x, y, z, w, h, bois='bois', gamme=CHAUD, forme='ogive', imposte=.26, heurtoir='gold', pentures='fer'):
    """double porte de bois a pentures, imposte vitree eclairee"""
    F = dk.arch if forme == 'ogive' else cintre; c = F(w + 3, h + 2, x=x, z=z - 1); hp = h * (1 - imposte)
    vitrage(nom + '_imposte', c, y - 2, (x, z + hp + 6), gamme, portee=46, carreau=7, grp=nom + '_imposte')
    for s in (-1, 1):
        a, b = sorted((x + s * .3, x + s * (w / 2 + 1))); p = dk.Pile([bois]); n = 4
        for i in range(n):
            u0, u1 = a + (b - a) * i / n, a + (b - a) * (i + 1) / n - 1.1; q = [(u0, y - 3, z), (u1, y - 3, z), (u1, y - 3, z + hp), (u0, y - 3, z + hp)]
            p.face(q, 0, ton((0, -1, 0), (.42, .7, .42, .66)[i])); p.face([(X + 1.1, Y + .5, Z) for X, Y, Z in q], 0, ton((0, -1, 0), -.8))
        p.build(f'{nom}_v{s}', nom + '_vantail')
        for k in (.18, .5, .82):                          # pentures en fer de lance
            m = z + hp * k; e = x + s * w / 2; i = x + s * w * .12; pts = [(e, m - 1.6), (i + s * 5, m - 1.6), (i + s * 5, m - 3.6), (i, m), (i + s * 5, m + 3.6), (i + s * 5, m + 1.6), (e, m + 1.6)]
            dk.plate(f'{nom}_p{s}{k}', pts if s < 0 else pts[::-1], 2, pentures, nom + '_penture', loc=(0, y - 4, 0))
        dk.plate(f'{nom}_h{s}', cercle(x + s * 5.5, z + hp * .4, 3.4), 2, heurtoir, nom + '_heurtoir', loc=(0, y - 5, 0), holes=[cercle(x + s * 5.5, z + hp * .4, 1.3)])
    sk.box(nom + '_linteau', (x, y - 4, z + hp + 1.5), (w + 2, 5, 4), pentures, nom + '_linteau')
    for k in ((0,) if forme == 'ogive' else (-.25, 0, .25)): sk.box(f'{nom}_meneau{k}', (x + w * k, y - 3.5, z + hp + h * imposte * .4), (2.4, 3, h * imposte * .8), pentures, nom + '_linteau')
    acc('porte', (x, y, z), largeur=w, hauteur=round(h * C20))

def lanterne(nom, x, y, z, s=1, potence=0, fer='fer', gamme=('verre1', 'verre2', 'verre3', 'verre4')):
    """lanterne de fer. potence : longueur du bras vers le mur (y grandissant), 0 = sans"""
    g = nom; dk.facet(sk.lathe(nom + '_bas', [(2 * s, -2 * s), (5.6 * s, 0), (5.6 * s, 2 * s)], fer, g, loc=(x, y, z), seg=6, rings=0))
    sk.lathe(nom + '_verre', [(4.4 * s, 1.5 * s), (6 * s, 14 * s)], [[-1, gamme[0]], [.1, gamme[1]], [.7, gamme[2]]], g + '_v', loc=(x, y, z)); q = [(0, 3), (2.6, 5.5), (1.8, 9), (0, 13), (-1.8, 9), (-2.6, 5.5)]
    dk.plate(nom + '_flamme', [(x + a * s, z + b * s) for a, b in q], 1, gamme[3], g + '_v', loc=(0, y - 7 * s, 0))
    for k in range(6): a = math.radians(-60 + 60 * k); dk.limb(f'{nom}_m{k}', [(x + 5 * s * math.cos(a), y + 5 * s * math.sin(a), z + s), (x + 6.8 * s * math.cos(a), y + 6.8 * s * math.sin(a), z + 14.5 * s)], [.9, .9], fer, g + '_m', seg=5, sub=1)
    dk.facet(sk.lathe(nom + '_toit', [(8.4 * s, 13.5 * s), (8.4 * s, 15 * s), (4.5 * s, 19 * s), (1.6 * s, 24 * s), (.4, 28 * s)], fer, g, loc=(x, y, z), seg=6, rings=0))
    if potence: dk.limb(nom + '_bras', [(x, y, z + 26 * s), (x, y, z + 32 * s), (x, y + potence * .5, z + 35 * s), (x, y + potence, z + 28 * s)], [1.5] * 4, fer, g + '_b', seg=8); sk.box(nom + '_platine', (x, y + potence, z + 27 * s), (7 * s, 3, 13 * s), fer, g + '_b')
    acc('lanternes', (x, y - 7 * s, z + 7 * s))

# ---------- ornements ----------
def fleuron(nom, x, y, z, s=1, ramp='gold', grp=None):
    """croix pointue fleurie"""
    g = grp or nom; sk.lathe(nom + '_t', [(1.6 * s, 0), (1.3 * s, 6 * s), (2.8 * s, 7 * s), (2.8 * s, 8.5 * s), (1.1 * s, 10 * s), (1.1 * s, 18 * s)], ramp, g, loc=(x, y, z), rings=0, seg=12)
    q = [(0, 10), (2, 13), (6, 14.5), (2, 16.5), (0, 24), (-2, 16.5), (-6, 14.5), (-2, 13)]; dk.plate(nom, [(x + a * s, z + b * s) for a, b in q], 3 * s, ramp, g, loc=(0, y, 0), bevel=.6)

def pinacle(nom, x, y, z, w=10, h=34, ramp='statue_ombre', grp=None, bout='gold'):
    g = grp or nom; sk.box(nom + '_d', (x, y, z + h * .15), (w, w, h * .3), ramp, g); sk.box(nom + '_c', (x, y, z + h * .33), (w + 4, w + 4, 3), ramp, g + '_c')
    dk.facet(sk.tube(nom + '_f', (x, y, z + h * .66), w * .62, .7, h * .62, ramp, g)); sk.ball(nom + '_b', (x, y, z + h), 2.3, bout, g + '_b', seg=16)
    for k in (.5, .68):
        for s in (-1, 1): sk.ball(f'{nom}_{k}{s}', (x + s * (w * .62 * (1 - (k - .35) / .65) + .6), y - 1, z + h * k), (2, 2, 1.7), ramp, g, seg=10)

def contrefort(nom, x, y, z, w=16, h=170, ramp=('pierre',), prof=(22, 16, 10), trim='statue_ombre', haut=30, bh=15, fond='pierre0'):
    """contrefort a ressauts, coiffe d'un pinacle ; y = mur"""
    e = [0, .4, .74, 1]
    for i, d in enumerate(prof):
        a, b = z + h * e[i], z + h * e[i + 1]; sk.box(f'{nom}_{i}', (x, y - d / 2 + 2, (a + b) / 2), (w, d + 4, b - a), fond, nom)
        mur(f'{nom}_m{i}', x - w / 2, x + w / 2, a, b - 1, y - d, ramp, bw=w * 1.4, bh=bh, grp=nom, epais=2, clair=.3, usure=0, fond=fond)
        p = dk.Pile([trim]); X = x + w / 2; p.face(((X - 2.4, y - d - 1.6, a), (X + .3, y - d - 1.6, a), (X + .3, y - d - 1.6, b - 1), (X - 2.4, y - d - 1.6, b - 1)), 0, ton((0, -1, 0), .58)); p.build(f'{nom}_l{i}', nom)
        nx = prof[i + 1] if i < len(prof) - 1 else 2; p = dk.Pile([trim]); W = w / 2 + 1.5; dz = (d - nx) * 1.1 + 3; Y0, Y1 = y - d - 2.5, y - nx + .5      # glacis en pente
        p.face(((x - W, Y0, b - 1), (x + W, Y0, b - 1), (x + W, Y1, b + dz), (x - W, Y1, b + dz))); p.face(((x - W, Y0, b - 4), (x + W, Y0, b - 4), (x + W, Y0, b - 1), (x - W, Y0, b - 1))); p.build(f'{nom}_g{i}', nom + '_g')
    if haut: pinacle(nom + '_pin', x, y - prof[-1] / 2 - 1, z + h + 3, w * .62, haut, trim)

def corniche(nom, x0, x1, y, z, h=9, saillie=9, trim='statue_ombre', dents=True, grp=None, pas=12):
    dk.plate(nom, [(x0, z), (x1, z), (x1, z + h), (x0, z + h)], saillie + 4, trim, grp or nom, loc=(0, y - saillie / 2 + 1, 0), bevel=1.5)
    if dents:
        n = round((x1 - x0) / pas)
        for i in range(n): sk.box(f'{nom}_{i}', (x0 + (x1 - x0) * (i + .5) / n, y - 3, z - 3), (pas * .5, 7, 6), trim, (grp or nom) + '_d')

def gargouille(nom, x, y, z, s=1, sens=1, ramp='statue_ombre'):
    """gargouille de profil, tendue vers l'exterieur (sens), gueule ouverte, ailes levees"""
    P = lambda pts: [(x + sens * a * s, z + b * s) for a, b in (pts if sens > 0 else pts[::-1])]; T = lambda a, b, c: (x + sens * a * s, y + b * s, z + c * s)
    dk.plate(nom + '_aile2', P([(2, 6), (10, 14), (13, 28), (6, 24), (1, 30), (-3, 22), (-8, 24), (-5, 10)]), 2, ramp, nom + '_aile', loc=(0, y + 5 * s, 0), bevel=.6)
    dk.limb(nom + '_corps', [T(-8, 2, 0), T(0, 0, 4), T(9, -2, 6), T(17, -3, 11)], [6 * s, 6.5 * s, 5 * s, 3.6 * s], ramp, nom, seg=12)
    dk.plate(nom + '_tete', P([(14, 8), (20, 8.5), (25, 5.5), (28, 6), (24, 10.5), (31, 11.5), (30, 14), (24, 16.5), (20, 23), (18.5, 17), (13, 21), (13, 14)]), 7 * s, ramp, nom, loc=(0, y - 3 * s, 0), bevel=1.2)
    sk.ball(nom + '_oeil', T(22, -7.2, 13.6), 1.3 * s, 'red', nom, seg=10); dk.limb(nom + '_patte', [T(3, -5, 3), T(9, -7, -2), T(6, -8, -7), T(11, -9, -8)], [2.6 * s, 2.2 * s, 1.8 * s, 1.6 * s], ramp, nom, seg=8)

def crete(nom, x0, x1, y, z, h=16, pas=18, ramp='gold', grp=None, barre=3):
    """faitage de fer : fers de lance"""
    g = grp or nom; sk.box(nom, ((x0 + x1) / 2, y, z), (x1 - x0, 4, barre), ramp, g); n = max(1, round((x1 - x0) / pas))
    for i in range(n):
        X = x0 + (x1 - x0) * (i + .5) / n; q = [(-.9, 0), (.9, 0), (.9, h * .42), (2.9, h * .52), (.5, h), (-.5, h), (-2.9, h * .52), (-.9, h * .42)]; dk.plate(f'{nom}_{i}', [(X + a, z + b) for a, b in q], 2, ramp, g, loc=(0, y, 0))

def cheminee(nom, x, y, z, w=30, h=60, ramp=('brique',), trim='statue_ombre', pots=2, fond='brique0'):
    mur(nom, x - w / 2, x + w / 2, z, z + h, y - w * .3, ramp, bw=11, bh=7, fond=fond, epais=w * .6, joint=1.3, bosse=.8, droite=.2); corniche(nom + '_c', x - w / 2 - 3, x + w / 2 + 3, y - w * .3, z + h - 2, 5, 4, trim, dents=False)
    sk.box(nom + '_c2', (x, y, z + h + 1.5), (w + 4, w * .7, 4), trim, nom + '_c'); corniche(nom + '_b', x - w / 2 - 2, x + w / 2 + 2, y - w * .3, z + h * .72, 3, 2, trim, dents=False)
    for i in range(pots):
        X = x + (i - (pots - 1) / 2) * w * .46; sk.lathe(f'{nom}_p{i}', [(4.6, 0), (3.6, 3), (3.8, 11), (5, 12), (5, 15), (3.6, 15), (3.4, 12)], 'cuivre', f'{nom}_p{i}', loc=(X, y, z + h + 3), rings=0, seg=20); sk.ball(f'{nom}_r{i}', (X, y, z + h + 16.5), (3.4, 3.4, .7), 'ink', f'{nom}_p{i}', seg=12)
    acc('cheminees', (x, y, z + h + 18))

def lierre(nom, tiges, y, mats='feuille', densite=.9, taille=5.2, fleurs=None, part=0, grp=None, seed=1, ampleur=6):
    """lierre plaque sur un mur. tiges : [[(x, z), ...], ...] ; feuilles plus serrees en bas de la tige. y : nombre ou f(x, z)"""
    rnd = random.Random(seed); Y = y if callable(y) else (lambda a, b: y); p = dk.Pile([mats, 'cypres'] + ([fleurs] if fleurs else [])); g = grp or nom; F = [(0, -.55), (.45, -.2), (.5, .15), (.2, .2), (0, .5), (-.2, .2), (-.5, .15), (-.45, -.2)]
    for t in tiges:
        dk.limb(f'{nom}_{t[0]}', [(a, Y(a, b) - 1, b) for a, b in t], [1.3] * len(t), 'ecorce', g, seg=6, sub=4); L = sum(math.dist(a, b) for a, b in zip(t, t[1:])); n = int(L * densite)
        for i in range(n):
            s = (rnd.random() ** 1.25) * L; acu = 0
            for a, b in zip(t, t[1:]):
                d = math.dist(a, b)
                if acu + d >= s: k = (s - acu) / d; c = (a[0] + (b[0] - a[0]) * k, a[1] + (b[1] - a[1]) * k); break
                acu += d
            else: c = t[-1]
            fr = s / L; amp = ampleur * (1.15 - .75 * fr); q = (c[0] + rnd.gauss(0, amp * .6), c[1] + rnd.gauss(0, 4)); e = taille * rnd.uniform(.8, 1.25); o = rnd.uniform(-.8, .8); co, si = math.cos(o), math.sin(o); fl = fleurs and rnd.random() < part; h = Y(*q) - 1.6 - rnd.random() * 3
            if fl: pts = [(q[0] + e * .55 * math.cos(w), h - 2, q[1] + e * .55 * math.sin(w)) for w in [k * math.pi / 3 for k in range(6)]]; p.face(pts, 2, ton((0, -1, 0), rnd.choice((.5, .85, .97)))); continue
            tt = .45 + .35 * (q[0] - c[0]) / max(2, amp) + rnd.gauss(0, .22); p.face([(q[0] + (a * co - b * si) * e, h, q[1] + (a * si + b * co) * e) for a, b in F], int(rnd.random() < .25), ton((0, -1, 0), max(-.5, min(.93, tt))))
    return p.build(nom, g)

def buisson(nom, x, y, z, w=34, h=22, mats='feuille', fleurs=None, part=0, seed=1, leaf=6):
    n = max(2, round(w / 14)); m = [(x + (i - (n - 1) / 2) * w / n, y + (i % 2) * 3, z + h * (.42 + .1 * ((i * 7 + seed) % 3)), w / n * .85, 9, h * .5) for i in range(n)]
    return dk.foliage(nom, m, mats, leaf=leaf, seed=seed, jitter=.18, accent=fleurs, share=part)

def marches(nom, x, y0, y1, w, n=3, h=5, ramp='statue_ombre', retrait=9):
    """perron : la premiere marche commence en y0 (le pied)"""
    d = (y1 - y0) / n
    for i in range(n): sk.box(f'{nom}{i}', (x, (y0 + i * d + y1 + 6) / 2, h * (i + .5)), (w - retrait * i, y1 + 6 - y0 - i * d, h), ramp, f'{nom}{i}')

def horloge(nom, x, y, z, r=24, heure=11, minute=55, cadran='statue', or_='gold'):
    """cadran, chiffres et aiguilles"""
    dk.plate(nom + '_bord', cercle(x, z, r + 5, 36), 8, or_, nom + '_bord', loc=(0, y - 4, 0), bevel=2, holes=[cercle(x, z, r - .5, 36)]); dk.plate(nom + '_fond', cercle(x, z, r + 1, 36), 2, cadran, nom, loc=(0, y - 3, 0)); dk.plate(nom + '_int', cercle(x, z, r * .5, 24), 1, 'statue5', nom, loc=(0, y - 4.4, 0))
    for i in range(12): a = math.radians(30 * i); q = r * .8; e = 2.5 if i % 3 else 4; sk.box(f'{nom}_c{i}', (x + q * math.sin(a), y - 4.8, z + q * math.cos(a)), (2.2, 1, e), 'hair_d', nom + '_c', rot=(0, a, 0))
    for l, a, w in ((.5, math.radians(30 * heure + minute / 2), 3), (.74, math.radians(6 * minute), 2.4)): sk.box(f'{nom}_a{l}', (x + r * l / 2 * math.sin(a), y - 6, z + r * l / 2 * math.cos(a)), (w, 1, r * l), 'ink', nom + '_a', rot=(0, a, 0))
    sk.ball(nom + '_axe', (x, y - 6, z), 2.6, 'red', nom + '_a', seg=12)

def rosace(nom, x, y, z, r=30, trim='statue_ombre', couleurs=('flamme0', 'verre2', 'arcane1', 'verre3'), petales=8, fer='fer'):
    """rosace de vitrail eclairee de l'interieur"""
    dk.plate(nom + '_cadre', cercle(x, z, r + 7, 40), 10, trim, nom + '_cadre', loc=(0, y - 5, 0), bevel=2.5, holes=[cercle(x, z, r, 40)]); p = dk.Pile(list(couleurs)); W = 2 * math.pi / petales
    P = lambda q, a: (x + q * math.cos(a), y - 1.5, z + q * math.sin(a)); arc = lambda q, a, b, n=4: [P(q, a + (b - a) * i / n) for i in range(n + 1)]
    for i in range(petales):
        a = i * W + W / 2; p.face(arc(r + 1.5, a, a + W) + arc(r * .7, a, a + W)[::-1], i % 2 * 2 if r > 22 else 1); p.face(arc(r * .7, a, a + W) + arc(r * .32, a, a + W)[::-1], 1 if i % 2 else 0)
    p.face([P(r * .32, k * math.pi / 8) for k in range(16)], 3); p.build(nom + '_vitre', nom + '_vitre')
    for i in range(petales): a = i * W + W / 2; sk.box(f'{nom}_r{i}', (x + r * .66 * math.cos(a), y - 4, z + r * .66 * math.sin(a)), (r * .7, 3, 2.4 if r > 22 else 2), fer, nom + '_plomb', rot=(0, -a, 0))
    for q in (.32, .7) if r > 22 else (.36,): dk.plate(f'{nom}_c{q}', cercle(x, z, r * q + 1.2, 28), 3, fer, nom + '_plomb', loc=(0, y - 4.2, 0), holes=[cercle(x, z, r * q - 1.2, 28)])
    acc('vitraux', (x, y, z), rayon=r)

def croissant(x, z, r, creux=.62, tourne=0, n=16):
    """croissant de lune ouvert vers la droite"""
    c = r * creux; q = r * .86; a0 = math.acos((r * r + c * c - q * q) / (2 * r * c)); b0 = math.acos((q * q + c * c - r * r) / (2 * q * c)); t = tourne
    pts = [(r * math.cos(a), r * math.sin(a)) for a in [a0 + (2 * math.pi - 2 * a0) * i / n for i in range(n + 1)]]; pts += [(c + q * math.cos(a), q * math.sin(a)) for a in [math.pi + b0 - 2 * b0 * i / n for i in range(1, n)]]
    return [(x + a * math.cos(t) - b * math.sin(t), z + a * math.sin(t) + b * math.cos(t)) for a, b in pts]

def tasse(nom, x, y, z, s=1, ramp='rosepale', vapeur='shade', grp=None):
    g = grp or nom; P = lambda pts: [(x + a * s, z + b * s) for a, b in pts]
    dk.plate(nom, P([(-9, 0), (6, 0), (10, 5), (11, 15), (-14, 15), (-13, 5)]), 5, ramp, g, loc=(0, y, 0), bevel=1); dk.plate(nom + '_s', P([(-17, -4), (14, -4), (17, -1), (-20, -1)]), 6, ramp, g, loc=(0, y, 0), bevel=1)
    dk.plate(nom + '_anse', cercle(x + 13 * s, z + 8.5 * s, 5.6 * s, 14), 3, ramp, g, loc=(0, y, 0), holes=[cercle(x + 13 * s, z + 8.5 * s, 2.6 * s, 12)])
    if vapeur:
        for k in (-7, 0, 7): dk.limb(f'{nom}_v{k}', [(x + (k - 1.5) * s, y, z + 18 * s), (x + (k + 1) * s, y, z + 22 * s), (x + (k - 1.5) * s, y, z + 26 * s), (x + (k + .5) * s, y, z + 30 * s)], [1.3, 1.5, 1.3, 1], vapeur, g + '_v', seg=6)

def tourner(f, pivot, angle):
    """construit avec f() puis fait tourner le tout autour de l'axe vertical de pivot (degres)"""
    from mathutils import Matrix
    avant = set(bpy.data.objects); f(); bpy.context.view_layer.update(); M = Matrix.Translation(V(pivot)) @ Matrix.Rotation(math.radians(angle), 4, 'Z') @ Matrix.Translation(-V(pivot))
    for o in set(bpy.data.objects) - avant: o.matrix_world = M @ o.matrix_world

def guirlande(nom, pts, creux=12, pas=17, couleurs=('verre3', 'flamme1', 'arcane2'), fil='fer1'):
    """ampoules de couleur sur un fil : pts = attaches (x, y, z)"""
    k = 0
    for i, (a, b) in enumerate(zip(pts, pts[1:])):
        a, b = V(a), V(b); L = (b - a).length; n = max(2, round(L / pas)); q = lambda t: a.lerp(b, t) - V((0, 0, creux * 4 * t * (1 - t))); dk.limb(f'{nom}_f{i}', [q(j / 8) for j in range(9)], [.9] * 9, fil, nom + '_f', seg=6, sub=2)
        for j in range(n): p = q((j + .5) / n); sk.box(f'{nom}_d{i}{j}', (p.x, p.y, p.z - 1.5), (2.4, 2.4, 3), fil, nom + '_f'); sk.ball(f'{nom}_a{i}{j}', (p.x, p.y - 1, p.z - 5), (2.5, 2.5, 3.1), couleurs[k % len(couleurs)], nom + '_a', seg=12); k += 1

def balcon(nom, x, y, z, w, prof=16, h=17, trim='rosepale', fer='fer', fleurs=None, seed=1):
    """balcon de pierre a consoles et garde-corps de fer a volutes"""
    dk.plate(nom + '_d', [(x - w / 2, z - 5), (x + w / 2, z - 5), (x + w / 2, z), (x - w / 2, z)], prof, trim, nom + '_d', loc=(0, y - prof / 2, 0), bevel=1)
    for s in (-1, 1): dk.limb(f'{nom}_c{s}', [(x + s * w * .34, y - 1, z - 18), (x + s * w * .34, y - 5, z - 10), (x + s * w * .34, y - prof + 3, z - 6)], [2.5, 3.4, 3], trim, nom + '_c', seg=8)
    Y = y - prof + 2
    for c in (z + 2, z + h): sk.box(f'{nom}_l{c}', (x, Y, c), (w - 2, 2.6, 2.4), fer, nom + '_g')
    n = max(4, round(w / 7.5))
    for i in range(n + 1): sk.box(f'{nom}_b{i}', (x - w / 2 + 2 + (w - 4) * i / n, Y, z + h / 2), (1.9, 2, h), fer, nom + '_g')
    for s in (-1, 0, 1): dk.plate(f'{nom}_o{s}', cercle(x + s * w * .3, z + h * .55, 4.2, 14), 3, fer, nom + '_g', loc=(0, Y - 1, 0), holes=[cercle(x + s * w * .3, z + h * .55, 2, 10)])
    if fleurs: buisson(nom + '_fl', x, Y - 3, z - 3, w * .8, 11, fleurs=fleurs, part=.3, seed=seed, leaf=4.5)

# ---------- eclairage : ombres portees et creux, calcules par Blender puis relus par les matieres ----------
def eclairage(k_ombre=.3, k_creux=.34, lune=(.42, -.56, .72), portee=14):
    def poser(v):
        sc = bpy.context.scene; r = sc.render; vl = bpy.context.view_layer; cy = sc.cycles
        def passe(nom, mat, pct, spp):
            vl.material_override = mat; r.resolution_percentage = pct; cy.samples = spp; r.filepath = os.path.join(sk.RAW, nom + '.png'); bpy.ops.render.render(write_still=True); r.resolution_percentage = 100; cy.samples = 1; vl.material_override = None
            im = bpy.data.images.load(r.filepath); im.colorspace_settings.name = 'Non-Color'; return im
        m = bpy.data.materials.new('PASSE_lune'); m.use_nodes = True; nt = m.node_tree; nt.nodes.clear(); a, o = nt.nodes.new('ShaderNodeBsdfDiffuse'), nt.nodes.new('ShaderNodeOutputMaterial'); a.inputs[0].default_value = (1, 1, 1, 1); nt.links.new(a.outputs[0], o.inputs[0])
        li = bpy.data.lights.new('lune', 'SUN'); li.energy = 12; li.angle = 0; s = bpy.data.objects.new('lune', li); sc.collection.objects.link(s); s.rotation_euler = V(lune).to_track_quat('Z', 'Y').to_euler(); cy.max_bounces = 0
        i1 = passe('ombre', m, 100, 1); bpy.data.objects.remove(s)
        m = bpy.data.materials.new('PASSE_creux'); m.use_nodes = True; nt = m.node_tree; nt.nodes.clear(); a, e, o = (nt.nodes.new(t) for t in ('ShaderNodeAmbientOcclusion', 'ShaderNodeEmission', 'ShaderNodeOutputMaterial')); a.samples = 16; a.inputs['Distance'].default_value = portee
        nt.links.new(a.outputs['AO'], e.inputs[0]); nt.links.new(e.outputs[0], o.inputs[0]); i2 = passe('creux', m, 40, 4)
        for key, mt in sk.S['mats'].items():
            nt = mt.node_tree; d = next((n for n in nt.nodes if n.type == 'VECT_MATH' and n.operation == 'DOT_PRODUCT'), None)
            if not d or any(w in key for w in ('verre', 'flamme', 'astral', 'arcane')): continue
            to = d.outputs['Value'].links[0].to_socket; tc = nt.nodes.new('ShaderNodeTexCoord'); val = d.outputs['Value']
            for im, k, interp in ((i1, k_ombre, 'Closest'), (i2, k_creux, 'Linear')):
                t = nt.nodes.new('ShaderNodeTexImage'); t.image = im; t.interpolation = interp; t.extension = 'EXTEND'; nt.links.new(tc.outputs['Window'], t.inputs[0]); q = t.outputs['Color']
                if im is i1: g = nt.nodes.new('ShaderNodeMath'); g.operation = 'GREATER_THAN'; g.inputs[1].default_value = .02; nt.links.new(q, g.inputs[0]); q = g.outputs[0]
                a = nt.nodes.new('ShaderNodeMath'); a.operation = 'SUBTRACT'; a.inputs[1].default_value = 1; nt.links.new(q, a.inputs[0]); b = nt.nodes.new('ShaderNodeMath'); b.operation = 'MULTIPLY_ADD'; b.inputs[1].default_value = k; nt.links.new(a.outputs[0], b.inputs[0]); nt.links.new(val, b.inputs[2]); val = b.outputs[0]
            nt.links.new(val, to)
    return poser

def finir(nom, **k):
    sk.render(on_view=eclairage(), foot=7, min_island=40, **k); json.dump(ACC, open(os.path.join(sk.OUT, 'accroches.json'), 'w'), indent=1); print('NOTE groupes', len(sk.S['groups'])); sk.done(nom)
