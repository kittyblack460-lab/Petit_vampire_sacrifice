# Bougie rituelle : coupelle de fer, cire cramoisie, coulures ivoire, flamme en 4 images. Pied a 7 px du bas, coeur de flamme a 33 px au-dessus du pied (case de 60).
import math, os, random, sys; sys.path[:0] = [os.environ['SPRITEKIT'], os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '_planche_sols')]
import spritekit as sk, decorkit as dk, commun as cm, autel as au
PI = math.pi; sk.new(px=60, palette=au.PAL); fixes = []
fixes.append(sk.lathe('coupelle', [(0, 0), (7, 0), (8, 1.2), (5, 2.4), (5, 4), (10.5, 5), (11, 6.8), (9.4, 6.4), (0, 5.8)], 'fer', 'fer'))
fixes.append(sk.lathe('cire', [(6.8, 5.6), (6.4, 8), (6, 22), (5.7, 24.6), (4, 25.4), (0, 24.4)], [[(-1, 'sang0'), (-.3, 'sang1'), (.35, 'sang2'), (.9, 'sang3')]], 'cire'))
for a, h, r in ((-2.2, 9, 2.1), (-1.35, 13, 2.2), (-.55, 6, 1.9), (-2.9, 5, 1.8), (-.1, 10, 1.9)):
    x, y = 5 * math.cos(a), 5 * math.sin(a); fixes.append(dk.limb(f'coulure{a}', [(x * .8, y * .8, 25), (x * 1.1, y * 1.1, 23), (x * 1.16, y * 1.16, 24.5 - h)], [r, r, r * .95], [[(-1, 'shade2'), (-.2, 'skin_m'), (.35, 'skin')]], 'cire'))
fixes.append(sk.tube('dessus', (0, 0, 24.9), 5.6, 5, 1.6, [[(-1, 'skin_m'), (.3, 'skin')]], 'cire')); fixes.append(sk.tube('meche', (0, 0, 27), .8, .7, 3.4, 'ink', 'cire'))
F = [(0, 1, 0), (1.6, .9, .35), (-.4, 1.12, -.1), (-1.7, .92, -.35)]
for k, (dx, h, b) in enumerate(F):
    for nom, l, H, z, m, y in (('dehors', 9.4, 17, 26.6, 'flamme1', -7.4), ('milieu', 6.4, 11.5, 27.2, 'flamme3', -8), ('coeur', 3.4, 6.4, 27.8, 'flamme4', -8.6)):
        H *= h; o = []
        for i in range(24):
            t = 2 * PI * i / 24; u = (1 - math.cos(t)) / 2; w = l / 2 * math.sin(t) * (1.25 - .85 * u) * (1 if u < .55 else (1 - u) / .45 * .55 + .45); o.append((w + dx * u * u * 1.5 + b * math.sin(u * 5), z + H * u))
        f = dk.plate(f'{nom}{k}', o[::-1], 1, m, 'flamme', loc=(0, y, -y * -math.tan(math.radians(20)) * 0))
        for g in range(1, 5): f.hide_render = g != k + 1; f.keyframe_insert('hide_render', frame=g)
sk.render(frames=range(1, 5), ms=130); sk.done('autel_bougie')
