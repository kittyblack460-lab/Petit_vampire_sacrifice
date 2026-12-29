#!/bin/bash
# faire.sh NOM ["marche:0,3 attaque:1"]  -> rendu par la file d'attente puis planches <nom>_<anim>.png (2e argument : essai rapide, a part)
D="$(cd "$(dirname "$0")/.." && pwd)"; N="$1"; [ -n "$2" ] && export SEUL="$2"; O="$D/$N/out"; [ -n "$2" ] && O="$D/_planche_ennemis/essai/$N"; mkdir -p "$O"
python3 "$D/../decor_v2/_rendu.py" ~/.claude/skills/blender-pixel-asset/scripts/make_sprite.sh "$D/$N/build.py" "$O" || exit 1
rm -rf "$O/raw"; [ -n "$2" ] || for f in "$O/${N}"_*_side*.png "$O/${N}"_*_side.gif; do [ -f "$f" ] && mv "$f" "${f/_side/}"; done; true
