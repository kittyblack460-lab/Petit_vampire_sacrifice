# Bibliotheque gothique : tour-horloge a pignon dore, rosace, portail a ogives, ailes a contreforts, tourelles, lucarnes, lierre.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), '_planche_batiments'))
from commun import *
sk.new(px=(750, 612), palette='decor')
PA = rampe('ardoise1', 'hair_m', 'hair_l', 'moon', 'statue4'); PB = rampe('pierre1', 'pierre2', 'pierre3', 'pierre4', 'statue4'); MUR = (PA, PA, PB); F = 'ardoise1'
TA = 'ardoise'; TB = rampe('ardoise0', 'ardoise1', 'hair_m', 'hair_l', 'moon'); TOIT = (TA, TA, TB)
TR = 'statue'; W0 = 100                                   # demi-largeur de la tour centrale
YT, YA = 26, 46                                           # nu de la tour, nu des ailes
# ---- ailes ----
for s in (-1, 1):
    a, b = sorted((s * (W0 - 4), s * 330)); n = 'g' if s < 0 else 'd'
    xs = [s * (W0 + 38 + 66 * i) for i in range(3)]
    mur('aile' + n, a, b, 0, 198, YA, MUR, fond=F, trous=[(x - 17, 53, x + 17, 142) for x in xs], droite=.12)
    corniche('plinthe' + n, a, b, YA, 14, 7, 9, 'statue_ombre', dents=False); corniche('bandeau' + n, a, b, YA, 186, 10, 12, TR)
    vues = {-1: [('livres', None, None), ('lampe', ('lecteur', 3, 2, 1.1, -1), None), ('eteinte', None, None)], 1: [('livres', None, None), ('eteinte', None, None), ('faible', ('chat', 0, 1, 1.15, 1), 'red')]}[s]
    for i, x in enumerate(xs): fenetre(f'f{n}{i}', x, YA, 56, 32, 100, vues[i][0], trim=TR, sil=vues[i][1], rideau=vues[i][2], **(dict(meneaux=0, traverses=(.58,)) if vues[i][1] else {}))
    for i in range(3):
        x = s * (W0 + 5 + 66 * i) if i else None
        if x: contrefort(f'c{n}{i}', x, YA, 0, 15, 186, (PB, PA), trim=TR, haut=32, fond=F)
    for i, x in enumerate(xs): sk.box(f'soup{n}{i}', (x, YA - 1, 27), (20, 4, 9), 'saule1', f'soup{n}{i}'); [sk.box(f'soup{n}{i}b{k}', (x + k * 6, YA - 4, 27), (2.4, 3, 10), 'fer', f'soup{n}{i}b') for k in (-1, 0, 1)]
    toit('toit' + n, a - (6 if s < 0 else 0), b + (6 if s > 0 else 0), YA - 11, 197, 100, 118, TOIT, droite=.12, tw=16, th=12)
    crete('crete' + n, a, b, YA + 90, 318); sk.box('cheneau' + n, ((a + b) / 2, YA - 12, 198), (b - a, 4, 4), 'gold', 'cheneau' + n)
    # lucarne
    for i, x in enumerate([s * (W0 + 71)]):
        y = YA + 6; mur(f'lu{n}', x - 21, x + 21, 215, 262, y, (PA,), bw=16, bh=11, fond=F, epais=50); q = 'faible' if s < 0 else 'eteinte'
        fenetre(f'luf{n}', x, y, 222, 20, 38, q, trim=TR, bord=4, meneaux=1, traverses=(.45,), appui=True, larmier=False)
        dk.plate(f'lup{n}', [(x - 25, 258), (x + 25, 258), (x, 296)], 6, PA, f'lup{n}', loc=(0, y - 1, 0), bevel=1)
        for k in (-1, 1): dk.plate(f'lur{n}{k}', [(x + k * 29, 253), (x, 300), (x, 293), (x + k * 24, 253)][::-k], 12, 'gold', f'lur{n}', loc=(0, y - 4, 0), bevel=1.5)
        fleuron(f'luc{n}', x, y - 4, 297, .7)
    # tourelle d'angle
    x, y, r = s * 328, YA + 14, 33
    tour('tr' + n, x, y, 0, 232, r, MUR, fond=F); anneau('tra' + n, x, y, 0, r + 1, 16, 'statue_ombre', 5); anneau('trb' + n, x, y, 116, r + 1, 7, TR, 3); anneau('trc' + n, x, y, 226, r, 12, TR, 6)
    for k in range(-3, 4): t = math.radians(-90 + k * 24); sk.box(f'trd{n}{k}', (x + (r + 2) * math.cos(t), y + (r + 2) * math.sin(t), 221), (5, 5, 9), TR, f'trd{n}', rot=(0, 0, t + math.pi / 2))
    fenetre('trf' + n, x, y - r - 1, 40, 18, 58, 'eteinte' if s < 0 else 'faible', trim=TR, bord=4, meneaux=0, traverses=(.4,), larmier=False); fenetre('trg' + n, x, y - r - 1, 144, 20, 60, 'lampe' if s < 0 else 'faible', trim=TR, bord=4, meneaux=0 if s < 0 else 1, traverses=(.72,) if s < 0 else (.4,), larmier=False, sil=('debout', 0, 1, .95, 1) if s < 0 else None)
    cone('trt' + n, x, y, 236, r + 10, 118, TOIT); fleuron('trx' + n, x, y, 350, 1.0)
cheminee('chem', -262, YA + 72, 262, 34, 92, ('brique',), TR, 2)
# ---- tour centrale ----
for s in (-1, 1): contrefort(f'cc{s}', s * (W0 - 6), YT, 0, 20, 268, (PB, PA), (20, 15, 10), TR, 46, fond=F)
mur('tour', -W0, W0, 0, 282, YT, MUR, fond=F, epais=80, droite=.15, trous=[(-40, 0, 40, 112), (-24, 172, 24, 216)])
corniche('tb', -W0 + 4, W0 - 4, YT, 246, 9, 9, TR)
PG = lambda x, z: z < 256 + (W0 - 8 - abs(x)) * 1.42 - 6
mur('pignon', -W0 + 6, W0 - 6, 256, 392, YT - 2, (PA,), bw=26, bh=13, fond=F, dans=PG, droite=.15); dk.plate('pignon_f', [(-W0 + 6, 254), (W0 - 6, 254), (0, 254 + (W0 - 6) * 1.42)], 6, F, 'pignon', loc=(0, YT + 2, 0))
for s in (-1, 1):                                         # rampants dores a crochets
    q = [(s * (W0 + 8), 246), (0, 246 + (W0 + 8) * 1.42), (0, 246 + (W0 + 8) * 1.42 - 13), (s * (W0 - 1), 246)]; dk.plate(f'ramp{s}', q if s > 0 else q[::-1], 16, TR, 'rampant', loc=(0, YT - 5, 0), bevel=2)
    q = [(s * (W0 + 8), 246), (0, 246 + (W0 + 8) * 1.42), (0, 246 + (W0 + 8) * 1.42 - 6), (s * (W0 + 3.8), 246)]; dk.plate(f'rampo{s}', q if s > 0 else q[::-1], 20, 'gold', 'rampant_or', loc=(0, YT - 6, 0), bevel=1.5)
    for i in range(1, 7): t = i / 7; sk.ball(f'cro{s}{i}', (s * (W0 + 9) * (1 - t), YT - 8, 249 + (W0 + 8) * 1.42 * t), (3.6, 4, 3.2), 'gold', 'rampant_or', seg=12)
    gargouille(f'garg{s}', s * (W0 + 12), YT - 10, 240, 1.15, s)
fleuron('croix', 0, YT - 6, 396, 1.5)
horloge('horl', 0, YT - 3, 304, 27, 11, 50)
rosace('rosace', 0, YT, 194, 31, TR)
# fleche derriere le pignon
S = (0, YT + 88, 552); q = [(-W0 + 4, YT + 62, 288), (-48, YT + 24, 288), (48, YT + 24, 288), (W0 - 4, YT + 62, 288)]
for i, (b, d) in enumerate(((-.36, .0), (0, .1), (.16, .3))): facette(f'fleche{i}', q[i], q[i + 1], S, TOIT, base=b, tw=14, th=12, clair=.1 + d, grp='fleche')
for i, a in enumerate(q): dk.limb(f'arete{i}', [a, S], [2.6, 1.8], 'gold' if i in (0, 3) else TR, 'aretes', seg=8, sub=1)
y = YT + 50; mur('abat', -13, 13, 424, 462, y, (PA,), bw=13, bh=10, fond=F, epais=40); fenetre('abatf', 0, y, 430, 14, 32, 'lampe', trim=TR, bord=4, meneaux=0, traverses=(.45,), larmier=False)      # lanterneau de la fleche
for k in (-1, 1): dk.plate(f'abatr{k}', [(k * 21, 456), (0, 500), (0, 491), (k * 15, 456)][::-k], 12, 'gold', 'abatr', loc=(0, y - 4, 0), bevel=1.5)
dk.plate('abatp', [(-15, 458), (15, 458), (0, 491)], 6, PA, 'abatp', loc=(0, y - 1, 0))
fleuron('grande_croix', 0, YT + 88, 546, 1.7)
# ---- portail ----
marches('perron', 0, 0, YT - 4, 150, 3, 5, 'statue_ombre', 14)
for i, (w, h, d, m) in enumerate(((100, 146, 22, TR), (86, 134, 16, 'statue_ombre'), (74, 122, 11, TR))): dk.plate(f'port{i}', dk.arch(w, h, z=12), d, m, f'port{i}', loc=(0, YT - d / 2 + 1, 0), bevel=2, holes=[dk.arch(w - 13, h - 11, z=11)])
porte('porte', 0, YT, 14, 62, 106)
for s in (-1, 1):
    sk.tube(f'colp{s}', (s * 55, YT - 20, 50), 4, 4, 74, 'statue', f'colp{s}'); sk.tube(f'colc{s}', (s * 55, YT - 20, 90), 4, 7.5, 8, TR, f'colc{s}'); sk.box(f'colb{s}', (s * 55, YT - 20, 10), (12, 12, 10), TR, f'colb{s}'); pinacle(f'colpin{s}', s * 55, YT - 20, 94, 8, 36, TR)
    lanterne(f'lant{s}', s * 72, YT - 14, 84, 1.25, 13); buisson(f'bui{s}', s * 172, YA - 16, 0, 56, 22, seed=3 + s); buisson(f'buj{s}', s * 240, YA - 16, 0, 46, 17, seed=8 + s, fleurs='red', part=.05)
# livres oublies sur le perron
for i, (c, dx, w) in enumerate((('red', 0, 17), ('gold', 1, 15), ('eau', -1, 16), ('rosepale', 1, 12))): sk.box(f'liv{i}', (-60 + dx, 9, 7 + 4 * i), (w, 10, 3.6), c, f'liv{i}', rot=(0, 0, .15 * dx))
# lierre
lierre('lierre1', [[(-356, 2), (-350, 60), (-338, 130), (-342, 196)], [(-338, 2), (-324, 70), (-330, 120)]], lambda a, b: YA + 14 - math.sqrt(max(1, 36 ** 2 - (a + 328) ** 2)), seed=2, ampleur=9)
lierre('lierre2', [[(-300, 4), (-290, 80), (-296, 150), (-284, 200)], [(-290, 90), (-276, 120)]], YA - 2, seed=5, ampleur=7)
lierre('lierre3', [[(286, 4), (292, 70), (282, 140), (290, 190)], [(290, 80), (276, 40)]], YA - 2, seed=9, ampleur=7)
finir('bat_bibliotheque')
