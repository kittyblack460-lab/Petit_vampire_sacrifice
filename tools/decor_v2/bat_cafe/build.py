# Cafe Lunaire : rez-de-chaussee de brique bordeaux, auvent raye, etage a colombages, tourelle, verriere, enseigne lune et tasse.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), '_planche_batiments'))
from commun import *
sk.new(px=(750, 520), palette='decor')
BA = 'tuile'; BB = rampe('tuile1', 'tuile2', 'tuile3', 'tuile4', 'rosepale2'); BC = rampe('brique0', 'brique1', 'cape_e', 'brique3', 'brique4'); MUR = (BB, BB, BC); F = 'tuile1'
TA = rampe('tuile0', 'tuile1', 'cape_l', 'cape_e', 'tuile4'); TB = rampe('tuile0', 'cape_m', 'tuile2', 'tuile3', 'tuile4'); TOIT = (TA, TB, TB)
PL = rampe('rosepale0', 'rosepale0', 'rosepale1', 'rosepale2', 'rosepale3'); PO = rampe('bois0', 'bois0', 'bois1', 'bois2', 'bois3'); TR = 'rosepale'
Y = 32; G, D = -262, 306                                  # facade, bornes gauche et droite du corps
# ---- murs ----
baies = [(-204, 66), (-108, 66), (112, 66)]
mur('rdc', G, D, 0, 152, Y, MUR, bw=24, bh=11, fond=F, trous=[(x - w / 2 - 2, 34, x + w / 2 + 2, 106) for x, w in baies] + [(-36, 0, 36, 100)], droite=.12)
corniche('plinthe', G, D, Y, 12, 7, 8, 'pierre', dents=False)
sk.box('etage', ((G + D) / 2, Y + 20, 204), (D - G, 44, 104), PL, 'etage')
YE = Y - 2; corniche('sabliere', G - 4, D + 4, YE, 150, 9, 9, 'bois', pas=20); corniche('sabliere2', G - 4, D + 4, YE, 247, 8, 10, TR)
pot = [G + 4, -238, -170, -142, -78, 78, 146, 236, D - 4]
for i, x in enumerate(pot): sk.box(f'pot{i}', (x, YE - 2, 204), (8, 5, 92), 'bois', 'colombage')
for a, b in zip(pot[:-1], pot[1:]):
    if a == -78 or (a, b) == (146, 236): continue
    sk.box(f'tra{a}', ((a + b) / 2, YE - 1.5, 178), (b - a, 4, 6), 'bois', 'colombage')
for x0, x1, z0, z1 in ((-256, -240, 160, 176), (-168, -144, 160, 176), (-144, -168, 182, 244), (-236, -172, 160, 175), (-140, -80, 160, 175), (80, 144, 160, 175), (302, 238, 160, 175)):      # echarpes
    dk.limb(f'ech{x0}{z0}', [(x0, YE - 1.5, z0), ((x0 + x1) / 2, YE - 1.5, (z0 + z1) / 2 + 3), (x1, YE - 1.5, z1)], [3, 3, 3], 'bois', 'colombage', seg=8)
# ---- vitrines du bas ----
sils = [('tasse', -14, 4, 1.15, 1), ('plante', 16, 4, 1.1, 1), ('tasse', 12, 4, 1.15, -1)]
for i, (x, w) in enumerate(baies):
    fenetre(f'v{i}', x, Y, 36, w, 76, 'lampe', 'cintre', TR, 5, 8, meneaux=1, traverses=(.68,), rideau='red', sil=sils[i], losange=False, carreau=9, portee=52)
    if i != 1: silhouette(f'v{i}t', 'tasse', x - sils[i][1], Y - 2.6, 40, 1.05, -sils[i][4], grp=f'v{i}_sil')
    dk.plate(f'v{i}table', [(x - 13, 58), (x + 13, 58), (x + 13, 61), (x - 13, 61)], 1, 'ecorce0', f'v{i}_sil', loc=(0, Y - 2.8, 0))
    sk.tube(f'v{i}susp', (x, Y - 5, 97), 7, 1.5, 7, 'cuivre', f'v{i}_susp'); sk.ball(f'v{i}amp', (x, Y - 6, 92.5), 3, 'verre4', f'v{i}_susp', seg=12)
# ---- etage ----
for i, (x, g, s) in enumerate(((-204, 'faible', None), (-110, 'eteinte', None), (112, 'lampe', ('chat', 1, 1, 1.15, 1)), (271, 'faible', None))):
    fenetre(f'e{i}', x, YE, 186, 32, 52, g, 'ogive', TR, 5, 7, meneaux=0 if s else 1, traverses=(.62,), rideau='cape' if i == 0 else 'red' if i == 2 else None, sil=s, larmier=False, remplage=False)
    if i != 2: sk.box(f'jar{i}', (x, YE - 9, 179), (42, 9, 8), 'bois', f'jar{i}'); buisson(f'jarf{i}', x, YE - 10, 180, 42, 14, fleurs='red' if i % 2 else 'rosepale', part=.28, seed=4 + i, leaf=4.5)
# ---- toit, lucarnes, cheminee ----
toit('toit', G - 10, D + 12, YE - 12, 254, 92, 112, TOIT, rond=True, fond='tuile1', tw=13, th=11, droite=.1, clair=.07, sombre=.08, coupe=(0, 26)); crete('crete', G + 20, D - 22, YE + 80, 367, 15, 19, 'rosepale')
sk.box('cheneau', ((G + D) / 2 + 1, YE - 13, 255), (D - G + 22, 5, 5), TR, 'cheneau')
for i, (x, g) in enumerate(((-168, 'lampe'), (186, 'eteinte'))):
    y = YE + 6; mur(f'lu{i}', x - 21, x + 21, 268, 312, y, (PL,), bw=60, bh=50, fond=PL, epais=50, joint=0, usure=0); fenetre(f'luf{i}', x, y, 275, 20, 34, g, 'ogive', TR, 4, 6, traverses=(.45,), larmier=False, rideau='red' if i == 0 else None)
    dk.plate(f'lup{i}', [(x - 24, 306), (x + 24, 306), (x, 338)], 6, PL, f'lup{i}', loc=(0, y - 1, 0))
    for k in (-1, 1): dk.plate(f'lur{i}{k}', [(x + k * 30, 300), (x, 344), (x, 335), (x + k * 23, 300)][::-k], 12, TR, f'lur{i}', loc=(0, y - 4, 0), bevel=1.5)
    fleuron(f'lux{i}', x, y - 4, 341, .6)
cheminee('chem', 246, YE + 62, 316, 34, 72, (BB, 'brique'), TR, 2, F)
# ---- pignon central et grande enseigne ----
YP = YE - 8; W = 80
sk.box('avant', (0, YP + 20, 206), (2 * W, 40, 100), PL, 'avant'); PG = lambda x, z: z < 256 + (W - abs(x)) * 1.3
dk.plate('pignon', [(-W, 254), (W, 254), (0, 254 + W * 1.3)], 8, PL, 'avant', loc=(0, YP + 4, 0))
for x0, z0, x1, z1 in ((-W + 4, 158, -W + 4, 256), (W - 4, 158, W - 4, 256), (-W, 257, W, 257), (-46, 258, -46, 296), (46, 258, 46, 296), (-20, 258, -44, 292), (20, 258, 44, 292)): dk.limb(f'pc{x0}{z1}', [(x0, YP - 2, z0), (x1, YP - 2, z1)], [4, 4], 'bois', 'pigbois', seg=8, sub=1)
corniche('avb', -W - 3, W + 3, YP, 150, 9, 8, TR, dents=False)
for s in (-1, 1):
    q = [(s * (W + 14), 240), (0, 258 + (W + 1) * 1.3), (0, 244 + (W + 1) * 1.3), (s * (W + 3), 240)]; dk.plate(f'ramp{s}', q if s > 0 else q[::-1], 18, TR, 'rampant', loc=(0, YP - 6, 0), bevel=2)
    dk.plate(f'feston{s}', cercle(s * (W + 5), 236, 6, 14), 10, TR, 'rampant', loc=(0, YP - 6, 0), bevel=1.5)
rosace('oeil', 0, YP - 3, 300, 17, TR, ('flamme0', 'verre2', 'verre1', 'verre4'), 6)
sk.lathe('mat', [(2, 0), (1.5, 12), (3.6, 13), (3.6, 15), (1.2, 17)], 'gold', 'lune_faite', loc=(0, YP - 6, 358), rings=0, seg=12); dk.plate('lune_faite', croissant(1, 390, 17, tourne=.35), 5, 'gold', 'lune_faite', loc=(0, YP - 6, 0), bevel=1.5)
dk.plate('ens_cadre', [(-72, 168), (72, 168), (72, 232), (62, 240), (-62, 240), (-72, 232)], 9, 'gold', 'ens_cadre', loc=(0, YP - 8, 0), bevel=2)
dk.plate('ens_fond', [(-66, 173), (66, 173), (66, 230), (59, 235), (-59, 235), (-66, 230)], 4, 'cape', 'ens_fond', loc=(0, YP - 11.5, 0), bevel=1.5)
dk.plate('ens_lune', croissant(-30, 204, 21, tourne=.3), 4, 'gold', 'ens_lune', loc=(0, YP - 15, 0), bevel=1.5); tasse('ens_tasse', 26, YP - 15, 187, 1.15, TR)
for a, b, r in ((-2, 222, 2.6), (-6, 187, 2), (54, 224, 2.2)): dk.plate(f'ens_e{a}', [(a + (r * 2.2 if k % 2 == 0 else r * .8) * math.cos(k * math.pi / 4), b + (r * 2.2 if k % 2 == 0 else r * .8) * math.sin(k * math.pi / 4)) for k in range(8)], 2, 'gold', 'ens_lune', loc=(0, YP - 14, 0))
for s in (-1, 1): lanterne(f'lan{s}', s * 89, YP - 16, 196, .95, 18)
# ---- porte et auvent ----
marches('perron', 0, 0, Y - 4, 128, 2, 6, 'pierre', 16)
for i, (w, h, d) in enumerate(((84, 108, 14), (74, 101, 9))): dk.plate(f'port{i}', cintre(w, h, 0, 10), d, TR if i == 0 else 'bois', f'port{i}', loc=(0, Y - d / 2 + 1, 0), bevel=2, holes=[cintre(w - 11, h - 8, 0, 9)])
porte('porte', 0, Y, 12, 62, 92, forme='cintre', imposte=.25); fer = 'fer'
ST = (rampe('cape_d', 'wine', 'red_d', 'red_m', 'red'), rampe('shade2', 'shade2', 'shade2', 'shade', 'white'))
def auvent(nom, x0, x1, z1, z0, y1, y0, n, bas=9):
    """toile rayee a festons"""
    p = dk.Pile(list(ST)); w = (x1 - x0) / n
    for i in range(n):
        a, b = x0 + i * w, x0 + (i + 1) * w
        for j in range(6):                                # toile un peu creusee
            g = lambda t: (y1 + (y0 - y1) * t, z1 + (z0 - z1) * t - 5 * math.sin(math.pi * t)); (ya, za), (yb, zb) = g(j / 6), g((j + 1) / 6); p.face(((a, yb, zb), (b, yb, zb), (b, ya, za), (a, ya, za)), i % 2)
        p.face([(b, y0, z0), (a, y0, z0)] + [(a + w * k / 6, y0 - .3, z0 - bas + 4 - 5 * math.sin(math.pi * k / 6)) for k in range(7)], i % 2, ton((0, -1, 0), .35))
    p.build(nom); dk.limb(nom + '_b', [(x0, y0 - .6, z0), (x1, y0 - .6, z0)], [1.6, 1.6], TR, nom + '_b', seg=8, sub=1)
auvent('auvent', G + 14, 164, 152, 126, Y, Y - 32, 23)
# ---- ardoise du menu, pots ----
dk.plate('ardoise_c', [(-78, 1), (-50, 1), (-52, 40), (-76, 40)], 4, 'bois', 'ardoise_c', loc=(0, 10, 0), rot=(-.18, 0, 0), bevel=1); dk.plate('ardoise_n', [(-75, 7), (-53, 7), (-55, 37), (-73, 37)], 1, 'cypres1', 'ardoise_n', loc=(0, 6.8, 0), rot=(-.18, 0, 0))
for i, w in enumerate((12, 8, 13, 9)): sk.box(f'craie{i}', (-64, 5 + i * 1.1, 32 - 6 * i), (w, 1, 2), 'shade' if i else 'gold_l', 'craie')
for x, f in ((60, 'red'), (-226, 'rosepale')): sk.lathe(f'potf{x}', [(6, 0), (8, 9), (9.5, 10), (9.5, 13), (7, 13)], 'cuivre', f'potf{x}', loc=(x, 12, 0), rings=0, seg=20); buisson(f'potb{x}', x, 12, 11, 24, 24, fleurs=f, part=.18, seed=int(x) + 300, leaf=5)
# ---- tourelle ----
x, y, r = -312, Y + 16, 44
tour('tr', x, y, 0, 246, r, MUR, fond=F, bw=20, bh=11); anneau('tra', x, y, 0, r + 1, 14, 'pierre', 5); anneau('trb', x, y, 146, r + 1, 9, TR, 4); anneau('trc', x, y, 240, r, 12, TR, 7)
fenetre('trf', x, y - r - 1, 38, 34, 84, 'lampe', 'ogive', TR, 5, 8, meneaux=0, traverses=(.66,), sil=('debout', 0, 1, 1.2, 1), rideau='red', larmier=False); fenetre('trg', x, y - r - 1, 170, 26, 60, 'faible', 'ogive', TR, 5, 7, traverses=(.45,), larmier=False)
cone('trt', x, y, 251, r + 14, 128, TOIT, fond='tuile1', evase=.24); sk.lathe('trm', [(2, 0), (1.5, 10), (3.4, 11), (3.4, 13), (1.2, 15)], 'gold', 'trl', loc=(x, y, 374), rings=0, seg=12); dk.plate('trl', croissant(x + 1, 401, 13, tourne=.35), 4, 'gold', 'trl', loc=(0, y, 0), bevel=1.2)
# ---- verriere ----
vx0, vx1, vy, vh, vt = 172, 366, 20, 112, 168
mur('vmur', vx0, vx1, 0, 30, vy, MUR, bw=24, bh=10, fond=F, epais=34); corniche('vapp', vx0 - 2, vx1 + 2, vy, 28, 6, 6, TR, dents=False)
n = 5; w = (vx1 - vx0) / n
for i in range(n):
    c = vx0 + w * (i + .5); vitrage(f'vg{i}', rect(c, 33, w, vh - 33), vy + 3, (c + 6, 66), force=1.05 if i in (1, 2) else .8, losange=False, carreau=9, portee=62, grp='vglace')
    dk.plate(f'varc{i}', rect(c, 33, w + 2, vh - 33), 4, 'fer', 'vfer', loc=(0, vy, 0), holes=[dk.arch(w - 4, vh - 38, x=c, z=35)]); sk.box(f'vtr{i}', (c, vy - .5, 77), (w, 3, 2.4), 'fer', 'vfer')
for i, (k, g, s) in enumerate(((0, 'plante', 1.25), (1, 'tasse', 1.2), (2, 'tasse', 1.2), (3, 'plante', 1.0), (4, 'plante', 1.4))): silhouette(f'vs{i}', g, vx0 + w * (k + .5) + (5 if k == 1 else -5 if k == 2 else 0), vy + 1.8, 34, s, -1 if k == 2 else 1, c='feuille0' if g == 'plante' else 'ecorce0', grp='vsil')
dk.plate('vtable', rect(vx0 + 2 * w, 54, 22, 3), 1, 'ecorce0', 'vsil', loc=(0, vy + 1.6, 0)); acc('fenetres_silhouette', (vx0 + 2 * w, vy, 66), genre='verriere', largeur=round(vx1 - vx0), hauteur=78)
f, nn = pente(vx0, vy, vh + 3, 18, vt - vh - 12); L = math.hypot(18, vt - vh - 12); p = dk.Pile(list(CHAUD[:4]) + ['saule3', 'saule4']); q = 10      # toit de verre : lueur en bas, lune en haut
for i in range(int((vx1 - vx0) / 9.7)):
    for j in range(6): u, v = i * 9.7, L * j / 6; r_ = R.random(); p.face((f(u, v, 0), f(u + 9.7, v, 0), f(u + 9.7, v + L / 6, 0), f(u, v + L / 6, 0)), 5 if (i * 1.0 + j * 1.6) % 13 < 1.6 else 4 if j > 3 and r_ < .75 else 0 if j > 2 else 1 if r_ < .7 else 2)
p.build('vtoit')
for i in range(2 * n + 1): dk.limb(f'vch{i}', [f(w / 2 * i, 0, 1.5), f(w / 2 * i, L, 1.5)], [1.7, 1.7], 'fer', 'vchev', seg=6, sub=1)
dk.limb('vpan', [f(0, L * .5, 1.6), f(vx1 - vx0, L * .5, 1.6)], [1.4, 1.4], 'fer', 'vchev', seg=6, sub=1); corniche('vcor', vx0 - 3, vx1 + 3, vy, vh, 6, 6, 'fer', dents=False); crete('vcre', vx0, vx1, vy + 18, vt - 7, 11, 16, 'fer', barre=4)
for x_ in (vx0, vx1): pinacle(f'vpin{x_}', x_, vy, vh + 4, 6, 24, 'fer')
buisson('bv1', 236, 13, 0, 58, 17, seed=11, fleurs='rosepale', part=.1); buisson('bv2', 320, 13, 0, 64, 19, seed=12, fleurs='red', part=.08)
# ---- potence de l'enseigne qui balance (image enseigne_cafe) ----
hx, hz = 193, 240; dk.limb('potence', [(150, YE - 5, hz - 4), (164, YE - 9, hz + 3), (hx + 22, YE - 9, hz + 3)], [2.2, 2, 1.6], 'fer', 'potence', seg=8); dk.limb('potence2', [(150, YE - 5, hz - 26), (166, YE - 9, hz - 18), (176, YE - 9, hz + 1)], [1.7, 1.6, 1.4], 'fer', 'potence', seg=8); sk.ball('potence3', (hx + 23, YE - 9, hz + 3), 3, 'gold', 'potence', seg=12)
acc('enseigne', (hx, YE - 9, hz), note='crochet de enseigne_cafe')
# ---- guirlandes et lierre ----
guirlande('g1', [(-262, YE - 12, 244), (-172, YE - 12, 246), (-84, YE - 14, 244)], 14); guirlande('g2', [(84, YE - 14, 244), (150, YE - 13, 244)], 9); guirlande('g3', [(232, YE - 13, 244), (306, YE - 13, 244)], 9)
lierre('l1', [[(-352, 2), (-344, 70), (-330, 150), (-338, 220)], [(-344, 70), (-318, 140)]], lambda a, b: y - math.sqrt(max(1, 46 ** 2 - (a + 312) ** 2)), seed=3, ampleur=8, fleurs='rosepale', part=.1)
finir('bat_cafe')
