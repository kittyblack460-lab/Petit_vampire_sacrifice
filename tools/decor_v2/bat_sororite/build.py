# Sororite : manoir de brique, portique a colonnes roses, balcons de fer, pavillons a toits pointus, rosiers grimpants.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), '_planche_batiments'))
from commun import *
sk.new(px=(788, 470), palette='decor')
BA = 'brique'; BB = rampe('brique0', 'brique2', 'brique3', 'brique4', 'rosepale2'); MUR = (BB, BB, BA, BB); F = 'brique1'
TA = 'ardoise'; TB = rampe('ardoise0', 'hair', 'hair_m', 'hair_l', 'moon'); TC = rampe('tuile0', 'cape_d', 'coat', 'rosepale0', 'rosepale1'); TOIT = (TA, TB, TA)
TR = 'rosepale'; Y = 40; YC = 28; YP = 28; C = 96; H1, H2 = 108, 212      # nus : ailes, centre, pavillons
OC = rampe('cape_d', 'wine', 'red_d', 'red_m', 'red')
for s in (-1, 1):
    n = 'g' if s < 0 else 'd'; a, b = sorted((s * (C - 6), s * 286)); xs = [s * (C + 48), s * (C + 134)]
    mur('aile' + n, a, b, 0, H2, Y, MUR, bw=20, bh=9, fond=F, droite=.12, bosse=1, trous=[(x - 17, 30, x + 17, 84) for x in xs] + [(x - 17, 126, x + 17, 180) for x in xs])
    corniche('plin' + n, a, b, Y, 12, 7, 8, 'pierre', dents=False); corniche('band' + n, a, b, Y, H1 - 2, 9, 9, TR, dents=False); corniche('corn' + n, a, b, Y, H2 - 6, 11, 13, TR, pas=14)
    bas = {-1: [('lampe', ('tasse', -2, 2, 1.1, 1), 'red'), ('eteinte', None, None)], 1: [('faible', None, 'red'), ('lampe', ('plante', 0, 2, 1.1, 1), None)]}[s]; haut = {-1: [('faible', None, 'red'), ('lampe', ('debout', -2, 1, 1.15, 1), 'rosepale')], 1: [('eteinte', None, None), ('lampe', ('chat', 1, 1, 1.2, -1), 'red')]}[s]
    for i, x in enumerate(xs):
        g, si, ri = bas[i]; fenetre(f'b{n}{i}', x, Y, 34, 34, 58, g, 'cintre', TR, 5, 7, meneaux=0 if si else 1, traverses=(.64,), rideau=ri, sil=si)
        g, si, ri = haut[i]; fenetre(f'h{n}{i}', x, Y, 126, 34, 62, g, 'ogive', TR, 5, 7, meneaux=0 if si else 1, traverses=(.6,), rideau=ri, sil=si, larmier=False, appui=False)
        balcon(f'bal{n}{i}', x, Y, 124, 58, 16, 17, TR, fleurs='red' if (i + s) % 2 else 'rosepale', seed=5 + i)
        buisson(f'bu{n}{i}', x, Y - 16, 0, 54, 20, seed=6 + i + s, fleurs='rosepale' if i else 'red', part=.14)
    x = s * (C + 91)                                      # colonne engagee entre les travees
    sk.tube(f'col{n}', (x, Y - 5, 112), 6, 5.4, 184, TR, f'col{n}'); [anneau(f'cola{n}{z}', x, Y - 5, z, 6, 6, TR, 3) for z in (18, 104, 198)]; sk.box(f'colb{n}', (x, Y - 7, 10), (18, 16, 20), TR, f'colb{n}')
    # comble brise et lucarnes
    toit('toit' + n, a, b, Y - 12, H2 + 6, 44, 74, TOIT, tw=14, th=10, droite=.12, clair=.1, sombre=.1); sk.box('chen' + n, ((a + b) / 2, Y - 13, H2 + 7), (b - a, 5, 4), TR, 'chen' + n); corniche('fait' + n, a, b, Y + 32, H2 + 78, 5, 5, TR, dents=False); crete('cr' + n, a, b, Y + 32, H2 + 85, 14, 16, 'fer')
    x = s * (C + 91); y = Y - 4; mur(f'lu{n}', x - 21, x + 21, H2 + 14, H2 + 58, y, MUR, bw=14, bh=8, fond=F, epais=50, bosse=.8); fenetre(f'luf{n}', x, y, H2 + 20, 22, 36, 'lampe' if s > 0 else 'veille', 'ogive', TR, 4, 6, traverses=(.45,), larmier=False, rideau='red' if s > 0 else None)
    dk.plate(f'lup{n}', [(x - 25, H2 + 52), (x + 25, H2 + 52), (x, H2 + 84)], 6, 'brique', f'lup{n}', loc=(0, y - 1, 0))
    for k in (-1, 1): dk.plate(f'lur{n}{k}', [(x + k * 30, H2 + 47), (x, H2 + 89), (x, H2 + 80), (x + k * 23, H2 + 47)][::-k], 12, TR, f'lur{n}', loc=(0, y - 4, 0), bevel=1.5)
    fleuron(f'lux{n}', x, y - 4, H2 + 86, .7, TR)
    # pavillon d'angle a oriel
    x = s * 331; W = 50; mur('pav' + n, x - W, x + W, 0, H2 + 8, YP, MUR, bw=20, bh=9, fond=F, epais=60, droite=.15, bosse=1, trous=[(x - 18, 30, x + 18, 84), (x - 18, 126, x + 18, 184)])
    corniche('pavp' + n, x - W - 2, x + W + 2, YP, 12, 7, 8, 'pierre', dents=False); corniche('pavb' + n, x - W - 2, x + W + 2, YP, H1 - 2, 9, 9, TR, dents=False); corniche('pavc' + n, x - W - 3, x + W + 3, YP, H2 + 2, 11, 12, TR, pas=13)
    for k in (-1, 1):                                     # chaines d'angle
        for i in range(12): sk.box(f'ch{n}{k}{i}', (x + k * (W - 5 - i % 2 * 2), YP - 1, 26 + i * 16.2), (10 + i % 2 * 4, 5, 13), TR, f'ch{n}')
    g1, g2 = (('faible', 'red', None), ('lampe', 'rosepale', None)) if s > 0 else (('lampe', None, ('lecteur', 2, 1, 1.0, 1)), ('eteinte', None, None))
    fenetre('pb' + n, x, YP, 34, 38, 60, g1[0], 'cintre', TR, 5, 8, meneaux=0 if g1[2] else 1, traverses=(.64,), rideau=g1[1], sil=g1[2]); fenetre('ph' + n, x, YP, 126, 38, 68, g2[0], 'ogive', TR, 5, 8, traverses=(.55,), rideau=g2[1], larmier=True, appui=False); balcon('bp' + n, x, YP, 124, 64, 15, 17, TR, fleurs='red', seed=9 + s)
    y0, z0, z1 = YP - 14, H2 + 13, H2 + 128; w = W + 10; S0 = (x, YP + 38, z1)      # toit pointu a quatre pans, vu de face
    q = [(x - w, y0 + 30, z0), (x - w * .5, y0, z0), (x + w * .5, y0, z0), (x + w, y0 + 30, z0)]
    for i, (bb, dd) in enumerate(((-.34, 0), (0, .08), (.16, .25))): facette(f'pt{n}{i}', q[i], q[i + 1], S0, TOIT, base=bb, tw=13, th=10, clair=.08 + dd, sombre=.1, grp='pt' + n)
    for i, k in enumerate(q): dk.limb(f'pa{n}{i}', [k, S0], [2.2, 1.6], TR if i in (0, 3) else 'ardoise', 'pa' + n, seg=8, sub=1)
    sk.box(f'pch{n}', (x, y0 + 2, z0), (w * 1.02, 5, 4), TR, 'pch' + n); fleuron('pf' + n, x, YP + 38, z1 - 2, 1.25, 'gold')
for s, y in ((-1, 0), (1, 0)): cheminee(f'chem{s}', s * 116, Y + 58, H2 + 54, 28, 62, (BB, BA), TR, 2)
# ---- corps central ----
mur('centre', -C, C, 0, 226, YC + 14, MUR, bw=20, bh=9, fond=F, epais=60, bosse=1, trous=[(-32, 0, 32, 96), (-24, 126, 24, 190)])
for s in (-1, 1): fenetre(f'cb{s}', s * 57, YC + 14, 36, 22, 56, 'lampe' if s < 0 else 'faible', 'ogive', TR, 4, 6, meneaux=1, traverses=(.5,), larmier=False); fenetre(f'ch{s}', s * 57, YC + 14, 130, 22, 58, 'faible' if s < 0 else 'lampe', 'ogive', TR, 4, 6, meneaux=1, traverses=(.5,), larmier=False, appui=False)
fenetre('rose_haut', 0, YC + 14, 124, 46, 74, 'lampe', 'ogive', TR, 6, 9, gamme=ROSE, meneaux=0, traverses=(.62,), rideau='red', sil=('debout', -4, 1, 1.35, 1))
marches('perron', 0, 0, YC - 14, 214, 3, 5, TR, 14); sk.box('parvis', (0, YC, 7), (186, 30, 14), TR, 'perron2')
for i, (w, h, d) in enumerate(((84, 112, 14), (74, 104, 9))): dk.plate(f'port{i}', cintre(w, h, 0, 13), d, TR if i == 0 else 'rosepale', f'port{i}', loc=(0, YC + 15 - d / 2, 0), bevel=2, holes=[cintre(w - 11, h - 8, 0, 12)])
porte('porte', 0, YC + 14, 15, 62, 92, forme='cintre', imposte=.25)
balcon('grand', 0, YC + 14, 124, 178, 22, 18, TR, fleurs=None)
for x in (-88, -46, 46, 88):                              # quatre colonnes de deux etages
    y = YC - 4; sk.box(f'cbz{x}', (x, y, 19), (17, 15, 12), TR, f'cbz{x}'); sk.tube(f'cf{x}', (x, y, 120), 6.6, 5.6, 194, TR, f'cf{x}'); anneau(f'c1{x}', x, y, 25, 6.4, 6, TR, 3); anneau(f'c2{x}', x, y, 116, 6, 7, TR, 3); anneau(f'c3{x}', x, y, 206, 5.6, 5, TR, 2); sk.lathe(f'c4{x}', [(5.8, 0), (7, 5), (10, 10), (10, 13)], TR, f'c4{x}', loc=(x, y, 211), rings=0, seg=24)
corniche('arch', -C - 8, C + 8, YC - 6, 224, 13, 12, TR, pas=13)
PG = lambda x, z: z < 238 + (C - abs(x)) * .92 - 4
dk.plate('fr_f', [(-C, 236), (C, 236), (0, 236 + C * .92)], 8, F, 'fronton', loc=(0, YC + 2, 0)); mur('fr', -C, C, 238, 326, YC - 3, MUR, bw=20, bh=9, fond=F, dans=PG, grp='fronton', bosse=1)
for s in (-1, 1): q = [(s * (C + 14), 234), (0, 236 + (C + 13) * .94), (0, 224 + (C + 13) * .94), (s * (C - 1), 234)]; dk.plate(f'fram{s}', q if s > 0 else q[::-1], 18, TR, 'fram', loc=(0, YC - 10, 0), bevel=2)
dk.plate('med', cercle(0, 272, 27, 28), 5, TR, 'med', loc=(0, YC - 6, 0), bevel=2, holes=[cercle(0, 272, 21, 28)]); dk.plate('med2', cercle(0, 272, 22, 28), 2, 'cape', 'med2', loc=(0, YC - 5, 0))
for i, (r, m, n) in enumerate(((16, 'red', 5), (11, OC, 5), (6.5, 'red', 5))):                       # rose de la maison
    for k in range(n): a = 2 * math.pi * (k + .5 * i) / n + .3; sk.ball(f'rose{i}{k}', (r * .55 * math.cos(a), YC - 9 - i * 2.4, 273 + r * .55 * math.sin(a)), (r * .56, 3, r * .52), m, f'rose{i}{k % 2}', seg=16)
for s in (-1, 1): dk.plate(f'feui{s}', [(s * 9, 262), (s * 18, 258), (s * 20, 266), (s * 13, 269)][::s], 2, 'feuille', 'feui', loc=(0, YC - 9, 0))
toit('toitc', -C - 2, C + 2, YC + 30, 262, 40, 92, TOIT, tw=14, th=10, clair=.1, sombre=.1, coupe=(44, 44)); corniche('faitc', -56, 56, YC + 68, 351, 5, 5, TR, dents=False); crete('crc', -54, 54, YC + 68, 358, 16, 15, 'fer'); fleuron('fxc', 0, YC - 12, 334, 1.4, 'gold')
for s in (-1, 1): lanterne(f'lan{s}', s * 67, YC - 4, 72, 1.1, 16); sk.lathe(f'urne{s}', [(5, 0), (4, 5), (9, 13), (9.5, 17), (7, 17)], TR, f'urne{s}', loc=(s * 104, 14, 0), rings=0, seg=20); buisson(f'urb{s}', s * 104, 14, 15, 24, 20, fleurs='red', part=.3, seed=20 + s, leaf=5)
sk.box('comble', (0, YC + 50, 246), (2 * C + 10, 24, 60), 'ardoise1', 'comble')
# ---- rosiers grimpants ----
lierre('r1', [[(-376, 2), (-372, 80), (-378, 150), (-370, 214)], [(-372, 80), (-356, 106)]], YP - 3, seed=2, ampleur=7, fleurs='red', part=.2); lierre('r2', [[(376, 2), (370, 60), (377, 130), (372, 190)]], YP - 3, seed=3, ampleur=7, fleurs='red', part=.2)
for x, sd in ((-88, 4), (88, 5)): lierre(f'r{x}', [[(x - 4, 22), (x + 5, 70), (x - 4, 120), (x + 4, 176), (x - 2, 214)]], YC - 11, seed=sd, ampleur=5, taille=4.8, fleurs='rosepale' if x < 0 else 'red', part=.26, densite=.75)
lierre('r5', [[(-278, 2), (-276, 90), (-282, 170), (-274, 204)]], Y - 3, seed=7, ampleur=6, fleurs='rosepale', part=.2); lierre('r6', [[(188, 20), (182, 60), (192, 100), (186, 150)]], Y - 12, seed=8, ampleur=5, taille=4.8, fleurs='red', part=.24)
finir('bat_sororite')
