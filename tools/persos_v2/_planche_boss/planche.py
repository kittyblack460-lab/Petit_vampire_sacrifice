"""Planches de controle (assemblage seulement) : tous les boss a taille reelle, silhouettes, avant/apres, GIF."""
import os, sys, numpy as np
from PIL import Image
P=os.path.dirname(os.path.abspath(__file__)); D=os.path.dirname(P); DC=os.path.dirname(D)+'/decor_v2'; RAC=os.path.dirname(os.path.dirname(os.path.dirname(D)))
sys.path.insert(0,os.path.expanduser('~/.claude/skills/blender-pixel-asset/scripts')); from moonlight import moonlight
im=lambda p: Image.open(p).convert('RGBA')
def nuit(a,k=.7): b=np.asarray(a).astype(float).copy(); b[...,:3]*=k; return Image.fromarray(b.round().astype('uint8'))
SOL=[nuit(im(f'{DC}/{n}/out/{n}.png')) for n in ('tile_parvis','tile_herbe')]; LAMPE=im(f'{DC}/lampadaire/out/lampadaire.png')
V=im(f'{RAC}/Assets/Resources/GothicArt/Characters/Designs/design_v3_attente.png').crop((0,0,84,84))
def plan(n,a): s=im(f'{D}/{n}/out/{n}_{a}.png'); h=s.height; return [s.crop((i*h,0,i*h+h,h)) for i in range(s.width//h)]
def mos(t,w,h):
    o=Image.new('RGBA',(w,h))
    for x in range(0,w,t.width):
        for y in range(0,h,t.height): o.paste(t,(x,y))
    return o
def coller(s,a,x,y): s.alpha_composite(a,(max(0,x),max(0,y)),(max(0,-x),max(0,-y)))
def ombre(s,x,y,r=20):
    Y,X=np.mgrid[0:14,0:2*r]; m=((X-r)/r)**2+((Y-7)/6)**2<1; o=np.zeros((14,2*r,4),'uint8'); o[m]=(10,4,18,110); coller(s,Image.fromarray(o),x-r,y-7)
def pose(s,c,x,y,om=20,lune=False):
    if om: ombre(s,x,y,om)
    if lune: r,k,pad=moonlight(np.asarray(c),1.5); r=Image.fromarray(r); r=r.resize((r.width//k,r.height//k),Image.BOX); coller(s,r,x-r.width//2,y+6+pad-r.height)
    else: coller(s,c,x-c.width//2,y+6-c.height)
B=['boss_fenrir','boss_valen','boss_seraphina','boss_solarius','boss_avatar']
L=[('morgana','vol',1),('varehim','marche',2)]+[(n,'marche',3) for n in B]; A=[('morgana','prepare',3),('varehim','attaque',1)]+[(n,'attaque',i) for n,i in zip(B,(1,1,1,2,2))]
def scene(lune):
    W=1080; s=Image.new('RGBA',(W,560))
    for k,t in enumerate(SOL): s.paste(mos(t,W,280),(0,280*k))
    for k in range(4):
        y=(120,262,400,542)[k]; pose(s,V,45,y,16,lune); x=135
        for n,a,i in (L if k%2==0 else A): pose(s,plan(n,a)[i],x,y,24,lune); x+=128
        coller(s,LAMPE,1040-LAMPE.width//2,y+7-LAMPE.height)
    return s.convert('RGB')
scene(False).save(f'{P}/_planche.png'); s=scene(True); s.save(f'{P}/planche_contour.png')
n=np.asarray(s).astype(float)*(.72,.74,.95); Image.fromarray(n.astype('uint8')).save(f'{P}/planche_assombrie.png'); scene(False).resize((2160,1120),0).save(f'{P}/_planche_x2.png')
s=Image.new('RGB',(1080,300),(124,118,146)); x0=45
for k,l in enumerate((L,A)):
    for (n,a,i),x in zip([None and 0 or ('V','',0)]+l,[45]+[135+128*j for j in range(7)]):
        c=V if n=='V' else plan(n,a)[i]; m=Image.new('RGBA',c.size,(8,4,14,255)); m.putalpha(c.getchannel('A')); s.paste(m,(x-c.width//2,140+150*k+6-c.height),m)
s.resize((2160,600),0).save(f'{P}/silhouettes.png')
# toutes les poses de Morgana
M=[('vol',4),('sort',4),('prepare',4),('eveil',4),('arrivee',4),('moquerie',4),('defaite',4),('touchee',2)]; s=Image.new('RGBA',(8*112,4*112))
for r in range(4): s.paste(mos(SOL[r%2],8*112,112),(0,112*r))
for k,(a,c) in enumerate(M):
    for i,f in enumerate(plan('morgana',a)): coller(s,f,(k%2*4+i)*112,k//2*112)
s.convert('RGB').resize((1792,896),0).save(f'{P}/morgana_poses.png')
# avant / apres a la meme echelle
R=f'{D}/_ref_ennemis'; PPU=dict(morgana=21,varehim=27); s=mos(SOL[0],1000,330)
for k,(n,a,i) in enumerate(L):
    o=im(f'{R}/{n}/walk_1.png'); q=37.5/PPU.get(n,30); o=o.resize((round(o.width*q),round(o.height*q)),0); x=75+140*k; coller(s,o,x-o.width//2,140-o.height); pose(s,plan(n,a)[i],x,310,0)
s.convert('RGB').resize((2000,660),0).save(f'{P}/avant_apres.png')
# GIF
def gif(nom,seq,sol,k=4):
    ims=[];du=[]
    for n,a,rep,ms in seq:
        for f in plan(n,a)*rep:
            b=mos(sol,f.width,f.height); 
            r,z,pad=moonlight(np.asarray(f),1.5); r=Image.fromarray(r); b=b.resize((b.width*z,b.height*z),0); coller(b,r,(b.width-r.width)//2,(b.height-r.height)//2); ims.append(b.convert('RGB')); du.append(ms)
    p=[i.quantize(255) for i in ims]; p[0].save(f'{P}/{nom}.gif',save_all=True,append_images=p[1:],duration=du,loop=0)
for a,ms in (('vol',166),('sort',166),('prepare',170),('eveil',166),('arrivee',166),('moquerie',166),('defaite',260),('touchee',166)): gif('morgana_'+a,[('morgana',a,1,ms)],SOL[0])
for n in ['varehim']+B:
    for a,ms in (('marche',110),('attaque',125)): gif(n+'_'+a,[(n,a,1,ms)],SOL[0 if a=='marche' else 1])
