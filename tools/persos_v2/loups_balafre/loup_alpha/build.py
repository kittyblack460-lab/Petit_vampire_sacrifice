# loup alpha « Vieux balafre » : le loup (memes os, meme tete), plus massif, pelage sang sombre et grande criniere rouge.
# attente 6, marche 8 (sur les poings), attaque 8 (se cabre et ecrase).
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'))
import local
from local import *

ALPHA = dict(LOUP, k='140A12', d='22121A', d2='311A22', m='44252B', n='5A3437', l='734746', h='965F58',
             z0='523F42', z1='7C6763', z2='A48F86', z3='CCBBAD', orl='6E1826')
SANG = dict(s0='2C0813', s1='4E0E1E', s2='7A162B', s3='A32638', s4='C94C50')      # la criniere : le seul element fort
def _alpha(c, r, f):
    for n, h in SANG.items(): c['L' + n] = {'hex': h, 'line': 'Ls0' if n > 's1' else 'ink', 'weight': 1.1}
    r['crin'] = f((-1, 's0'), (-.12, 's1'), (.3, 's2'), (.82, 's3'), (.97, 's4'))
    r['mante'] = f((-1, 's1'), (.05, 's2'), (.62, 's3'), (.95, 's4'))
# six grandes meches couchees vers l'arriere, bien separees : c'est la silhouette de l'alpha (racine, pointe, racine)
MECHES = [((-28, 41), (-42, 50, 1), (-17, 48)), ((-19, 45), (-37, 61, 1), (-8, 54)), ((-10, 50), (-28, 72, 1), (1, 61)), ((0, 57), (-17, 77.4, 1), (11, 66)), ((9, 62), (-1, 79.6, 1), (21, 66)), ((18, 60), (17, 78, 1), (29, 59))]
def criniere(b, q):
    for k, (a, p, c) in enumerate(MECHES):
        mx, mz = (a[0] + c[0]) / 2, (a[1] + c[1]) / 2; e = R(mx, mz, -5 * q['heriss'] + q['vent'] * .3 + 2 * math.sin(TAU * q['ph'] - .8 * k), q.get('cr', 1), b)
        poser(e, ('crin', 6), 'crin', touffe(f'meche{k}', a, p, c, (mx, mz), 3.4, 1.5), k, .15, 5)
MANTE = [(31, 56), (22, 63), (10, 65.4), (-2, 61), (-14, 52), (-25, 43, 1), (-15.4, 43), (-20, 33.4, 1), (-9.4, 37.6), (-11.4, 26.6, 1), (-1.4, 33.6), (1, 24, 1), (8, 33), (14, 27, 1), (20, 38), (28, 44)]
COL = [(-6, 23), (2, 30, 1), (4, 20), (12, 24, 1), (10, 8), (11, -12), (12, -26, 1), (4, -20), (1, -32, 1), (-6, -20), (-12, -28, 1), (-18, -14), (-28, -16, 1), (-25, -5), (-34, -1, 1), (-26, 5), (-31, 15, 1), (-24, 15), (-25, 26, 1), (-16, 23), (-13, 32, 1)]
CORPS_A = [(-37, 28), (-38, 36), (-33, 43), (-22, 47), (-10, 53), (0, 61), (10, 66), (21, 64.4), (30, 57), (33, 45), (30, 32), (21, 23.4), (8, 19), (-6, 19.6), (-18, 22.4), (-28, 20)]
MASSE = dict(selle=None, ep_av=1.2, ep_ar=1.08, corps=('corps_a', CORPS_A, 12))
def alpha(p):
    q = dict(local.BASE, **MASSE); q.update(p); s, b, w = corps(q)
    arriere(('ar2', 1), b.p(5, 0), q['ar2'], True, q); avant(('av2', 3), s.p(9, -1), q['av2'], True, q)
    criniere(w, q); queue(R(*b.p(-10, 5), -q['queue'][0] + b.a, 1.08), q)
    arriere(('ar', 12), b.p(0, 0), q['ar'], False, q); avant(('av', 14), s.p(-3, 1), q['av'], False, q)
    # criniere jetee sur les epaules, pointes vers le bas
    v = q['vent'] * .12 + 1.2 * math.sin(TAU * q['ph'] - 1.4); fl = lambda X, Z: (X + np.clip((52 - Z) / 26, 0, 1) * v, Z)
    poser(w, ('crin', 6), 'mante', forme('mante', MANTE, 7), 198, .3, 8, -.04, fl)
    for k in (0, 1): membre(b, ('ar', 12), 'Lcic', [(-5 + 5 * k, 5 - k, 24), (-2.4 + 5 * k, 0, 24), (-1.6 + 5 * k, -5 - k, 24)], [.3, .9, .3], 5, 6)      # coup de griffes a la cuisse
    x, z, a = q['tete']; t = R(*s.p(x, z), a); t.x, t.z = round(t.x), round(t.z)
    poser(t, ('tour', 19), 'crin', forme('col_a', COL, 6), 0, .2, 7)      # meme calque que la collerette de la tete : une seule masse
    tete(t, q)

DEBOUT = dict(ar=(-26, 0, 0), ar2=(-13, 0, 0), av=(4, 0, 0), av2=(23, 0, 0))
def port(S, x, z, a):
    """La tete placee dans l'image, et non sur le dos qui bouge : elle garde son dessin et suit avec son propre retard."""
    s = R(*S); dx, dz = x - s.x, z - s.z; return (dx * s.c - dz * s.s, dx * s.s + dz * s.c, a - s.a)
def attente(i, t):
    r = (0, .5, .92, 1, .6, .2)[i]                       # souffle lourd, tete haute et presque immobile : seule la criniere respire avec lui
    S = (4.8 - .6 * r, 42.8 + 2.8 * r, .8 - 2 * r)
    return dict(DEBOUT, S=S, H=(-26 + .5 * sin(t - .1), 33.2 - .8 * r, 0), souffle=2.8 * r, ph=t, heriss=.5 * r, tete=port(S, 22, (41, 41, 41, 42, 42, 42)[i], 3), oreilles=(0, 0, .26, .08, 0, 0)[i],
                oeil='clos' if i == 4 else 'mechant', queue=(68 + 6 * sin(t - .1), 6 + 18 * sin(t - .25)))

V = 5                                                    # recul d'une patte posee, par image (comme le loup)
def pas(i, dec, x, haut, ang, dx):
    """Plus lourd que le loup : 6 images au sol (a la derniere le talon se leve, la pointe reste plantee ; dx cale cette image au pixel), 2 en l'air."""
    k = (i - dec) % 8
    if k < 6: return (x - V * k - dx, -.7, 16) if k == 5 else (x - V * k, 0, 0)
    return [(x - 3.1 * V, haut, ang), (x - .7 * V, haut * .7, -4)][k - 6]
def marche(i, t):
    a, p = (i - 2) % 4, i % 4                            # images depuis l'appui d'un poing, d'un pied : contact, ecrasement, passage, poussee
    S = (5 + (0, .6, .4, -.5)[a], (43.4, 41, 41.8, 44)[a], (.4, 2, 1, -1)[a])
    return dict(ar=pas(i, 0, -14, 5, 34, 0), av=pas(i, 2, 15, 5, 22, 1.2), ar2=pas(i, 4, -6, 5, 34, .35), av2=pas(i, 6, 32, 5, 22, 1.2), S=S, H=(-26, (33, 31.2, 31.8, 33.6)[p], -1.8 * sin(t + .1)),
                tete=port(S, 22, (41, 41, 40, 40)[a], 3), ph=t, vent=(-10, 12, 20, 4)[a], heriss=(0, .35, .2, 0)[a], queue=(69 + 5 * sin(t) + (0, 3, 1, -3)[p], 6 + 18 * sin(t - .22)))

def course(i, t):
    """Galop de chasse, 12 px de recul par image : 0-2 les arrieres poussent, 3 vol etire, 4-6 les avants encaissent, 7 vol ramasse."""
    S = [(3, 45, -6), (6, 47.4, -10), (9, 49, -9), (9, 49.4, -3), (8, 41.4, 6), (6, 38.6, 9), (4, 40, 8), (3, 44, 2)][i]
    H = [(-20, 32, -16), (-22, 31.6, -11), (-24, 35, -3), (-25, 40.6, 6), (-25, 41, 10), (-23, 39.6, 4), (-21, 37, -6), (-18, 35, -16)][i]
    ar = [(-4, 0, 0), (-16, 0, 0), (-27.6, -.8, 22), (-52, 11, 120), (-51, 17, 126), (-41, 18, 96), (-24, 13, 44), (8, 6, -10)][i]
    ar2 = [(7, 0, 0), (-5, 0, 0), (-26, 4, 48), (-43, 10, 114), (-41, 17, 122), (-28, 16, 84), (-7, 10, 24), (15, 7, -14)][i]
    av = [(-3, 21, 50), (9, 19, 46), (25, 13, 16), (34, 14, -16), (25, 0, 0), (13, 0, 0), (1, 0, 0), (-17, 8, 58)][i]
    av2 = [(9, 14, 70), (21, 16, 40), (37, 15, 0), (45, 14, -20), (43, 6, -14), (36, 0, 0), (24, 0, 0), (-3, 12, 62)][i]
    x, z = [(21, 40), (22, 41.4), (23, 42), (24, 41), (24, 38.6), (23, 36.6), (22, 36), (21, 37.6)][i]; z = z + 1.4; e = R(*S)      # la tete vise la proie : presque stable, en retard sur le garrot
    return dict(S=S, H=H, ar=ar, ar2=ar2, av=av, av2=av2, tete=((x - e.x) * e.c - (z - e.z) * e.s, (x - e.x) * e.s + (z - e.z) * e.c, 7 + 2 * sin(t - .3)), g=.46 + .1 * sin(t - .1), oreilles=.75, vent=-52 + 14 * sin(t - .3), ph=t, queue=([52, 60, 75, 86, 87, 77, 62, 55][i], [26, 36, 48, 56, 54, 36, 16, 16][i]))

def attaque(i, t):
    P = [
     dict(DEBOUT, S=(1, 36, 9), H=(-29, 28.6, 2), tete=(17, -2, 13), g=0, heriss=.5, oreilles=.6, queue=(76, -14)),
     dict(S=(-7, 51, -28), H=(-23, 29, -22), ar=(-26, 0, 0), ar2=(-13, 0, 0), av=(11, 19, 34), av2=(29, 26, 24), tete=(18, -4, -2), cr=.9, g=.4, heriss=.6, oreilles=.6, queue=(48, 12)),
     dict(S=(-8, 56, -43), H=(-22, 29.6, -38), ar=(-26, 0, 0), ar2=(-13, 0, 0), av=(18, 24, 6, .8), av2=(16, 81, 14, .8), tete=(15, -8, -10), cr=.86, g=.9, oeil='rage', heriss=1, oreilles=.8, queue=(26, 8)),
     dict(S=(-7, 57.5, -42), H=(-21, 30.4, -38), ar=(-26, 0, 0), ar2=(-13, 0, 0), av=(22, 27, 16, 1), av2=(23, 86.4, 14, .85), tete=(15, -9, -20), cr=.84, g=1.12, oeil='rage', heriss=1.1, oreilles=.9, queue=(26, 18)),
     dict(S=(3, 55, -22), H=(-19, 39, -20), ar=(-42, 0, 62), ar2=(-31, 0, 56), av=(25, 27, 12, 1), av2=(35, 34, 6, .85), tete=(15, -1, -6), g=.9, oeil='rage', heriss=.4, vent=-20, oreilles=.9, queue=(40, -20)),
     dict(S=(4, 54, -6), H=(-22, 49, -4), ar=(-50, 27, 108), ar2=(-41, 20, 98), av=(23, 20, 14, 1), av2=(35, 31, 6, .85), tete=(14, 3, -5), g=1.1, oeil='rage', heriss=.1, vent=-44, oreilles=1, queue=(-46, 40)),
     dict(S=(4, 47, 12), H=(-23, 51, 12), ar=(-46, 31, 104), ar2=(-35, 24, 92), av=(19, 17, 26, 1), av2=(34, 20, 16, 1), tete=(15, 3, 12), g=.5, oeil='rage', heriss=.2, vent=-30, oreilles=.8, queue=(-64, -40)),
     dict(S=(4, 38, 9), H=(-26, 37, 8), ar=(-19, 5, 26), ar2=(-28, 2, 20), av=(11, 0, 0), av2=(27, 0, 0), tete=(17, -3, 9), g=0, heriss=.3, vent=10, oreilles=.4, queue=(76, 12))]
    return dict(P[i], ph=i * .07)
debut_loup(112, ALPHA, _alpha)
for nom, n, f, ms in (('attente', 6, attente, 200), ('marche', 8, marche, 120), ('course', 8, course, 50), ('attaque', 8, attaque, [130, 80, 90, 180, 80, 180, 160, 130])):
    anim(nom, n, lambda i, t, f=f: alpha(f(i, t)), 100 if os.environ.get('SEUL') else ms)
fin('loup_alpha')
