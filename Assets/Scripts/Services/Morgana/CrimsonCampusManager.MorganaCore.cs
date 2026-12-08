using System;
using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // ANTAGONISTE PRINCIPALE : MORGANA, SOUVERAINE DE L'ECLIPSE
        // - 3 apparitions sarcastiques en personne (25%, 50%, 75%) sur Map Principale
        // - Duel final multi-phases a 100% (10T Sang) sur Map Principale (~1 min, 6 Sceaux)
        //   et sur Cartes New Game+ (~2 min, 12 Sceaux, identites thematiques)
        // =====================================================================
        private enum MorganaMode
        {
            Inactive = 0,
            CampusTaunt = 1,
            DuelIntro = 2,
            DuelActive = 3,
            PhaseTransition = 4,
            DuelDefeat = 5
        }

        private sealed class MorganaOrb
        {
            public GameObject Go;
            public SpriteRenderer Sr;
            public Vector2 Pos;
            public Vector2 Vel;
            public float LifeLeft;
            public float HitRadius;
            public bool IsLance;
            public Color BaseColor;
        }

        private sealed class MorganaCurseCircle
        {
            public GameObject Go;
            public SpriteRenderer Sr;
            public GameObject InnerGo;
            public SpriteRenderer InnerSr;
            public Vector2 Pos;
            public float Elapsed;
            public float WarningDuration;
            public float ActiveDuration;
            public float Radius;
            public bool Detonated;
            public bool HitPlayer;
            public bool IsComet;
        }

        private sealed class MorganaBloodStrikeFx
        {
            public GameObject BeamGo;
            public SpriteRenderer BeamSr;
            public Vector2 StartPos;
            public Vector2 EndPos;
            public float Elapsed;
            public float Duration;
            public Color StartCol;
            public Color EndCol;
        }

        private sealed class MorganaEclipseBeam
        {
            public GameObject Go;
            public SpriteRenderer Sr;
            public GameObject CoreGo;
            public SpriteRenderer CoreSr;
            public float BaseAngle;
            public float AngularSpeed;
            public float Length;
            public float Width;
            public float Elapsed;
            public float WarnDuration;
            public float ActiveDuration;
            public float HitCooldown;
        }

        private sealed class MorganaMirage
        {
            public GameObject Go;
            public SpriteRenderer Sr;
            public GameObject AuraGo;
            public SpriteRenderer AuraSr;
            public Vector2 Pos;
            public float LifeLeft;
            public float FireCooldown;
            public int Index;
        }

        private sealed class MorganaShockwave
        {
            public GameObject Go;
            public SpriteRenderer Sr;
            public Vector2 Center;
            public float CurrentRadius;
            public float MaxRadius;
            public float Speed;
            public bool HitPlayer;
        }

        private const int MorganaDefaultNormalSeals = 6;
        private const int MorganaDefaultNgPlusSeals = 12;
        private const float MorganaTauntArriveSec = 0.55f;
        private const float MorganaTauntCastSec = 1.55f;
        private const float MorganaTauntHoldSec = 4.35f;
        private const float MorganaTauntTotalSec = 5.05f;
        private const float MorganaDuelIntroSec = 10.00f;
        private const float MorganaPhase2TransSec = 2.20f;
        private const float MorganaPhase3TransSec = 2.50f;
        private const float MorganaDuelDefeatSec = 2.80f;
        private const float MorganaFreezeResistSec = 1.80f;

        private static readonly float[] MorganaTauntThresholds = { 0.25f, 0.50f, 0.75f };

        private MorganaMode _morganaMode = MorganaMode.Inactive;
        private GameObject _morganaAntagGo;
        private SpriteRenderer _morganaAntagSr;
        private SpriteRenderer _morganaContrastHaloSr;
        private GameObject _morganaPortalGo;
        private SpriteRenderer _morganaPortalSr;
        private GameObject _morganaAntagAuraGo;
        private SpriteRenderer _morganaAntagAuraSr;
        private GameObject _morganaTeleportMarkerGo;
        private SpriteRenderer _morganaTeleportMarkerSr;

        private readonly List<GameObject> _morganaCrystalGos = new List<GameObject>();
        private readonly List<SpriteRenderer> _morganaCrystalSrs = new List<SpriteRenderer>();
        private readonly List<MorganaOrb> _morganaOrbs = new List<MorganaOrb>();
        private readonly List<MorganaCurseCircle> _morganaCurseCircles = new List<MorganaCurseCircle>();
        private readonly List<MorganaBloodStrikeFx> _morganaStrikeBeams = new List<MorganaBloodStrikeFx>();
        private readonly List<MorganaEclipseBeam> _morganaEclipseBeams = new List<MorganaEclipseBeam>();
        private readonly List<MorganaMirage> _morganaMirages = new List<MorganaMirage>();
        private readonly List<MorganaShockwave> _morganaShockwaves = new List<MorganaShockwave>();

        private Vector2 _morganaPos;
        private Vector2 _morganaLastKnownPlayerPos;
        private float _morganaAnimT;
        private int _morganaAnimFrame;
        private float _morganaModeElapsed;
        private int _morganaActiveTauntStage;
        private bool _morganaTauntSummoned;

        // Etat du Duel Final de Rituel (Normal vs NG+)
        private bool _morganaIsNgPlusDuel;
        private NgPlusScenarioKind _morganaThemeScenario = NgPlusScenarioKind.VarehimAltar;
        private int _morganaShieldMaxSeals = MorganaDefaultNormalSeals;
        private int _morganaShieldSeals = MorganaDefaultNormalSeals;
        private int _morganaDuelPhase = 1; // 1, 2, 3
        private int _morganaTargetPhase = 1;
        private float _morganaTransitionDuration = MorganaPhase2TransSec;
        private bool _morganaTransitionBurstDone;
        private float _morganaHitFlashTimer;
        private float _morganaStunTimer;
        private int _morganaCounterStacks;
        private float _morganaOrbitAngle;
        private float _morganaOrbCooldown;
        private float _morganaCurseCooldown;
        private float _morganaTeleportCooldown;
        private float _morganaTeleportTelegraphLeft;
        private Vector2 _morganaTeleportTarget;
        private float _morganaBeamCooldown;
        private float _morganaMirageCooldown;
        private float _morganaSoulStealCooldown;
        private float _morganaLanceStormCooldown;
        private float _morganaLanceSecondWaveLeft;
        private float _morganaLanceWaveAngleOffset;
        private float _morganaCometCooldown;
        private int _morganaCometBurstRemaining;
        private float _morganaCometBurstTimer;
        private float _morganaShockwaveCooldown;
        private float _morganaCastPoseTimer;
        private float _morganaFreezeElapsed;
        private bool _morganaFreezeBroken;
        private float _morganaGodModeKnockCd;
        private float _morganaAltarDenyToastCd;
        private float _morganaCameraZoomBlend;
        private float _morganaEclipseBlend;

        // Dialogue sarcastique affiche dans le bandeau HUD
        private string _morganaDialogueText = "";
        private string _morganaDialogueSub = "";
        private float _morganaDialogueTimer;
        private float _morganaDialogueDuration;
        private bool _morganaDialogueFurious;

        // Carte-titre plein ecran BOSS FINAL & Bannieres Phase II / III
        private string _morganaBannerKicker = "";
        private string _morganaBannerTitle = "";
        private string _morganaBannerSub = "";
        private float _morganaBannerTimer;
        private float _morganaBannerDuration = 1f;
        private int _morganaBannerPhase = 1;

        private bool IsMorganaVisibleInWorld()
        {
            return _morganaMode != MorganaMode.Inactive && _morganaAntagGo != null;
        }

        private bool IsMorganaDuelActive()
        {
            return _morganaMode == MorganaMode.DuelIntro
                || _morganaMode == MorganaMode.DuelActive
                || _morganaMode == MorganaMode.PhaseTransition
                || _morganaMode == MorganaMode.DuelDefeat;
        }

        private bool IsMorganaBlockingVictory()
        {
            return IsMorganaDuelActive() || (_state != null && _state.morganaFinalDuelPending && !_state.eternalNightAchieved);
        }

        private float CalcMorganaProximity01(float bloodGoalProgress01)
        {
            if (IsMorganaDuelActive()) return 1f;
            float tauntFloor = _state != null ? Mathf.Clamp01(_state.morganaTauntStage * 0.24f) : 0f;
            float tauntSpike = _morganaMode == MorganaMode.CampusTaunt ? 0.35f : 0f;
            return Mathf.Clamp01(Mathf.Max(bloodGoalProgress01, tauntFloor) + tauntSpike);
        }

        private int GetMorganaMinRitualFollowers()
        {
            int maxGirls = GetMaxRoamingGirls();
            if (_morganaIsNgPlusDuel)
                return Mathf.Clamp(Mathf.RoundToInt(maxGirls * 0.13f), 6, 13);
            return Mathf.Clamp(Mathf.RoundToInt(maxGirls * 0.11f), 5, 11);
        }

        private int GetMorganaCritRitualFollowers()
        {
            return Mathf.Max(GetMorganaMinRitualFollowers() + 3, Mathf.RoundToInt(GetMorganaMinRitualFollowers() * 1.65f));
        }

        private int GetMorganaEffectiveRitualFollowers()
        {
            return GetTotalGirls() + _morganaCounterStacks * 4;
        }

        private bool IsAltarBlockedByMorgana()
        {
            if (!IsMorganaDuelActive()) return false;
            if (_morganaMode != MorganaMode.DuelActive) return true;
            if (IsAltarSealedByMorganaAnchors()) return true;
            if (GetMorganaEffectiveRitualFollowers() < GetMorganaMinRitualFollowers()) return true;
            return false;
        }

        private void NotifyAltarBlockedByMorgana()
        {
            if (!IsMorganaDuelActive() || _morganaAltarDenyToastCd > 0f) return;
            _morganaAltarDenyToastCd = 1.15f;
            _audio?.Play("altar_sealed_deny");

            if (_morganaMode == MorganaMode.DuelIntro || _morganaMode == MorganaMode.PhaseTransition)
            {
                SpawnFloatLabel(
                    _playerPos + Vector2.up * 1.85f,
                    CrimsonLoc.Pick("MORGANA INVULNERABLE !", "MORGANA INVULNERABLE!", "MORGANA INVULNERABLE!"),
                    GameCatalog.Hex("#d8b4fe"));
                return;
            }

            int anchors = CountActiveMorganaAnchors();
            if (anchors > 0 || _morganaAltarSealed)
            {
                SpawnFloatLabel(
                    _playerPos + Vector2.up * 1.85f,
                    CrimsonLoc.Pick($"AUTEL SCELLE : BRISE {anchors} ANCRE(S) !", $"ALTAR SEALED: BREAK {anchors} ANCHOR(S)!", $"ALTAR SELLADO: ROMPE {anchors} ANCLA(S)!"),
                    GameCatalog.Hex("#fde047"));
                ShowToast(CrimsonLoc.Pick(
                    $"Autel scelle ! Brise les {anchors} Ancre(s) d'Eclipse (Bat Dash, Onde <= 7.5u ou 0.55s dedans) !",
                    $"Altar sealed! Shatter the {anchors} Eclipse Anchor(s) (Bat Dash, Wave <= 7.5u, or stand 0.55s)!",
                    $"Altar sellado! Rompe {anchors} Ancla(s) de Eclipse (Bat Dash, Onda <= 7.5u o 0.55s dentro)!"));
                return;
            }

            int have = GetMorganaEffectiveRitualFollowers();
            int need = GetMorganaMinRitualFollowers();
            SpawnFloatLabel(
                _playerPos + Vector2.up * 1.85f,
                CrimsonLoc.Pick($"CORTEGE REQUIS : {have} / {need}", $"COVEN REQUIRED: {have} / {need}", $"SEQUITO REQUERIDO: {have} / {need}"),
                GameCatalog.Hex("#fb7185"));
            ShowToast(CrimsonLoc.Pick(
                $"Il faut au moins {need} fideles ({have}/{need}) pour percer le Bouclier Lunaire de Morgana !",
                $"You need at least {need} followers ({have}/{need}) to pierce Morgana's Lunar Shield!",
                $"Necesitas al menos {need} fieles ({have}/{need}) para atravesar el Escudo Lunar de Morgana!"));
        }

        private void GetMorganaThemeColors(out Color primary, out Color secondary, out Color accent)
        {
            if (!_morganaIsNgPlusDuel || _morganaThemeScenario == NgPlusScenarioKind.VarehimAltar)
            {
                primary = GameCatalog.Hex("#a855f7");
                secondary = GameCatalog.Hex("#ef1d42");
                accent = GameCatalog.Hex("#fde047");
                return;
            }
            if (_morganaThemeScenario == NgPlusScenarioKind.HolyFountains)
            {
                primary = GameCatalog.Hex("#38bdf8");
                secondary = GameCatalog.Hex("#9333ea");
                accent = GameCatalog.Hex("#e0f2fe");
                return;
            }
            if (_morganaThemeScenario == NgPlusScenarioKind.HunterSpikes)
            {
                primary = GameCatalog.Hex("#e11d48");
                secondary = GameCatalog.Hex("#7e22ce");
                accent = GameCatalog.Hex("#fda4af");
                return;
            }
            // Ballroom (SolarRays)
            primary = GameCatalog.Hex("#f59e0b");
            secondary = GameCatalog.Hex("#ef1d42");
            accent = GameCatalog.Hex("#fef08a");
        }

        private string GetMorganaBossTitle()
        {
            if (!_morganaIsNgPlusDuel || _morganaThemeScenario == NgPlusScenarioKind.VarehimAltar)
                return CrimsonLoc.Pick("MORGANA, SOUVERAINE DE L'ECLIPSE", "MORGANA, SOVEREIGN OF THE ECLIPSE", "MORGANA, SOBERANA DEL ECLIPSE");
            if (_morganaThemeScenario == NgPlusScenarioKind.HolyFountains)
                return CrimsonLoc.Pick("MORGANA, GARDIENNE DES FONTAINES", "MORGANA, WARDEN OF THE FOUNTAINS", "MORGANA, GUARDIANA DE LAS FUENTES");
            if (_morganaThemeScenario == NgPlusScenarioKind.HunterSpikes)
                return CrimsonLoc.Pick("MORGANA, MAITRESSE DES RONCES", "MORGANA, MISTRESS OF THORNS", "MORGANA, SENORA DE LAS ESPINAS");
            return CrimsonLoc.Pick("MORGANA, AVATAR DE L'AUBE", "MORGANA, AVATAR OF DAWN", "MORGANA, AVATAR DEL ALBA");
        }

        private string GetMorganaPhaseName(int phase)
        {
            if (phase >= 3)
                return CrimsonLoc.Pick("PHASE III - ECLIPSE TOTALE", "PHASE III - TOTAL ECLIPSE", "FASE III - ECLIPSE TOTAL");
            if (phase == 2)
                return CrimsonLoc.Pick("PHASE II - FUREUR DE LA LUNE NOIRE", "PHASE II - BLACK MOON FURY", "FASE II - FURIA DE LA LUNA NEGRA");
            return CrimsonLoc.Pick("PHASE I - LA SORCIERE DE L'OMBRE", "PHASE I - WITCH OF SHADOWS", "FASE I - LA BRUJA DE LAS SOMBRAS");
        }

        private float GetMorganaMusicIntensityFloor()
        {
            if (!IsMorganaDuelActive()) return 0f;
            if (_morganaMode == MorganaMode.DuelDefeat) return 0.78f;
            if (_morganaDuelPhase >= 3 || (_morganaMode == MorganaMode.PhaseTransition && _morganaTargetPhase >= 3)) return 1.00f;
            if (_morganaDuelPhase == 2 || (_morganaMode == MorganaMode.PhaseTransition && _morganaTargetPhase == 2)) return 0.90f;
            return 0.78f;
        }

        private float GetMorganaCameraZoomFactor()
        {
            float targetOffset = 0f;
            if (IsMorganaDuelActive())
            {
                if (_morganaMode == MorganaMode.DuelIntro)
                    targetOffset = GetMorganaIntroCameraZoomOffset();
                else if (_morganaMode == MorganaMode.PhaseTransition)
                    targetOffset = 0.072f;
                else if (_morganaMode == MorganaMode.DuelDefeat)
                    targetOffset = 0.04f;
                else
                    targetOffset = 0.16f;
            }
            float udt = Mathf.Min(0.06f, Time.unscaledDeltaTime);
            _morganaCameraZoomBlend = Mathf.Lerp(_morganaCameraZoomBlend, targetOffset, Mathf.Min(1f, udt * 4.5f));
            if (Mathf.Abs(_morganaCameraZoomBlend - targetOffset) < 0.002f) _morganaCameraZoomBlend = targetOffset;
            return 1f + _morganaCameraZoomBlend;
        }

        private Vector2 GetMorganaCameraFocusPos(Vector2 defaultPos)
        {
            if (!IsMorganaDuelActive()) return defaultPos;
            if (_morganaMode == MorganaMode.DuelIntro)
                return GetMorganaIntroCameraFocusPos(defaultPos);
            if (_morganaMode == MorganaMode.PhaseTransition)
            {
                float t = Mathf.Clamp01(_morganaModeElapsed / Mathf.Max(0.1f, _morganaTransitionDuration));
                float focusW = t < 0.75f ? EaseOutCubic(Mathf.Clamp01(t / 0.24f)) : (1f - EaseOutCubic((t - 0.75f) / 0.25f));
                return Vector2.Lerp(defaultPos, _morganaPos, focusW * 0.75f);
            }
            if (_morganaMode == MorganaMode.DuelDefeat)
            {
                return Vector2.Lerp(defaultPos, _morganaPos, 0.65f);
            }
            return defaultPos;
        }

        private void GetMorganaEclipseOverlayInfo(out int phase, out float intensity, out Color tint)
        {
            GetMorganaThemeColors(out Color primary, out Color secondary, out _);
            if (!IsMorganaDuelActive())
            {
                phase = 0;
                intensity = 0f;
                tint = primary;
                return;
            }
            int activeP = _morganaMode == MorganaMode.PhaseTransition ? _morganaTargetPhase : _morganaDuelPhase;
            phase = Mathf.Clamp(activeP, 1, 3);
            intensity = _morganaEclipseBlend;
            tint = phase >= 3 ? Color.Lerp(primary, secondary, 0.68f) : (phase == 2 ? Color.Lerp(primary, secondary, 0.32f) : primary);
        }

        private void ShowMorganaBanner(string kicker, string title, string sub, float duration, int phase)
        {
            _morganaBannerKicker = kicker ?? "";
            _morganaBannerTitle = title ?? "";
            _morganaBannerSub = sub ?? "";
            _morganaBannerDuration = Mathf.Max(1.2f, duration);
            _morganaBannerTimer = _morganaBannerDuration;
            _morganaBannerPhase = Mathf.Clamp(phase, 1, 3);
        }

        private void InitMorganaAntagonist()
        {
            ResetMorganaAntagonistState();
            if (_state != null && _state.morganaFinalDuelPending && !_state.eternalNightAchieved && !_isDead)
            {
                // Si la partie (Normale ou NG+) a ete sauvegardee a 10T avant la defaite de Morgana, relance le duel proprement
                TryStartMorganaFinalDuel();
            }
        }

        private void ResetMorganaAntagonistState()
        {
            DestroyMorganaVisuals();
            ClearMorganaDuelHazards();
            _morganaMode = MorganaMode.Inactive;
            _morganaModeElapsed = 0f;
            _morganaActiveTauntStage = 0;
            _morganaTauntSummoned = false;
            _morganaIsNgPlusDuel = false;
            _morganaThemeScenario = NgPlusScenarioKind.VarehimAltar;
            _morganaShieldMaxSeals = MorganaDefaultNormalSeals;
            _morganaShieldSeals = MorganaDefaultNormalSeals;
            _morganaDuelPhase = 1;
            _morganaTargetPhase = 1;
            _morganaTransitionDuration = MorganaPhase2TransSec;
            _morganaTransitionBurstDone = false;
            _morganaHitFlashTimer = 0f;
            _morganaStunTimer = 0f;
            _morganaCounterStacks = 0;
            _morganaOrbitAngle = Mathf.PI * 0.5f;
            _morganaOrbCooldown = 1.4f;
            _morganaCurseCooldown = 2.8f;
            _morganaTeleportCooldown = 5.5f;
            _morganaTeleportTelegraphLeft = 0f;
            _morganaBeamCooldown = 3.2f;
            _morganaMirageCooldown = 8.0f;
            _morganaSoulStealCooldown = 6.5f;
            _morganaLanceStormCooldown = 4.2f;
            _morganaLanceSecondWaveLeft = 0f;
            _morganaCometCooldown = 5.0f;
            _morganaCometBurstRemaining = 0;
            _morganaCometBurstTimer = 0f;
            _morganaShockwaveCooldown = 6.0f;
            _morganaCastPoseTimer = 0f;
            _morganaFreezeElapsed = 0f;
            _morganaFreezeBroken = false;
            _morganaGodModeKnockCd = 0f;
            _morganaAltarDenyToastCd = 0f;
            _morganaCameraZoomBlend = 0f;
            _morganaEclipseBlend = 0f;
            _morganaDialogueText = "";
            _morganaDialogueSub = "";
            _morganaDialogueTimer = 0f;
            _morganaDialogueDuration = 1f;
            _morganaDialogueFurious = false;
            _morganaBannerKicker = "";
            _morganaBannerTitle = "";
            _morganaBannerSub = "";
            _morganaBannerTimer = 0f;
            _morganaBannerDuration = 1f;
            ResetMorganaIntroAndGhostState();
        }

        private void ClearMorganaHazardsOnlyForVictory()
        {
            ClearMorganaDuelHazards();
            DestroyMorganaVisuals();
            _morganaMode = MorganaMode.Inactive;
            _morganaDialogueTimer = 0f;
            _morganaBannerTimer = 0f;
            _morganaEclipseBlend = 0f;
            ResetMorganaIntroAndGhostState();
        }

        private void DestroyMorganaVisuals()
        {
            DestroyMorganaArenaVisuals();
            if (_morganaAntagGo != null) Destroy(_morganaAntagGo);
            if (_morganaPortalGo != null) Destroy(_morganaPortalGo);
            if (_morganaAntagAuraGo != null) Destroy(_morganaAntagAuraGo);
            if (_morganaTeleportMarkerGo != null) Destroy(_morganaTeleportMarkerGo);
            _morganaAntagGo = null;
            _morganaAntagSr = null;
            _morganaContrastHaloSr = null;
            _morganaPortalGo = null;
            _morganaPortalSr = null;
            _morganaAntagAuraGo = null;
            _morganaAntagAuraSr = null;
            _morganaTeleportMarkerGo = null;
            _morganaTeleportMarkerSr = null;
            DestroyMorganaShieldCrystals();
        }

        private void DestroyMorganaShieldCrystals()
        {
            for (int i = 0; i < _morganaCrystalGos.Count; i++)
            {
                if (_morganaCrystalGos[i] != null) Destroy(_morganaCrystalGos[i]);
            }
            _morganaCrystalGos.Clear();
            _morganaCrystalSrs.Clear();
        }

        private void ClearMorganaDuelHazards()
        {
            for (int i = 0; i < _morganaOrbs.Count; i++)
                if (_morganaOrbs[i]?.Go != null) Destroy(_morganaOrbs[i].Go);
            _morganaOrbs.Clear();

            for (int i = 0; i < _morganaCurseCircles.Count; i++)
            {
                if (_morganaCurseCircles[i]?.Go != null) Destroy(_morganaCurseCircles[i].Go);
                if (_morganaCurseCircles[i]?.InnerGo != null) Destroy(_morganaCurseCircles[i].InnerGo);
            }
            _morganaCurseCircles.Clear();

            for (int i = 0; i < _morganaStrikeBeams.Count; i++)
                if (_morganaStrikeBeams[i]?.BeamGo != null) Destroy(_morganaStrikeBeams[i].BeamGo);
            _morganaStrikeBeams.Clear();

            for (int i = 0; i < _morganaEclipseBeams.Count; i++)
            {
                if (_morganaEclipseBeams[i]?.Go != null) Destroy(_morganaEclipseBeams[i].Go);
                if (_morganaEclipseBeams[i]?.CoreGo != null) Destroy(_morganaEclipseBeams[i].CoreGo);
            }
            _morganaEclipseBeams.Clear();

            for (int i = 0; i < _morganaMirages.Count; i++)
            {
                if (_morganaMirages[i]?.Go != null) Destroy(_morganaMirages[i].Go);
                if (_morganaMirages[i]?.AuraGo != null) Destroy(_morganaMirages[i].AuraGo);
            }
            _morganaMirages.Clear();

            for (int i = 0; i < _morganaShockwaves.Count; i++)
                if (_morganaShockwaves[i]?.Go != null) Destroy(_morganaShockwaves[i].Go);
            _morganaShockwaves.Clear();

            if (_morganaTeleportMarkerGo != null)
            {
                Destroy(_morganaTeleportMarkerGo);
                _morganaTeleportMarkerGo = null;
                _morganaTeleportMarkerSr = null;
            }
            _morganaTeleportTelegraphLeft = 0f;
            _morganaCometBurstRemaining = 0;
            _morganaLanceSecondWaveLeft = 0f;
        }

        private void EnsureMorganaVisualsSpawned(Vector2 pos, bool withShieldCrystals)
        {
            _morganaPos = pos;
            GetMorganaThemeColors(out Color primary, out Color secondary, out Color accent);
            string themeKey = _morganaThemeScenario.ToString();

            if (_morganaPortalGo == null)
            {
                _morganaPortalGo = new GameObject("MorganaArcanePortal");
                _morganaPortalSr = _morganaPortalGo.AddComponent<SpriteRenderer>();
                _morganaPortalSr.sprite = PixelSpriteFactory.GetRingSprite(
                    "morgana_portal_ring_" + themeKey,
                    64,
                    new Color(primary.r * 0.35f, primary.g * 0.15f, primary.b * 0.45f, 0.56f),
                    primary,
                    4.0f);
                _morganaPortalSr.sortingOrder = -9948;
            }
            _morganaPortalGo.transform.position = new Vector3(pos.x, pos.y - 0.15f, 0f);

            if (_morganaAntagAuraGo == null)
            {
                _morganaAntagAuraGo = new GameObject("MorganaLunarAura");
                _morganaAntagAuraSr = _morganaAntagAuraGo.AddComponent<SpriteRenderer>();
                _morganaAntagAuraSr.sprite = PixelSpriteFactory.GetRingSprite(
                    "morgana_lunar_aura_" + themeKey,
                    64,
                    new Color(primary.r, primary.g, primary.b, 0.20f),
                    secondary,
                    3.0f);
                _morganaAntagAuraSr.sortingOrder = -9944;
            }
            _morganaAntagAuraGo.transform.position = new Vector3(pos.x, pos.y + 0.35f, 0f);

            if (_morganaAntagGo == null)
            {
                _morganaAntagGo = new GameObject("MorganaAntagonist");
                _morganaAntagSr = _morganaAntagGo.AddComponent<SpriteRenderer>();
                _morganaAntagSr.sprite = withShieldCrystals
                    ? MorganaDuelSpriteAtlas.GetSprite(GetCurrentMorganaAnimPose(), 0, _morganaDuelPhase >= 3)
                    : MorganaMageSprite.GetSprite(0);
                _morganaContrastHaloSr = EnemySpotlightService.AttachMorganaHalo(_morganaAntagGo.transform);
            }
            _morganaAntagGo.transform.position = new Vector3(pos.x, pos.y, 0f);

            if (withShieldCrystals)
                BuildMorganaShieldCrystals();
            else
                DestroyMorganaShieldCrystals();
        }

        private void BuildMorganaShieldCrystals()
        {
            DestroyMorganaShieldCrystals();
            GetMorganaThemeColors(out Color primary, out _, out Color accent);
            Sprite orbSprite = MorganaAnchorSprites.GetShieldCrystalSprite(_morganaThemeScenario.ToString(), primary, accent);

            int maxSeals = Mathf.Max(1, _morganaShieldMaxSeals);
            for (int i = 0; i < maxSeals; i++)
            {
                GameObject cGo = new GameObject("MorganaShieldCrystal_" + i);
                cGo.transform.localScale = Vector3.one * (_morganaIsNgPlusDuel ? 0.58f : 0.70f);
                SpriteRenderer cSr = cGo.AddComponent<SpriteRenderer>();
                cSr.sprite = orbSprite;
                cSr.sortingOrder = 5480;
                _morganaCrystalGos.Add(cGo);
                _morganaCrystalSrs.Add(cSr);
            }
        }

        private void ShowMorganaDialogue(string quote, string subLabel, float duration, bool furious)
        {
            _morganaDialogueText = quote ?? "";
            _morganaDialogueSub = subLabel ?? "";
            _morganaDialogueDuration = Mathf.Max(1.8f, duration);
            _morganaDialogueTimer = _morganaDialogueDuration;
            _morganaDialogueFurious = furious;
        }

        private void UpdateMorganaAntagonist(float worldDt, float realDt = -1f)
        {
            float uiDt = realDt >= 0f ? realDt : worldDt;
            float udt = Mathf.Min(0.06f, Time.unscaledDeltaTime);

            if (_morganaDialogueTimer > 0f)
                _morganaDialogueTimer = Mathf.Max(0f, _morganaDialogueTimer - udt);
            if (_morganaBannerTimer > 0f)
                _morganaBannerTimer = Mathf.Max(0f, _morganaBannerTimer - udt);
            if (_morganaSealDamageGhostTimer > 0f)
                _morganaSealDamageGhostTimer = Mathf.Max(0f, _morganaSealDamageGhostTimer - udt);

            if (_morganaHitFlashTimer > 0f)
                _morganaHitFlashTimer = Mathf.Max(0f, _morganaHitFlashTimer - uiDt);
            if (_morganaCastPoseTimer > 0f)
                _morganaCastPoseTimer = Mathf.Max(0f, _morganaCastPoseTimer - uiDt);
            if (_morganaGodModeKnockCd > 0f)
                _morganaGodModeKnockCd = Mathf.Max(0f, _morganaGodModeKnockCd - uiDt);
            if (_morganaAltarDenyToastCd > 0f)
                _morganaAltarDenyToastCd = Mathf.Max(0f, _morganaAltarDenyToastCd - uiDt);

            UpdateMorganaBloodStrikeBeams(uiDt);

            // Mise a jour douce de l'intensite du filtre d'Eclipse selon la phase
            float targetEclipse = 0f;
            if (IsMorganaDuelActive())
            {
                if (_morganaMode == MorganaMode.DuelDefeat) targetEclipse = 0.25f;
                else if (_morganaDuelPhase >= 3 || (_morganaMode == MorganaMode.PhaseTransition && _morganaTargetPhase >= 3)) targetEclipse = 1.0f;
                else if (_morganaDuelPhase == 2 || (_morganaMode == MorganaMode.PhaseTransition && _morganaTargetPhase == 2)) targetEclipse = 0.72f;
                else targetEclipse = 0.45f;
            }
            _morganaEclipseBlend = Mathf.MoveTowards(_morganaEclipseBlend, targetEclipse, udt * 1.15f);

            if (_state == null || _isDead || IsVictorySequenceActive())
                return;

            _morganaAnimT += uiDt;
            _morganaAnimFrame = ((int)(_morganaAnimT * 6.0f)) & 3;

            switch (_morganaMode)
            {
                case MorganaMode.CampusTaunt:
                    UpdateMorganaCampusTaunt(worldDt);
                    break;
                case MorganaMode.DuelIntro:
                case MorganaMode.DuelActive:
                case MorganaMode.PhaseTransition:
                case MorganaMode.DuelDefeat:
                    UpdateMorganaFinalDuel(worldDt, uiDt);
                    break;
            }

            if (IsMorganaVisibleInWorld() && _morganaContrastHaloSr != null)
            {
                GetMorganaThemeColors(out Color haloPrimary, out _, out _);
                EnemySpotlightService.UpdateMorganaHalo(_morganaContrastHaloSr, Time.time, haloPrimary, _morganaEclipseBlend);
            }
        }

        // =====================================================================
        // APPARITIONS EN PERSONNE PENDANT LA RUN (25%, 50%, 75%)
        // =====================================================================
        private void CheckMorganaProgressTaunts(float bloodProgress01)
        {
            if (_state == null || _isDead || _state.eternalNightAchieved || IsVictorySequenceActive()) return;
            if (IsNgPlusMapActive()) return;
            if (IsTutorialSafePhase() || _bossActive || IsAscensionAnimActive()) return;
            if (_morganaMode != MorganaMode.Inactive) return;
            if (bloodProgress01 >= 0.995f) return;

            int reachedStage = 0;
            for (int i = 0; i < MorganaTauntThresholds.Length; i++)
            {
                if (bloodProgress01 >= MorganaTauntThresholds[i])
                    reachedStage = i + 1;
            }

            if (reachedStage > _state.morganaTauntStage)
            {
                _state.morganaTauntStage = reachedStage;
                StartMorganaCampusTaunt(reachedStage);
            }
        }

        private Vector2 FindMorganaPortalSpotNearPlayer()
        {
            float minDist = 6.2f;
            float maxDist = 9.4f;
            Vector2 best = _playerPos + new Vector2(0f, 7.0f);
            bool found = false;

            for (int tries = 0; tries < 28; tries++)
            {
                float ang = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                float rad = UnityEngine.Random.Range(minDist, maxDist);
                Vector2 cand = _playerPos + new Vector2(Mathf.Cos(ang) * rad, Mathf.Sin(ang) * rad);
                if (cand.x < 6f || cand.x > WorldConfig.WorldW - 6f || cand.y < 6f || cand.y > WorldConfig.WorldH - 6f)
                    continue;
                if (IsPointBlocked(cand.x, cand.y, 1.15f)) continue;
                if (Vector2.Distance(cand, WorldConfig.AltarPos) < 4.0f) continue;
                best = cand;
                found = true;
                break;
            }

            if (!found)
                best = WorldConfig.AltarPos + new Vector2(0f, 5.8f);
            return best;
        }

        private void StartMorganaCampusTaunt(int stage)
        {
            _morganaMode = MorganaMode.CampusTaunt;
            _morganaModeElapsed = 0f;
            _morganaActiveTauntStage = Mathf.Clamp(stage, 1, 3);
            _morganaTauntSummoned = false;

            Vector2 spot = FindMorganaPortalSpotNearPlayer();
            EnsureMorganaVisualsSpawned(spot, false);

            _audio?.Play("boss_spawn");
            TriggerShake(0.18f, 0.22f);
            SpawnBurst(spot + Vector2.up * 0.6f, 16, GameCatalog.Hex("#c084fc"));
            SpawnParticle(spot, Vector2.zero, 0.65f, GameCatalog.Hex("#c084fc"), ParticleKind.PerfectDodgeRing, 1.45f);

            string quote;
            string sub;
            bool furious = _morganaActiveTauntStage >= 3;
            if (_morganaActiveTauntStage == 1)
            {
                quote = CrimsonLoc.Pick(
                    "\"Toujours debout ? Quelle mignonne obstination... voyons l'avis de mes loups-garous.\"",
                    "\"Still alive? How adorable... let's see what my werewolves think.\"",
                    "\"Sigues vivo? Que adorable... veamos que opinan mis hombres lobo.\"");
                sub = CrimsonLoc.Pick("25% SANG - MORGANA SE MOQUE", "25% BLOOD - MORGANA MOCKS YOU", "25% SANGRE - MORGANA SE BURLA");
            }
            else if (_morganaActiveTauntStage == 2)
            {
                quote = CrimsonLoc.Pick(
                    "\"Tiens donc, plus tetu que prevu. Chasseurs, faites-lui passer l'envie !\"",
                    "\"Well, more stubborn than I thought. Hunters, cure him of this ambition!\"",
                    "\"Vaya, eres mas terco de lo que creia. Cazadores, quitadle las ganas!\"");
                sub = CrimsonLoc.Pick("50% SANG - MORGANA S'AGACE", "50% BLOOD - MORGANA GROWS ANNOYED", "50% SANGRE - MORGANA SE MOLESTA");
            }
            else
            {
                quote = CrimsonLoc.Pick(
                    "\"Assez joue ! Cette lune est a MOI ! Inquisition, reduisez-le en cendres !\"",
                    "\"Enough games! That moon is MINE! Inquisition, reduce him to ashes!\"",
                    "\"Basta de juegos! Esa luna es MIA! Inquisicion, acabad con el!\"");
                sub = CrimsonLoc.Pick("75% SANG - FUREUR DE MORGANA", "75% BLOOD - MORGANA'S WRATH", "75% SANGRE - FURIA DE MORGANA");
            }

            ShowMorganaDialogue(quote, sub, 5.4f, furious);
            SpawnFloatLabel(spot + Vector2.up * 2.5f, "MORGANA !", furious ? GameCatalog.Hex("#ff4563") : GameCatalog.Hex("#d8b4fe"));
        }

        private void UpdateMorganaCampusTaunt(float dt)
        {
            _morganaModeElapsed += dt;

            float arriveT = Mathf.Clamp01(_morganaModeElapsed / MorganaTauntArriveSec);
            float leaveT = _morganaModeElapsed > MorganaTauntHoldSec
                ? Mathf.Clamp01((_morganaModeElapsed - MorganaTauntHoldSec) / Mathf.Max(0.1f, MorganaTauntTotalSec - MorganaTauntHoldSec))
                : 0f;
            float vis = EaseOutCubic(arriveT) * (1f - leaveT * leaveT);

            if (!_morganaTauntSummoned && _morganaModeElapsed >= MorganaTauntCastSec)
            {
                _morganaTauntSummoned = true;
                _morganaCastPoseTimer = 0.65f;
                ExecuteMorganaTauntSummon(_morganaActiveTauntStage);
            }

            float hoverY = Mathf.Sin(_morganaAnimT * 3.4f) * 0.18f + (1f - arriveT) * 0.9f + leaveT * 0.85f;
            if (_morganaAntagGo != null && _morganaAntagSr != null)
            {
                _morganaAntagGo.transform.position = new Vector3(_morganaPos.x, _morganaPos.y + hoverY, 0f);
                _morganaAntagGo.transform.localScale = Vector3.one * (1.18f * Mathf.Lerp(0.35f, 1f, vis));
                _morganaAntagSr.sprite = MorganaMageSprite.GetSprite(_morganaCastPoseTimer > 0f ? 1 : _morganaAnimFrame);
                _morganaAntagSr.flipX = _playerPos.x < _morganaPos.x;
                _morganaAntagSr.sortingOrder = Mathf.RoundToInt(-_morganaPos.y * 100f) + 6;
                Color baseTint = _morganaActiveTauntStage >= 3 ? GameCatalog.Hex("#ffd6e7") : Color.white;
                _morganaAntagSr.color = new Color(baseTint.r, baseTint.g, baseTint.b, vis);
            }

            if (_morganaPortalGo != null && _morganaPortalSr != null)
            {
                _morganaPortalGo.transform.position = new Vector3(_morganaPos.x, _morganaPos.y - 0.12f, 0f);
                _morganaPortalGo.transform.Rotate(0f, 0f, dt * 85f);
                float ps = (1.35f + 0.14f * Mathf.Sin(_morganaAnimT * 5f)) * vis;
                _morganaPortalGo.transform.localScale = new Vector3(ps, ps * 0.62f, 1f);
                Color pCol = _morganaActiveTauntStage >= 3 ? GameCatalog.Hex("#fb7185") : GameCatalog.Hex("#c084fc");
                _morganaPortalSr.color = new Color(pCol.r, pCol.g, pCol.b, 0.85f * vis);
            }

            if (_morganaAntagAuraGo != null && _morganaAntagAuraSr != null)
            {
                _morganaAntagAuraGo.transform.position = new Vector3(_morganaPos.x, _morganaPos.y + 0.35f + hoverY * 0.5f, 0f);
                float auraS = (1.85f + 0.25f * Mathf.Sin(_morganaAnimT * 6f)) * vis;
                _morganaAntagAuraGo.transform.localScale = Vector3.one * auraS;
                Color aCol = _morganaActiveTauntStage >= 3 ? GameCatalog.Hex("#ef1d42") : GameCatalog.Hex("#a855f7");
                _morganaAntagAuraSr.color = new Color(aCol.r, aCol.g, aCol.b, 0.45f * vis);
            }

            if (_morganaModeElapsed >= MorganaTauntTotalSec)
            {
                SpawnBurst(_morganaPos + Vector2.up * 0.6f, 14, GameCatalog.Hex("#c084fc"));
                DestroyMorganaVisuals();
                _morganaMode = MorganaMode.Inactive;
            }
        }

        private void ExecuteMorganaTauntSummon(int stage)
        {
            Color fxCol = stage >= 3 ? GameCatalog.Hex("#ff3855") : GameCatalog.Hex("#c084fc");
            SpawnBurst(_morganaPos + Vector2.up * 0.8f, 18, fxCol);
            SpawnParticle(_morganaPos + Vector2.up * 0.3f, Vector2.zero, 0.72f, fxCol, ParticleKind.PerfectDodgeRing, 2.0f);
            TriggerShake(0.22f, 0.26f);

            Vector2 spawnBase = FindSafeSummonPointAround(_morganaPos, 2.4f, 4.4f);
            if (stage == 1)
                SpawnEnemyAt(EnemyKind.Werewolf, spawnBase, -1f, false, false);
            else if (stage == 2)
                SpawnEnemyAt(EnemyKind.Hunter, spawnBase, -1f, false, false);
            else
            {
                SpawnEnemyAt(EnemyKind.HunterElite, spawnBase, -1f, false, false);
                Vector2 wolfSpot = FindSafeSummonPointAround(_morganaPos, 2.8f, 5.2f);
                SpawnEnemyAt(EnemyKind.WerewolfAlpha, wolfSpot, -1f, false, false);
            }
        }

        private Vector2 FindSafeSummonPointAround(Vector2 origin, float minR, float maxR)
        {
            for (int tries = 0; tries < 24; tries++)
            {
                float ang = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                float rad = UnityEngine.Random.Range(minR, maxR);
                Vector2 cand = origin + new Vector2(Mathf.Cos(ang) * rad, Mathf.Sin(ang) * rad);
                if (cand.x < 4f || cand.x > WorldConfig.WorldW - 4f || cand.y < 4f || cand.y > WorldConfig.WorldH - 4f)
                    continue;
                if (IsMorganaDuelActive() && Vector2.Distance(cand, WorldConfig.AltarPos) > MorganaArenaRadius - 2.2f)
                    continue;
                if (IsPointBlocked(cand.x, cand.y, 0.75f)) continue;
                if (Vector2.Distance(cand, _playerPos) < 4.5f) continue;
                if (Vector2.Distance(cand, WorldConfig.AltarPos) < AltarEnemyBarrierRadius + 1.2f) continue;
                return cand;
            }
            Vector2 away = (_playerPos - WorldConfig.AltarPos).sqrMagnitude > 0.1f
                ? (WorldConfig.AltarPos - _playerPos).normalized
                : Vector2.up;
            return WorldConfig.AltarPos + away * (AltarEnemyBarrierRadius + 3.0f);
        }

        private void SpawnMorganaBloodStrikeBeam(Vector2 startPos, Vector2 endPos, Color? startCol = null, Color? endCol = null, float duration = 0.65f)
        {
            Vector2 delta = endPos - startPos;
            float dist = Mathf.Max(0.5f, delta.magnitude);
            float ang = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;

            GameObject go = new GameObject("MorganaBloodStrikeBeam");
            go.transform.position = new Vector3(startPos.x, startPos.y, 0f);
            go.transform.rotation = Quaternion.Euler(0f, 0f, ang - 90f);
            go.transform.localScale = new Vector3(1.25f, dist / 4.5f, 1f);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = VfxSpriteAtlas.GetLightBeamSprite();
            Color sc = startCol ?? GameCatalog.Hex("#fde047");
            Color ec = endCol ?? GameCatalog.Hex("#ef1d42");
            sr.color = sc;
            sr.sortingOrder = 5520;

            _morganaStrikeBeams.Add(new MorganaBloodStrikeFx
            {
                BeamGo = go,
                BeamSr = sr,
                StartPos = startPos,
                EndPos = endPos,
                Elapsed = 0f,
                Duration = Mathf.Max(0.18f, duration),
                StartCol = sc,
                EndCol = ec
            });
        }

        private void UpdateMorganaBloodStrikeBeams(float dt)
        {
            for (int i = _morganaStrikeBeams.Count - 1; i >= 0; i--)
            {
                MorganaBloodStrikeFx b = _morganaStrikeBeams[i];
                if (b == null || b.BeamGo == null)
                {
                    _morganaStrikeBeams.RemoveAt(i);
                    continue;
                }
                b.Elapsed += dt;
                float t = Mathf.Clamp01(b.Elapsed / b.Duration);
                float widthScale = Mathf.Lerp(1.45f, 0.18f, t);
                Vector3 ls = b.BeamGo.transform.localScale;
                b.BeamGo.transform.localScale = new Vector3(widthScale, ls.y, 1f);
                if (b.BeamSr != null)
                {
                    Color c = Color.Lerp(b.StartCol, b.EndCol, t);
                    b.BeamSr.color = new Color(c.r, c.g, c.b, 1f - t * t);
                }
                if (t >= 1f)
                {
                    Destroy(b.BeamGo);
                    _morganaStrikeBeams.RemoveAt(i);
                }
            }
        }
    }
}
