"""Flamme seule du carreau. Le projectile et le halo sont dessines en jeu."""
import os, sys
sys.path.insert(0, os.environ['SPRITEKIT'])
from math import sin, tau
import spritekit as sk
import decorkit as dk

sk.new(px=(64, 40), palette='enhanced')
poses = []

# Abscisse en retrait de la pointe (43, 20), hauteur et rayon de chaque section.
# Les langues de feu partagent un groupe pour garder un contour unique.
def tongue(name, sections, y, color):
    path = [(43 - 32 - d, y, 20 + z) for d, z, r in sections]
    radii = [r for d, z, r in sections]
    return dk.limb(name, path, radii, color, 'feu', seg=12, sub=3)


for f in range(4):
    t = f / 4
    pose = []
    # La crete de l'onde se deplace de six pixels vers la gauche par pose.
    def wave(d):
        return sin(tau * (t - d / 24))

    a, b, c = wave(12), wave(18), wave(24)
    tail = 35 + 2 * a
    pose.append(tongue('Panache', [
        (0, 0, .35), (4, 0, 4), (9, .3, 6), (14, a, 5.2),
        (20, 1.7*b, 3.6), (26, 2*c, 2.7), (tail, 2.6*a, .15)
    ], 0, [[(-1, 'red_m'), (.10, 'red')]]))

    # Deux langues de longueurs opposees se detachent de la trainee centrale.
    for sign in (-1, 1):
        reach = 25 + sign*4*b
        arch = 6 + sign*a
        pose.append(tongue('Flamme laterale', [
            (5, sign*1.6, 1), (12, sign*4, 3.1),
            (17, sign*arch, 2.8), (reach, sign*(8.5 + sign*c), .15)
        ], -.7, 'red'))
        pose.append(tongue('Filet ambre', [
            (8, sign*1.5, 1.4), (13, sign*3.5, 2),
            (18, sign*(arch-.6), 1.2), (reach-2, sign*7.7, .12)
        ], -5, 'gold_flat'))

    pose.append(tongue('Or fondu', [
        (.3, 0, .2), (5, 0, 3.6), (10, .25, 4.7), (14, .8*a, 3.5),
        (20, 1.6*b, 2.35), (25, 1.8*c, 1.6), (tail-3, 1.9*a, .1)
    ], -6, 'gold_flat'))
    pose.append(tongue('Coeur jaune', [
        (.4, 0, .3), (6, 0, 3.1), (11, .35, 3.2), (15, a, 2.3),
        (20, 1.5*b, 1.3), (24+2*b, 1.7*c, .15)
    ], -11, 'gold_l'))
    pose.append(tongue('Pointe blanche', [
        (.5, 0, .25), (5, 0, 2.1), (9, .2, 2.25), (16+2*c, a, .15)
    ], -14, 'white'))

    # Deux braises montent ou plongent en s'eloignant du carreau.
    for sign in (-1, 1):
        age = (t + (.5 if sign < 0 else 0)) % 1
        d = 13 + 28 * age
        z = sign * (10.4 + age*4)
        color = 'gold_l' if age < .5 else 'gold_flat'
        pose.append(tongue('Braise', [
            (d-1, z, .45), (d, z, 1.55-.55*age), (d+4, z+sign, .12)
        ], 0, color))
    poses.append(pose)

sk.variants(poses)
sk.render('idle', frames=range(1, 5), views=('side',), target=(0, 0, 20), min_island=2)
sk.done('arrow')
