"""Vieux balafre : modele commun au loup-garou et a Fenrir.
Unites = pixels de l'image finale (37,5 px/unite). x vers la droite, z vers le haut, sol a z = 0."""
import os, sys; sys.dont_write_bytecode = True
ICI = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, ICI)
import commun
from commun import *
from commun import _mesh
from mathutils import Vector
from mathutils.geometry import delaunay_2d_cdt
commun.ECH[0] = 1.0

# ---------- couleurs ----------
LOUP = dict(k='17111B', d='2B2129', d2='3A2D34', m='4C3D41', n='665352', l='816C60', h='A28C7A',      # pelage brun-gris terne
            z0='5C5052', z1='85786F', z2='AEA194', z3='D3C9B8',                                       # poil blanchi du museau
            orl='54303A', cic='A85A60', cic_l='DE9C94', cic_d='5A2A34',                                # oreille, cicatrices
            gorge='22060F', gueule='4E1020', langue='A83A48', langue_d='74202F', gen='8A3A48',
            iv='F5EAD0', iv_d='B7A286', gr='CFC0A6', gr_d='8D7C6E',
            tr='1D1720', tr_l='5D5464',                                                               # truffe
            lait='DCE6EA', lait_d='9FB0BE', lait_p='7F92A6', a='FFB01F', a_l='FFE48A', a_d='C25E0C')
TRAIT = dict(d='k', d2='k', m='d', n='d', l='d2', h='m', z0='d', z1='d2', z2='z0', z3='z0', orl='k', cic='cic_d', cic_l='cic_d', langue='gueule', gr='d', gr_d='k')
def palette_loup(col, extra=None):
    base = commun.palette(); c, r = base['colors'], base['ramps']
    for n, h in col.items(): c['L' + n] = {'hex': h, 'line': 'L' + TRAIT[n] if n in TRAIT else 'ink'}
    for n in ('iv', 'iv_d', 'gr', 'gr_d', 'lait', 'lait_d', 'lait_p', 'a', 'a_l', 'a_d', 'cic', 'cic_l', 'cic_d', 'gueule', 'gorge', 'gen', 'tr', 'tr_l', 'k', 'd', 'm', 'h', 'z0', 'z1', 'z2', 'z3', 'langue', 'langue_d'):
        c['LX' + n] = {'hex': '%06X' % (int(col[n], 16) ^ 1), 'line': 'ink', 'weight': 1.5, 'keep': True}      # touches posees au pixel
    for n in ('a', 'a_l', 'a_d'): c['LX' + n]['glow'] = True
    f = lambda *s: [[t, 'L' + n] for t, n in s]
    r.update(poil=f((-1, 'd'), (-.2, 'd2'), (.14, 'm'), (.55, 'n'), (.86, 'l'), (.985, 'h')), poil_loin=f((-1, 'k'), (.05, 'd'), (.7, 'd2')),
             crin=f((-1, 'k'), (.0, 'd'), (.66, 'd2'), (.95, 'm')), tete=f((-1, 'd'), (-.05, 'd2'), (.2, 'm'), (.55, 'n'), (.9, 'l')),
             ventre=f((-1, 'd'), (.3, 'd2')), museau=f((-1, 'z0'), (.08, 'z1'), (.5, 'z2'), (.9, 'z3')), joue=f((-1, 'd2'), (.1, 'z0'), (.62, 'z1')), mach=f((-1, 'z0'), (.3, 'z1'), (.8, 'z2')))
    if extra: extra(c, r, f)
    return base
def debut_loup(px=112, couleurs=LOUP, extra=None): sk.new(px=px, palette=palette_loup(couleurs, extra))

# ---------- formes gonflees (technique de persos_v3/loup) ----------
def contour(pts, sub=4):
    n = len(pts); co = [i for i, p in enumerate(pts) if len(p) > 2]
    if not co: return [tuple(p) for p in courbe([p[:2] for p in pts], sub, True)]
    out = []
    for a, b in zip(co, co[1:] + [co[0] + n]): out += [tuple(p) for p in courbe([pts[i % n][:2] for i in range(a, b + 1)], sub)[:-1]]
    return out
def _aire(p): return sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(p, p[1:] + p[:1])) / 2
def _dedans(P, X, Z):
    r = np.zeros(X.shape, bool)
    for (x0, z0), (x1, z1) in zip(P, P[1:] + P[:1]):
        if z0 != z1: r ^= ((z0 > Z) != (z1 > Z)) & (X < (x1 - x0) * (Z - z0) / (z1 - z0) + x0)
    return r
def _hash(i): return np.modf(np.abs(np.sin(i * 12.9898 + 4.1) * 43758.5453))[0]
def touffes(x, z, per=6, pente=.45):
    s = (x + pente * z) / per; i = np.floor(s); f = s - i; return (1 - 2 * np.abs(f - .35) / .65) * (.35 + .65 * _hash(i)) - .25
_CACHE = {}
def forme(cle, pts, h, pas=1.1):
    """Volume a silhouette libre (coussin tendu sur le contour) : sommets, faces, epaisseur, pente."""
    if cle and cle in _CACHE: return _CACHE[cle]
    P = contour(pts); P = P if _aire(P) > 0 else P[::-1]; xs, zs = np.array(P).T; q = .6
    gx, gz = np.arange(xs.min() - 1, xs.max() + 1 + q, q), np.arange(zs.min() - 1, zs.max() + 1 + q, q); X, Z = np.meshgrid(gx, gz); M = _dedans(P, X, Z); u = np.zeros(X.shape)
    for _ in range(int(3 * max(X.shape))): u = np.where(M, (np.roll(u, 1, 0) + np.roll(u, -1, 0) + np.roll(u, 1, 1) + np.roll(u, -1, 1)) / 4 + q * q, 0)
    H = np.sqrt(u); H = H / H.max() * h; HX = np.gradient(H, q, axis=1); HZ = np.gradient(H, q, axis=0)
    for _ in range(3): HX, HZ = ((g + np.roll(g, 1, 0) + np.roll(g, -1, 0) + np.roll(g, 1, 1) + np.roll(g, -1, 1)) / 5 for g in (HX, HZ))
    V2 = [Vector(p) for p in P]; bx, bz = np.meshgrid(np.arange(xs.min() + pas / 2, xs.max(), pas), np.arange(zs.min() + pas / 2, zs.max(), pas)); ok = _dedans(P, bx, bz); V2 += [Vector(p) for p in zip(bx[ok], bz[ok])]
    vs, _, fs, _, _, _ = delaunay_2d_cdt(V2, [], [list(range(len(P)))], 1, 1e-4); use = sorted({i for f in fs for i in f}); at = {v: k for k, v in enumerate(use)}
    v = np.array([vs[i][:2] for i in use]); F = []
    for f in fs:
        f = tuple(at[i] for i in f); F.append(f if _aire([tuple(v[i]) for i in f]) > 0 else f[::-1])
    ix, iz = np.clip(np.rint((v[:, 0] - gx[0]) / q).astype(int), 0, len(gx) - 1), np.clip(np.rint((v[:, 1] - gz[0]) / q).astype(int), 0, len(gz) - 1)
    r = (v, F, H[iz, ix], np.stack([-HX[iz, ix], -HZ[iz, ix], np.ones(len(v))], 1)); r[3][:] /= np.linalg.norm(r[3], axis=1)[:, None]
    if cle: _CACHE[cle] = r
    return r
def _pose(G, mat, x, z, d, N, F):
    o = _mesh(G[0], G[1], mat, [(a, -(c + G[1] * PAS), b) for a, b, c in zip(x, z, d)], F)
    N = N / np.linalg.norm(N, axis=1)[:, None]; o.data.normals_split_custom_set_from_vertices([(a, -c, b) for a, b, c in N]); return o
def poser(t, G, mat, f, d=0, dents=0, per=6, clair=0, plie=None):
    """t : repere, ou (repere A, repere B, poids(x)) pour un corps souple. dents : bord de lumiere en poils. plie(x, z) deforme avant."""
    v, F, h, n = f; X, Z = v[:, 0], v[:, 1]; N = n.copy()
    if dents: N[:, 1] += dents * touffes(X, Z, per)
    N[:, 1] += clair
    if plie: X, Z = plie(X, Z)
    def pl(r): return r.x + r.k * (X * r.c + Z * r.s), r.z + r.k * (-X * r.s + Z * r.c), N[:, 0] * r.c + N[:, 1] * r.s, -N[:, 0] * r.s + N[:, 1] * r.c
    if isinstance(t, tuple):
        A, B, w = pl(t[0]), pl(t[1]), t[2](v[:, 0]); a, b, p, q = (i * (1 - w) + j * w for i, j in zip(A, B))
    else: a, b, p, q = pl(t)
    return _pose(G, mat, a, b, h + d, np.stack([p, q, N[:, 2]], 1), F)
def boudin(G, mat, pts, ray, d=0, dents=0, per=6, clair=(0, 0), sub=6, n=14):
    """Membre : axe courbe, un rayon par cote (gauche, droite du sens de marche) a chaque point."""
    C = np.array(courbe([tuple(p) + tuple(r if isinstance(r, (tuple, list)) else (r, r)) for p, r in zip(pts, ray)], sub)); T = np.gradient(C[:, :2], axis=0); T /= np.maximum(np.linalg.norm(T, axis=1), 1e-6)[:, None]
    L = np.concatenate(([0], np.cumsum(np.linalg.norm(np.diff(C[:, :2], axis=0), axis=1)))); s = np.sin(np.linspace(-1, 1, n + 1) * math.pi / 2); c = np.sqrt(np.maximum(0, 1 - s * s)); m = len(C); Q = np.stack([-T[:, 1], T[:, 0]], 1)
    R_ = np.where(s[None] > 0, C[:, 2:3], C[:, 3:4]); R_ = np.maximum(R_, .05); X = C[:, 0:1] + Q[:, 0:1] * s * R_; Z = C[:, 1:2] + Q[:, 1:2] * s * R_; k = (L / L[-1])[:, None]
    N = np.stack([Q[:, 0:1] * s, Q[:, 1:2] * s + clair[0] * (1 - k) + clair[1] * k + (dents * touffes(L[:, None] * .8 + 3 * s * R_ / 5, L[:, None] * .9, per) if dents else 0), np.broadcast_to(c + .05, X.shape)], 2)
    F = [(i * (n + 1) + j, (i + 1) * (n + 1) + j, (i + 1) * (n + 1) + j + 1, i * (n + 1) + j + 1) for i in range(m - 1) for j in range(n)]
    return _pose(G, mat, X.ravel(), Z.ravel(), (d + c * R_).ravel(), N.reshape(-1, 3), F)
def pli(t, G, mat, pts, r=.8, d=20): return membre(t, G, mat, [tuple(p) + (d,) for p in pts], [r * .4] + [r] * (len(pts) - 2) + [r * .4], 4, 6)

# ---------- touches posees au pixel ----------
ENCRE = {'#': 'ink', 'I': 'LXiv', 'i': 'LXiv_d', 'R': 'LXgr', 'r': 'LXgr_d', 'g': 'LXgueule', 'G': 'LXgorge', 'n': 'LXgen', 'T': 'LXlangue', 't': 'LXlangue_d', 'k': 'LXk', 'd': 'LXd', 'm': 'LXm', 'h': 'LXh',
         'W': 'LXlait', 'w': 'LXlait_d', 'p': 'LXlait_p', 'Y': 'LXa', 'L': 'LXa_l', 'o': 'LXa_d', 'C': 'LXcic_l', 'c': 'LXcic', 'x': 'LXcic_d', 'N': 'LXtr', 'v': 'LXtr_l', '0': 'LXz0', '1': 'LXz1', '2': 'LXz2', '3': 'LXz3'}
def pixels(G, d, pts):
    for c in sorted(set(pts.values())):
        v = []; F = []
        for (X, Y), k in pts.items():
            if k == c and Y >= 0: n = len(v); F.append((n, n + 1, n + 2, n + 3)); v += [(X + a, -(d + G[1] * PAS), Y + b) for a, b in ((0, 0), (1, 0), (1, 1), (0, 1))]
        _mesh(G[0], G[1], ENCRE[c], v, F, False)
def ancre(t, x, z): X, Z = t.p(x, z); return math.floor(X + .5), math.floor(Z + .5)
def tampon(t, G, d, x, z, lignes, chg={}, pente=1):
    """Petit dessin en lettres, coin haut gauche en (x, z) ; suit la pente de la tete par cisaillement, sans flou."""
    X, Z = ancre(t, x, z); k = math.tan(rad(max(-40, min(40, t.a)))) * pente; pixels(G, d, {(X + i, Z - j - 1 - round(i * k)): chg.get(c, c) for j, l in enumerate(lignes) for i, c in enumerate(l) if c not in ' .'})

# ---------- membres ----------
LONG = []                                                # verifie la longueur constante des os
def _ik(a, b, l, sens, nom):
    L = math.hypot(b[0] - a[0], b[1] - a[1])
    if L > sum(l) + .3 or L < abs(l[0] - l[1]) - .3: print(f'WARN os {nom} : distance {L:.1f} pour {l} (image {NF[0]})')
    return genou(a, b, *l, sens)
PEAU = []                                                # dernier corps dessine : epaule et hanche s'y fondent sans trait
def _teintes():
    """Ajoute a la palette le pelage 'poil_f' (memes couleurs que le corps, mais qui n'affiche pas de trait) et 'loin' (membres du fond, lisibles)."""
    P = sk.S['pal']; c, r = P['colors'], P['ramps']
    if 'poil_f' in r: return
    for _, n in r['poil']: c['F' + n] = {'hex': '%06X' % (int(c[n]['hex'], 16) ^ 0x200), 'line': 'F' + n}
    r['poil_f'] = [[t, 'F' + n] for t, n in r['poil']]; r['loin'] = [[-1, 'Lk'], [-.3, 'Ld'], [.3, 'Ld2'], [.86, 'Lm']]
def fondre(a, b, ray, haut=0, dos=0):
    """Autour de l'articulation a (membre dirige vers b), le corps ne trace pas de contour : seul le bas du membre garde son pli. dos : fondu plus long derriere."""
    _teintes(); dx, dz = b[0] - a[0], b[1] - a[1]; L = math.hypot(dx, dz) or 1
    for o in PEAU:
        me = o.data; n = len(me.polygons); c = np.empty(n * 3); me.polygons.foreach_get('center', c); c = c.reshape(-1, 3); X, Z = c[:, 0] - a[0], c[:, 2] - a[1]; k = np.empty(n, int); me.polygons.foreach_get('material_index', k)
        if len(me.materials) < 2: me.materials.append(sk.toon('poil_f'))
        k[((X * dx + Z * dz) / L < haut + dos * ((X * dz - Z * dx) > 0)) & (np.hypot(X, Z) < ray)] = 1; me.polygons.foreach_set('material_index', k); me.update()
def stable(a, repos, k=.85, m=50): return max(-m, min(m, k * (((a - repos) + 180) % 360 - 180)))      # part de la rotation d'un os que la lumiere ignore
def muscle(G, mat, pts, dents=.25, per=6, clair=(.08, -.1), sub=6, n=14, lum=0):
    """Volume d'un os : axe courbe, chaque point = (x, z, rayon devant, rayon derriere, avancee vers la camera).
    lum : degres de rotation a retirer de l'eclairage, pour que le membre garde ses teintes quand il tourne."""
    C = np.array(courbe(pts, sub)); T = np.gradient(C[:, :2], axis=0); T /= np.maximum(np.linalg.norm(T, axis=1), 1e-6)[:, None]; m = len(C); Q = np.stack([-T[:, 1], T[:, 0]], 1)
    L = np.concatenate(([0], np.cumsum(np.linalg.norm(np.diff(C[:, :2], axis=0), axis=1)))); s = np.sin(np.linspace(-1, 1, n + 1) * math.pi / 2); c = np.sqrt(np.maximum(0, 1 - s * s)); k = (L / L[-1])[:, None]
    r = np.maximum(np.where(s[None] > 0, C[:, 2:3], C[:, 3:4]), .05); X, Z = C[:, 0:1] + Q[:, 0:1] * s * r, C[:, 1:2] + Q[:, 1:2] * s * r
    u, v = math.cos(rad(lum)), math.sin(rad(lum)); N = np.stack([Q[:, 0:1] * s * u - Q[:, 1:2] * s * v, Q[:, 0:1] * s * v + Q[:, 1:2] * s * u + clair[0] * (1 - k) + clair[1] * k + (dents * touffes(L[:, None] * .8 + 3 * s * r / 5, L[:, None] * .9, per) if dents else 0), np.broadcast_to(c + .05, X.shape)], 2)
    F = [(i * (n + 1) + j, (i + 1) * (n + 1) + j, (i + 1) * (n + 1) + j + 1, i * (n + 1) + j + 1) for i in range(m - 1) for j in range(n)]
    return _pose(G, mat, X.ravel(), Z.ravel(), (C[:, 4:5] + c * np.minimum(r, 9)).ravel(), N.reshape(-1, 3), F)
def axe(a, b): return R(a[0], a[1], 90 - math.degrees(math.atan2(a[1] - b[1], a[0] - b[0])))      # repere d'un os : +x devant, -z vers le bout b
def griffe(t, G, x, z, a, L=5, r=1.25, d=9, loin=False):
    """Griffe courbe : racine sombre, pointe ivoire."""
    c = lambda u, da: (x + math.cos(rad(a)) * u + math.sin(rad(a)) * da, z + math.sin(rad(a)) * u - math.cos(rad(a)) * da, d)
    membre(t, G, 'LXgr_d' if loin else 'LXgr', [c(-.6, 0), c(L * .5, -.3), c(L, .8)], [r, r * .85, .25], 4, 8)
POING = [(-7.6, 1), (-8.2, 6), (-6.4, 11), (-1, 12.6), (4.6, 11), (7.6, 7.4), (8.3, 3), (7.2, .2, 1), (-6.6, .2, 1)]
def poing(p, G, loin, k=1):
    """Poing pose sur les phalanges : quatre doigts plies, griffes rentrees dessous."""
    poser(R(0, 0, 0, k, p), G, ('loin' if k == 1 else 'poil_loin') if loin else 'poil', forme('poing', POING, 5), 4, .15, 5, -.05)
    if abs(p.a) < 4 and k == 1:
        for x in (-3, 1, 5): tampon(p, G, 14, x, 6.4 - (x > 4) * .8, ('d', 'k', 'k', 'k', 'k') if not loin else ('k',) * 5)
        for x in (-6, -2, 2, 6): tampon(p, G, 15, x, 3, ('r.', 'RR', '.R') if not loin else ('k.', 'rr', '.r'))
    elif abs(p.a) < 4:
        for x in (-4, 2, 8): tampon(p, G, 14, x, 9 - (x > 6), ('d', 'k', 'k', 'k', 'k', 'k', 'k') if not loin else ('k',) * 7)
        for x in (-8, -2, 4, 9): tampon(p, G, 15, x, 3, ('.rr', 'rRR', 'RR.') if not loin else ('.kk', 'krr', 'rr.'))
    else:
        for x in (-3, 1, 5): pli(R(0, 0, 0, k, p), G, 'Lk', [(x + .4, 6.4), (x + .6, 3.6), (x + .2, .4)], .6, 14)
        for x in (-5, -1, 3, 6.6): X, Z = ancre(R(0, 0, 0, k, p), x, 1); c = 'r' if loin else 'R'; pixels(G, 15, {(X, Z): c, (X, Z + 1): 'r', (X - 1, Z): c, **({(X + 1, Z + 1): 'r', (X - 1, Z - 1): c, (X, Z - 1): c} if k > 1 and Z > 0 else {})})      # griffes repliees vers la paume
PLAT = [(-9.4, 1), (-9.6, 6), (-6, 10.4), (0, 10.6), (6, 8.4), (10.6, 5.6), (11.4, 2), (10, .2, 1), (-8, .2, 1)]
def main_l(p, G, loin, ouvre=1):
    """Main de loup : paume epaisse, quatre doigts serres et plies en crochet, longues griffes recourbees vers le bas."""
    m = 'loin' if loin else 'poil'; u_ = lambda a, L: (math.cos(rad(a)) * L, math.sin(rad(a)) * L)
    D_ = ((-1, 9.6, 27), (2.4, 7.6, 8), (3, 4.4, -12), (.6, 1.6, -34)); J = []
    for i, (x, z, a) in enumerate(D_):
        a *= ouvre; A = (x + u_(a, 6.4)[0], z + u_(a, 6.4)[1]); B = (A[0] + u_(a - 24, 4)[0], A[1] + u_(a - 24, 4)[1]); J.append((A, B)); Q = (G[0], G[1])
        griffe(p, Q, B[0], B[1], a - 40, 6, 1.45, 6 + i, loin); muscle(Q, m, [tuple(p.p(*v)) + (r, r, 5 + i) for v, r in (((x - 2, z), 2.4), (A, 2.6), (B, 1.7))], .1)
    poser(p, G, m, forme('paume_l', [(-7.4, 1.6), (-7.6, 7.6), (-4, 11.8), (1.4, 12), (5, 8.6), (5.4, 3.6), (2.4, -.6), (-3.6, -.8)], 4.5), 6, .2, 5)
    for (A, B), (A2, B2) in zip(J, J[1:]): M = ((A[0] + A2[0]) / 2, (A[1] + A2[1]) / 2); pli(p, G, 'Lk', [(M[0] - 4.6, (M[1] - 5) * .8 + 5), (M[0] - 1.6, (M[1] - 5) * .92 + 5), (M[0] + 1.6, M[1] - .3)], .6, 18)
def main(p, G, loin, k=1, ouvre=1):
    if k == 1 and abs(p.a) >= 4: return main_l(p, G, loin, ouvre)
    """Main ouverte : paume, quatre doigts ecartes et griffes, doigts vers +x. Posee au sol, elle s'aplatit."""
    m = ('loin' if k == 1 else 'poil_loin') if loin else 'poil'; q = R(0, 0, 0, k, p)
    if abs(p.a) < 4:
        poser(q, G, m, forme('plat', PLAT, 5), 4, .15, 5, -.05); K = ('k', 'r', 'r') if loin else ('k', 'R', 'r')
        for x in (0, 4, 8): X, Z = ancre(q, x, 0); pixels(G, 14, {(X, Z + y): 'k' for y in range(1, round(k * (6 - (x > 6))))})
        for x in (2, 6, 10): X, Z = ancre(q, x, 0); pixels(G, 15, {(X, Z + 2): K[2], (X + 1, Z + 2): K[1], (X + 1, Z + 1): K[1], (X + 2, Z + 1): K[1], (X + 2, Z): K[1], **({(X, Z + 3): K[2], (X + 1, Z + 3): K[1], (X, Z + 2): K[1], (X + 3, Z): K[1], (X + 3, Z + 1): K[1]} if k > 1 else {})})
        return
    D_ = ((9.6, 34, 1), (7.4, 11, 3), (4.4, -10, 3), (2, -33, 1)); f = lambda z, a, x, u: (x + math.cos(rad(a * ouvre)) * u, z + math.sin(rad(a * ouvre)) * u)
    for z, a, x in D_:
        griffe(q, G, *f(z, a, x, 8.6), a * ouvre - 8, 5.4, 1.35, 5, loin); boudin(G, m, [tuple(q.p(*f(z, a, x, u))) for u in (-3, 1, 5, 8.8)], [2.6 * k, 2.7 * k, 2.6 * k, 1.8 * k], 6)
    poser(q, G, m, forme('paume', [(-7, 2.4), (-7, 7.6), (-3, 11.6), (2, 12), (5, 9), (5.6, 4), (3, 0), (-3, .2)], 4.5), 5, .2, 5)
    for (z, a, x), (z2, a2, x2) in zip(D_, D_[1:]): A, B = f(z, a, x, 5), f(z2, a2, x2, 5); M = ((A[0] + B[0]) / 2, (A[1] + B[1]) / 2); pli(q, G, 'Lk', [(M[0] - 5, (M[1] - 6) * .7 + 6), (M[0] - 2.4, (M[1] - 6) * .85 + 6), M], .55, 14)
PATTE = [(-6.8, 1.4), (-7, 4.4), (-4.4, 7.8), (.6, 7.8), (5, 5.8), (7.6, 3.6), (7.8, .8, 1), (0, .1), (-5.2, .1)]
def patte(p, G, loin, k=1):
    m = ('loin' if k == 1 else 'poil_loin') if loin else 'poil'; q = R(0, 0, 0, k, p); poser(q, G, m, forme('patte', PATTE, 4), 4, .2, 5, -.06)
    if abs(p.a) < 4:
        for x in (-1, 3): tampon(q, G, 14, x, 4, ('k',) * round(4 * k))
        for x in (0, 4, 8): tampon(q, G, 15, x, 3 if x < 8 else 2.6, (('r.', 'RR', '.R') if not loin else ('..', 'r.', '.r')) if k == 1 else (('rr..', 'rRR.', '.RRR', '..RR') if not loin else ('....', 'rr..', '.rr.', '..rr')))
    else:
        for x in (-.8, 3.2): pli(q, G, 'Lk', [(x, 4), (x + .3, 2), (x + .4, 0)], .6, 14)
        for x in (.6, 4.4, 8): X, Z = ancre(q, x, 1.6); c = 'r' if loin else 'R'; X -= 1; pixels(G, 15, {(X, Z): 'r', (X, Z - 1): c, (X + (p.a < 45), Z - 1): c, **({(X + 1, Z): 'r', (X + 1, Z - 2): c} if k > 1 and Z > 1 else {})} if Z > 0 else {(X, Z): c, (X + 1, Z): c})
def au_pixel(h): return (round(h[0]),) + tuple(h[1:]) if h[1] < .1 and abs(h[2]) < 1 else tuple(h)
def arriere(G, ha, h, loin, q):
    """Cuisse en goutte fondue dans la croupe, genou vers l'avant, jarret pointu vers l'arriere, canon, doigts au sol."""
    if 'feu' in q: return arriere_f(G, ha, h, loin, q)
    _teintes(); m = 'loin' if loin else 'poil'; h = au_pixel(h); e = q['ep_ar']; p = pied(h[0], h[1], h[2], 7.6, 6); ja = p.p(-6.6, 11.4); ge = _ik(ha, ja, q['l_ar'], 1, G[0]); c, t = axe(ha, ge), axe(ge, ja); lc, lt = q['l_ar']
    v = lambda r, x, z, a, b, d: tuple(r.p(x, z)) + (a, b, d)
    muscle(G, m, [v(t, 0, 4, 2, 2, -2), v(t, 0, 1, 5.4 * e, 5 * e, 1), v(t, -.6, -lt * .34, 4.4 * e, 5.4 * e, 2), v(t, 0, -lt * .72, 3.3, 3.8, 2), v(t, 0, -lt, 3.2, 3.4, 2)], .2, lum=stable(t.a, 45))
    muscle(G, m, [v(p, -6.6, 11.4, 3.3, 3.3, 2), v(p, -5.6, 7.6, 3.1, 3.1, 2.4), v(p, -3.2, 3.8, 3.4, 3, 2)], 0)      # canon
    poser(R(ja[0], ja[1], p.a), G, m, forme('jarret_l', [(2.6, 2.6), (-.6, 3.8), (-4, 4.4), (-6, 5.6, 1), (-4.6, .8), (-2.6, -4), (2.4, -3)], 3), 3)
    muscle(G, m, [v(c, 0, 10 * e, 3, 3, 0), v(c, 0, 7 * e, 8 * e, 8 * e, 2), v(c, -.4, 0, 9.4 * e, 10 * e, 4), v(c, 0, -lc * .45, 8.6 * e, 8.6 * e, 5), v(c, .6, -lc * .85, 6 * e, 5.4 * e, 5), v(c, .8, -lc - 3.4, 2.4, 2, 3)], .1, 7, lum=stable(c.a, -20))
    poser(R(*c.p(0, 0), c.a, e), G, m, forme('culotte', [(2, -4), (-6, -3), (-9.4, -5.4), (-11.6, -11.4, 1), (-7.6, -9.6), (-8.6, -15.4, 1), (-4.6, -12.4), (-4, -17.4, 1), (1, -12)], 3), 5.4, .12, 7, -.06)      # franges a l'arriere de la cuisse
    patte(p, G, loin)
    if not loin:
        fondre(ha, ge, 21 * e, 3.5, 7); pli(c, G, 'Ld', [(-6.4 * e, -lc + 1.6), (-2.6, -lc - 2), (1.4, -lc - 3)], .7, 18)      # creux derriere le genou
    return ge, ja, p
def avant(G, ep, h, loin, q):
    """Bras de lutteur : epaule fondue dans le dos, coude pointu vers l'arriere, avant-bras enorme qui se resserre au poignet, poing ou main (4e valeur)."""
    if 'feu' in q: return avant_f(G, ep, h, loin, q)
    _teintes(); m = 'loin' if loin else 'poil'; h = au_pixel(h); e = q['ep_av']; ou = h[3] if len(h) > 3 else 0; p = pied(h[0], h[1], h[2], 7, 7) if h[1] < 12 else R(*h[:3]); po = p.p(-4.4, 7) if ou else p.p(-1.6, 10); co = _ik(ep, po, q['l_av'], -1, G[0])
    b, a = axe(ep, co), axe(co, po); lb, la = q['l_av']; v = lambda r, x, z, f, g, d: tuple(r.p(x, z)) + (f, g, d)
    poser(R(co[0], co[1], (b.a + a.a) / 2, e), G, m, forme('coude_l', [(4, 7), (-3, 8.6), (-7.6, 5), (-9, 2.4), (-13, -1.4, 1), (-8.4, -2.4), (-9.6, -6.4, 1), (-3, -7), (4, -5)], 3), 1, .2, 5)      # pointe du coude
    muscle(G, m, [v(b, 0, 11 * e, 3, 3, 0), v(b, 0, 7.6 * e, 8.6 * e, 8.4 * e, 1), v(b, 0, 1, 10.4 * e, 10.4 * e, 2), v(b, 0, -lb * .5, 9.2 * e, 9.6 * e, 2), v(b, 0, -lb * .92, 7.2 * e, 7.4 * e, 1), v(b, 0, -lb - 5, 3, 3, -3)], .13, 8, lum=stable(b.a, 20, .7, 40))
    muscle(G, m, [v(a, .4, 5, 3, 3, -6), v(a, .6, 1, 7.6 * e, 7.4 * e, 0), v(a, 1, -la * .3, 10 * e, 9 * e, 3.4), v(a, .8, -la * .6, 8.8 * e, 7.8 * e, 4), v(a, 0, -la * .88, 6.8 * e ** .5, 6.4 * e ** .5, 4), v(a, 0, -la - 2, 5.8, 5.6, 3)], .16, 8, lum=stable(a.a, -20, .7, 40))
    (main(p, G, loin, 1, ou) if ou else poing(p, G, loin))
    if not loin: fondre(ep, co, 20 * e, 1.5, 5)
    return co, po, p

# ---- pattes de Fenrir : memes articulations que le loup, os plus lourds, dessinees a son echelle ----
def _teintes_f():
    """'loin_f' : membres du fond de Fenrir, un ton plus sombres que devant mais lisibles sur le ventre noir."""
    _teintes(); r = sk.S['pal']['ramps']
    if 'loin_f' not in r: r['loin_f'] = [[-1, 'Lk'], [-.42, 'Ld'], [.06, 'Ld2'], [.62, 'Lm']]
def griffe_f(q, G, x, z, a, L, r, loin):
    """Griffe d'une patte levee ; pres du sol elle se couche au lieu de s'y enfoncer."""
    X, Z = q.p(x, z); Z = max(1.3, Z); a = max(a - q.a, -math.degrees(math.asin(min(1, max(.1, (Z - .7) / (L * q.k)))))) if Z < 9 and abs(a - q.a) < 125 else a - q.a; L *= .6 if a > -35 else 1; griffe(R(X, Z, 0, q.k), G, 0, 0, a, L, r, 15, loin)
def au_sol(q, P):
    """Patte qui bascule : le repere remonte juste assez pour que rien ne passe sous le sol."""
    m = min(q.p(x, z)[1] for x, z, *_ in P); return R(q.x, q.z - min(0, m), q.a, q.k)
POING_F = [(-7.6, 1), (-8.4, 5.6), (-6.6, 10.6), (-1, 12), (4.4, 10.8), (7.8, 7.6), (8.7, 3.4), (7.8, .2, 1), (-6.6, .2, 1)]
def poing_f(p, G, loin, k):
    """Poing de colosse : quatre phalanges, griffes epaisses plantees dessous."""
    m = 'loin_f' if loin else 'poil'; q = au_sol(R(0, 0, 0, k, p), POING_F); poser(q, G, m, forme('poing_f', POING_F, 5), 4, .12, 5, -.04)
    if abs(p.a) < 4:
        for x in (-4, 2, 8): tampon(p, G, 14, x, 9 - (x > 6), ('d', 'k', 'k', 'k', 'k', 'k', 'k') if not loin else ('k',) * 7)
        for x in (-8, -2, 4, 9): tampon(p, G, 15, x, 3, ('.rr', 'rRR', 'RR.') if not loin else ('.kk', 'krr', 'rr.'))
    else:
        for x in (-3, 1, 5): pli(q, G, 'Lk', [(x + .4, 6.4), (x + .7, 3.6), (x + .3, .4)], .5, 14)
        for x in (-5.4, -1.2, 3, 7): griffe_f(q, G, x, .9, -74, 2.3, 1.05, loin)
def main_f(p, G, loin, k, ouvre=1):
    """Grande main crochue : paume epaisse, quatre doigts serres plies en crochet, longues griffes. Posee a plat, elle s'ecrase."""
    if abs(p.a) < 4: return main(p, G, loin, k, ouvre)
    m = 'loin_f' if loin else 'poil'; q = R(0, 0, 0, k, p); u_ = lambda a, L: (math.cos(rad(a)) * L, math.sin(rad(a)) * L); J = []
    for i, (x, z, a) in enumerate(((-1, 9.6, 27), (2.4, 7.6, 8), (3, 4.4, -12), (.6, 1.6, -34))):
        a *= ouvre; A = (x + u_(a, 6.2)[0], z + u_(a, 6.2)[1]); B = (A[0] + u_(a - 26, 4)[0], A[1] + u_(a - 26, 4)[1]); J.append((A, B))
        griffe(q, G, B[0], B[1], a - 44, 6, 1.4, 6 + i, loin); muscle(G, m, [tuple(q.p(*v)) + (r * k, r * k, 5 + i) for v, r in (((x - 2, z), 2.4), (A, 2.5), (B, 1.7))], .1)
    poser(q, G, m, forme('paume_f', [(-7.4, 1.6), (-7.6, 7.6), (-4, 11.8), (1.4, 12), (5, 8.6), (5.4, 3.6), (2.4, -.6), (-3.6, -.8)], 4.5), 6, .2, 5)
    for (A, B), (A2, B2) in zip(J, J[1:]): M = ((A[0] + A2[0]) / 2, (A[1] + A2[1]) / 2); pli(q, G, 'Lk', [(M[0] - 4.6, (M[1] - 5) * .8 + 5), (M[0] - 1.6, (M[1] - 5) * .92 + 5), (M[0] + 1.6, M[1] - .3)], .5, 18)
def patte_f(p, G, loin, k):
    m = 'loin_f' if loin else 'poil'; q = au_sol(R(0, 0, 0, k, p), PATTE); poser(q, G, m, forme('patte', PATTE, 4), 4, .15, 5, -.05)
    if abs(p.a) < 4:
        for x in (-1, 3): tampon(q, G, 14, x, 4, ('k',) * 5)
        for x in (0, 4, 8): tampon(q, G, 15, x, 3 if x < 8 else 2.6, ('rr..', 'rRR.', '.RRR', '..RR') if not loin else ('....', 'rr..', '.rr.', '..rr'))
    else:
        for x in (-.8, 3.2): pli(q, G, 'Lk', [(x, 4), (x + .3, 2), (x + .4, 0)], .5, 14)
        for x in (-.4, 3.7, 7.4): griffe_f(q, G, x, 1.1, -58, 2.5, 1, loin)
def arriere_f(G, ha, h, loin, q):
    """Cuisse massive fondue dans la croupe, genou vers l'avant, jarret pointu vers l'arriere, canon, doigts au sol."""
    _teintes_f(); m = 'loin_f' if loin else 'poil'; h = au_pixel(h); e = q['ep_ar']; kp = q['patte']; p = pied(h[0], h[1], h[2], 7.6 * kp, 6 * kp); P = R(0, 0, 0, kp, p); ja = P.p(-6.6, 11.4); ge = _ik(ha, ja, q['l_ar'], 1, G[0]); c, t = axe(ha, ge), axe(ge, ja); lc, lt = q['l_ar']
    v = lambda r, x, z, a, b, d: tuple(r.p(x, z)) + (a, b, d)
    muscle(G, m, [v(t, 0, 5, 2.4, 2.4, -2), v(t, 0, 1, 7, 6.6, 1), v(t, -.8, -lt * .34, 5.6, 7, 2), v(t, 0, -lt * .72, 4.2, 5, 2), v(t, 0, -lt, 4.1, 4.4, 2)], .2, 7, lum=stable(t.a, 45))      # mollet
    muscle(G, m, [v(P, -6.6, 11.4, 4.2, 4.2, 2), v(P, -5.6, 7.6, 4, 4, 2.4), v(P, -3.2, 3.8, 4.4, 3.9, 2)], 0)      # canon
    poser(R(ja[0], ja[1], p.a, kp), G, m, forme('jarret_f', [(2.6, 2.6), (-.6, 3.8), (-4, 4.4), (-6, 5.6, 1), (-4.6, .8), (-2.6, -4), (2.4, -3)], 3), 3)
    muscle(G, m, [v(c, 0, 9.6 * e, .6, .6, 2), v(c, 0, 7 * e, 8.6 * e, 8.6 * e, 2), v(c, -.4, 0, 10.2 * e, 10.4 * e, 4), v(c, 0, -lc * .45, 9 * e, 9 * e, 5), v(c, .6, -lc * .85, 6.2 * e, 5.8 * e, 5), v(c, .8, -lc - 4, 2.8, 2.4, 3)], .06, 8, (-.03, -.12), lum=stable(c.a, -20, .92, 80))
    poser(R(*c.p(0, 0), c.a, e), G, m, forme('culotte_f', [(2, -4), (-6, -3), (-9.4, -5.4), (-11.4, -11.4, 1), (-7.6, -9.8), (-8.2, -15, 1), (-4, -11.4), (1, -11)], 3), 5.4, .12, 8, -.06 - .7 * max(0, math.sin(rad(min(90, stable(-20, c.a, 1, 180))))))      # franges de la cuisse ; assombries quand la cuisse monte, pour garder leur teinte
    patte_f(p, G, loin, kp)
    if not loin: fondre(ha, ge, 24 * e, 6, 9); pli(c, G, 'Ld', [(-6 * e, -lc + 2), (-3, -lc - 2.4), (1.8, -lc - 3.6)], .8, 18)      # creux derriere le genou
    return ge, ja, p
def avant_f(G, ep, h, loin, q):
    """Bras de colosse : epaule fondue dans le garrot, coude pointu vers l'arriere, avant-bras enorme qui se resserre au poignet, poing ou main (4e valeur)."""
    _teintes_f(); m = 'loin_f' if loin else 'poil'; h = au_pixel(h); e = q['ep_av']; ou = h[3] if len(h) > 3 else 0; km = q['main']; p = pied(h[0], h[1], h[2], 7 * km, 7 * km) if h[1] < 12 else R(*h[:3]); po = p.p(-4.4 * km, 7 * km) if ou else p.p(-1.6 * km, 10 * km); co = _ik(ep, po, q['l_av'], -1, G[0])
    b, a = axe(ep, co), axe(co, po); lb, la = q['l_av']; v = lambda r, x, z, f, g, d: tuple(r.p(x, z)) + (f, g, d); GA = (G[0] + '_av', G[1] + .4)
    muscle(G, m, [v(b, 0, 11 * e, 4, 4, 0), v(b, 0, 7.6 * e, 8.8 * e, 8.6 * e, 1), v(b, 0, 1, 10.6 * e, 10.8 * e, 2), v(b, 0, -lb * .5, 9.2 * e, 9.6 * e, 2), v(b, 0, -lb * .92, 7 * e, 7.2 * e, 1), v(b, 0, -lb - 6, 4, 4, -3)], .13, 9, lum=stable(b.a, 20, .7, 40))
    poser(R(co[0], co[1], (b.a + a.a) / 2, e), GA, m, forme('coude_f', [(4, 6), (-3, 7.6), (-7.6, 4.6), (-9.4, 2), (-13, -1.8, 1), (-8.4, -3), (-9.4, -7, 1), (-3, -7), (4, -5)], 3), 1, .2, 6)      # pointe du coude
    muscle(GA, m, [v(a, .6, 6, 4, 4, -6), v(a, .8, 1, 7.4 * e, 7.4 * e, 0), v(a, 1.4, -la * .3, 9.6 * e, 9 * e, 3.4), v(a, 1, -la * .58, 8.2 * e, 7.6 * e, 4), v(a, 0, -la * .86, 5.9 * e, 5.7 * e, 4), v(a, 0, -la - 2, 7.6, 7.4, 3)], .16, 9, lum=stable(a.a, -20, .7, 40))
    (main_f(p, GA, loin, km, ou) if ou else poing_f(p, GA, loin, km))
    if not loin: fondre(ep, co, 20 * e, 2, 8)
    return co, po, p

# ---------- tete ----------
CRANE = [(-13, 9), (-7, 12.4), (1, 13), (9, 12.6), (15, 10.6), (18.8, 7), (18.4, 2), (12, -4), (5, -8), (1.6, -13.4, 1), (-1.4, -10.4), (-5, -16, 1), (-7.4, -10.6), (-13.4, -13.6, 1), (-13, -7.4), (-19, -6.6, 1), (-16, -1.6), (-20, 2.6, 1), (-15.6, 5)]
MUSEAU = [(5.4, 1.2), (8.6, 2.6), (13, 2.4), (18, 3), (23, 2.8), (26.6, 1.4), (27.6, -1.6), (26.6, -5), (24.6, -6.6, 1), (18, -6), (12, -5.4), (6, -6), (1, -8.4, 1), (1.6, -4), (3.4, -1.4)]
OREILLE = [(-6.4, -2), (-6.6, 4), (-4.4, 11), (0, 20.5, 1), (3, 12.4), (6, 5.4), (6.8, -1), (0, -3)]
OREILLE_D = [(-6.6, -2), (-7.8, 5), (-7.4, 12), (-5, 22.6, 1), (-1.6, 18.6), (.4, 16, 1), (-2.6, 13.4, 1), (3.6, 12, 1), (6.4, 5.6), (7, -1), (0, -3)]      # dechiree : une seule grande encoche nette dans le bord avant
OREILLE_L = [(-6.4, -2), (-6.8, 5), (-4.6, 12), (.6, 23.6, 1), (3.4, 12.8), (6, 5.4), (6.8, -1), (0, -3)]
JOUE = [(-3, -1), (3, -1.6), (8, -4), (6, -8), (1.6, -13.4, 1), (-1.4, -10), (-5, -16, 1), (-7, -9.6), (-12.6, -12.4, 1), (-11, -6.6), (-15, -4.4, 1), (-9, -2.4)]
MACH = [(2, -1), (8, -1.6), (16, -1.8), (22.6, -1.6), (23.8, -3.4), (22, -6.6), (20.4, -10.4, 1), (17.6, -7.6), (14.6, -10.8, 1), (12, -7.4), (5, -7), (-1, -5)]
OEIL_P = dict(      # oeil laiteux : arcade lourde, coupee par la cicatrice (elle reprend sur la paupiere du bas)
    mechant=('kkk...xC....',
             'kkkkkkxCC...',
             '.kkkkkkxCkk.',
             '..kWWWkkkkkk',
             '..kwWWppWkkk',
             '..kkwWppWwk.',
             '....kkwwwxC.',
             '......kkxCC.'),
    rage=('kkk...xC....',
          'kkkkkkxCC...',
          '.kkkkkkxCkk.',
          '.kWWWWkkkkkk',
          '.kwWWWppWWkk',
          '..kkwWppWWk.',
          '...kkwwwwxC.',
          '.....kkkxCC.'),
    clos=('kkk...xC....',
          'kkkkkkxCC...',
          '.kkkkkkxCkk.',
          '..mmmkkkkCkk',
          '..kmmmmmmCk.',
          '..kkkmmmmCk.',
          '....kkkkkxC.',
          '........xCC.'))
OEIL_L = dict(      # oeil ambre : cerne sur tout le tour, au fond de l'orbite
    mechant=('......kkd',
             '...kkkkkd',
             'kkkkkkkkd',
             'kkkYkYLkd',
             'kYYYkYYk.',
             '.kooYok..',
             '..kkkk...'),
    rage=('......kkd',
          '...kkkkkd',
          'kkkkYYLkd',
          'kYYYkYLkd',
          'kYYYkYYk.',
          '.kooYok..',
          '..kkkk...'),
    clos=('......kkd',
          '...kkkkkd',
          'kkkkkkkkd',
          'kkmmmmmkd',
          'kmmmmmkk.',
          '.kkkkkk..',
          '.........'))
def oeil_loin(t, T, x, z, M):
    """Oeil du fond : centre en (x, z) dans la tete, glisse sous l'arete du museau qui le coupe ; meme dessin a toutes les images."""
    X, Z = t.p(x, z); tampon(R(X, Z), T, 16.4, -len(M[0]) / 2, len(M) / 2, M)
def cerne(e, T, F, k):
    """Lisere sombre d'un pixel derriere l'oreille proche : la dechirure se lit sur le garrot."""
    C = contour(F)
    for dx, dz in ((-1.1, 0), (1.1, 0), (0, 1.1), (-.8, .8), (.8, .8)): plaque(R(e.x + dx, e.z + dz, e.a, e.k), T, 'Lk', C, k - 3 - dx * .1 - dz * .01)
def tete(t, q):
    g, T = q['g'], ('tete', 20); t.x, t.z = round(t.x), round(t.z)
    fr = q['fenrir']
    poser(t, ('tour', 19), 'crin', forme('collerette', [(-4, 27), (0, 33, 1), (3, 24), (9, 26, 1), (8, 10), (4, -14), (-2, -19, 1), (-6, -15), (-12, -20, 1), (-14, -13), (-21, -15, 1), (-20, -7), (-27, -4, 1), (-22, 2), (-27, 9, 1), (-21, 12), (-23, 20, 1), (-17, 21), (-18, 31, 1), (-11, 27), (-8, 34, 1)], 5), 0, .2, 6)
    for nom, F, I, piv, a, k in (('l', OREILLE_L, None, (9.6, 10.4), -6, -4), ('p', OREILLE_D, 1, (-7.4, 10), -20, 6)):
        e = R(*piv, a - 34 * q['oreilles'], 1 if nom == 'p' else .8, t); cerne(e, T, F, k) if nom == 'p' else None; poser(e, T, 'tete', forme('or' + nom, F, 2.6), k)
        plaque(e, T, 'Lorl', contour([(-3.4, 0), (-4.4, 5), (-4, 14, 1), (-2.2, 11), (1.6, 6.4), (3.4, -1)]), k + 6)
    j = R(-1, -5.4, 30 * g, 1, t)
    poser(j, T, 'mach', forme('mach', MACH, 3.4), -12, .1, 5, -.12)
    if g > .12: gueule_l(t, j, T, g)
    poser(t, T, 'tete', forme('crane', CRANE, 7), 8, .14, 6)
    poser(t, T, 'joue', forme('joue', JOUE, 3), 15, .16, 5); poser(t, T, 'museau', forme('museau', MUSEAU, 4), 17, .1, 5)
    if g <= .12: levre(t, T)
    # truffe integree au bout du museau : dessus plat, narine, sillon jusqu'a la levre
    tampon(t, T, 31, 23, 3, ('.vvvd.', 'NvvNNN', 'NNNkNN', '.NNkkN', '..NNN.', '...k..'))
    o = q['oeil'] if q['oeil'] in OEIL_P else 'mechant'; o = 'rage' if g > .7 and o != 'clos' else o
    tampon(t, T, 32, -5, 8, OEIL_P[o], pente=.6); oeil_loin(t, T, 13, 6.2, OEIL_L[o])
    # la cicatrice : du front a la joue, a travers l'oeil laiteux
    tampon(t, T, 33, -3, 13, ('xC.......', 'xCC......', '.xCx.....', '.xCCx....', '..xCx....'))
    tampon(t, T, 33, 3, 0, ('xCCx..', '.xCx..', '.xCCx.', '..xCx.', '..xCC.', '...xC.'))
def levre(t, T):
    """Gueule fermee, levre retroussee : bande de gencive, canines du haut (celle du fond cassee), canine du bas devant."""
    plaque(t, T, 'LXk', [(0, -3), (8, -3), (8, -8), (3, -8)], 5)      # commissure : pas de criniere visible entre joue et machoire
    tampon(t, T, 31, 7, -4, ('kk..........kk.....',
                             '.kkk......kknnkkkk.',
                             '..kkkkkkkkknIInknIIk',
                             '...kkiIkiIkIIIkIkIik',
                             '....kIkkIkkIIIkIkkkk',
                             '.....kkkkkkiIIkIIkk.',
                             '.........kkkIIkIIk..',
                             '...........kIkkkk...',
                             '............k.......'))
CROCS = dict(        # une dent = toujours le meme dessin, racine dans la gencive : grand croc, incisive, croc casse, molaires
    canine=('nnnn', 'IIII', 'iIII', 'iIII', '.iII', '.iII', '..I.', '..I.'), incisive=('nnn', 'iII', '.I.'), casse=('nn', 'iI', '.i'), molaire=('nnn', 'iII', 'iI.'), petite=('nn', 'iI'),
    canine_b=('.kk.', '.kI.', '.kI.', 'kiII', 'kiII', 'kIII'), incisive_b=('I.', 'II', 'II'), molaire_b=('.I.', 'iII', 'iII'), petite_b=('iI', 'iI'))
def croc(t, T, d, nom, x, z):
    M = CROCS[nom]; X, Z = ancre(t, x, z); b = nom.endswith('_b'); pixels(T, d, {(X + i - 1, Z + (len(M) - 2 - n if b else -n)): c for n, l in enumerate(M) for i, c in enumerate(l) if c != '.'})
def gueule_l(t, j, T, g):
    """Gueule ouverte du loup : fond noir, palais, langue, bord avant legerement creuse, les crocs se detachent sur le noir."""
    u, v = t.p(21, -5), j.p(21.6, -2); m = ((u[0] + v[0]) / 2, (u[1] + v[1]) / 2)
    plaque(W, T, 'LXgorge', contour([t.p(1.6, -5) + (1,), t.p(12, -4.6), t.p(24.6, -4.6) + (1,), m, j.p(22, -2) + (1,), j.p(12, -2.6), j.p(2, -.8) + (1,)]), 10)
    plaque(t, T, 'LXgueule', contour([(4, -4.6, 1), (22, -4.6, 1), (17, -6.4 - g), (10, -6 - 1.6 * g)]), 11)
    plaque(j, T, 'LXlangue_d', contour([(3, -2), (5, .6), (10, 1.2 + .8 * g), (16, .8), (17.6, -1.6), (12, -3)]), 12)
    plaque(j, T, 'LXlangue', contour([(7.6, .4), (10, 1.2 + g), (13.4, .8 + g), (17, 1.4 + 1.8 * g), (17.8, .6 + g), (15, -.6), (10, -1)]), 13)
    for n, x in (('petite', 6.6), ('molaire', 10.4), ('canine', 17), ('casse', 21.4), ('incisive', 24)): croc(t, T, 30 if n == 'canine' else 26, n, x, -4.6)
    for n, x in (('petite_b', 7), ('molaire_b', 11.4), ('incisive_b', 16.6), ('canine_b', 22.6 - 2.2 * min(1, max(0, g - .5) / .3))):
        if g > .6 or x > 12: croc(j, T, 31 if n == 'canine_b' else 28, n, x, -2)
    pli(j, T, 'LXk', [(1, -1), (8, -2.8), (16, -3), (24, -1.6)], .7, 29)
def gueule(t, j, T, g):
    haut = [(1.6, -5.4), (8, -5), (16, -5.4), (24.6, -5.4)]; bas = [(23, -1.4), (16, -2.6), (8, -2.4), (2, -.6)]; B = [j.p(*p) for p in bas]
    A = [t.p(*p) for p in haut]; f = [tuple(p) for p in A + B]
    plaque(W, T, 'LXgorge', f, 10)
    c = lambda u, v: tuple((1 - v) * np.array(j.p(3 + 18 * u, -2)) + v * np.array(t.p(3 + 21 * u, -5)))
    plaque(W, T, 'LXgueule', contour([c(.1, 0), c(.05, .5), c(.3, .5), c(.7, .4), c(1, .1), c(.9, 0)]), 11)
    plaque(W, T, 'LXlangue', contour([c(.16, 0), c(.2, .24), c(.5, .34), c(.8, .26), c(.92, .02), c(.5, -.04)]), 12)
    for x, r, L in ((22.8, 1.35, 3), (15.4, 2.1, 7.6)):      # haut : le croc du fond est casse
        if L > 4: plaque(t, T, 'LXiv', [(x - r, -4.8), (x + r, -4.8), (x + .7, -5.4 - L * .6), (x + .2, -5.4 - L), (x - .6, -5.4 - L * .6)], 26)
        else: plaque(t, T, 'LXiv', [(x - r, -4.8), (x + r, -4.8), (x + r, -5.4 - L), (x - r * .3, -5.4 - L * .5), (x - r, -5.4 - L * .9)], 26)
    for x, r in ((20.2, .8), (18.4, .8), (12, 1.2), (9.2, 1.2)): plaque(t, T, 'LXiv_d' if r > 1 else 'LXiv', [(x - r, -4.8), (x + r, -4.8), (x + r * .3, -7.4), (x - r * .3, -7.4)], 25)
    for x, r, L in ((20, 1.6, 4.6), (12, 1.3, 2.8), (8.6, 1.2, 2.2)): plaque(j, T, 'LXiv', [(x - r, -2.4), (x - .3, -2.4 + L), (x + .3, -2.4 + L), (x + r, -2.4)], 28)
    pli(j, T, 'LXk', [(1, -1), (8, -2.8), (16, -3), (24, -1.6)], .7, 29)

# ---------- corps ----------
S0, H0 = (10, 42), (-24, 32)
CORPS = [(-36, 28), (-37, 35), (-32, 42), (-22, 45.6), (-10, 51.6), (0, 60), (10, 64.6), (20, 63), (28, 56), (31, 45), (28, 33), (20, 25), (8, 20.6), (-6, 21), (-18, 23.4), (-28, 21)]
VENTRE = [(-20, 24), (-10, 28), (2, 28), (14, 33), (22, 40), (28, 38), (26, 31), (19, 25), (8, 21), (-6, 21.4), (-16, 24)]
CRIN = [((-22, 42), (-29, 50, 1), (-14, 50)), ((-15, 45), (-23, 57, 1), (-6, 55)), ((-7, 50), (-15, 64, 1), (3, 60)), ((2, 55), (-6, 71, 1), (12, 63)), ((11, 58), (6, 73, 1), (21, 62)), ((19, 56), (18, 70, 1), (28, 56))]
QUEUE = [(5, 3), (0, 3.6), (-6, 4.6), (-12, 5), (-17, 5.2, 1), (-17.6, 3), (-23, 2.4, 1), (-21, .4), (-27, -2.4, 1), (-19, -3), (-19, -6.4, 1), (-12, -5), (-5, -4), (5, -3)]
SELLE = [(-33, 41, 1), (-22, 47), (-10, 53), (0, 61.4), (10, 66), (21, 64), (24, 57), (11, 51, 1), (12, 56.4), (-.6, 45.6, 1), (1.4, 53), (-10, 41.4, 1), (-7, 48), (-20, 38.6, 1), (-16.6, 44)]
BASE = dict(S=(5, 42, 0), H=(-29, 32, 0), tete=(17, -4, 6), g=0, oeil='mechant', oreilles=0, heriss=0, vent=0, queue=(68, 10), souffle=0, ph=0, fenrir=False,
            l_av=(19, 18.6), l_ar=(14.6, 13.6), ep_av=1, ep_ar=1, main=1, patte=1, S0=S0, H0=H0, corps=('corps', CORPS, 11), ventre=('ventre', VENTRE, 3), selle=SELLE)
def touffe(cle, a, p, c, o, h, fine=1):
    """Meche de poils : racine a-c, grande pointe p, petite pointe detachee dessous (o : origine)."""
    u = lambda A, B, t, n: (A[0] + (B[0] - A[0]) * t - (B[1] - A[1]) / math.hypot(B[0] - A[0], B[1] - A[1]) * n, A[1] + (B[1] - A[1]) * t + (B[0] - A[0]) / math.hypot(B[0] - A[0], B[1] - A[1]) * n)
    P = [a[:2], u(a, p, .34, 1.4 * fine), u(a, p, .66, 2.5 * fine) + (1,), u(a, p, .56, -.7) + (1,), u(a, p, .8, -.1), tuple(p[:2]) + (1,), u(c, p, .5, -1.7), c[:2], (o[0] + 2, o[1] - 6)]
    return forme(cle, [(x - o[0], z - o[1]) + tuple(v) for x, z, *v in P], h)
QUEUE_L = [(6, 2.6), (0, 3.4), (-5, 5.2), (-10, 6.4), (-15.6, 6.4, 1), (-14.6, 4.4), (-20.6, 3.8, 1), (-19, 1.8), (-27, -.8, 1), (-19, -1.8), (-20, -4.6, 1), (-14.6, -3.8), (-13, -6.8, 1), (-8.4, -4.8), (0, -3.8), (6, -2.6)]      # panache touffu
def crins(b, q, G=('crin', 6), mat='crin'):
    for k, (a, p, c) in enumerate(CRIN):
        mx, mz = (a[0] + c[0]) / 2, (a[1] + c[1]) / 2; e = R(mx, mz, -(6 * q['heriss']) + q['vent'] * .3 + 2 * math.sin(TAU * q['ph'] - .8 * k), 1 + .16 * q['heriss'], b)
        if 'feu' not in q: poser(e, G, mat, touffe(f'crin{k}', a, p, c, (mx, mz), 3), k, .15, 5); continue
        f = lambda P: [(P[0] - mx, P[1] - mz) + tuple(P[2:])]
        poser(e, G, mat, forme(f'crin{k}', f(a) + f(((a[0] + p[0]) / 2 - 1.4, (a[1] + p[1]) / 2)) + f(p) + f(((c[0] + p[0]) / 2 + 2.2, (c[1] + p[1]) / 2 + 1.2)) + f(c) + f((mx + 2, mz - 6)), 3), k, .15, 5)
def queue(t, q):
    c = rad(q['queue'][1]) / 20
    def w(X, Z): s = np.maximum(0, -X); a = c * s; r = np.where(np.abs(c) < 1e-4, s, np.sin(a) / (c or 1)); y = (1 - np.cos(a)) / c if abs(c) > 1e-4 else 0 * s; return -(r - Z * np.sin(a)) + np.maximum(0, X), y + Z * np.cos(a)
    poser(t, ('queue', 4), 'poil', forme('queue', QUEUE, 4) if 'feu' in q else forme('queue_l', QUEUE_L, 5), 0, .3, 5, -.1, w)
def corps(q):
    """Repere du dos (epaule) et du bassin : le meme contour, tordu en douceur entre les deux."""
    (sx, sz), (hx, hz) = q['S0'], q['H0']; L = sx - hx; s, b = R(*q['S']), R(*q['H']); hb = R(*b.p(sx - hx, sz - hz), b.a); k = 1 + .012 * q['souffle']; r = R(s.x, s.z, s.a, k)
    f = lambda x: (lambda u: u * u * (3 - 2 * u))(np.clip((x + L * .94) / (L * .76), 0, 1)); de = lambda P: [(x - sx, z - sz) + tuple(v) for x, z, *v in P]
    (n1, C, h1), (n2, V, h2) = q['corps'], q['ventre']
    PEAU[:] = [poser((hb, r, f), ('corps', 8), 'poil', forme(n1, de(C), h1), 0, .3, 8, .02)]; poser((hb, r, f), ('corps', 8), 'ventre', forme(n2, de(V), h2), h1, .3, 6)
    if q['selle']: poser((hb, r, f), ('crin', 6), 'crin', forme('selle', de(q['selle']), 4), 187, .2, 7)      # dos sombre : la criniere descend en meches sur le pelage
    return s, b, R(*s.p(-sx, -sz), s.a)
def loup(p):
    q = dict(BASE); q.update(p); s, b, w = corps(q)
    arriere(('ar2', 1), b.p(5, 0), q['ar2'], True, q); avant(('av2', 3), s.p(9, -1), q['av2'], True, q)
    crins(w, q); queue(R(*b.p(-10, 5), -q['queue'][0] + b.a), q)
    arriere(('ar', 12), b.p(0, 0), q['ar'], False, q); co = avant(('av', 14), s.p(-3, 1), q['av'], False, q)[0]; u = axe(s.p(-3, 1), co)
    for k in (0, 1): membre(u, ('av', 14), 'Lcic', [(-7.4 + 5 * k, 1 - k, 24), (-5 + 5 * k, -4, 24), (-4.2 + 5 * k, -8.6 - k, 24)], [.3, .9, .3], 5, 6)
    x, z, a = q['tete']; tete(R(*s.p(x, z), a), q)

# ==================== FENRIR ====================
FENRIR = dict(LOUP, k='0F0B14', d='1A151F', d2='26202B', m='332B37', n='463C49', l='62545F', h='85747C',      # charbon
              z0='443C46', z1='655B64', z2='8D8288', z3='B9ADAE', orl='6B1D1A', tr='120D16', tr_l='4C4453',      # museau de cendre
              cic='E8590C', cic_l='FFC04A', cic_d='7A1A12', a='FF9A1A', a_l='FFF0A0', a_d='C8340C', langue='C2402E', langue_d='7E1F1C', gueule='5E1010')
BRAISE = dict(b0='4E1210', b1='9A2312', b2='E4540C', b3='FF9E22', b4='FFE07A')
def _fenrir(c, r, f):
    for n, h in BRAISE.items(): c['L' + n] = {'hex': h, 'line': 'Lb0' if n > 'b1' else 'ink', 'weight': 1.3, 'glow': True}
    c['Lb3']['weight'] = c['Lb4']['weight'] = 1.5
    for i, (h, l) in enumerate((('23232F', 'ink'), ('444858', 'ink'), ('6F768A', 'fer0'), ('A9B2C4', 'fer0'))): c[f'Lfer{i}'] = {'hex': h, 'line': 'Lfer0' if l == 'fer0' else 'ink', 'weight': 1.1}
    r['fer_b'] = f((-1, 'fer0'), (-.3, 'fer1'), (.28, 'fer2'), (.74, 'fer3'))
def debut_fenrir(px=160): debut_loup(px, FENRIR, _fenrir)

def flamme(t, G, x, z, h, w, a, ph, d=0, coeur=1, courbure=1):
    """Meche de feu : trois couches emboitees, pointe qui ondule. a : inclinaison (0 = vers le haut, + = vers la droite)."""
    e = R(x, z, a, 1, t); o = 1.6 * math.sin(TAU * ph)
    c_ = courbure if a <= 0 else -courbure
    def goutte(k, y0): H, L = h * k, w * k; p = o * k - .75 * L * c_; return contour([(-L, y0), (-L * 1.02, y0 + H * .28), (-L * .8 + p * .3, y0 + H * .56), (p - L * .1, y0 + H, 1), (L * .22 + p * .15, y0 + H * .7), (L * .78, y0 + H * .4), (L, y0 + H * .12), (L * .7, y0 - 1)] if c_ > 0 else [(L, y0), (L * 1.02, y0 + H * .28), (L * .8 + p * .3, y0 + H * .56), (p + L * .1, y0 + H, 1), (-L * .22 + p * .15, y0 + H * .7), (-L * .78, y0 + H * .4), (-L, y0 + H * .12), (-L * .7, y0 - 1)])
    for n, (c, k, y) in enumerate((('b1', 1, 0), ('b2', .76, 0), ('b3', .5, .4), ('b4', .26, .8))[:3 + coeur]): plaque(e, G, 'L' + c, goutte(k, y), d + n * .3)
def fissure(t, G, pts, d, r=1.5):
    """Cicatrice incandescente : croute sombre, braise, coeur clair."""
    for c, k, o in (('Lb0', 1.9, 0), ('Lb2', 1, .8), ('Lb4', .42, 1.6)): membre(t, G, c, [tuple(p) + (d + o,) for p in pts], [r * k * .35] + [r * k] * (len(pts) - 2) + [r * k * .35], 4, 6, .2)
def plaie(t, G, pts, veines, d):
    """Plaque de cicatrice : croute noire aux bords anguleux, fendue par des veines de braise."""
    plaque(t, G, 'Lk', pts, d); c = np.mean([p[:2] for p in pts], 0); plaque(t, G, 'Ld2', [tuple(c + (np.array(p[:2]) - c) * .8) for p in pts], d + .3)
    for l, k, o in (('Lb1', 1.5, .5), ('Lb2', .95, 1), ('Lb3', .5, 1.5)):
        for v in veines: membre(t, G, l, [tuple(p) + (d + o,) for p in v], [k * .5] + [k] * (len(v) - 2) + [k * .4], 1, 6, .2)
def maillon(t, G, x, z, a, plat): membre(R(x, z, a, 1, t), G, 'fer_b', [(3 * math.cos(u) * (.35 if plat else 1), 4.2 * math.sin(u), 0) for u in np.linspace(.2, TAU + .2, 11)], [1.25] * 11, 2, 8)

def langue_f(X, Z, a, h, w, ph, vent, G, d, courbe_=-30):
    """Langue de feu : suite de tranches le long d'un axe qui ondule et se couche vers l'arriere. Quatre couches du meme feu, la plus claire a la racine."""
    A = [(X, Z)]; N = 12; T = []
    for i in range(N + 1):
        u = i / N; t = rad(a + courbe_ * u + (6 + 20 * u) * math.sin(TAU * (ph - .6 * u)) + vent * (.25 + .7 * u)); T.append(t); A.append((A[-1][0] + math.sin(t) * h / N, A[-1][1] + math.cos(t) * h / N))
    for n, (c, kh, kw) in enumerate((('b1', 1, 1), ('b2', .76, .72), ('b3', .56, .5), ('b4', .32, .24))):
        if n == 3 and h < 21: continue
        v = []; m = N * kh
        for i in range(N + 1):
            u = i / N; j = u * m; k = min(N - 1, int(j)); g = j - k; x, z = (A[k][o] + (A[k + 1][o] - A[k][o]) * g for o in (0, 1)); t = T[k]; r = w * kw * (1 + 1.1 * u) * (1 - u) ** .85 + .05
            v += [(x - math.cos(t) * r, -(d + n * 2 + G[1] * PAS), z + math.sin(t) * r), (x + math.cos(t) * r, -(d + n * 2 + G[1] * PAS), z - math.sin(t) * r)]
        _mesh(G[0], G[1], 'L' + c, v, [(2 * i, 2 * i + 1, 2 * i + 3, 2 * i + 2) for i in range(N)], False)
def fente_f(t, G, veines, d):
    """Fissure de braise dans la peau : levre noire, bord rougeoyant, coeur clair. La premiere veine est la grande."""
    for c, k, o in (('Lk', 2.3, 0), ('Lb2', 1.25, .6), ('Lb3', .62, 1.2)):
        for i, V in enumerate(veines):
            if c == 'Lb3' and i: continue
            membre(t, G, c, [tuple(p) + (d + o,) for p in V], [k * .6] + [k] * (len(V) - 2) + [k * .35], 1, 8, .2)
def anneau_f(e, G, L, l, r, ouvert=0):
    """Maillon de forge vu de face ; ouvert : rompu, l'extremite baille."""
    u = np.linspace(-1.2 + ouvert, TAU - 1.2, 15); membre(e, G, 'fer_b', [(l * math.cos(k), L * math.sin(k), 0) for k in u], [r] * 15, 2, 8)
def barre_f(e, G, L, r): membre(e, G, 'fer_b', [(0, L, 3), (0, L * .6, 3), (0, 0, 3), (0, -L * .6, 3), (0, -L, 3)], [r * .7, r, r, r, r * .7], 3, 10)      # maillon vu de chant
def chaine_f(t, b):
    """Lourde chaine au cou : elle descend derriere la joue, puis pend, rompue, en retard sur la tete (b)."""
    arc = lambda a: (-15 + 15 * math.cos(rad(a)), 1 + 25 * math.sin(rad(a)))
    for k, a in enumerate((136, 158, 180, 203)):
        x, z = arc(a); x1, z1 = arc(a + 3); g = math.degrees(math.atan2(x1 - x, z1 - z)); e = R(x, z, g, 1, t)
        barre_f(e, ('chaine1', 19.3), 6.4, 2.4) if k % 2 == 0 else anneau_f(e, ('chaine0', 19), 6.8, 5.2, 2)
    X, Z = t.p(*arc(215)); e = R(X, Z, b * .6); barre_f(R(0, -5.4, 0, 1, e), ('chaine1', 19.3), 5.6, 2.3)
    e = R(*e.p(0, -10), b); anneau_f(R(0, -4.4, 6, 1, e), ('chaine2', 19.1), 5, 4.4, 2, 1.5)

CRANE_F = [(-17, 12), (-9, 16.6), (1, 17.6), (12, 16.8), (20, 14), (25.6, 9.4), (25, 2.4), (16, -5), (7, -10), (2, -19, 1), (-2, -13.6), (-7, -23, 1), (-10, -14.4), (-18, -20, 1), (-17.4, -10.4), (-26, -10.4, 1), (-21.4, -2), (-28, 3, 1), (-20.8, 7)]
MUSEAU_F = [(7.6, 3.4), (11.6, 5), (17, 4.4), (24, 4.4), (30, 4.6), (34.6, 2.6), (35.8, -1.4), (34.2, -6), (31.8, -8.8, 1), (24.6, -7.6), (15.6, -7), (7.8, -8.2), (1, -11.6, 1), (2, -5.4), (4.6, -1.4)]
JOUE_F = [(-4, -1.4), (4, -2), (10.6, -5.4), (8, -10.6), (2, -19, 1), (-2, -13.6), (-7, -23, 1), (-9.6, -13), (-17, -18, 1), (-14.6, -8.6), (-21, -7, 1), (-12, -3)]
MACH_F = [(3, -1), (10, -2), (20, -2.4), (30, -2), (32, -4.8), (30.6, -8.6), (28.4, -13.4, 1), (25, -10.6), (20.6, -15.6, 1), (17.4, -10.8), (11.6, -15, 1), (8.6, -10), (3.4, -12.6, 1), (1.4, -8), (-2, -6)]
OREILLE_F = [(-8.6, -3), (-10, 6), (-9.6, 15), (-6.6, 27, 1), (-2.4, 22), (-.4, 18.6, 1), (-4, 14.6, 1), (4, 14.4, 1), (8, 7), (9, -1), (0, -4)]      # dechiree : une grande morsure dans le bord avant
COL_F = [(-6, 34), (0, 40, 1), (4, 30), (11, 33, 1), (11, 13), (6, -18), (-3, -25, 1), (-8, -20), (-16, -27, 1), (-18, -17), (-28, -20, 1), (-27, -9), (-36, -5, 1), (-29, 3), (-36, 12, 1), (-28, 16), (-30, 27, 1), (-22, 26), (-22, 37, 1), (-14, 32), (-11, 41, 1)]
OEIL_FP = dict(      # oeil laiteux sous une paupiere lourde (la cicatrice, dessinee a part, passe derriere le globe)
    mechant=('kkkk............',
             'kkkkkkkk........',
             '.kkkkkkkkkkk....',
             '..kkkkkkkkkkkkk.',
             '..kwWWkkkkkkkkkk',
             '..kwWWWWWkkkkkkk',
             '..kwWWWWppWWkkk.',
             '...kwWWWppWWWkk.',
             '....kwwWWWWwkk..',
             '.....kkkkkkkkk..'),
    rage=('kkkk............',
          'kkkkkkkk........',
          '.kkkkkkkkkkk....',
          '..kkkkkkkkkkkkk.',
          '.kwWWWkkkkkkkkkk',
          '.kwWWWWWppWWkkkk',
          '..kwWWWWppWWWkk.',
          '..kkwwWWWWWwkk..',
          '....kkwwwwwkkk..',
          '......kkkkkk....'),
    clos=('kkkk............',
          'kkkkkkkk........',
          '.kkkkkkkkkkk....',
          '..kkkkkkkkkkkkk.',
          '..kmmmmmkkkkkkkk',
          '..kkmmmmmmmmkkk.',
          '...kkkmmmmmmmkk.',
          '.....kkkkkkmmkk.',
          '.........kkkkk..'))
OEIL_FL = dict(      # oeil de braise : fente verticale, au fond de l'orbite
    mechant=('........kkd',
             '.....kkkkkd',
             '..kkkkkkkkd',
             'kkkkkkkkkkd',
             'kkkkoYkYLkd',
             'kYYYYYkYLkd',
             'koYYYYkYYk.',
             '.kooYYkok..',
             '...kkkkk...'),
    rage=('........kkd',
          '.....kkkkkd',
          '..kkkkkkkkd',
          'kkkkkYkYLkd',
          'kYYYYYkYLkd',
          'kYYYYYkYYkd',
          'kooYYYkYok.',
          '.kkoookok..',
          '...kkkkk...'),
    clos=('........kkd',
          '.....kkkkkd',
          '..kkkkkkkkd',
          'kkkkmmmmkkd',
          'kmmmmmmmmkd',
          'kmmmmmmmkk.',
          '.kkkkkkkk..',
          '...........',
          '...........'))
LEVRE_F = ('kk..............kkk.......',      # gueule fermee, levre retroussee sur le grand croc ; croc du bas devant, croc du fond casse
           '.kkk..........kkknnkkk....',
           '..kkkkk....kkkkknnnnkkkkk.',
           '...kkkkkkkkkkkknIIIInkkknn',
           '....kkiIIkiIIkkiIIIIkkIkiI',
           '.....kkiIkkiIkkiIIIIkiIkki',
           '......kkkiIkkkkiIIIIkiIkkk',
           '.......kkiIkkkkkiIIkkiIIk.',
           '........kkkkkkkkiIIkiIIIk.',
           '...............kkIIkiIIIk.',
           '................kiIkkkkk..',
           '................kkIk......',
           '.................kk.......')
CROCS_F = dict(      # memes regles que CROCS, a la taille du boss
    canine=('nnnnnn', 'nIIIIn', 'iIIIII', 'iIIIII', 'iIIII.', '.iIII.', '.iIII.', '.iII..', '..II..', '..I...', '..I...'), casse=('nnnn', 'iIII', 'iII.', '.i..'), incisive=('nnnn', 'iIII', '.II.'),
    molaire=('nnnn', 'iIII', 'iIII', '.II.'), petite=('nnn', 'iII', '.I.'),
    canine_b=('..kk..', '..kI..', '.kkIk.', '.kiIk.', '.kiII.', 'kkIII.', 'kiIIIk', 'kiIIIk'), incisive_b=('.I.', 'iII', 'iII'), molaire_b=('.I..', 'iII.', 'iIII'), petite_b=('.I.', 'iII'))
def croc_f(t, T, d, nom, x, z):
    M = CROCS_F[nom]; X, Z = ancre(t, x, z); b = nom.endswith('_b'); pixels(T, d, {(X + i - 2, Z + (len(M) - 2 - n if b else -n)): c for n, l in enumerate(M) for i, c in enumerate(l) if c != '.'})
def gueule_f(t, j, T, g):
    """Gueule ouverte de Fenrir : gorge noire, palais sombre, langue de braise eteinte ; les crocs se detachent sur le noir."""
    u, v = t.p(29, -7), j.p(29, -2.6); m = ((u[0] + v[0]) / 2 - .6, (u[1] + v[1]) / 2)
    plaque(W, T, 'LXgorge', contour([t.p(3, -7) + (1,), t.p(16, -6.2), t.p(33, -6.4) + (1,), m, j.p(29.6, -2.6) + (1,), j.p(16, -3.4), j.p(3.4, -1) + (1,)]), 10)
    plaque(t, T, 'LXgueule', contour([(5.4, -6.2, 1), (29, -6.2, 1), (22, -8.4 - 1.4 * g), (13, -8 - 2.2 * g)]), 11)
    plaque(j, T, 'LXlangue_d', contour([(4.4, -2.6), (7, .8), (14, 1.6 + g), (21.4, 1), (23.4, -2.2), (16, -4)]), 12)
    plaque(j, T, 'LXlangue', contour([(10, .4), (13.4, 1.6 + 1.4 * g), (18, 1 + 1.4 * g), (22.6, 1.8 + 2.4 * g), (23.6, .8 + 1.4 * g), (20, -.8), (13.4, -1.4)]), 13)
    for n, x in (('molaire', 10.8), ('petite', 15.6), ('canine', 20.8), ('incisive', 27.4), ('casse', 32)): croc_f(t, T, 30 if n == 'canine' else 26, n, x, -6.2)
    for n, x in (('molaire_b', 13.4), ('incisive_b', 21), ('canine_b', 29.4 - 2.4 * min(1, max(0, g - .85) / .25))):
        if g > .6 or x > 20: croc_f(j, T, 31 if n == 'canine_b' else 28, n, x, -2.6)
    pli(j, T, 'LXk', [(4.4, -2.6), (11, -3.8), (21, -4), (31, -2.4)], .8, 29)
def fente(t, T, pts, d):
    """Cicatrice ardente : un seul trait de braise, pose ligne par ligne au pixel, donc sans cassure quelle que soit la pente de la tete."""
    C = np.array(courbe([t.p(*p) for p in pts], 8))[::-1]; h, b = math.floor(C[-1, 1]), math.ceil(C[0, 1]); M = {}
    for Z in range(b, h + 1):
        X, l = math.floor(np.interp(Z + .5, C[:, 1], C[:, 0]) + .5), 'xcCx' if min(h - Z, Z - b) > 1 else 'xCx' if min(h - Z, Z - b) else '.C.'
        M.update({(X + i - 2, Z): c for i, c in enumerate(l) if c != '.'})
    pixels(T, d, M)
def langue_de_feu(t, G, x, z, h, w, a, ph, d):
    """Meche de la barbe : flamme qui pend, racine claire sous la machoire, corps qui ondule vers une pointe sombre."""
    e = R(x, z, a, 1, t); S = np.linspace(0, 1, 9)
    for n, (c, k, l) in enumerate((('b1', 1, 1), ('b2', .78, .74), ('b3', .5, .5), ('b4', .26, .34))[:4 if h > 30 else 3]):
        ax = lambda s: (1.4 + .075 * h) * math.sin(TAU * (ph - .75 * s)) * s ** .8 - 2.4 * s * s; r = [k * w * (.8 + 1.3 * s) * (1 - s) ** .85 for s in S]
        P = [(ax(s * l) - r[i], -h * l * s - max(0, n - 1) * 1.4) for i, s in enumerate(S)] + [(ax(s * l) + r[i], -h * l * s - max(0, n - 1) * 1.4) for i, s in reversed(list(enumerate(S[:-1])))]; plaque(e, G, 'L' + c, P, d + n * .3)
def tete_f(t, q):
    g, T, ph = q['g'], ('tete', 20), q['ph']; t.x, t.z = round(t.x), round(t.z)
    poser(t, ('tour', 18), 'crin', forme('col_f', COL_F, 7), 0, .2, 8)
    b = q['balance']; chaine_f(t, b)
    for nom, F, piv, a, k, s in (('l', OREILLE, (13, 13.6), -6, -4, 1.1), ('p', OREILLE_F, (-10.4, 13.4), -22, 6, 1.06)):
        e = R(*piv, a - 34 * q['oreilles'], s, t); cerne(e, T, F, k) if nom == 'p' else None; poser(e, T, 'tete', forme('orf' + nom, F, 3.2), k); plaque(e, T, 'Lorl', contour([(-4.6, 0), (-6.4, 8), (-6, 18.6, 1), (-3.4, 13), (1.4, 9), (4.4, -1)] if nom == 'p' else [(-4.4, 0), (-5.4, 6), (-3.6, 13, 1), (-1, 9), (2.6, 6), (4, -1)]), k + 6)
    j = R(-1.4, -7, 30 * g, 1, t)
    # barbe de braise : langues inegales qui pendent de la machoire, en retard sur la tete
    for k, (x, z, h, w, a) in enumerate(((11.6, -7, 19, 4, 4), (28.6, -6, 15, 3.4, -6), (7.4 + 3 * g, -6.4, 27, 4.6, 10), (23.2, -7.6, 24, 4.2, -3), (16, -8.6, 35, 5, 2))):
        X, Z = j.p(x, z); l = min(h * q['barbe'], Z - 3); langue_de_feu(R(X, Z), ('barbe', 18.2), 0, 0, l, w * min(1, .45 + .6 * l / h), a + q['balance'] * .7, ph + .21 * k, 1.5 * k)
    poser(j, T, 'mach', forme('mach_f', MACH_F, 4.4), -12, .12, 6, -.12)
    if g > .12: gueule_f(t, j, T, g)
    poser(t, T, 'tete', forme('crane_f', CRANE_F, 9), 8, .14, 7); poser(t, T, 'joue', forme('joue_f', JOUE_F, 4), 15, .16, 6); poser(t, T, 'museau', forme('museau_f', MUSEAU_F, 5), 17, .1, 6)
    if g <= .12: tampon(t, T, 31, 8, -4.6, LEVRE_F)
    # truffe integree au bout du museau : dessus plat, narine, sillon jusqu'a la levre
    tampon(t, T, 31, 30, 4.6, ('..vvvd..', '.NvvvNNN', 'NNNNNNNN', 'NNNNkkNN', '.NNNkkkN', '..NNNNN.', '....k...', '....k...'))
    o = q['oeil'] if q['oeil'] in OEIL_FP else 'mechant'; o = 'rage' if g > .7 and o != 'clos' else o
    tampon(t, T, 32, -8, 10.6, OEIL_FP[o], pente=.6); oeil_loin(t, T, 17.4, 8.6, OEIL_FL[o])
    # la cicatrice ardente : du front a la levre, d'un seul trait a travers l'oeil laiteux
    fente(t, T, [(-3.8, 16.6), (-3.2, 13.4), (-.6, 10), (.4, 6), (3.8, 1), (4.2, -3), (7.6, -8.6)], 33)
    if o != 'clos': tampon(t, T, 34, -8, 10.6, [''.join(c if c in 'wWp' else '.' for c in l) for l in OEIL_FP[o]], pente=.6)      # le globe reste devant la fente

CORPS_F = [(-47, 36), (-49, 45), (-43, 54), (-32, 58), (-18, 65), (-4, 77), (10, 84), (24, 83), (36, 74), (41, 60), (38, 44), (28, 32), (12, 26), (-8, 27), (-24, 31), (-37, 27)]
VENTRE_F = [(-28, 32), (-14, 36), (2, 36), (18, 43), (29, 53), (37, 50), (35, 41), (26, 32), (12, 26.6), (-8, 27.6), (-22, 32)]
CRIN_F = [((-40, 50), (-49, 56, 1), (-27, 59)), ((-31, 55), (-39, 64, 1), (-17, 65)), ((-21, 60), (-29, 71, 1), (-7, 73)), ((-10, 67), (-18, 80, 1), (4, 80)), ((1, 74), (-5, 87, 1), (17, 83)), ((13, 77), (9, 91, 1), (30, 79))]
FEU_F = [(-41, 54, 15, 4, -62), (-34, 57, 22, 5, -54), (-27, 60, 14, 4.4, -48), (-20, 64, 29, 6, -42), (-12, 69, 18, 5, -38), (-5, 74, 35, 7, -31), (3, 79, 20, 5.4, -26), (10, 82, 38, 7.4, -17), (18, 83, 22, 5.6, -12), (25, 82, 31, 6.4, -3)]      # langues inegales : une grande, une petite
SELLE_F = [(-22, 62, 1), (-12, 70), (-3, 78.4), (10, 85.4), (24, 84.6), (36, 76), (31, 68, 1), (27, 75), (17, 63, 1), (14, 74), (1, 58, 1), (1, 70), (-11, 57, 1), (-10, 66)]      # l'echine noire descend en meches sur les epaules
QUEUE_F = [(6, 3), (0, 3.8), (-7, 5.8), (-13, 7), (-18.4, 6.4, 1), (-17.4, 4.6), (-24, 3, 1), (-22.4, 1), (-29.6, -2.4, 1), (-21.6, -2.8), (-21.6, -5.8, 1), (-15.6, -4.8), (-14, -7.4, 1), (-9, -5.2), (0, -3.8), (6, -2.6)]
def dos_f(q):
    """Suit un point du dos : meme torsion entre bassin et garrot que le corps, pour que la crete reste plantee dans l'echine."""
    (sx, sz), (hx, hz) = q['S0'], q['H0']; L = sx - hx; s, b = R(*q['S']), R(*q['H']); hb = R(*b.p(L, sz - hz), b.a)
    def f(x, z): u = min(1, max(0, (x - sx + L * .94) / (L * .76))); u = u * u * (3 - 2 * u); A, B = hb.p(x - sx, z - sz), s.p(x - sx, z - sz); return A[0] * (1 - u) + B[0] * u, A[1] * (1 - u) + B[1] * u, b.a * (1 - u) + s.a * u
    return f
def crete_f(q):
    """Meches noires de l'echine, et le feu qui en sort d'un seul tenant."""
    D = dos_f(q); ph = q['ph']
    for k, (x, z, h, l, a) in enumerate(FEU_F):
        X, Z, g = D(x, z - 4); langue_f(X, Z, a + .7 * g, (h + 5) * q['feu'] * (1 + .13 * math.sin(TAU * (ph + .37 * k))), l, ph + .29 * k, q['vent'], ('feu', 5), k * .1)
    for k, (a, p, c) in enumerate(CRIN_F):
        mx, mz = (a[0] + c[0]) / 2, (a[1] + c[1]) / 2; X, Z, g = D(mx, mz); poser(R(X, Z, g - 6 * q['heriss'] + q['vent'] * .3 + 2 * math.sin(TAU * ph - .8 * k), 1 + .12 * q['heriss']), ('crin', 6), 'crin', touffe(f'crin_f{k}', a, p, c, (mx, mz), 3, 1.2), k, .15, 6)
def queue_f(t, q):
    c = rad(q['queue'][1]) / 20
    def w(X, Z): s = np.maximum(0, -X); a = c * s; r = np.where(np.abs(c) < 1e-4, s, np.sin(a) / (c or 1)); y = (1 - np.cos(a)) / c if abs(c) > 1e-4 else 0 * s; return -(r - Z * np.sin(a)) + np.maximum(0, X), y + Z * np.cos(a)
    poser(t, ('queue', 4), 'poil', forme('queue_f', QUEUE_F, 5), 0, .3, 6, -.1, w)
BASE_F = dict(BASE, S0=(14, 60), H0=(-32, 40), S=(6, 60, 0), H=(-36, 40, 0), tete=(25, -8, 6), l_av=(27, 26), l_ar=(17.6, 16.6), ep_av=1.42, ep_ar=1.3, main=1.4, patte=1.3,
              selle=SELLE_F, corps=('corps_f', CORPS_F, 15), ventre=('ventre_f', VENTRE_F, 4), balance=0, barbe=1, feu=1, queue=(62, 10), impact=None)
def fenrir(p):
    q = dict(BASE_F); q.update(p); s, b, w = corps(q)
    arriere(('ar2', 1), b.p(7, 0), q['ar2'], True, q); avant(('av2', 3), s.p(12, -1), q['av2'], True, q)
    crete_f(q); queue_f(R(*b.p(-13, 7), -q['queue'][0] + b.a, 1.25), q)
    arriere(('ar', 12), b.p(0, 0), q['ar'], False, q); co, po, m = avant(('av', 14), s.p(-4, 1), q['av'], False, q)
    # fissures de braise : une au flanc, une sur l'avant-bras
    a = axe(co, po); M, N = a.p(0, -8), s.p(*q['tete'][:2])      # sous la joue, elle n'y ferait que des miettes
    if M[0] - N[0] < -30 or M[1] - N[1] < -25: fente_f(a, ('av_av', 14.4), [[(-6, 4), (-3, -3), (-7, -9), (-2, -18)], [(-3, -3), (4, -7)]], 34)
    fente_f(R(*dos_f(q)(-17, 54)), ('corps', 8), [[(-13, 1), (-6, 4), (0, -1), (10, 2.4)], [(0, -1), (-2, -8)]], 26)
    # menotte du poignet, maillon casse
    u = R(*a.p(0, -q['l_av'][1] + 1.6), a.a); G = ('menotte', 15); membre(u, G, 'Lfer1', [(0, -3, 21), (0, 3, 21)], [9.6, 9.6], 1, 18, .9)
    for z in (-3, 3): membre(u, G, 'fer_b', [(0, z - 1.3, 22), (0, z - .9, 22), (0, z + .9, 22), (0, z + 1.3, 22)], [9.4, 10.4, 10.4, 9.4], 2, 18, .9)
    X, Z = ancre(u, 3, 0); plaque(W, G, 'Lfer3', [(X - 1, Z - 1), (X + 1, Z - 1), (X + 1, Z + 1), (X - 1, Z + 1)], 36)      # rivet
    if q['impact']:
        x, v = q['impact']
        for k, (dx, h, l, an, n) in enumerate(((-33, 17, 5, -24, 2.2), (-25, 25, 6, -14, 2.3), (1, 22, 5, -4, 2.35), (27, 20, 5.4, 10, 2.4), (34, 13, 4.4, 24, 2.5))): langue_f(x + dx * (.85 + .15 * v), 2.6, an * 1.3, (h + 4) * (1.1 - .6 * v), l * 1.25 * (1 - .2 * v), k * .3 + v, 0, ('choc%d' % k, n), 0, an)
    x, z, a = q['tete']; tete_f(R(*s.p(x, z), a), q)
