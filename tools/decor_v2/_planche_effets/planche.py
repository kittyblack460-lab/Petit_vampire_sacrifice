"""Planche de controle : planche.py SORTIE.png ZOOM asset[:RRGGBB] ... (fond = pave et herbe de nuit). Ne sert qu'a regarder."""
import sys, os
from PIL import Image, ImageDraw
import numpy as np
D = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')
out, zoom, noms = sys.argv[1], float(sys.argv[2]), sys.argv[3:]
sols = [np.asarray(Image.open(f'{D}/{n}/out/{n}.png').convert('RGB')).astype(float) * np.array((.78, .82, 1.18)) for n in ('tile_allee', 'tile_herbe')]
def fond(w, h, k): return Image.fromarray(np.tile(sols[k], (h // 300 + 1, w // 300 + 1, 1))[:h, :w].clip(0, 255).astype('uint8')).convert('RGBA')
lignes = []
for n in noms:
    n, _, t = n.partition(':'); im = Image.open(f'{D}/{n}/out/{n}.png').convert('RGBA'); a = np.asarray(im).copy()
    if t: a[..., :3] = (a[..., :3] * (np.array([int(t[i:i+2], 16) for i in (0, 2, 4)]) / 255)).astype('uint8')
    im = Image.fromarray(a); W = im.width; bg = fond(W, im.height, 0); bg.paste(fond(W, im.height, 1), (W // 2, 0)) if False else None
    k = 0 if len(lignes) % 2 == 0 else 1; bg = fond(W, im.height, k); bg.alpha_composite(im); lignes.append((n, bg.resize((int(W * zoom), int(im.height * zoom)), 0)))
P = Image.new('RGB', (max(l.width for _, l in lignes), sum(l.height + 14 for _, l in lignes)), (12, 10, 20)); d = ImageDraw.Draw(P); y = 0
for n, l in lignes: d.text((3, y + 1), n, fill='white'); P.paste(l.convert('RGB'), (0, y + 14)); y += l.height + 14
P.save(out); print(P.size)
