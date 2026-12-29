#!/usr/bin/env python3
"""Pour chaque film NOM_000.png... d'un dossier : NOM.gif (640 px) et NOM_planche.png (12 images reparties)."""
import glob, os, re, sys
from PIL import Image
d = sys.argv[1]
films = {}
for f in sorted(glob.glob(os.path.join(d, '*_[0-9][0-9][0-9].png'))):
    films.setdefault(re.sub(r'_\d{3}\.png$', '', os.path.basename(f)), []).append(f)
for name, files in films.items():
    imgs = [Image.open(f).convert('RGB') for f in files]
    w, h = imgs[0].size
    small = [i.resize((640, h * 640 // w), Image.LANCZOS) for i in imgs]
    small[0].save(os.path.join(d, name + '.gif'), save_all=True, append_images=small[1:], duration=67, loop=0)
    pick = [small[round(k * (len(small) - 1) / 11)] for k in range(12)] if len(small) > 12 else small
    s = Image.new('RGB', (1920, -(-len(pick) // 3) * small[0].height))
    for k, i in enumerate(pick): s.paste(i, (k % 3 * 640, k // 3 * i.height))
    s.save(os.path.join(d, name + '_planche.png'))
    print(os.path.join(d, name + '_planche.png'), len(files), 'images')
