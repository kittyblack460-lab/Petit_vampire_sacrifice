#!/usr/bin/env bash
# Lanceur SteamOS / Steam Deck (LCD & OLED HDR) pour Vampire Ascension (Crimson Campus)
set -euo pipefail
DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"

# Evite la minimisation lors du menu STEAM / Quick Access
export SDL_VIDEO_MINIMIZE_ON_FOCUS_LOSS=0

# Active la couche WSI HDR Vulkan sous Gamescope (Steam Deck OLED 90 Hz / HDR 1000 nits)
export ENABLE_HDR_WSI="${ENABLE_HDR_WSI:-1}"

chmod +x "$DIR/VampireAscension.x86_64" 2>/dev/null || true

# Sous Gamescope (Mode Jeu SteamOS), privilegie Vulkan pour HDR + latence minimale,
# sauf si l'utilisateur a deja passe un flag graphique explicite.
EXTRA_ARGS=()
if [[ -n "${GAMESCOPE_WAYLAND_DISPLAY:-}" ]]; then
  has_gfx_flag=0
  for arg in "$@"; do
    case "$arg" in
      -force-vulkan|-force-glcore*|-force-opengl) has_gfx_flag=1 ;;
    esac
  done
  if [[ "$has_gfx_flag" -eq 0 ]]; then
    EXTRA_ARGS+=("-force-vulkan")
  fi
fi

exec "$DIR/VampireAscension.x86_64" "${EXTRA_ARGS[@]}" "$@"
