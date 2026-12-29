#!/usr/bin/env bash
# Usage: tools/mini_unity.sh [compile|test|build|build_linux|build_windows|build_win8_portable]
# Demo sur la map v2 : tools/mini_unity.sh morgana_demo v2
# MacBook = source, Mac mini = execution. Unity tourne sur une copie jetable.
# Config hors Git : ~/.config/crimsoncampus/config.json
#   { "user":"maxime", "host":"Macmini-de-Maxime.local", "hostKeyAlias":"192.168.1.20",
#     "fastHost":"10.77.0.2", "t7":"/Volumes/T7", "unity":"/Applications/Unity/Hub/Editor/<ver>/Unity.app/Contents/MacOS/Unity" }
set -euo pipefail
MODE="${1:-compile}"
EXTRA=""; [ "${2:-}" = "v2" ] && EXTRA="-mapV2"   # demos sur la map v2
CFG="$HOME/.config/crimsoncampus/config.json"
[ -f "$CFG" ] || { echo "Config manquante: $CFG"; exit 2; }
j() { /usr/bin/plutil -extract "$1" raw -o - "$CFG"; }
USER_=$(j user); HOST=$(j host); ALIAS=$(j hostKeyAlias); FAST=$(j fastHost); T7=$(j t7); UNITY=$(j unity)

# StrictHostKeyChecking conserve : jamais d'acceptation automatique.
SSHO=(-o BatchMode=yes -o ConnectTimeout=6 -o StrictHostKeyChecking=yes -o HostKeyAlias="$ALIAS" -i "$HOME/.ssh/mini_ed25519" -o IdentitiesOnly=yes)
TARGET="$HOST"
if [ -n "$FAST" ] && ping -c1 -t2 "$FAST" >/dev/null 2>&1; then TARGET="$FAST"; fi   # pont Thunderbolt si dispo
SSH="ssh ${SSHO[*]} $USER_@$TARGET"
$SSH hostname || { echo "SSH impossible (cle d'hote inconnue/modifiee ? mini eteint ?)"; exit 3; }

# T7 : s'arreter s'il est absent (pas de repli sur le disque interne)
$SSH "test -d '$T7' && touch '$T7/.w' && rm '$T7/.w'" || { echo "T7 absent/verrouille"; exit 4; }

ID="run_$(date +%H%M%S)_$$"
COPY="/tmp/cc_$ID"                       # chemin court (socket Unity <= 104 car.)
OUT="$T7/CrimsonCampus/$ID"
$SSH "mkdir -p '$COPY' '$OUT'"
rsync -az --delete -e "ssh ${SSHO[*]}" \
  --exclude Library --exclude Temp --exclude Builds --exclude .git --exclude .local --exclude /VERSION \
  ./ "$USER_@$TARGET:$COPY/"

case "$MODE" in
  compile) METHOD="CrimsonCI.Compile"; Q="-quit" ;;
  test)    METHOD="CrimsonCI.RunSmokeTest"; Q="" ;;
  demo)    METHOD="CrimsonCI.RecordTreeClimbDemo"; Q="" ;;
  ascension_demo) METHOD="CrimsonCI.RecordAscensionDemo"; Q="" ;;
  superpowers_demo) METHOD="CrimsonCI.RecordSuperPowersDemo"; Q="" ;;
  landing_demo) METHOD="CrimsonCI.RecordLandingDemo"; Q="" ;;
  splash_demo) METHOD="CrimsonCI.RecordSplashDemo"; Q="-quit" ;;
  spider_demo) METHOD="CrimsonCI.RecordSpiderDemo"; Q="-quit" ;;
  aura_showcase) METHOD="CrimsonCI.RecordAuraShowcase"; Q="" ;;
  gameover_demo) METHOD="CrimsonCI.RecordGameOverDemo"; Q="" ;;
  morgana_demo) METHOD="CrimsonCI.RecordMorganaDemo"; Q="" ;;
  dash_demo) METHOD="CrimsonCI.RecordBatDashDemo"; Q="" ;;
  loups_demo) METHOD="CrimsonCI.RecordWolfDemo"; Q="" ;;
  varehim_portal_demo) METHOD="CrimsonCI.RecordVarehimPortalDemo"; Q="" ;;
  crowd_demo) METHOD="CrimsonCI.RecordCrowdDemo"; Q="" ;;
  polish_capture) METHOD="CrimsonCI.CapturePolish"; Q="" ;;
  bloodrain_capture) METHOD="CrimsonCI.CaptureBloodRain"; Q="" ;;
  mapv2_capture) METHOD="CrimsonCI.CaptureMapV2"; Q="" ;;
  mapv2_wind) METHOD="CrimsonCI.CaptureMapV2Wind"; Q="" ;;
  monsters_export) METHOD="CrimsonCI.ExportMonsterSprites"; Q="-quit" ;;
  audit_capture) METHOD="CrimsonCI.ExportTop20Audit"; Q="-quit" ;;
  wardrobe_preview) METHOD="CrimsonCI.ExportWardrobePreview"; Q="-quit" ;;
  build)   METHOD="CrimsonCI.BuildMac"; Q="-quit" ;;
  build_linux|steamdeck) METHOD="CrimsonCI.BuildLinux"; Q="-quit" ;;
  build_windows|proton)  METHOD="CrimsonCI.BuildWindows"; Q="-quit" ;;
  build_win8_exe|build_win8|win8_exe)
    METHOD="CrimsonCI.BuildWindows8Portable"; Q="-quit"
    # Selectionner automatiquement Unity 2021.3 LTS (compatible Windows 7 SP1 / 8 / 8.1 natif)
    WIN8_UNITY=$($SSH 'setopt NULL_GLOB 2>/dev/null || true; for u in "$HOME"/Unity/Unity-2021.3*/Unity.app/Contents/MacOS/Unity /Applications/Unity/Hub/Editor/2021.3*/Unity.app/Contents/MacOS/Unity /Applications/Unity/Unity-2021.3*/Unity.app/Contents/MacOS/Unity; do [ -x "$u" ] || continue; d="$(dirname "$(dirname "$(dirname "$(dirname "$u")")")")"; if [ -d "$d/PlaybackEngines/WindowsStandaloneSupport" ]; then echo "$u"; break; fi; done')
    if [ -z "$WIN8_UNITY" ]; then echo "Unity 2021.3 LTS + WindowsStandaloneSupport introuvable sur le Mac mini"; exit 6; fi
    UNITY="$WIN8_UNITY"
    ;;
  build_win8_portable|build_webgl|win8)
    METHOD="CrimsonCI.BuildWebGL"; Q="-quit"
    # Selectionner automatiquement l'editeur Unity equipe du module WebGLSupport sur le Mac mini
    WEBGL_UNITY=$($SSH 'setopt NULL_GLOB 2>/dev/null || true; for u in "'"$UNITY"'" /Applications/Unity/Hub/Editor/*/Unity.app/Contents/MacOS/Unity /Applications/Unity/*/Unity.app/Contents/MacOS/Unity; do [ -x "$u" ] || continue; d="$(dirname "$(dirname "$(dirname "$(dirname "$u")")")")"; if [ -d "$d/PlaybackEngines/WebGLSupport" ]; then echo "$u"; break; fi; done')
    if [ -n "$WEBGL_UNITY" ]; then UNITY="$WEBGL_UNITY"; fi
    ;;
  *) echo "Mode inconnu: $MODE (attendu: compile|test|build|build_linux|build_windows|build_win8_portable)"; exit 5 ;;
esac
set +e
$SSH "'$UNITY' -batchmode $Q -projectPath '$COPY' -executeMethod $METHOD -logFile '$OUT/unity.log' -buildOutput '$OUT' $EXTRA"
RC=$?
set -e

mkdir -p Builds/mini_$ID
$SSH "tar -C '$OUT' -cf - ." | tar -xf - -C "Builds/mini_$ID"
$SSH "rm -rf '$COPY'"
echo "Code sortie: $RC  Journal: Builds/mini_$ID/unity.log"
grep -m1 "error CS" "Builds/mini_$ID/unity.log" || echo "(aucune erreur CS)"
exit $RC
