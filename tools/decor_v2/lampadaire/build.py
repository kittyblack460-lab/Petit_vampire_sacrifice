# Lampadaire gothique : socle a pans, fut bague d'or, volutes, lanterne a toit pointu. Le verre est la seule partie lumineuse.
import math, os, sys; sys.path.insert(0, os.environ['SPRITEKIT'])
import spritekit as sk, decorkit as dk
sk.new(px=144, palette='decor')
dk.facet(sk.lathe('socle', [(13, 0), (13, 4), (10, 6), (9, 12), (6, 15), (5.5, 18), (7, 19), (7, 22), (4, 24)], 'fer', 'socle', seg=8, rings=0))
sk.lathe('fut', [(3, 23), (2.8, 42), (5, 43), (5, 47), (2.8, 48), (2.5, 66), (4.5, 67), (6, 71), (4, 73)], 'fer', 'fut')
sk.lathe('bague', [(5.5, 43.6), (5.5, 46.2)], 'gold', 'bague'); sk.lathe('bague2', [(6.5, 69), (6.5, 71.4)], 'gold', 'bague2')
for s in (-1, 1):                                         # volutes de fer sous la lanterne
    dk.limb(f'volute{s}', [(s * 2, -1, 53), (s * 9, -1, 55), (s * 14, -1, 62), (s * 12, -1, 69), (s * 7.5, -1, 67), (s * 9, -1, 63)], [1.5, 1.6, 1.6, 1.5, 1.4, 1.3], 'fer', 'volutes', seg=8)
dk.facet(sk.lathe('plateau', [(5, 72), (11, 75), (11.5, 78), (9, 79)], 'fer', 'plateau', seg=6, rings=0))
sk.lathe('verre', [(8, 78), (12, 100)], [[(-1, 'verre0'), (.1, 'verre1'), (.7, 'verre2')]], 'verre', seg=48)
def goutte(k, z0): return [(k * x, z0 + k * z) for x, z in ((0, 0), (2.4, 1), (3.8, 3.6), (3.4, 7), (1.6, 10.5), (.3, 14.5), (-.6, 14), (-1.8, 10), (-3.5, 7), (-3.8, 3.6), (-2.4, 1))]
dk.plate('flamme', goutte(1.15, 80), 1, 'verre3', 'verre', loc=(0, -12, 0)); dk.plate('coeur', goutte(.66, 81.5), 1, 'verre4', 'verre', loc=(0, -13, 0))      # vraie flamme, dans le calque _lumiere
for k in range(6):                                        # montants de la lanterne
    a = math.radians(-60 + 60 * k); dk.limb(f'montant{k}', [(9 * math.cos(a), 9 * math.sin(a), 78), (13 * math.cos(a), 13 * math.sin(a), 101)], [1.2, 1.2], 'fer', 'montants', seg=6, sub=1)
dk.facet(sk.lathe('toit', [(15.5, 98), (16, 101), (12, 103), (8.5, 107), (6, 113), (4, 116), (4.4, 118), (2, 119.5)], 'fer', 'toit', seg=6, rings=0))
for k in range(6):                                        # petites pointes aux angles du toit
    a = math.radians(60 * k); sk.tube(f'pointe{k}', (15 * math.cos(a), 15 * math.sin(a), 103.5), 1.5, .4, 6, 'fer', 'toit')
sk.box('croix', (0, 0, 123), (2.2, 2, 9), 'fer', 'croix'); sk.box('croix2', (0, 0, 123.6), (6.5, 2, 2.2), 'fer', 'croix')
sk.render(); sk.done('lampadaire')
