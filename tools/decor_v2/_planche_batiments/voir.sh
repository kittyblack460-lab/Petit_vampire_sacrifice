#!/bin/bash
# voir.sh NOM : lance un batiment puis l'agrandit deux fois, en nuit (x0,7)
D=$(cd "$(dirname "$0")/.." && pwd); python3 $D/_rendu.py ~/.claude/skills/blender-pixel-asset/scripts/make_sprite.sh $D/$1/build.py $D/$1/out || exit 1
python3 - $D/$1/out/$1.png $D/$1/out/_vue.png <<'P'
import sys; from PIL import Image; import numpy as np
a=Image.open(sys.argv[1]).convert('RGBA'); b=Image.new('RGBA',a.size,(38,58,54,255)); b.alpha_composite(a); b=b.convert('RGB').resize((a.width*2,a.height*2),0); b.save(sys.argv[2])
P
