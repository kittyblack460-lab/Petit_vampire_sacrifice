"""Empaqueter les rendus Blender allumes et eteints sur une texture partagee."""
from PIL import Image
from math import hypot

flames = Image.open('arrow/arrow_idle_side.png').convert('RGBA')
shafts = Image.open('shafts/shafts_idle_side.png').convert('RGBA')
assert flames.size == (256,40) and shafts.size == (120,60)
sheet = Image.new('RGBA',(300,120))
preview = []
for i in range(5):
    cell = Image.new('RGBA',(60,60))
    if i < 4:
        # Halo precalcule, rien a generer en vol. La pointe regarde vers +X.
        for x in range(60):
            for y in range(60):
                r = hypot(x-35,y-29.5) / (24 + (i % 2))
                cell.putpixel((x,y),(255,88,10,round(210*max(0,1-r*r)**2)))
        cell.alpha_composite(flames.crop((64*i,0,64*i+64,40)), (1,10))
    for k in range(2):
        frame = Image.alpha_composite(cell, shafts.crop((60*k,0,60*k+60,60)))
        sheet.paste(frame,(60*i,60*k))
    if i < 4:
        pair = sheet.crop((60*i,0,60*i+60,120))
        scene = Image.new('RGB',(60,120),'#180F25')
        scene.paste(pair,(0,0),pair)
        preview.append(scene.resize((240,480),Image.Resampling.NEAREST))
sheet.save('hunter_fire.png')
preview[0].save('fleches.gif',save_all=True,append_images=preview[1:],duration=80,loop=0)
for k in range(2):
    sheet.crop((0,k*60,240,k*60+60)).save('arrow/flight_%d.png'%k)
