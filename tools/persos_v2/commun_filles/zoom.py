"""zoom.py SORTIE ID CLIP:IMAGE ... : agrandissement x10."""
import os, sys
from PIL import Image
D = os.path.dirname(os.path.dirname(os.path.abspath(__file__))); L = [a.split(':') for a in sys.argv[2:]]
o = Image.new('RGBA', (84 * len(L), 72), (92, 88, 112, 255))
for k, (i, c, f) in enumerate(L): a = Image.open(f'{D}/fille_{i}/out/fille_{i}_{c}.png').convert('RGBA'); f = int(f); o.alpha_composite(a.crop((84 * f, 12, 84 * f + 84, 84)), (84 * k, 0))
z = 1900 // o.width; o.resize((o.width * z, o.height * z), 0).convert('RGB').save(sys.argv[1])
