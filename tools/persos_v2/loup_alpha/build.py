# loup_alpha : galop, attente, bond gueule ouverte.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'commun_ennemis'))
from loups import *
debut(112)
anim('marche', 8, lambda i, t: loup(course(i, t), True), 80); anim('attente', 4, lambda i, t: loup(attente(i, t), True), 180); anim('attaque', 4, lambda i, t: loup(bond(i, t), True), 90)
fin('loup_alpha')
