# Fenrir « Vieux balafre » : attente 6, marche 8, course 8, attaque 8 (se cabre et ecrase, gerbe de braises).
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'))
from local import *
DEBOUT = dict(ar=(-36, 0, 0), ar2=(-18, 0, 0), av=(4, 0, 0), av2=(31, 0, 0))
def port(S, x, z, a):
    """La tete placee dans l'image, et non sur le dos qui bouge : la couronne posee par le jeu reste sur le crane."""
    s = R(*S); dx, dz = x - s.x, z - s.z; return (dx * s.c - dz * s.s, dx * s.s + dz * s.c, a - s.a)
def attente(i, t):
    r = (0, .45, .9, 1, .62, .22)[i]                     # souffle lent de vieux colosse : le dos se souleve, le feu s'attise, la tete ne bouge presque pas
    S = (6 - .6 * r, 59.4 + 3 * r, .8 - 2 * r)
    return dict(DEBOUT, S=S, H=(-36 + .6 * sin(t - .1), 40.4 - .8 * r, 0), souffle=2.6 * r, ph=t, tete=port(S, 31, (52, 52, 52, 53, 53, 53)[i], 6), oreilles=(0, 0, .3, .1, 0, 0)[i],
                oeil='clos' if i == 4 else 'mechant', feu=.96 + .1 * r, heriss=.4 * r, queue=(64 + 5 * sin(t - .1), 7 + 15 * sin(t - .25)), balance=7 * sin(t - .3), barbe=1 + .05 * sin(t - .2))

V = 7                                                    # recul d'une patte posee, par image
def pas(i, dec, x, haut, ang):
    """Pied : 6 images au sol (a la derniere le talon se leve, la pointe reste plantee), 2 en l'air."""
    k = (i - dec) % 8
    if k < 6: return (x - V * k, 0, 0) if k < 5 else (x - V * k + 2, -.7, 16)
    return [(x - 3.1 * V, haut, ang), (x - .7 * V, haut * .7, -4)][k - 6]
def poing(i, dec, x, haut, ang):
    """Poing : 5 images au sol, 3 en l'air ; il quitte le sol avant que le pied du meme cote arrive derriere lui."""
    k = (i - dec) % 8
    return (x - V * k, 0, 0) if k < 5 else [(x - 4 * V, haut * .9, ang + 8), (x - 2.4 * V, haut, ang * .5), (x - .5 * V, haut * .55, -4)][k - 5]
def marche(i, t):
    a, p = (i - 2) % 4, i % 4                            # images depuis l'appui d'un poing, d'un pied : contact, ecrasement, passage, poussee
    S = (6 + (0, .8, .5, -.6)[a], (60.4, 57, 58, 61)[a], (.4, 2.2, 1, -1.2)[a])
    return dict(ar=pas(i, 0, -16, 7, 34), av=poing(i, 2, 20, 11, 34), ar2=pas(i, 4, -6, 7, 34), av2=poing(i, 6, 43, 11, 34), S=S, H=(-36, (40.4, 38, 38.8, 41)[p], -1.6 * sin(t + .1)),
                tete=port(S, 31, (52, 52, 51, 51)[a], 6), ph=t, vent=(-4, 1, 3, -1)[a], heriss=(0, .35, .2, 0)[a], feu=(.98, 1, 1.07, 1.03)[a], queue=(65 + 5 * sin(t) + (0, 3, 1, -2)[p], 7 + 15 * sin(t - .22)),
                balance=(-9, 3, 10, -2)[a], barbe=(1.04, .94, .98, 1.05)[a])

def course(i, t):
    """Galop de colosse, 14 px de recul par image : 7-2 les arrieres poussent, 3 vol etire, 4-6 les poings encaissent tout le poids."""
    S = [(4, 60, -3), (7, 64, -8), (10, 67, -9), (12, 67, -2), (10, 57, 6), (8, 53.6, 8), (5, 55, 6), (3, 57.6, 2)][i]
    H = [(-28, 37, -12), (-30, 38, -11), (-33, 41, -6), (-37, 47, 3), (-34, 49, 8), (-32, 47, 5), (-29, 43, -3), (-27, 38, -9)][i]
    ar = [(-16, 0, 0), (-30, 0, 0), (-42, -.8, 26), (-61, 13, 98), (-61, 21, 112), (-56, 22, 100), (-18, 9, 20), (-2, 0, 0)][i]
    ar2 = [(1, 0, 0), (-13, 0, 0), (-27, 0, 0), (-47, 11, 84), (-49, 19, 108), (-43, 21, 94), (-8, 10, 16), (10, 8, -8)][i]
    av = [(0, 24, 54), (13, 24, 44), (30, 18, 16), (42, 19, -14), (30, 0, 0), (16, 0, 0), (2, 0, 0), (-5, 23, 66)][i]
    av2 = [(16, 18, 60), (30, 20, 38), (46, 18, 4), (61, 20, -16), (54, 8, -12), (44, 0, 0), (30, 0, 0), (16, -.8, 20)][i]
    x, z = [(31, 52), (31, 53), (32, 53), (32, 53), (32, 52), (31, 51), (30, 51), (30, 51)][i]
    return dict(S=S, H=H, ar=ar, ar2=ar2, av=av, av2=av2, tete=port(S, x, z, 6.4 + 1.4 * sin(t - .3)), g=.4 + .08 * sin(t - .1), oreilles=.7, vent=-46 + 14 * sin(t - .3), ph=2 * t, feu=(1, .98, .95, .95, 1, 1.06, 1.08, 1.04)[i],
                queue=([56, 62, 74, 84, 86, 78, 64, 58][i], [18, 27, 38, 45, 42, 30, 16, 12][i]), balance=(14, 22, 28, 26, 6, -10, -4, 8)[i], barbe=(.8, .84, .86, .84, .7, .68, .74, .78)[i])

def attaque(i, t):
    """0 se ramasse, 1-3 se dresse et rugit (3 est tenue), 4 detente poings armes derriere le crane, 5 plein vol, 6 les deux poings s'abattent, 7 fracas."""
    P = [
     dict(DEBOUT, S=(1, 50, 9), H=(-38, 35, 3), tete=(25, 42, 13), g=0, heriss=.5, oreilles=.6, queue=(66, -12), feu=.82, barbe=.72, balance=-6),
     dict(S=(-6, 73, -28), H=(-32, 38, -22), ar=(-36, 0, 0), ar2=(-18, 0, 0), av=(24, 32, 20), av2=(47, 44, 6), tete=(20, 78, -2), g=.45, heriss=.6, oreilles=.6, queue=(44, 12), feu=1, balance=-14),
     dict(S=(-8, 81, -43), H=(-30, 39.4, -38), ar=(-36, 0, 0), ar2=(-18, 0, 0), av=(33, 38, 10, .8), av2=(28, 121, 16, .8), tete=(13, 92, -10), g=.95, oeil='rage', heriss=1, oreilles=.8, queue=(28, 10), feu=1, balance=10),
     dict(S=(-7, 82.6, -42), H=(-29, 40.4, -38), ar=(-36, 0, 0), ar2=(-18, 0, 0), av=(36, 41, 18, 1), av2=(31, 124, 22, .9), tete=(14, 94, -14), g=1.12, oeil='rage', heriss=1.1, oreilles=.9, queue=(28, 18), feu=1.06, balance=2),
     dict(S=(3, 77, -22), H=(-26, 54, -20), ar=(-54, 5, 56), ar2=(-40, 5, 50), av=(-24, 125, 138), av2=(-9, 130, 150), tete=(27, 82, -6), g=.9, oeil='rage', heriss=.4, vent=-14, oreilles=.9, queue=(40, -20), feu=1.05, barbe=.95, balance=20),
     dict(S=(5, 73, -4), H=(-28, 60, -4), ar=(-59, 32, 108), ar2=(-48, 25, 98), av=(34, 129, -140), av2=(46, 127, -134), tete=(31, 73, -2), g=1.1, oeil='rage', heriss=.1, vent=-34, oreilles=1, queue=(24, -8), feu=1, barbe=.9, balance=30),
     dict(S=(6, 65, 14), H=(-30, 63, 14), ar=(-60, 38, 104), ar2=(-46, 30, 92), av=(51, 21, -45), av2=(64, 20, -45), tete=(28, 66, 9), g=.6, oeil='rage', heriss=.2, vent=-26, oreilles=.8, queue=(26, -26), feu=1, barbe=.55, balance=30),
     dict(S=(8, 49, 12), H=(-34, 43, 10), ar=(-24, 0, 0), ar2=(-34, 0, 0), av=(33, 0, 0), av2=(48, 0, 0), tete=(28, 46, 10), g=0, oeil='rage', heriss=.3, vent=12, oreilles=.6, queue=(66, 10), feu=.95, barbe=.72, balance=14, impact=(35, 0))]
    p = P[i]; e = R(*p['S']); x, z, a = p['tete']; x -= e.x; z -= e.z      # tete donnee dans l'image, et non sur le dos qui bascule
    return dict(p, tete=(x * e.c - z * e.s, x * e.s + z * e.c, a), ph=i * .13)
debut_fenrir(160)
for nom, n, f, ms in (('attente', 6, attente, 220), ('marche', 8, marche, 110), ('course', 8, course, 60), ('attaque', 8, attaque, [140, 90, 100, 200, 100, 280, 190, 130])):
    anim(nom, n, lambda i, t, f=f: fenrir(f(i, t)), 100 if os.environ.get('SEUL') else ms)
fin('fenrir')
