#!/usr/bin/env python3
"""eteindre.py CHATEAU.png CHATEAU_lumiere.png SORTIE.png
Chateau aux vitres eteintes : le jeu le montre pendant qu'il sort de terre, puis allume _lumiere par-dessus."""
import sys
from PIL import Image

BRAISE = [(0x21, 0x03, 0x11), (0x3E, 0x08, 0x20), (0x61, 0x12, 0x34), (0x88, 0x13, 0x37)]  # du creux a la braise
image, lumiere = (Image.open(p).convert('RGBA') for p in sys.argv[1:3])
px, lu = image.load(), lumiere.load()
for y in range(image.height):
    for x in range(image.width):
        if lu[x, y][3]:
            r, g, b, _ = lu[x, y]
            clair = (r * 299 + g * 587 + b * 114) // 1000
            px[x, y] = BRAISE[min(3, max(0, (clair - 60) // 50))] + (255,)
image.save(sys.argv[3])
