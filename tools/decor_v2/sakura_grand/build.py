# Grand sakura cramoisi : tronc tordu, racines, masses de fleurs bien separees.
import math, os, sys; sys.path.insert(0, os.environ['SPRITEKIT'])
import spritekit as sk, decorkit as dk
sk.new(px=256, palette='decor')
dk.limb('tronc', [(0, 0, -3), (-4, 0, 14), (6, 0, 38), (-7, 2, 64), (4, 4, 92), (8, 6, 120)], [16, 12.5, 10.5, 10, 9, 5], 'ecorce', 'tronc', seg=48, bumps=1.3, ridges=(4, 7), twist=.3)
for i, (x, y, r) in enumerate(((-28, -4, 5.5), (-16, -11, 5), (14, -11, 5), (29, -2, 5.5), (3, -13, 4))):
    dk.limb(f'racine{i}', [(x * .2, y * .2, 15), (x * .6, y * .6, 6), (x, y, 0)], [7, r, 1.5], 'ecorce', 'tronc', seg=14, bumps=.5)
dk.limb('branche_g', [(-6, 1, 60), (-22, -2, 76), (-42, -4, 88), (-60, -4, 110)], [7.5, 6.5, 5, 3], 'ecorce', 'tronc', seg=16, bumps=.6)
dk.limb('branche_d', [(1, 2, 76), (20, -2, 90), (42, -3, 98), (58, -2, 118)], [7, 6, 4.5, 3], 'ecorce', 'tronc', seg=16, bumps=.6)
masses = ((4, 18, 174, 56, 38, 38), (-40, 12, 162, 34, 28, 28), (-68, 0, 138, 38, 32, 29), (68, 2, 146, 40, 34, 32), (-32, -20, 130, 36, 25, 24), (34, -20, 124, 34, 24, 21), (-88, -8, 118, 18, 14, 13), (88, -8, 122, 17, 14, 14), (4, -27, 142, 22, 16, 13), (-14, 14, 196, 26, 22, 18), (40, 10, 180, 26, 20, 18))
for i, m in enumerate(masses): dk.foliage(f'masse{i}', [m], 'sakura', 'haut' if m[2] > 170 else None, leaf=9, cover=2.6, jitter=.17, shade=1, seed=i + 1)
sk.render(); sk.done('sakura_grand')
