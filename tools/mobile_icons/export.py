"""Depuis le dossier des rendus de make_sprite.sh, exporter les cases sans retouche."""
from pathlib import Path
from PIL import Image

out = Path('MobileIcons')
out.mkdir(exist_ok=True)
keys = ['dash', 'super', 'super_invis', 'super_slowmo', 'super_freeze']
sheet = Image.open('abilities/abilities_idle_side.png').convert('RGBA')
book = Image.open('book/book_idle_side.png').convert('RGBA')
assert book.size == (84, 84) and sheet.size == (84*len(keys), 84)
preview = Image.new('RGB', (84*(len(keys)+1), 84), '#1a0d26')
for i, key in enumerate(keys + ['book']):
    frame = book if key == 'book' else sheet.crop((84*i, 0, 84*(i+1), 84))
    frame.save(out / (key + '.png'))
    preview.paste(frame, (84*i, 0), frame)
preview.resize((preview.width*2, 168), Image.Resampling.NEAREST).save('apercu.png')
