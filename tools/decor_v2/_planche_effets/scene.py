"""Scene a taille reelle : ombres avant / apres, animaux, particules a l'echelle du jeu. Controle visuel seulement."""
import os, math
from PIL import Image
import numpy as np
D = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'); W, H = 860, 400; PPU = 37.5
o = lambda n: Image.open(f'{D}/{n}/out/{n}.png').convert('RGBA')
def case(n, i=0, c=60): return o(n).crop((i * c, 0, i * c + c, o(n).height))
def tint(im, rgb, a=1): x = np.asarray(im).astype(float); x[..., :3] *= rgb; x[..., 3] *= a; return Image.fromarray(x.clip(0, 255).astype('uint8'))
def scene(neuf):
    amb = np.array((.82, .80, 1.12) if neuf else (.72, .70, .98)); h, p = o('tile_herbe'), o('tile_allee'); S = Image.new('RGBA', (W, H))
    for x in range(0, W, 300):
        for y in range(0, H, 300): S.paste(h if x < 600 else p, (x, y))
    def pose(im, x, y, w=None, hh=None, px=.5, py=.5, rot=0):
        if w: im = im.resize((max(1, int(w * PPU)), max(1, int(hh * PPU))), 1 if im.width < 200 else 2)
        S.alpha_composite(im, (int(x - px * im.width), int(y - (1 - py) * im.height)))
    def ombre(x, y, l, L, a):
        if neuf: L *= 1.35
        pose(tint(o('ombre_longue'), (0, 0, 0), a * (.88 if neuf else .42)), x, y, (l + L * .85) / .75, (min(l * .35, .9) + L * .5) / .75, .875, .875)
    v = Image.open(f'{D}/../vampires/16_heros/out/vampire_course_side.png').convert('RGBA'); v = v.crop((0, 0, v.height, v.height))
    for n, x, y, l, L in (('statue_ange', 150, 330, 1.6, 2.2), ('lampadaire', 330, 330, .9, 2.2)): ombre(x, y, l, L, 1); pose(o(n), x, y, px=.5, py=7 / o(n).height)
    ombre(480, 330, .9, 1.1, .8); pose(v, 480, 336, 60 / 37.5 * v.width / 60, 60 / 37.5 * v.width / 60, .5, 7 / 60)
    if neuf:
        for i, x in enumerate((40, 235, 400)): ombre(x, 370, .55, .45, .8); pose(case('corbeau', i), x, 370, 1.47, 1.47, .5, 7 / 60)
        pose(case('corbeau', 7), 560, 120, 1.47, 1.47); pose(case('corbeau', 0), 330, 330 - 117, 1.47, 1.47, .5, 7 / 60)
        for i, (x, y) in enumerate(((305, 240), (352, 262), (345, 232))): pose(case('papillon_nuit', i % 2), x, y, 1, 1)
        for i, (x, y) in enumerate(((60, 90), (110, 60))): pose(case('feu_follet', i * 3), x, y, 1.28, 1.28)
        for i in range(6): pose(case('petale', i), 180 + i * 22, 60 + (i * 37) % 60, 1.8, 1.8)
        for i in range(3): pose(case('luciole', i), 420 + i * 40, 60, 1.2, 1.2)
        for i in range(6): pose(case('eclaboussure', i), 625 + i * 40, 60, 1.4, 1.4); pose(case('eclaboussure_sang', i), 625 + i * 40, 110, 1.4, 1.4)
        for i in range(4): pose(tint(case('tache_sang', i), (.82, .76, .8), .62), 640 + i * 55, 160, 1.3, 1.3); pose(tint(case('braise', i), (1, .55, .2)), 640 + i * 30, 205, .5, .5)
        for i in range(3): pose(case('goutte_sang', i), 780 + i * 18, 205, .5, .5)
        for i in range(4): pose(tint(case('rune_volante', i), (1, .8, .5)), 640 + i * 30, 240, .6, .6)
        for i in range(6): pose(case('etincelle', i), 640 + i * 30, 272, .5, .5)
        pose(tint(case('trainee_etincelle'), (1, .8, .5)), 830, 240, .9, .9)
        for i in range(2): pose(tint(case('reflet_eau', i, 112), (.72, .86, 1), .6), 680 + i * 100, 330)
    x = np.asarray(S.convert('RGB')).astype(float) * amb * (1.2 if neuf else 1); return Image.fromarray(x.clip(0, 255).astype('uint8'))
P = Image.new('RGB', (W, 2 * H + 6), 'white'); P.paste(scene(False), (0, 0)); P.paste(scene(True), (0, H + 6)); P = P.resize((W * 2, (2 * H + 6) * 2), 0); P.save(f'{D}/_planche_effets/scene_avant_apres.png')
