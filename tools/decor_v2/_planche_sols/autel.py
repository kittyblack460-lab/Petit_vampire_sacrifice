"""Pieces communes de l'autel. Centre = (0, 0), socle de 300 px = 8 unites. Les bougies du jeu sont a 110,6 px, a 22,5 degres + 45 k."""
import math, random
import spritekit as sk, decorkit as dk, commun as cm, bords as bd
PI = math.pi; BOUGIE = 110.6; ANGLES = [PI / 8 + k * PI / 4 for k in range(8)]
PAL = bd.PAL; PAL['colors'].update({n: {'hex': h} for n, h in (('sang0', '4A0F26'), ('sang1', '7E1535'), ('sang2', 'B31C41'), ('sang3', 'E03A58'), ('sang4', 'FF8A9A'),
    ('froid0', '1E1B30'), ('froid1', '2C2A44'), ('froid2', '3E3D5E'), ('sol0', '2D2346'), ('sol1', '352A52'), ('sol2', '3E325E'), ('sol3', '5A4B7E'), ('or0', '8A5A1E'), ('or1', 'D99A35'), ('or2', 'FFD98A'), ('ivoire', 'FFF4DC'))})
SOL = [[[-1, 'pave0'], [-.2, 'pave1'], [.3, f'sol{k}'], [.7, 'sol3']] for k in range(3)]

def fente(p, pts, l0, l1, z, tons):
    """Trait effile, plusieurs tons l'un dans l'autre. tons : [(part de la largeur, matiere), ...] du plus large au plus fin."""
    g, d = cm._cotes(pts, .5, False); n = len(pts)
    for k, (part, m) in enumerate(tons):
        w = [(l0 + (l1 - l0) * i / (n - 1)) * part for i in range(n)]; P = lambda i, q: (pts[i][0] + (q[i][0] - pts[i][0]) * w[i], pts[i][1] + (q[i][1] - pts[i][1]) * w[i])
        for i in range(n - 1): p.face(cm._haut([(*P(i, d), z + k * .2), (*P(i + 1, d), z + k * .2), (*P(i + 1, g), z + k * .2), (*P(i, g), z + k * .2)]), m)
def onde(r, amp, n, dec=0, pas=2): k = int(2 * PI * r / pas); return [cm.pol(r + amp * math.sin(n * 2 * PI * i / k + dec), 2 * PI * i / k) for i in range(k)]
def croissant(x, y, r, a, ouv=.42, ep=.62):
    """Croissant de lune : contour ferme, cornes dans la direction a."""
    e = [cm.pol(r, a + ouv * PI / 2 + (2 * PI - ouv * PI) * i / 22, (x, y)) for i in range(23)]; c = cm.pol(r * (1 - ep) + r * .12, a, (x, y)); u, v = e[-1], e[0]
    q = math.hypot(u[0] - c[0], u[1] - c[1]); b0 = math.atan2(u[1] - c[1], u[0] - c[0]); b1 = math.atan2(v[1] - c[1], v[0] - c[0])
    while b1 > b0: b1 -= 2 * PI
    return e, [cm.pol(q, b0 + (b1 - b0) * i / 18, c) for i in range(1, 18)]
def lune(p, x, y, r, a, z, tons):
    """tons : [(epaisseur ajoutee, matiere)]"""
    for k, (g, m) in enumerate(tons):
        e, i = croissant(x, y, r, a); mid = e[::1]; n = len(e)
        for j in range(n - 1):                             # bandes entre l'arc du dehors et celui du dedans
            f = lambda j: i[min(len(i) - 1, max(0, round((n - 1 - j) / (n - 1) * (len(i) - 1))))]; o = lambda q, s: (x + (q[0] - x) * s, y + (q[1] - y) * s)
            A, B, C, E = e[j], e[j + 1], f(j + 1), f(j); w = lambda q, t, s: (q[0] + (q[0] - t[0]) / (math.hypot(q[0] - t[0], q[1] - t[1]) or 1) * s, q[1] + (q[1] - t[1]) / (math.hypot(q[0] - t[0], q[1] - t[1]) or 1) * s)
            p.face(cm._haut([(*w(A, E, g), z + k * .2), (*w(B, C, g), z + k * .2), (*w(C, B, g), z + k * .2), (*w(E, A, g), z + k * .2)]), m)
def fleche(l, h, t=.25): return [(-l / 2, 0), (0, -h * .12), (l / 2, 0), (l * .2, h * t), (0, h), (-l * .2, h * t)]
