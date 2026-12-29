# loup-garou « Vieux balafre » : attente 6, marche 8 (lourde, sur les poings), attaque 8 (se cabre et ecrase).
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'))
from local import *
DEBOUT = dict(ar=(-26, 0, 0), ar2=(-13, 0, 0), av=(4, 0, 0), av2=(22, 0, 0))
def port(S, x, z, a):
    """La tete placee dans l'image, et non sur le dos qui bouge : elle garde son dessin et suit avec son propre retard."""
    s = R(*S); dx, dz = x - s.x, z - s.z; return (dx * s.c - dz * s.s, dx * s.s + dz * s.c, a - s.a)
def attente(i, t):
    r = (0, .5, .92, 1, .6, .2)[i]                       # il inspire vite, expire lentement ; la tete suit une image plus tard, puis les paupieres tombent
    S = (4.6 - .8 * r, 42.4 + 2.8 * r, 1.2 - 2 * r)
    return dict(DEBOUT, S=S, H=(-26 + .6 * sin(t - .1), 33.2 - .9 * r, 0), souffle=2.8 * r, ph=t, heriss=.22 * r, tete=port(S, 23, (38, 38, 39, 40, 40, 39)[i], 6), oreilles=(0, 0, .26, .08, 0, 0)[i],
                oeil='clos' if i == 4 else 'mechant', queue=(66 + 7 * sin(t - .1), 8 + 22 * sin(t - .25)))

V = 5                                                    # recul d'une patte posee, par image
def pas(i, dec, x, haut, ang, dx):
    """5 images au sol (recul constant ; a la derniere le talon se leve, la pointe reste plantee ; dx cale cette image au pixel), 3 en l'air."""
    k = (i - dec) % 8
    if k < 5: return (x - V * k - dx, -.7, 16) if k == 4 else (x - V * k, 0, 0)
    return [(x - 3.7 * V, haut * .6, ang), (x - 1.9 * V, haut, ang * .5), (x - .4 * V, haut * .5, -8)][k - 5]
def marche(i, t):
    a, p = (i - 2) % 4, i % 4                            # images depuis l'appui d'un poing, d'un pied : contact, ecrasement, passage, poussee
    S = (4.8 + (0, .5, .2, -.4)[a], (43.2, 41, 42.8, 44)[a], (.6, 2, .4, -1)[a])
    return dict(ar=pas(i, 0, -16, 5, 40, 0), av=pas(i, 2, 14, 5, 26, 1.2), ar2=pas(i, 4, -8, 5, 40, .35), av2=pas(i, 6, 31, 5, 26, 1.2), S=S, H=(-26, (33, 31.4, 32.2, 33.6)[p], -2 * sin(t + .1)),
                tete=port(S, 23, (38, 37, 36, 37)[a], 6), ph=t, vent=(-6, 8, 14, 2)[a], heriss=(0, .2, .1, 0)[a], queue=(64 + 7 * sin(t) + (0, 3, 1, -3)[p], 8 + 22 * sin(t - .22)))

def course(i, t):
    """Galop de chasse, 12 px de recul par image : 0-2 les arrieres poussent, 3 vol etire, 4-6 les avants encaissent, 7 vol ramasse."""
    S = [(3, 45, -6), (6, 47.4, -10), (9, 49, -9), (9, 49.4, -3), (8, 41.4, 6), (6, 38.6, 9), (4, 40, 8), (3, 44, 2)][i]
    H = [(-20, 32, -16), (-22, 31.6, -11), (-24, 35, -3), (-25, 40.6, 6), (-25, 41, 10), (-23, 39.6, 4), (-21, 37, -6), (-18, 35, -16)][i]
    ar = [(-4, 0, 0), (-16, 0, 0), (-27.6, -.8, 22), (-52, 11, 120), (-51, 17, 126), (-41, 18, 96), (-24, 13, 44), (8, 6, -10)][i]
    ar2 = [(7, 0, 0), (-5, 0, 0), (-26, 4, 48), (-43, 10, 114), (-41, 17, 122), (-28, 16, 84), (-7, 10, 24), (15, 7, -14)][i]
    av = [(-3, 21, 50), (9, 19, 46), (25, 13, 16), (34, 14, -16), (25, 0, 0), (13, 0, 0), (1, 0, 0), (-17, 8, 58)][i]
    av2 = [(9, 14, 70), (21, 16, 40), (37, 15, 0), (45, 14, -20), (43, 6, -14), (36, 0, 0), (24, 0, 0), (-3, 12, 62)][i]
    x, z = [(21, 40), (22, 41.4), (23, 42), (24, 41), (24, 38.6), (23, 36.6), (22, 36), (21, 37.6)][i]; e = R(*S)      # la tete vise la proie : presque stable, en retard sur le garrot
    return dict(S=S, H=H, ar=ar, ar2=ar2, av=av, av2=av2, tete=((x - e.x) * e.c - (z - e.z) * e.s, (x - e.x) * e.s + (z - e.z) * e.c, 7 + 2 * sin(t - .3)), g=.46 + .1 * sin(t - .1), oreilles=.75, vent=-34 + 14 * sin(t - .3), ph=t, queue=([52, 58, 70, 80, 82, 74, 62, 55][i], [26, 36, 48, 56, 54, 36, 16, 16][i]))

def attaque(i, t):
    P = [
     dict(DEBOUT, S=(1, 36, 9), H=(-29, 28.6, 2), tete=(17, -2, 13), g=0, heriss=.5, oreilles=.6, queue=(76, -14)),
     dict(S=(-7, 51, -28), H=(-23, 29, -22), ar=(-26, 0, 0), ar2=(-13, 0, 0), av=(11, 19, 34), av2=(29, 26, 24), tete=(18, -4, -2), g=.4, heriss=.6, oreilles=.6, queue=(48, 12)),
     dict(S=(-8, 56, -43), H=(-22, 29.6, -38), ar=(-26, 0, 0), ar2=(-13, 0, 0), av=(18, 24, 6, .8), av2=(16, 81, 14, .8), tete=(15, -8, -10), g=.9, oeil='rage', heriss=1, oreilles=.8, queue=(26, 8)),
     dict(S=(-7, 57.5, -42), H=(-21, 30.4, -38), ar=(-26, 0, 0), ar2=(-13, 0, 0), av=(22, 27, 16, 1), av2=(23, 85, 24, .85), tete=(15, -8, -14), g=1.12, oeil='rage', heriss=1.1, oreilles=.9, queue=(26, 18)),
     dict(S=(3, 55, -22), H=(-19, 39, -20), ar=(-42, 0, 62), ar2=(-31, 0, 56), av=(25, 27, 12, 1), av2=(35, 34, 6, .85), tete=(15, -1, -6), g=.9, oeil='rage', heriss=.4, vent=-20, oreilles=.9, queue=(40, -20)),
     dict(S=(4, 54, -6), H=(-22, 49, -4), ar=(-50, 27, 108), ar2=(-41, 20, 98), av=(23, 20, 14, 1), av2=(35, 31, 6, .85), tete=(14, 3, -5), g=1.1, oeil='rage', heriss=.1, vent=-44, oreilles=1, queue=(-36, 40)),
     dict(S=(4, 47, 12), H=(-23, 51, 12), ar=(-46, 31, 104), ar2=(-35, 24, 92), av=(19, 17, 26, 1), av2=(34, 20, 16, 1), tete=(15, 3, 12), g=.5, oeil='rage', heriss=.2, vent=-30, oreilles=.8, queue=(-58, -44)),
     dict(S=(4, 38, 9), H=(-26, 37, 8), ar=(-19, 5, 26), ar2=(-28, 2, 20), av=(11, 0, 0), av2=(27, 0, 0), tete=(17, -3, 9), g=0, heriss=.3, vent=10, oreilles=.4, queue=(76, 12))]
    return dict(P[i], ph=i * .07)
debut_loup(112)
for nom, n, f, ms in (('attente', 6, attente, 180), ('marche', 8, marche, 95), ('course', 8, course, 50), ('attaque', 8, attaque, [130, 80, 90, 180, 80, 180, 160, 130])):
    anim(nom, n, lambda i, t, f=f: loup(f(i, t)), 100 if os.environ.get('SEUL') else ms)
fin('loup')
