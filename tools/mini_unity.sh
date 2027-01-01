#!/usr/bin/env bash
# Usage: tools/mini_unity.sh [compile|test|build|build_linux|build_windows|build_android|build_ios|test_mobile|build_win8_portable]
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

echo "Sortie sur le Mac mini : $OUT"
case "$MODE" in
  build_android|build_ios)
    METHOD="CrimsonCI.BuildMobile"; Q="-quit"
    MOBILE_UNITY=$($SSH 'echo "$HOME/Unity/CrimsonMobile-6000.3.0f1/Unity.app/Contents/MacOS/Unity"')
    if $SSH "test -x '$MOBILE_UNITY'"; then UNITY="$MOBILE_UNITY"; fi
    if [ "$MODE" = build_android ]; then PLATFORM=Android; else PLATFORM=iOS; fi
    VERSION_NUMBER=$(tr -cd '0-9.' < VERSION)
    EXTRA="-buildTarget $PLATFORM -gameVersion $VERSION_NUMBER"
    if [ "$MODE" = build_ios ] && [ "${IOS_SIMULATOR:-0}" = 1 ]; then
      EXTRA="$EXTRA -mobileSDK simulator"
      VERIFY_IOS=1
    fi
    MINI_ONLY=1
    ;;
  test_mobile) METHOD="CrimsonCI.RunMobileTest"; Q=""; MINI_ONLY=1 ;;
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
  *) echo "Mode inconnu: $MODE (attendu: compile|test|build|build_linux|build_windows|build_android|build_ios|test_mobile|build_win8_portable)"; exit 5 ;;
esac
BUILD_OUT="$OUT"
if [ "$MODE" = build_ios ] && [ "${IOS_SIMULATOR:-0}" = 1 ]; then BUILD_OUT="$COPY/Builds"; fi
set +e
$SSH "'$UNITY' -batchmode $Q -projectPath '$COPY' -executeMethod $METHOD -logFile '$OUT/unity.log' -buildOutput '$BUILD_OUT' $EXTRA"
RC=$?
set -e
if [ "$MODE" = build_ios ] && [ "$RC" = 0 ]; then
  $SSH "python3 '$COPY/tools/ios_scene.py' '$BUILD_OUT/iOS'" || RC=$?
fi

# Verification native facultative sur le mini. Garder l'export Unity propre et
# utiliser sa copie temporaire pour les caches IL2CPP et les intermediaires Xcode.
if [ "$MODE" = build_ios ] && [ "${VERIFY_IOS:-0}" = 1 ] && [ "$RC" = 0 ]; then
  echo "Verification Xcode sur le Mac mini : $OUT/xcodebuild.log"
  DESTINATION="generic/platform=iOS"; SDK=iphoneos; ARTIFACT=Unsigned
  if [ "${IOS_SIMULATOR:-0}" = 1 ]; then
    DESTINATION="generic/platform=iOS Simulator"; SDK=iphonesimulator; ARTIFACT=Simulator
  fi
  $SSH "set -e
    if [ '$SDK' = iphonesimulator ]; then
      mv '$BUILD_OUT/iOS' '$COPY/ios-check'
    else
      cp -R '$OUT/iOS' '$COPY/ios-check'
    fi
    cd '$COPY/ios-check'
    xcodebuild -project Unity-iPhone.xcodeproj -scheme Unity-iPhone -configuration Release \
      -destination '$DESTINATION' -sdk '$SDK' -derivedDataPath '$COPY/DerivedData' -jobs 4 \
      CODE_SIGNING_ALLOWED=NO CODE_SIGNING_REQUIRED=NO build > '$OUT/xcodebuild.log' 2>&1
    mkdir -p '$OUT/$ARTIFACT'
    cp -R '$COPY/DerivedData/Build/Products/Release-$SDK/'*.app '$OUT/$ARTIFACT/'
    tail -4 '$OUT/xcodebuild.log'" || RC=$?
  if [ "$RC" != 0 ]; then
    $SSH "if test -f '$OUT/xcodebuild.log'; then grep -E 'error:|BUILD FAILED' '$OUT/xcodebuild.log' | tail -15; fi"
  fi
fi

if [ "${MINI_ONLY:-0}" = 1 ]; then
  $SSH "rm -rf '$COPY'"
  echo "Code sortie: $RC  Journal sur le Mac mini: $OUT/unity.log"
  if [ "$RC" -ne 0 ]; then
    $SSH "grep -iE 'error CS|exception|failed|error:' '$OUT/unity.log' | tail -25; tail -12 '$OUT/unity.log'"
  fi
  if [ "$MODE" = test ] && [ "$RC" = 0 ]; then $SSH "cat '$OUT/report.json'"; fi
  if [ "$MODE" = test_mobile ] && [ "$RC" = 0 ]; then $SSH "cat '$OUT/touch.json'"; fi
  exit "$RC"
fi

mkdir -p Builds/mini_$ID
$SSH "tar -C '$OUT' -cf - ." | tar -xf - -C "Builds/mini_$ID"
$SSH "rm -rf '$COPY'"
echo "Code sortie: $RC  Journal: Builds/mini_$ID/unity.log"
grep -m1 "error CS" "Builds/mini_$ID/unity.log" || echo "(aucune erreur CS)"
exit $RC
