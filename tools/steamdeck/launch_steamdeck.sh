#!/usr/bin/env bash
# Lanceur SteamOS / Steam Deck pour Vampire Ascension (Crimson Campus)
set -euo pipefail
DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
export SDL_VIDEO_MINIMIZE_ON_FOCUS_LOSS=0
chmod +x "$DIR/VampireAscension.x86_64" 2>/dev/null || true
exec "$DIR/VampireAscension.x86_64" "$@"
