# Chasseur de vampires : grand chapeau, foulard rouge, arbalete d'argent, pieu.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'commun_ennemis'))
from humain import *
debut(84)
anim('marche', 8, lambda i, t: personnage(marche(i, t))); anim('attente', 4, lambda i, t: personnage(attente(i, t)), 180); anim('attaque', 4, lambda i, t: personnage(attaque(i, t)), 90)
fin('chasseur')
