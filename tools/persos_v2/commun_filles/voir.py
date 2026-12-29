"""voir.py SORTIE ID... : agrandissement x4 (marche 1,3,5 / attente 1,3 / charmee marche 1,4 / charmee attente 1,2), planche de controle."""
import os, sys
from PIL import Image
D = os.path.dirname(os.path.dirname(os.path.abspath(__file__))); ids = sys.argv[2:]
S = [('marche', 0), ('marche', 2), ('marche', 5), ('attente', 0), ('attente', 2), ('charmee_marche', 1), ('charmee_marche', 4), ('charmee_attente', 0), ('charmee_attente', 2)]
o = Image.new('RGBA', (76 * len(S), 70 * len(ids)), (92, 88, 112, 255))
for j, i in enumerate(ids):
    for k, (c, f) in enumerate(S): a = Image.open(f'{D}/fille_{i}/out/fille_{i}_{c}.png').convert('RGBA'); o.alpha_composite(a.crop((84 * f + 4, 13, 84 * f + 80, 82)), (76 * k, 70 * j))
z = 3 if len(ids) > 3 else 4; o.resize((o.width * z // 1, o.height * z), 0).convert('RGB').save(sys.argv[1])
