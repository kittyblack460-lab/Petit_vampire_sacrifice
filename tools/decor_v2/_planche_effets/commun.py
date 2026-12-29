"""Petites aides communes aux assets de l'agent Effets (rien n'est dessine hors de Blender)."""
import os, sys, math
sys.path.insert(0, os.environ['SPRITEKIT'])
import spritekit as sk, decorkit as dk
import bpy
from mathutils import Vector
_z = [0.0]

def z():
    _z[0] += .02; return _z[0]

def nappe(formule, taille, pos=(0, 0), angle=0, couleur='FFFFFF', force=1, nom='nappe'):
    """Carte douce posee au-dessus des precedentes."""
    return dk.card(nom, dk.soft_mat(formule, couleur, force), (pos[0], pos[1], z()), taille, angle)

def lueur(x, y, rayon, force=1, couleur='FFFFFF', k=4.0):
    return nappe(f'{force} * exp(-r * r * {k}) * step(1, .6, r)', (2 * rayon, 2 * rayon), (x, y), 0, couleur)

def trait(x0, y0, x1, y1, l, couleur='FFFFFF', force=1, bout=1.0):
    """Trait plein aux bords a peine adoucis, bouts ronds ou amincis (bout < 1)."""
    L = math.hypot(x1 - x0, y1 - y0) + l; a = math.degrees(math.atan2(y1 - y0, x1 - x0)); k = l / L
    f = f'{force} * step(1, .62, abs(y) / max(.05, 1 - (1 - {bout}) * abs(x))) * step(1, {1 - k * .8:.4f}, abs(x))'
    return nappe(f, (L, l * 1.25), ((x0 + x1) / 2, (y0 + y1) / 2), a, couleur)

def poly(pts, mat, h=0, nom='poly', lisse=False):
    p = dk.Pile(mat); p.face([(x, y, h) for x, y in pts]); return p.build(nom)

def bande(images, nom, soft='white', ms=80, vue='sol', **k):
    """images : une liste d'objets par case."""
    if len(images) > 1: sk.variants(images)
    sk.render(views=(vue,), frames=range(1, len(images) + 1), soft=soft, ms=ms, **k); sk.done(nom)
