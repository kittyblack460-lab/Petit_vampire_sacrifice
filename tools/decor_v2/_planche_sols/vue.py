"""vue.py sortie zoom fichier... : pose les images cote a cote sur un fond de parvis, d'allee ou d'herbe (controle)."""
import sys; from PIL import Image
D=__file__.rsplit('/_planche',1)[0]
def fond(n,w,h):
    t=Image.open(f'{D}/{n}/out/{n}.png').convert('RGBA'); o=Image.new('RGBA',(w,h))
    for x in range(0,w,300):
        for y in range(0,h,300): o.paste(t,(x,y))
    return o
if __name__=='__main__':
    ims=[Image.open(f).convert('RGBA') for f in sys.argv[4:]]; o=fond(sys.argv[3],max(i.width for i in ims),sum(i.height for i in ims)); y=0
    for i in ims: o.alpha_composite(i,(0,y)); y+=i.height
    z=int(sys.argv[2]); o.convert('RGB').resize((o.width*z,o.height*z),0).save(sys.argv[1])
