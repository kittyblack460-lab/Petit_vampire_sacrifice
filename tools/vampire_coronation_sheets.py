"""Planches de la coronation du vampire 3 : ailes ouvertes sans mare, couronne, version doree, invites. Lancer a la racine du depot."""
import sys
from PIL import Image, ImageDraw
D='Assets/Resources/GothicArt/Characters/Designs/design_v3_'
S=sys.argv[1].rstrip('/')+'/' if len(sys.argv)>1 else None  # dossier d'apercus, facultatif
OUT=(13,5,20,255)
def load(n): return Image.open(D+n+'.png').convert('RGBA')
def cell(im,f,c):
    k=im.width//c; return im.crop((f%k*c,f//k*c,f%k*c+c,f//k*c+c))
def main_part(im):
    w,h=im.size; p=im.load(); seen=set(); best=[]
    for y in range(h):
        for x in range(w):
            if p[x,y][3] and (x,y) not in seen:
                st=[(x,y)]; seen.add((x,y)); comp=[]
                while st:
                    a,b=st.pop(); comp.append((a,b))
                    for dx in(-1,0,1):
                        for dy in(-1,0,1):
                            q=(a+dx,b+dy)
                            if 0<=q[0]<w and 0<=q[1]<h and q not in seen and p[q][3]: seen.add(q); st.append(q)
                if len(comp)>len(best): best=comp
    o=Image.new('RGBA',im.size); q=o.load()
    for c in best: q[c]=p[c]
    return o
CR=["......o......o......o......",
    ".....ohO....ohO....ohO.....",
    ]
# couronne 23x13 : g or, h clair, d ombre, r rubis, R rubis clair, o contour
CR=["...........o...........",
    "..........oho..........",
    "..o......ohhgo......o..",
    ".oho.....ogrgo.....oho.",
    ".ohgo...ohrRrgo...ohgo.",
    ".ogrgo..ogrrrgo..ogrgo.",
    ".ohgggoohggrgggoohgggo.",
    ".ohgggghgggggggghggggo.",
    ".ohggggggggggggggggddo.",
    ".odddddddddddddddddddo.",
    ".ohrRghhhgrRrghhhgrRgo.",
    ".ogrrggggggrgggggggrdo.",
    "..odddddddddddddddddo..",
    "...ooooooooooooooooo..."]
PAL={'o':OUT,'g':(245,158,11,255),'h':(255,216,115,255),'d':(180,83,9,255),'r':(184,24,59,255),'R':(255,92,120,255)}
crown=Image.new('RGBA',(23,14))
for y,r in enumerate(CR):
    assert len(r)==23,(y,len(r))
    for x,c in enumerate(r):
        if c!='.': crown.putpixel((x,y),PAL[c])
HAIR={(51,32,77),(67,48,92),(94,72,130),(136,116,180)}
def head(im):
    pts=[(x,y) for y in range(im.height) for x in range(48,98) if im.getpixel((x,y))[:3] in HAIR and im.getpixel((x,y))[3]]
    top=min(y for x,y in pts); xs=[x for x,y in pts if y<top+8]; return (min(xs)+max(xs))/2, top
a=load('ascension'); order=[0,1,2,7,8,9,10,11,12,13,14,15,16]+list(range(17,25))
GOLD={(43,2,13):(74,38,6),(82,6,26):(120,62,8),(136,19,55):(168,92,10),(160,22,58):(196,116,14),(184,24,59):(222,146,24),(230,41,80):(250,190,60),(255,92,120):(255,232,150),(33,3,17):(56,28,8),(80,13,42):(110,58,10),(97,18,52):(130,72,12),(74,18,51):(104,56,14),(126,28,69):(176,104,20)}
frames=[]; heads=[]
for i,f in enumerate(order):
    c=cell(a,f,144)
    if f>=5:
        c.paste((0,0,0,0),(0,129,144,144)); c=main_part(c)
    frames.append(c); heads.append(head(c))
print([ (h, fr.getbbox()) for h,fr in zip(heads,frames)])
def gold(c):
    c=c.copy(); p=c.load(); skin={(255,240,244),(243,220,228),(227,197,209),(255,179,198)}
    for y in range(144):
        for x in range(144):
            t=p[x,y][:3]
            if p[x,y][3] and t in GOLD:
                n=sum(p[x+dx,y+dy][:3] in skin for dx in(-1,0,1) for dy in(-1,0,1) if 0<=x+dx<144 and 0<=y+dy<144)
                if n<2 and not (abs(x-72)<=2 and 90<y<115 and False): p[x,y]=GOLD[t]+(255,)
    return c
def sheet(fr,cols,c):
    o=Image.new('RGBA',(cols*c,-(-len(fr)//cols)*c))
    for i,f in enumerate(fr): o.paste(f,(i%cols*c,i//cols*c))
    return o
def crowned(c,h):
    c=c.copy(); c.alpha_composite(crown,(round(h[0]-11),h[1]-10)); return c
G=[gold(f) for f in frames]
res={'couronnement':sheet(frames,7,144),'couronnement_roi':sheet([crowned(f,h) for f,h in zip(frames,heads)],7,144),
 'couronnement_or':sheet(G,7,144),'couronnement_or_roi':sheet([crowned(f,h) for f,h in zip(G,heads)],7,144)}
fc=Image.new('RGBA',(48,48)); fc.paste(crown,(13,48-6-14)); res['couronne']=fc
# --- invites ---
idle=load('arret_bas'); walk=load('course_cote')
def cheer(f,up):
    c=cell(idle,f,84); p=c.load()
    # bras baisses remplaces par la doublure de la cape
    for y in range(52,67):
        for x in list(range(31,38))+list(range(47,54)):
            if p[x,y][3] and p[x,y][:3]!=OUT[:3]: p[x,y]=(160,22,58,255) if (x%3) else (136,19,55,255)
            elif p[x,y][3] and 33<x<51 : p[x,y]=(97,18,52,255)
    d=ImageDraw.Draw(c); hy=(36 if up else 41)
    for s in(-1,1):
        X=lambda v:int(round(42+s*v))
        def ln(x0,y0,x1,y1,w,col):
            n=24
            for k in range(n+1):
                xx=X(x0+(x1-x0)*k/n); yy=round(y0+(y1-y0)*k/n); r=w//2
                d.rectangle((xx-r,yy-r,xx-r+w-1,yy-r+w-1),fill=col)
        ln(8,53,20,hy+6,7,OUT); ln(8,53,20,hy+6,5,(74,18,51,255)); ln(8,52,19,hy+5,2,(97,18,52,255))
        hx=X(22); d.rectangle((hx-3,hy-1,hx+3,hy+5),fill=OUT); d.rectangle((hx-2,hy,hx+2,hy+4),fill=(255,240,244,255))
        d.line((hx-2,hy+4,hx+2,hy+4),fill=(227,197,209,255)); d.point((hx,hy-1),fill=(255,240,244,255))
    return c
REDS=[(33,3,17),(43,9,30),(62,8,32),(74,18,51),(80,13,42),(97,18,52),(126,28,69),(136,19,55),(160,22,58),(184,24,59),(230,41,80),(255,92,120),(90,26,66)]
HA=[(30,16,48),(51,32,77),(67,48,92),(94,72,130),(136,116,180)]
import colorsys
VAR=[(0.77,.80,[(43,20,16),(84,40,28),(112,58,36),(150,86,52),(196,130,84)]),
     (0.62,.80,[(74,78,96),(126,132,152),(158,164,184),(192,198,216),(232,236,246)]),
     (0.46,.72,[(20,14,20),(38,28,40),(56,44,60),(84,70,92),(126,110,140)])]
SK={(255,240,244),(243,220,228),(255,179,198)}
def tint(c,v):
    h,sat,ha=v; o=c.copy(); p=c.load(); q=o.load(); W,H=c.size
    for y in range(H):
        for x in range(W):
            t=p[x,y][:3]
            if not p[x,y][3]: continue
            if t in REDS:
                n=sum(p[x+dx,y+dy][:3] in SK for dx in(-1,0,1) for dy in(-1,0,1) if 0<=x+dx<W and 0<=y+dy<H)
                if 34<y<46 and n>=3: continue
                _,s,vv=colorsys.rgb_to_hsv(*[k/255 for k in t]); q[x,y]=tuple(int(k*255) for k in colorsys.hsv_to_rgb(h,s*sat,vv*.86))+(255,)
            elif t in HA and y<46: q[x,y]=ha[HA.index(t)]+(255,)
    return o
party=[]
for n,v in enumerate(VAR):
    fr=[tint(cell(walk,k,84),v) for k in range(8)]+[tint(cheer(f,u),v) for f,u in((0,0),(0,1),(6,1),(6,0))]
    res['fete_%d'%n]=sheet(fr,12,84)
for n,i in res.items(): i.save(D+n+'.png')
def prev(im,z,n):
    if not S: return
    b=Image.new('RGBA',im.size,(70,50,75,255)); b.alpha_composite(im); b.resize((im.width*z,im.height*z),0).convert('RGB').save(S+n)
prev(res['couronnement_roi'],2,'p1.png'); prev(res['couronnement_or_roi'].crop((0,288,1008,432)),2,'p2.png')
pp=Image.new('RGBA',(1008,252))
for n in range(3): pp.paste(res['fete_%d'%n],(0,84*n))
prev(pp,2,'p3.png')
