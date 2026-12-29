# Ombre longue, blanche, a teinter en sombre par le jeu. Origine du monde = pied de l'objet, a 32 px du bord droit et 32 px du haut.
# L'ombre part vers le bas a gauche (lune en haut a droite), s'elargit, s'adoucit et s'efface.
import os, sys; sys.path.insert(0, os.environ['SPRITEKIT'])
import spritekit as sk, decorkit as dk
sk.new(px=256, palette='decor')
# carte couchee le long de l'ombre : x = -1 un peu avant le pied, 1 au bout ; y en travers
L, l = 250, 110; t = '((x + 1) / 2)'; large = f'(.22 + .5 * {t})'; bord = f'max(0, 1 - pow(abs(y) / {large}, 2))'
alpha = f'pow({bord}, 1 + 1.2 * {t}) * step(0, .07, {t}) * pow(max(0, 1 - {t}), 1.1)'
import math; a = math.radians(225); avance = L / 2 - 14
dk.card('ombre', dk.soft_mat(alpha), (avance * math.cos(a), avance * math.sin(a), 0), (L, l), 225)
sk.render(views=('sol',), soft='white', target=(32 - 128, 32 - 128, 0)); sk.done('ombre_longue')
