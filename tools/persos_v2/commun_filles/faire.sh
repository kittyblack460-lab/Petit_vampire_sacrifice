#!/bin/bash
# faire.sh ID... : rend les planches d'une ou plusieurs etudiantes (file d'attente Blender comprise) -> fille_ID/out/fille_ID_ANIM.png
D="$(cd "$(dirname "$0")/.." && pwd)"; K=~/.claude/skills/blender-pixel-asset/scripts
for id in "$@"; do
  o="$D/fille_$id/out"; mkdir -p "$o"
  python3 "$D/../decor_v2/_rendu.py" "$K/make_sprite.sh" "$D/fille_$id/build.py" "$o" || echo "ECHEC $id"
  for e in png gif; do for f in "$o"/*_side.$e; do [ -e "$f" ] && mv "$f" "${f%_side.$e}.$e"; done; done
  sed -i '' 's/_side//g' "$o/sprites.json"
done
