"""Planche de controle : assemble les images rendues par Blender (PIL ne dessine rien). Ecrit aussi accroches.json."""
import json, os, numpy as np
from PIL import Image
D = os.path.dirname(os.path.dirname(os.path.abspath(__file__))); G = os.path.dirname(os.path.dirname(os.path.dirname(D))); S = D + '/_planche_batiments'
im = lambda a, s='': Image.open(f'{D}/{a}/out/{a}{s}.png').convert('RGBA')
v = Image.open(f'{G}/Assets/Resources/GothicArt/Characters/Designs/design_v3_attente.png').convert('RGBA'); vamp = v.crop((0, 0, 84, 84))
BAT = ['bat_bibliotheque', 'bat_cafe', 'bat_sororite', 'bat_observatoire']; ACC = {b: json.load(open(f'{D}/{b}/out/accroches.json')) for b in BAT}
coul, crochet = 7, json.load(open(f'{D}/enseigne_cafe/out/accroches.json'))['crochet']
p = ACC['bat_observatoire']['coupole'][0]; e = ACC['bat_cafe']['enseigne'][0]; e['pied_du_sprite'] = [round(e['x'] - crochet[0], 1), round(e['y'] - crochet[1], 1)]
json.dump({'unite': 'pixels depuis le pied (centre, rang 7 du bas), x a droite, y vers le haut ; diviser par 37,5 pour les unites du jeu', 'pieces_animees': {
    'coupole_telescope': {'batiment': 'bat_observatoire', 'pied_px': [p['x'], p['y']], 'offset_unites': [round(p['x'] / 37.5, 3), round(p['y'] / 37.5, 3)]},
    'enseigne_cafe': {'batiment': 'bat_cafe', 'pied_px': e['pied_du_sprite'], 'offset_unites': [round(q / 37.5, 3) for q in e['pied_du_sprite']]},
    'fumee_cheminee': [{'batiment': b, 'pied_px': [c['x'], c['y']], 'offset_unites': [round(c['x'] / 37.5, 3), round(c['y'] / 37.5, 3)]} for b in BAT for c in ACC[b].get('cheminees', [])]}, **ACC}, open(f'{S}/accroches.json', 'w'), indent=1, ensure_ascii=False)
CW, CH = 860, 740; W, H = CW * 2, CH * 2; herbe, allee, halo, ombre = im('tile_herbe'), im('tile_allee'), im('halo_rond'), im('ombre_longue')
def mosaique(t, w, h):
    o = Image.new('RGBA', (w, h)); [o.paste(t, (x, y)) for x in range(0, w, 300) for y in range(0, h, 300)]; return o
def teinte(a, rgb, k): b = np.asarray(a).astype(float).copy(); b[..., :3] = rgb; b[..., 3] *= k; return Image.fromarray(b.round().astype(np.uint8))
sc = mosaique(herbe, W, H)
def poser(a, x, y): x, y = round(x), round(y); sc.alpha_composite(a, (max(0, x), max(0, y)), (max(0, -x), max(0, -y)))
nuit = np.zeros((H, W, 3)) + np.array((.58, .61, .88)); air = np.zeros((H, W, 3))      # environ 0,7 comme en jeu
def champ(a, x, y, rgb, k, c):
    x, y = round(x), round(y); b = np.asarray(a).astype(float)[..., 3:] / 255; x0, y0 = max(0, x), max(0, y); x1, y1 = min(W, x + a.width), min(H, y + a.height)
    if x1 > x0 and y1 > y0: c[y0:y1, x0:x1] += b[y0 - y:y1 - y, x0 - x:x1 - x] * k * np.array(rgb)
taille = lambda w, h: halo.resize((w, h), Image.BICUBIC)
for i, b in enumerate(BAT):
    cx, fy = i % 2 * CW + CW // 2, i // 2 * CH + 636; a = im(b); sc.paste(mosaique(allee, 128, CH - 636), (cx - 64, fy))
    for x in range(-a.width // 2 + 40, a.width // 2, 60): poser(teinte(halo.resize((190, 60), Image.BILINEAR), (13, 5, 20), .6), cx + x - 125, fy - 38)
    poser(a, cx - a.width // 2, fy + 7 - a.height); l = im(b, '_lumiere'); champ(l, cx - a.width // 2, fy + 7 - a.height, (255, 190, 120), .28, air); al = np.asarray(l)
    for y0 in range(0, a.height, 60):                     # une lueur par groupe de vitres, comme le jeu
        for x0 in range(0, a.width, 60):
            t = al[y0:y0 + 60, x0:x0 + 60]; m = t[..., 3] > 0
            if m.sum() < 25: continue
            c = t[m][:, :3].mean(0) / 255; yy, xx = np.where(m); X, Y = cx - a.width // 2 + x0 + xx.mean(), fy + 7 - a.height + y0 + yy.mean(); q = min(1, m.sum() / 700); champ(taille(210, 210), X - 105, Y - 105, c, .55 * q, nuit); champ(taille(150, 150), X - 75, Y - 75, c * 255, .16 * q, air)
    def piece(nom, cell, k, px, py, al=1): z = im(nom).crop((cell * k, 0, cell * k + cell, cell)); z = teinte(z, (150, 140, 175), al) if al != 1 else z; poser(z, cx + px - cell / 2, fy - py + 7 - cell)
    if b == 'bat_observatoire': piece('coupole_telescope', 256, 2, p['x'], p['y'])
    if b == 'bat_cafe': piece('enseigne_cafe', 112, 1, *e['pied_du_sprite'])
    for k, c in enumerate(ACC[b].get('cheminees', [])): piece('fumee_cheminee', 112, k * 3, c['x'], c['y'], .6)
    poser(im('lampadaire'), cx + 100 - 72, fy + 60 + 7 - 144); champ(taille(420, 280), cx + 100 - 210, fy + 60 - 150, (1.25, .74, .34), 1.2, nuit); champ(taille(300, 300), cx + 100 - 150, fy + 60 - 77 - 150, (255, 150, 66), .7, air)
    poser(vamp, cx - 20 - 42, fy + 40 + 6 - 84); champ(taille(240, 200), cx - 140, fy - 90, (.42, .42, .55), .8, nuit)
sc.convert('RGB').save(f'{S}/_planche_neutre.png'); base = np.asarray(sc.convert('RGB')).astype(float); rgb = base * nuit.clip(0, 1.3); rgb = 255 - (255 - rgb.clip(0, 255)) * (1 - air / 255).clip(0, 1)
n = Image.fromarray(rgb.clip(0, 255).round().astype(np.uint8)); n.save(f'{S}/_planche.png'); Image.fromarray((base * .7).astype(np.uint8)).save(f'{S}/_planche_x07.png')
for i, b in enumerate(BAT): n.crop((i % 2 * CW, i // 2 * CH, i % 2 * CW + CW, i // 2 * CH + CH)).resize((CW * 2, CH * 2), 0).save(f'{S}/nuit_{b}_x2.png')
