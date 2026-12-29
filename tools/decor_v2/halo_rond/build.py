# Halo rond, blanc, a teinter et a ajouter (additif) par le jeu : coeur clair serre, puis long voile tres doux, nul au bord.
import os, sys; sys.path.insert(0, os.environ['SPRITEKIT'])
import spritekit as sk, decorkit as dk
sk.new(px=256, palette='decor')
dk.card('halo', dk.soft_mat('.46 * exp(-r * r * 90) + .30 * pow(max(0, 1 - r * r), 14) + .24 * pow(max(0, 1 - r), 1.6) * step(1, .55, r)'), size=(250, 250))
sk.render(views=('sol',), soft='white'); sk.done('halo_rond')
