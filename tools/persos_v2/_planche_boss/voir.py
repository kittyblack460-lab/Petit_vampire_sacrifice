"""voir.py SORTIE PLANCHE... [-k 6] : agrandit chaque planche sur pave et herbe de nuit (x0,7). Controle seulement."""
import sys, os
from PIL import Image
import numpy as np
D='/Users/maxime/Downloads/CrimsonCampus_Unity2D/Builds/sprites/decor_v2'; a=sys.argv[2:]; k=6
if '-k' in a: i=a.index('-k'); k=int(a[i+1]); del a[i:i+2]
A,H=(Image.open(f'{D}/{n}/out/{n}.png').convert('RGBA') for n in ('tile_allee','tile_herbe')); rows=[]
for p in a:
    s=Image.open(p).convert('RGBA'); h=s.height; b=Image.new('RGBA',s.size)
    for i in range(s.width//h+1): b.paste((A if i%2==0 else H).crop((20,20,20+h,20+h)),(i*h,0))
    n=np.asarray(b).astype(float); n[...,:3]*=(.56,.59,.9); b=Image.fromarray(n.astype('uint8')); c=np.asarray(s).astype(float); c[...,:3]*=(.72,.74,.95) if os.environ.get('NUIT') else 1
    b.alpha_composite(Image.fromarray(c.clip(0,255).astype('uint8'))); rows.append(b.resize((b.width*k,b.height*k),0))
o=Image.new('RGB',(max(r.width for r in rows),sum(r.height for r in rows))); y=0
for r in rows: o.paste(r.convert('RGB'),(0,y)); y+=r.height
o.save(sys.argv[1])
