"""Mesure seulement : clarte (gris 0-255) moyenne, mediane et ecart-type des pixels opaques."""
import sys, numpy as np
from PIL import Image
for f in sys.argv[1:]:
    a = np.asarray(Image.open(f).convert('RGBA')).astype(float); g = (a[..., :3] @ [.299, .587, .114])[a[..., 3] > 127]; print(f"{f.split('decor_v2/')[-1]:52s} moyenne {g.mean():5.1f}  mediane {np.median(g):5.1f}  ecart-type {g.std():4.1f}")
