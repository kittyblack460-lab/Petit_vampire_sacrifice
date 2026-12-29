"""zoom.py SORTIE k PLANCHE... : planches empilees, sols de nuit alternes. Controle seulement."""
import sys
from PIL import Image
import numpy as np
D='/Users/maxime/Downloads/CrimsonCampus_Unity2D/Builds/sprites/decor_v2'; k=int(sys.argv[2])
T=[]
for n in ('tile_parvis','tile_herbe'):
    a=np.asarray(Image.open(f'{D}/{n}/out/{n}.png').convert('RGBA')).astype(float); a[...,:3]*=.7; T.append(Image.fromarray(a.astype('uint8')))
rows=[]
for p in sys.argv[3:]:
    s=Image.open(p).convert('RGBA'); h=s.height; b=Image.new('RGBA',s.size)
    for i in range(s.width//h): b.paste(T[i%2].crop((20,20,20+h,20+h)),(i*h,0))
    b.alpha_composite(s); rows.append(b.resize((b.width*k,b.height*k),0))
W=max(r.width for r in rows); o=[]; x=y=0; H=rows[0].height; L=[]
for r in rows:                                   # deux planches courtes par ligne si elles tiennent
    if x and x+r.width<=W: L.append((r,x,y)); x+=r.width
    else: y+=H if x else 0; L.append((r,0,y)); x=r.width
o=Image.new('RGB',(W,y+H))
for r,x,y in L: o.paste(r.convert('RGB'),(x,y))
o.save(sys.argv[1]); print(o.size)
