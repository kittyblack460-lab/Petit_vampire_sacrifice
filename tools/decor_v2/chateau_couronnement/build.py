# Chateau du couronnement (fin du jeu) : enceinte crenelee, chatelet a porte ouverte et tapis rouge, donjon a rosace, fleches cramoisies.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), '_planche_batiments'))
from commun import *
sk.new(px=(660, 400), palette='decor')
PA = rampe('pierre0', 'pierre2', 'pierre3', 'pierre3', 'pierre4'); PB = rampe('pierre1', 'hair_m', 'hair_l', 'moon', 'statue4'); MUR = (PA, PA, PB); F = 'pierre1'
FA = rampe('hair_d', 'pierre1', 'hair_m', 'pierre2', 'hair_l'); FOND = (FA, FA, PA)                      # murs du fond, plus sombres
TA = rampe('cape_d', 'cape_l', 'wine', 'red_d', 'red_m'); TB = rampe('cape_d', 'cape', 'cape_e', 'wine', 'red_d'); TOIT = (TA, TB, TA)
TR = 'statue_ombre'
def creneaux(nom, x0, x1, y, z, pas=17, w=10, h=12):
    n = round((x1 - x0) / pas)
    for i in range(n): X = x0 + (x1 - x0) * (i + .5) / n; sk.box(f'{nom}_{i}', (X, y, z + h / 2), (w, 9, h), 'pierre', nom); sk.box(f'{nom}_c{i}', (X, y - .5, z + h + 1), (w + 2.5, 11, 3), TR, nom + '_c')
def couronne(nom, x, y, z, r, n=14, w=9, h=11):
    anneau(nom + '_a', x, y, z - 9, r, 9, TR, 6); sk.tube(nom + '_p', (x, y, z + 1.5), r + 5, r + 5, 3, 'pierre', nom + '_a')
    for k in range(n):
        t = 2 * math.pi * (k + .5) / n - math.pi / 2; X, Y = x + (r + 3) * math.cos(t), y + (r + 3) * math.sin(t)
        if math.sin(t) > .75: continue
        sk.box(f'{nom}_{k}', (X, Y, z + 3 + h / 2), (6, w, h), 'pierre', f'{nom}_m{k % 2}{int(math.sin(t) > 0)}', rot=(0, 0, t)); sk.box(f'{nom}_c{k}', (X, Y, z + 4 + h), (8, w + 2, 3), TR, f'{nom}_n{int(math.sin(t) > 0)}', rot=(0, 0, t))
def fleche(nom, x, y, z, r, h, s=.9): anneau(nom + '_a', x, y, z - 8, r, 9, TR, 5); cone(nom, x, y, z + 1, r + 6, h, TOIT, fond='cape_d', tw=9, th=8, evase=.3); fleuron(nom + '_x', x, y, z + h - 5, s)
CS = [(0, -7), (1.8, -3), (4, -5), (5.6, -1.6), (8.6, -4), (9, 3), (6.4, 6.5), (4.4, 2.4), (2.6, 2.4), (2.4, 6.5), (0, 4)]; CS += [(-a, b) for a, b in CS[1:-1][::-1]]
def baniere(nom, x, y, z, w=20, h=54):
    sk.tube(nom + '_b', (x, y - 5, z), 1.6, 1.6, w + 9, 'gold', nom + '_b', rot=(0, math.pi / 2, 0)); a = w / 2
    dk.plate(nom, [(x - a, z - h), (x, z - h + 9), (x + a, z - h), (x + a, z), (x - a, z)], 2, 'red', nom, loc=(0, y - 4, 0)); dk.plate(nom + '_l', [(x - a, z - h), (x - a + 2.6, z - h + 2.2), (x - a + 2.6, z), (x - a, z)], 1, 'wine', nom, loc=(0, y - 5.5, 0))
    q = z - h * .42; dk.plate(nom + '_s', [(x + i, q + j) for i, j in CS], 1, 'gold', nom + '_s', loc=(0, y - 6, 0))      # chauve-souris d'or
# ---- donjon ----
YD = 96; W = 82
sk.tube('flc', (0, YD + 46, 122), 29, 29, 244, F, 'gt'); tour('gt', 0, YD + 46, 170, 250, 29, FOND, fond=F); fleche('gtt', 0, YD + 46, 250, 29, 92, 1.1)
for s in (-1, 1): fenetre(f'gtf{s}', s * 13, YD + 16, 208, 12, 32, 'faible' if s < 0 else 'lampe', trim=TR, bord=3, saillie=5, meneaux=0, traverses=(.5,), larmier=False, appui=False)
mur('donjon', -W, W, 0, 200, YD, MUR, bw=28, bh=13, fond=F, epais=40, droite=.12, trous=[(-24, 120, 24, 196)])
PG = lambda x, z: z < 196 + (W - abs(x)) * .92 - 4
dk.plate('pig_f', [(-W, 196), (W, 196), (0, 196 + W * .92)], 6, F, 'pignon', loc=(0, YD + 2, 0)); mur('pignon', -W, W, 198, 270, YD - 2, MUR, bw=24, bh=12, fond=F, dans=PG, droite=.12)
for s in (-1, 1):
    for d, e, g, m in ((11, 0, 14, TR), (5, 6, 6, 'gold')):
        q = [(s * (W + 9), 190 + e * 0), (0, 190 + (W + 9) * .94), (0, 190 + (W + 9) * .94 - d), (s * (W + 9 - d * 1.05), 190)]; dk.plate(f'ramp{s}{m}', q if s > 0 else q[::-1], g, m, 'rampant' + m, loc=(0, YD - (5 if m == TR else 16), 0), bevel=0)
    contrefort(f'dc{s}', s * (W - 4), YD, 90, 17, 108, (PB, PA), (15, 11, 8), TR, 36, fond=F)
fleuron('dx', 0, YD - 6, 270, 1.3)
fenetre('verriere', 0, YD, 128, 50, 84, 'lampe', trim=TR, bord=6, saillie=9, gamme=ROSE, meneaux=2, traverses=(.42,), appui=False, remplage=False)
rosace('rosace', 0, YD - 6, 186, 17, TR)
for s in (-1, 1): fenetre(f'df{s}', s * 51, YD, 142, 16, 44, 'lampe' if s > 0 else 'faible', trim=TR, bord=4, saillie=5, meneaux=0, traverses=(.45,), larmier=False)
# ---- ailes et tours du fond ----
for s in (-1, 1):
    n = 'g' if s < 0 else 'd'; a, b = sorted((s * (W + 8), s * 246)); Y = 84
    mur('aile' + n, a, b, 0, 150, Y, FOND, bw=26, bh=12, fond=F, droite=.1); corniche('acor' + n, a, b, Y, 146, 8, 8, TR, pas=11)
    toit('atoit' + n, a - 2, b + 2, Y - 9, 154, 36, 46, TOIT, fond='cape_d', tw=13, th=9, droite=.12); crete('acr' + n, a, b, Y + 27, 201, 13, 15)
    for i, x in enumerate((s * 176, s * 224)): fenetre(f'af{n}{i}', x, Y, 112, 16, 32, ('lampe', 'faible')[(i + (s > 0)) % 2], trim=TR, bord=4, saillie=5, meneaux=0, traverses=(.5,), larmier=False, appui=False)
    x, y, r = s * 134, 78, 25                              # haute tour a fleche
    tour('ht' + n, x, y, 60, 218, r, MUR, fond=F); sk.tube('htf' + n, (x, y, 40), r, r, 80, F, 'ht' + n); anneau('hta' + n, x, y, 158, r, 7, TR, 3); fleche('htt' + n, x, y, 218, r, 84)
    fenetre('htw' + n, x, y - r - 1, 174, 14, 34, 'lampe', trim=TR, bord=3.5, saillie=5, meneaux=0, traverses=(.45,), larmier=False); fenetre('htv' + n, x, y - r - 1, 118, 12, 30, 'faible', trim=TR, bord=3.5, saillie=5, meneaux=0, traverses=(.45,), larmier=False, appui=False)
    x, y, r = s * 254, 74, 19                              # tourelle
    tour('pt' + n, x, y, 0, 172, r, MUR, fond=F); fleche('ptt' + n, x, y, 172, r, 68, .8); fenetre('ptw' + n, x, y - r - 1, 134, 11, 28, 'lampe' if s < 0 else 'faible', trim=TR, bord=3, saillie=5, meneaux=0, traverses=(.45,), larmier=False, appui=False)
# ---- enceinte ----
YE = 38
for s in (-1, 1):
    n = 'g' if s < 0 else 'd'; a, b = sorted((s * 70, s * 262))
    mur('enc' + n, a, b, 0, 92, YE, MUR, bw=30, bh=13, fond=F, droite=.1); corniche('encp' + n, a, b, YE, 10, 7, 8, TR, dents=False); corniche('encc' + n, a, b, YE, 86, 8, 9, TR, pas=11); creneaux('encm' + n, a, b, YE - 1, 94)
    contrefort('encb' + n, s * 174, YE, 0, 16, 78, (PB, PA), (17, 13, 9), TR, 0, fond=F)
    for i, x in enumerate((s * 134, s * 214)): baniere(f'ban{n}{i}', x, YE, 80, 22, 58)
    x, y, r = s * 282, 40, 33                              # tour d'angle
    tour('ta' + n, x, y, 0, 122, r, MUR, fond=F); anneau('tab' + n, x, y, 0, r + 1, 14, TR, 5); anneau('tac' + n, x, y, 62, r, 6, TR, 3); couronne('tam' + n, x, y, 124, r); cone('tah' + n, x, y, 126, r - 5, 62, TOIT, fond='cape_d', tw=9, th=8, evase=.3); fleuron('tax' + n, x, y, 183, .85)
    fenetre('taw' + n, x - s * 4, y - r - 1, 76, 12, 32, 'lampe', trim=TR, bord=3.5, saillie=5, meneaux=0, traverses=(.45,), larmier=False); fenetre('tav' + n, x - s * 4, y - r - 1, 22, 9, 28, 'faible', trim=TR, bord=3, saillie=5, meneaux=0, traverses=(.5,), larmier=False, appui=False)
# ---- chatelet ----
YC = 26
mur('chat', -46, 46, 0, 128, YC, MUR, bw=24, bh=12, fond=F, epais=36, trous=[(-34, 0, 34, 98)]); corniche('chatc', -44, 44, YC, 116, 8, 10, TR, pas=11); creneaux('chatm', -40, 40, YC - 1, 125, 16)
for i, (w, h, d, m) in enumerate(((88, 106, 16, TR), (76, 97, 11, 'pierre'))): dk.plate(f'port{i}', dk.arch(w, h, z=6), d, m, f'port{i}', loc=(0, YC - d / 2 + 1, 0), bevel=2, holes=[dk.arch(w - 11, h - 8, z=5)])
for i, (w, h, m) in enumerate(((70, 94, 'flamme0'), (62, 86, 'verre1'), (52, 76, 'verre2'), (40, 63, 'verre3'), (26, 47, 'verre4'))): dk.plate(f'feu{i}', dk.arch(w, h, z=5), 1, m, 'feu', loc=(0, YC - .5 - i * .6, 0))
for i in range(-2, 3): z = 101 - abs(i) * 7 - abs(i) ** 2; sk.box(f'herse{i}', (i * 12, YC - 5, (z + 70) / 2), (3, 3, z - 70), 'fer', 'herse'); dk.plate(f'hersp{i}', [(i * 12 - 2.6, 70), (i * 12, 63), (i * 12 + 2.6, 70)], 3, 'fer', 'herse', loc=(0, YC - 5, 0))
sk.box('hersb', (0, YC - 6, 75), (60, 2, 3), 'fer', 'herse')
for s in (-1, 1):                                          # battants ouverts
    q = [(s * 33, 6), (s * 23, 2), (s * 23, 68), (s * 33, 78)]; dk.plate(f'bat{s}', q if s < 0 else q[::-1], 3, 'bois', f'bat{s}', loc=(0, YC - 6, 0), bevel=.8); [sk.box(f'batp{s}{z}', (s * 28, YC - 8, z), (10, 2, 3), 'gold', f'batp{s}') for z in (20, 58)]
    x, y, r = s * 64, 24, 24
    tour(f'ct{s}', x, y, 0, 146, r, MUR, fond=F); anneau(f'cta{s}', x, y, 0, r + 1, 13, TR, 4); anneau(f'ctb{s}', x, y, 104, r, 6, TR, 3); couronne(f'ctm{s}', x, y, 148, r, 12, 8, 10); cone(f'cth{s}', x, y, 150, r - 3, 52, TOIT, fond='cape_d', tw=8, th=7, evase=.3); fleuron(f'ctx{s}', x, y, 197, .8); fenetre(f'ctw{s}', x, y - r - 1, 112, 12, 28, 'lampe', trim=TR, bord=3, saillie=5, meneaux=0, traverses=(.45,), larmier=False, appui=False)
    baniere(f'ctn{s}', x, y - r, 98, 19, 52); gargouille(f'garg{s}', s * 88, y - 8, 128, .8, s)
dk.plate('embl', [(a * 1.6, 108 + b * 1.45) for a, b in CS], 4, 'gold', 'embl', loc=(0, YC - 14, 0), bevel=.8)
marches('perron', 0, 0, YC - 8, 104, 2, 3, TR, 14)
p = dk.Pile(['red', 'gold']); [p.face([(-u, a, z), (u, a, z), (u, b, z2), (-u, b, z2)], m) for u, d, m in ((19, 0, 1), (16.5, .4, 0)) for a, b, z, z2 in ((-.5 - d, -.5 - d, d, 3.4 + d), (-.5 - d, 9 - d, 3.4 + d, 3.4 + d), (8.6 - d, 8.6 - d, 3.4 + d, 6.4 + d), (8.6 - d, YC - 2, 6.4 + d, 6.4 + d))]; p.build('tapis', 'tapis')
lierre('l1', [[(-304, 2), (-298, 50), (-306, 100)], [(-240, 4), (-248, 60), (-240, 88)]], lambda a, b: 40 - math.sqrt(max(1, 36 ** 2 - (a + 282) ** 2)) if a < -247 else YE - 2, seed=2, ampleur=7)
lierre('l2', [[(238, 4), (246, 50), (238, 84)], [(98, 2), (104, 46)]], YE - 2, seed=5, ampleur=6)
finir('chateau_couronnement')
