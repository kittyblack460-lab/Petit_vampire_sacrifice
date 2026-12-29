using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// In-game live victory climax state machine supporting all 4 endings:
    /// 1. Main Game (Morgana defeated): Crimson sky -> Gothic Castle rises -> Happy Vampires ->
    ///    Player levitates with arms open -> Royal Cape &amp; Crown appear ("Vampire King") -> 4-page storybook.
    /// 2. Extra Map 1 (Cloister): Holy Water Fountains turn Blood-Red -> Happy Vampires -> Nightmare Cat (+5% Blood).
    /// 3. Extra Map 2 (Alleys): Wood Spikes shatter -> Black Roses bloom -> Happy Vampires -> 3 Bats (+3% Speed).
    /// 4. Extra Map 3 (Ballroom Grand Finale): Absorb Solar Rays -> Golden Daylight -> Golden Gothic Suit.
    /// </summary>
    public partial class CrimsonCampusManager
    {
        private enum VictorySequencePhase
        {
            None = 0,
            MoonAwakening = 1,
            TransitionFade = 2
        }

        private const float VictoryTransitionFadeDuration = 0.85f;

        private VictorySequencePhase _victorySeqPhase = VictorySequencePhase.None;
        private VictoryEndingKind _activeVictoryEnding = VictoryEndingKind.MorganaKingCoronation;
        private VictoryEndingKind _lastCompletedVictoryEnding = VictoryEndingKind.MorganaKingCoronation;
        private float _victorySeqElapsed;
        private float _victoryAwakeningDuration = 7.65f;
        private float _victoryPlayerLiftY;
        private bool _victoryAftershock1Fired;
        private bool _victoryAftershock2Fired;
        private bool _victoryMilestone1Fired;
        private bool _victoryMilestone2Fired;
        private bool _victoryBossFleeActive;
        private Vector2 _victoryBossFleeDir = Vector2.right;
        private float _victoryBossFleeTimer;

        private readonly VictoryBeamVfxService _victoryBeams = new VictoryBeamVfxService();
        private readonly VictoryCinematicStageService _victoryStage = new VictoryCinematicStageService();

        private bool IsVictorySequenceActive()
        {
            return _victorySeqPhase != VictorySequencePhase.None;
        }

        private void TriggerExtraMapSpellBreakVictory()
        {
            if (_state == null || IsVictorySequenceActive()) return;

            NgPlusScenarioKind scenario = GetActiveNgPlusScenario();
            VictoryEndingKind ending;
            if (scenario == NgPlusScenarioKind.HolyFountains)
            {
                _state.mapCloisterCompleted = true;
                _state.nightmareUnlocked = true;
                ending = VictoryEndingKind.CloisterBloodFountains;
            }
            else if (scenario == NgPlusScenarioKind.HunterSpikes)
            {
                _state.mapAlleysCompleted = true;
                _state.batEntourageUnlocked = true;
                ending = VictoryEndingKind.AlleysBlackRoses;
            }
            else
            {
                _state.mapBallroomCompleted = true;
                _state.goldenGothicSuitUnlocked = true;
                _state.daylightWalkUnlocked = true;
                ending = VictoryEndingKind.BallroomSolarAscension;
            }

            _state.eternalNightAchieved = true;
            _state.gameCompletedOnce = true;
            _state.victoryModalDismissed = false;
            _showVictoryOverlay = false;
            _hunterHeat = 0f;
            _lastThreatTier = 0;

            _state.EnsureValid();
            CaptureVictoryRunRecords();
            SaveGame(false);
            _victoryIsReplay = false;
            StartVictoryInGameSequence(ending);
        }

        private void StartVictoryInGameSequence(VictoryEndingKind ending = VictoryEndingKind.MorganaKingCoronation)
        {
            if (IsVictorySequenceActive()) return;

            _activeVictoryEnding = ending;
            _lastCompletedVictoryEnding = ending;
            _victoryAwakeningDuration = ending == VictoryEndingKind.MorganaKingCoronation
                ? 7.65f
                : (ending == VictoryEndingKind.BallroomSolarAscension ? 7.15f : 5.95f);

            // Collect active NG+ hazard positions before clearing them so blood fountains / black roses erupt in place
            List<Vector2> siteCoords = CollectVictoryStageSiteCoords(ending);

            // 1. Close menus/modals, restore normal timeScale, cancel active hazards & superpowers
            _paused = false;
            _drawerOpen = false;
            _drawerAnimT = 0f;
            _showConfirmModal = false;
            _showMapSelectorModal = false;
            _showWardrobeModal = false;
            _showVictoryOverlay = false;
            _pointerTarget = null;
            _altarMoonOfferHolding = false;
            _playerVelocity = Vector2.zero;
            _dashTimer = 0f;
            _dashInvulnTimer = 0f;
            CancelAscensionAnim();
            ResetTreeClimbState();
            ResetSuperPowersState();
            ResetGrimoireHoldState();
            Time.timeScale = 1f;

            // Cancel active hostile projectiles, holy water zones, solar beams & NG+ traps immediately
            ClearProjectiles();
            ClearHolyWaterZones();
            ResetSolarSpotlightsForRun();
            ClearBossHazardsOnlyForVictory();
            ClearMorganaHazardsOnlyForVictory();
            ClearNgPlusEntities();

            _victorySeqPhase = VictorySequencePhase.MoonAwakening;
            _victorySeqElapsed = 0f;
            _victoryPlayerLiftY = 0f;
            _victoryAftershock1Fired = false;
            _victoryAftershock2Fired = false;
            _victoryMilestone1Fired = false;
            _victoryMilestone2Fired = false;

            // Preload Victory storybook textures early for the main ending so Page I has zero hitch
            if (ending == VictoryEndingKind.MorganaKingCoronation)
                StoryPageCatalog.PreloadChapter(StoryChapterId.Victory);

            // 2. Seismic audio, light edge flash & haptic shockwave (readable, no red wash)
            _audio?.Play("victory_moon_quake");
            _crimsonFlashAlpha = ending == VictoryEndingKind.BallroomSolarAscension ? 0.22f : 0.28f;
            TriggerHapticVictoryQuakePulse(0.95f, 0.34f, 0.28f);

            // 3. Spawn dramatic world VFX + custom live stage choreography
            if (ending != VictoryEndingKind.BallroomSolarAscension)
                _victoryBeams.Begin(transform, _playerPos, WorldConfig.AltarPos, _cam);
            _victoryStage.Begin(transform, ending, _playerPos, siteCoords);

            SpawnBurst(_playerPos + Vector2.up * 0.9f, 16, GameCatalog.Hex("#f2cc72"));
            SpawnBurst(_playerPos + Vector2.up * 1.0f, 12, GameCatalog.Hex("#e2e8f0"));
            SpawnParticle(_playerPos + Vector2.up * 0.3f, Vector2.zero, 1.5f, GameCatalog.Hex("#f2cc72"), ParticleKind.AscensionBeam, 1.8f);

            // 4. Make every enemy (and active boss) panic and flee off-screen immediately
            TriggerAllEnemiesVictoryFlee();
        }

        private List<Vector2> CollectVictoryStageSiteCoords(VictoryEndingKind ending)
        {
            List<Vector2> list = new List<Vector2>();
            if (ending == VictoryEndingKind.CloisterBloodFountains)
            {
                for (int i = 0; i < _ngHolyFountains.Count; i++)
                    list.Add(_ngHolyFountains[i].Pos);
            }
            else if (ending == VictoryEndingKind.AlleysBlackRoses)
            {
                for (int i = 0; i < _ngFloorSpikes.Count; i++)
                    list.Add(_ngFloorSpikes[i].Pos);
            }
            return list;
        }

        private void UpdateVictorySequence(float dt)
        {
            if (!IsVictorySequenceActive()) return;

            if (!Mathf.Approximately(Time.timeScale, 1f))
                Time.timeScale = 1f;

            _victorySeqElapsed += dt;
            float totalDur = _victoryAwakeningDuration + VictoryTransitionFadeDuration;

            // Optional clean skip (after 1.80s on first watch, 0.35s on replay)
            if (CanSkipActiveVictorySequence() &&
                (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Escape)
                 || Input.GetMouseButtonDown(0)
                 || PadDown(PadButton.A) || PadDown(PadButton.B) || PadDown(PadButton.Start)))
            {
                _usingGamepad = PadDown(PadButton.A) || PadDown(PadButton.B) || PadDown(PadButton.Start);
                _victorySeqPhase = VictorySequencePhase.TransitionFade;
                _victorySeqElapsed = _victoryAwakeningDuration;
                _audio?.Play("click");
            }

            // Timed dramatic VFX / audio beats tailored to each ending (never fired all at once on skip)
            if (_victorySeqPhase == VictorySequencePhase.MoonAwakening)
                UpdateVictoryEndingMilestones();

            if (_victorySeqPhase == VictorySequencePhase.MoonAwakening && _victorySeqElapsed >= _victoryAwakeningDuration)
            {
                _victorySeqPhase = VictorySequencePhase.TransitionFade;
            }

            float fadeProgress = _victorySeqPhase == VictorySequencePhase.TransitionFade
                ? Mathf.Clamp01((_victorySeqElapsed - _victoryAwakeningDuration) / VictoryTransitionFadeDuration)
                : 0f;

            // Update sky beams & live stage choreography
            _victoryBeams.Tick(dt, 1f - fadeProgress * 0.65f);
            _victoryStage.Tick(dt, 1f - fadeProgress * 0.72f, _playerPos, _victoryPlayerLiftY);

            // Keep the vampire regal / levitating in place while world transforms around him
            _playerMoving = false;
            _playerVelocity = Vector2.zero;
            _prevPlayerPosForVel = _playerPos;
            UpdateAuraVisual(dt);
            RefreshPlayerSprite();

            // Keep campus alive while enemies flee and celebration unfolds
            UpdateRoamingGirls(dt);
            UpdateFollowersFormation(dt);
            UpdateSacrificeAnimations(dt);
            UpdateActiveEnemies(dt, GetTotalGirls(), 0);
            UpdateVictoryBossFlee(dt);
            UpdateParticlesAndLabels(dt);
            UpdateCamera(dt);
            _fx?.Tick(dt, _cam != null ? new Vector2(_cam.transform.position.x, _cam.transform.position.y) : _playerPos, true);

            if (_victorySeqElapsed >= totalDur)
            {
                CompleteVictoryInGameSequence();
            }
        }

        private void UpdateVictoryEndingMilestones()
        {
            float t = _victorySeqElapsed;

            // Castle emergence / spell shatter tremors
            if (!_victoryAftershock1Fired && t >= 1.35f)
            {
                _victoryAftershock1Fired = true;
                if (_activeVictoryEnding == VictoryEndingKind.MorganaKingCoronation)
                    _audio?.Play("victory_castle_rumble");
                _crimsonFlashAlpha = Mathf.Max(_crimsonFlashAlpha, 0.18f);
                TriggerHapticVictoryQuakePulse(0.76f, 0.30f, 0.22f);
                SpawnBurst(_playerPos + Vector2.up * 0.9f, 12, GameCatalog.Hex("#f2cc72"));
                for (int i = 0; i < 6; i++)
                    SpawnParticle(_playerPos + new Vector2(UnityEngine.Random.Range(-2.5f, 2.5f), 2.5f),
                        new Vector2(UnityEngine.Random.Range(-2.2f, 2.2f), UnityEngine.Random.Range(1.4f, 3.4f)),
                        0.95f, Color.white, ParticleKind.MiniBat, 0.95f);
            }
            if (!_victoryAftershock2Fired && t >= 3.15f)
            {
                _victoryAftershock2Fired = true;
                TriggerHapticVictoryQuakePulse(0.46f, 0.20f, 0.16f);
            }

            if (_activeVictoryEnding == VictoryEndingKind.MorganaKingCoronation)
            {
                // Royal Cape unfurls dramatically in mid-air at t = 4.95s
                if (!_victoryMilestone1Fired && t >= 4.95f)
                {
                    _victoryMilestone1Fired = true;
                    _audio?.Play("prestige_ascend");
                    _crimsonFlashAlpha = Mathf.Max(_crimsonFlashAlpha, 0.18f);
                    SpawnBurst(_playerPos + Vector2.up * (_victoryPlayerLiftY + 1.0f), 18, GameCatalog.Hex("#ef1d42"));
                    SpawnBurst(_playerPos + Vector2.up * (_victoryPlayerLiftY + 1.0f), 16, GameCatalog.Hex("#fde047"));
                }
                // Royal Crown settles onto the Vampire King's head at t = 6.02s
                if (!_victoryMilestone2Fired && t >= 6.02f)
                {
                    _victoryMilestone2Fired = true;
                    _audio?.Play("victory_coronation_fanfare");
                    _crimsonFlashAlpha = Mathf.Max(_crimsonFlashAlpha, 0.22f);
                    TriggerHapticVictoryQuakePulse(0.88f, 0.38f, 0.26f);
                    SpawnBurst(_playerPos + Vector2.up * (_victoryPlayerLiftY + 1.7f), 32, GameCatalog.Hex("#fde047"));
                    SpawnBurst(_playerPos + Vector2.up * (_victoryPlayerLiftY + 1.4f), 16, GameCatalog.Hex("#fff8dc"));
                    SpawnParticle(_playerPos + Vector2.up * (_victoryPlayerLiftY + 1.1f), Vector2.zero, 1.55f, GameCatalog.Hex("#fde047"), ParticleKind.PerfectDodgeRing, 3.0f);
                }
            }
            else if (_activeVictoryEnding == VictoryEndingKind.CloisterBloodFountains)
            {
                if (!_victoryMilestone1Fired && t >= 2.25f)
                {
                    _victoryMilestone1Fired = true;
                    _audio?.Play("mystery_chime");
                    SpawnBurst(_playerPos + new Vector2(-1.4f, 0.5f), 18, GameCatalog.Hex("#ff2955"));
                    SpawnParticle(_playerPos + new Vector2(-1.3f, 0.9f), Vector2.up * 0.7f, 1.3f, GameCatalog.Hex("#ff4d7d"), ParticleKind.Spark, 0.75f);
                }
            }
            else if (_activeVictoryEnding == VictoryEndingKind.AlleysBlackRoses)
            {
                if (!_victoryMilestone1Fired && t >= 0.65f)
                {
                    _victoryMilestone1Fired = true;
                    _audio?.Play("mystery_chime");
                    SpawnBurst(_playerPos + Vector2.up * 0.6f, 20, GameCatalog.Hex("#e11d48"));
                }
                if (!_victoryMilestone2Fired && t >= 2.45f)
                {
                    _victoryMilestone2Fired = true;
                    _audio?.Play("bat_dash");
                    SpawnBurst(_playerPos + Vector2.up * 1.3f, 16, GameCatalog.Hex("#c084fc"));
                }
            }
            else if (_activeVictoryEnding == VictoryEndingKind.BallroomSolarAscension)
            {
                // Absorbing the sun peaks -> Golden Daylight erupts & Golden Gothic Suit appears!
                if (!_victoryMilestone1Fired && t >= 4.15f)
                {
                    _victoryMilestone1Fired = true;
                    _audio?.Play("victory_coronation_fanfare");
                    _audio?.Play("prestige_ascend");
                    _crimsonFlashAlpha = Mathf.Max(_crimsonFlashAlpha, 0.24f);
                    TriggerHapticVictoryQuakePulse(0.95f, 0.42f, 0.30f);
                    SpawnBurst(_playerPos + Vector2.up * (_victoryPlayerLiftY + 1.1f), 36, GameCatalog.Hex("#fde047"));
                    SpawnBurst(_playerPos + Vector2.up * (_victoryPlayerLiftY + 1.0f), 22, GameCatalog.Hex("#ff4d7d"));
                    SpawnParticle(_playerPos + Vector2.up * (_victoryPlayerLiftY + 1.0f), Vector2.zero, 1.6f, GameCatalog.Hex("#fef08a"), ParticleKind.PerfectDodgeRing, 3.2f);
                }
            }
        }

        /// <summary>
        /// Drives the player's levitation &amp; open-arms coronation / solar-absorption sprite during the live endings.
        /// Returns true when overriding normal walking sprite.
        /// </summary>
        private bool ApplyVictoryCoronationPlayerVisuals()
        {
            if (_playerGo == null || _playerSr == null) return false;

            float t = _victorySeqElapsed;
            bool isCoronation = _activeVictoryEnding == VictoryEndingKind.MorganaKingCoronation;
            bool isSolar = _activeVictoryEnding == VictoryEndingKind.BallroomSolarAscension;

            if (!isCoronation && !isSolar)
            {
                _victoryPlayerLiftY = 0f;
                return false;
            }

            float liftStart = isCoronation ? 3.85f : 0.75f;
            if (t < liftStart)
            {
                _victoryPlayerLiftY = 0f;
                return false;
            }

            float liftU = Mathf.Clamp01((t - liftStart) / 1.15f);
            float liftEase = 1f - Mathf.Pow(1f - liftU, 3f);
            float hover = Mathf.Sin((t - liftStart) * 3.4f) * 0.14f;
            bool art = VampireCoronationArt.Available;
            _victoryPlayerLiftY = Mathf.Lerp(0f, 1.55f, liftEase) + hover * liftEase;

            VampireAppearance appearance = WardrobeCatalog.BuildAppearance(_state);
            bool goldenGothic = isSolar
                ? (t >= 4.15f || appearance.OutfitId == "golden_gothic")
                : (appearance.OutfitId == "golden_gothic");
            if (isSolar && t >= 4.15f)
            {
                appearance = new VampireAppearance(
                    "golden_gothic",
                    appearance.HairStyleId,
                    appearance.HairColorId,
                    appearance.ShowCrown,
                    appearance.AccessoryId,
                    appearance.FaceAccessoryId,
                    appearance.NeckAccessoryId,
                    appearance.EyeColorId,
                    appearance.AuraColorId);
            }

            bool showCape = isSolar
                || (_state != null && _state.upgrades.Contains("cape"))
                || (_state != null && _state.vampireKingUnlocked)
                || goldenGothic
                || t >= 4.95f;
            bool showCrown = isSolar
                ? (_state != null && _state.vampireKingUnlocked && appearance.ShowCrown)
                : t >= 6.08f;

            int animFrame = Mathf.FloorToInt(t * 6.5f) % 4;
            _playerSr.flipX = false;
            if (art)
            {
                int artFrame = VampireCoronationArt.SceneFrame(t - liftStart);
                VampireAnimArt.Clip clip = VampireCoronationArt.GetClip(showCrown, isSolar && t >= 4.15f);
                _playerSr.sprite = VampireAnimArt.Get(clip, artFrame);
                PrepareVampireScene(clip, artFrame);
                // Contour de la tenue suivante pret avant le changement (couronne, or)
                if (isCoronation && !showCrown) PrepareVampireScene(VampireCoronationArt.GetClip(true, false), artFrame);
                else if (isSolar && t < 4.15f) PrepareVampireScene(VampireCoronationArt.GetClip(showCrown, true), artFrame);
            }
            else _playerSr.sprite = VampireCoronationSpriteService.GetLevitatingKingSprite(
                _state != null && _state.upgrades.Contains("hair"),
                true,
                _state != null && _state.upgrades.Contains("fangs"),
                showCape,
                showCrown,
                goldenGothic,
                animFrame,
                appearance);

            float popScale = 1.08f;
            if (isCoronation && t >= 6.08f && t < 6.55f)
                popScale += 0.14f * Mathf.Sin(((t - 6.08f) / 0.47f) * Mathf.PI);
            else if (isSolar && t >= 4.15f && t < 4.70f)
                popScale += 0.18f * Mathf.Sin(((t - 4.15f) / 0.55f) * Mathf.PI);

            float artLift = art ? VampireCoronationArt.BodyLift * liftEase : 0f; // le nouveau dessin s'eleve deja dans sa case
            _playerGo.transform.position = new Vector3(_playerPos.x, _playerPos.y + _victoryPlayerLiftY - artLift, 0f);
            _playerGo.transform.localScale = Vector3.one * popScale;
            _playerSr.sortingOrder = 5610;
            _playerSr.color = Color.white;
            return true;
        }

        private void CompleteVictoryInGameSequence()
        {
            VictoryEndingKind finishedKind = _activeVictoryEnding;
            bool wasReplay = _victoryIsReplay;
            CleanupVictorySequence();
            ClearEnemies();
            ClearBossEntities();
            ClearProjectiles();
            ClearHolyWaterZones();
            CrimsonGamepad.StopHaptics();

            // Restore player grounded transform & sync newly unlocked companions (Nightmare / 3 Bats / Crown & Suit)
            if (_playerGo != null)
            {
                _playerGo.transform.position = new Vector3(_playerPos.x, _playerPos.y, 0f);
                _playerGo.transform.localScale = Vector3.one;
            }
            SyncCompanionVisuals(snapToPlayer: true);
            RefreshPlayerSprite();

            if (finishedKind == VictoryEndingKind.MorganaKingCoronation)
            {
                // Main ending: live animation -> 4 illustrated storybook pages -> Victory overlay!
                OpenVictoryStoryCinematic(returnToPause: false, returnToVictoryOverlay: true, isReplay: wasReplay);
            }
            else
            {
                // Extra map endings: open the Victory overlay directly to celebrate the unlocked reward!
                OpenVictoryOverlayModal();
            }
        }

        private void CleanupVictorySequence()
        {
            _victorySeqPhase = VictorySequencePhase.None;
            _victoryIsReplay = false;
            _victorySeqElapsed = 0f;
            _victoryPlayerLiftY = 0f;
            _victoryAftershock1Fired = false;
            _victoryAftershock2Fired = false;
            _victoryMilestone1Fired = false;
            _victoryMilestone2Fired = false;
            _victoryBossFleeActive = false;
            _victoryBossFleeTimer = 0f;
            _victoryBeams.Cleanup();
            _victoryStage.Cleanup();
        }

        private float GetVictoryMoonAwakenIntensity()
        {
            if (!IsVictorySequenceActive()) return 0f;
            if (_activeVictoryEnding == VictoryEndingKind.BallroomSolarAscension)
            {
                // Brief crimson onset before golden daylight takes over at t = 4.0s
                float rampIn = Mathf.Clamp01(_victorySeqElapsed / 0.55f);
                float fadeBeforeSun = _victorySeqElapsed > 3.2f
                    ? Mathf.Clamp01(1f - (_victorySeqElapsed - 3.2f) / 1.0f)
                    : 1f;
                return rampIn * fadeBeforeSun * 0.55f;
            }

            float r = Mathf.Clamp01(_victorySeqElapsed / 0.55f);
            float ease = r * r * (3f - 2f * r);
            return Mathf.Lerp(0.18f, 1.0f, ease);
        }

        private float GetVictoryDaylightIntensity()
        {
            if (!IsVictorySequenceActive()) return 0f;
            if (_activeVictoryEnding != VictoryEndingKind.BallroomSolarAscension) return 0f;
            if (_victorySeqElapsed < 3.65f) return 0f;
            float u = Mathf.Clamp01((_victorySeqElapsed - 3.65f) / 1.15f);
            return u * u * (3f - 2f * u);
        }

        private Vector2 GetVictoryCameraQuakeOffset()
        {
            if (!IsVictorySequenceActive()) return Vector2.zero;

            float t = _victorySeqElapsed;
            // Keep seismic shake focused strictly on ground fissure & castle emergence, rock-steady during coronation
            if (t >= 3.85f) return Vector2.zero;

            float initialPeak = Mathf.Exp(-Mathf.Max(0f, t - 0.10f) * 3.8f) * 0.45f;
            float fissureRise = t >= 1.25f && t <= 3.55f
                ? Mathf.Sin(Mathf.Clamp01((t - 1.25f) / 2.30f) * Mathf.PI) * 0.85f
                : 0f;
            float fadeOut = t > 3.25f ? Mathf.Clamp01(1f - (t - 3.25f) / 0.60f) : 1f;

            float amp = Mathf.Clamp01(initialPeak + fissureRise) * 0.20f * fadeOut;
            if (amp <= 0.0005f) return Vector2.zero;

            float lowX = Mathf.Sin(t * 24.0f) * 0.58f + Mathf.Cos(t * 15.5f + 0.7f) * 0.42f;
            float lowY = Mathf.Cos(t * 21.5f + 1.1f) * 0.56f + Mathf.Sin(t * 13.0f) * 0.44f;
            float highX = Mathf.Sin(t * 58.0f + 0.4f) * 0.28f;
            float highY = Mathf.Cos(t * 53.5f + 2.1f) * 0.28f;

            return new Vector2((lowX + highX) * amp, (lowY + highY) * amp * 0.88f);
        }

        private float GetVictoryCameraZoomFactor()
        {
            if (!IsVictorySequenceActive()) return 1f;

            float t = _victorySeqElapsed;
            if (_activeVictoryEnding == VictoryEndingKind.MorganaKingCoronation)
            {
                // Act I (0..3.8s): smooth zoom-in 1.00 -> 0.90 framing Castle + Altar + Honor Semicircle
                // Act II (3.8..6.2s): regal close-up 0.90 -> 0.80 on the levitating crowned Vampire King
                // Nouveau chateau, plus grand : cadre plus large pour garder ses fleches a l'image
                float actOne = VictoryCastleArt.Available ? 1.00f : 0.90f;
                float actTwo = VictoryCastleArt.Available ? 0.92f : 0.80f;
                if (t < 3.80f)
                {
                    float u1 = Mathf.Clamp01(t / 3.80f);
                    float e1 = u1 * u1 * (3f - 2f * u1);
                    return Mathf.Lerp(1.00f, actOne, e1);
                }
                float u2 = Mathf.Clamp01((t - 3.80f) / 2.40f);
                float e2 = 1f - Mathf.Pow(1f - u2, 2.6f);
                return Mathf.Lerp(actOne, actTwo, e2);
            }

            float u = Mathf.Clamp01(t / Mathf.Max(0.1f, _victoryAwakeningDuration * 0.78f));
            float ease = 1f - Mathf.Pow(1f - u, 2.4f);
            return Mathf.Lerp(1.00f, 0.86f, ease);
        }

        private float GetVictoryHapticSeismicIntensity()
        {
            if (!IsVictorySequenceActive()) return 0f;
            float t = _victorySeqElapsed;
            float initialPeak = Mathf.Exp(-t * 1.45f) * 0.78f;
            float after1 = Mathf.Exp(-Mathf.Pow((t - 1.65f) / 0.38f, 2f)) * 0.58f;
            float after2 = Mathf.Exp(-Mathf.Pow((t - 3.20f) / 0.35f, 2f)) * 0.42f;
            float rumble = t < 4.0f ? (0.22f + 0.08f * Mathf.Sin(t * 14f)) : 0.08f;
            float fade = t > _victoryAwakeningDuration
                ? Mathf.Clamp01(1f - (t - _victoryAwakeningDuration) / (VictoryTransitionFadeDuration * 0.85f))
                : 1f;
            return Mathf.Clamp01((initialPeak + after1 + after2 + rumble) * fade);
        }

        private void ClearBossHazardsOnlyForVictory()
        {
            for (int i = 0; i < _bossProjectiles.Count; i++)
                if (_bossProjectiles[i] != null && _bossProjectiles[i].Go != null) Destroy(_bossProjectiles[i].Go);
            _bossProjectiles.Clear();

            for (int i = 0; i < _bossHazards.Count; i++)
                if (_bossHazards[i] != null && _bossHazards[i].Go != null) Destroy(_bossHazards[i].Go);
            _bossHazards.Clear();

            for (int i = 0; i < _bossRunes.Count; i++)
                if (_bossRunes[i] != null && _bossRunes[i].Go != null) Destroy(_bossRunes[i].Go);
            _bossRunes.Clear();

            _bossPendingAction = BossPendingAction.None;
            _bossTelegraphTimer = 0f;
            _bossLungeTimer = 0f;
            _bossLungeChainLeft = 0;
            _bossSpiralShotsLeft = 0;
            if (_bossTelegraphSr != null) _bossTelegraphSr.enabled = false;
            if (_bossIceSr != null) _bossIceSr.enabled = false;
        }

        private void TriggerAllEnemiesVictoryFlee()
        {
            int visibleCount = 0;
            for (int i = 0; i < _enemies.Count; i++)
            {
                EnemyEntity e = _enemies[i];
                if (e == null || e.Go == null) continue;
                StartEnemyVictoryFlee(e);
                if (!IsEnemyOffScreen(e.Pos, 0.4f))
                    visibleCount++;
            }

            if (_bossActive && _bossGo != null && _bossSr != null)
            {
                _victoryBossFleeActive = true;
                _victoryBossFleeTimer = 0f;
                Vector2 away = _bossWorldPos - _playerPos;
                _victoryBossFleeDir = away.sqrMagnitude > 0.01f ? away.normalized : Vector2.right;
                SpawnFloatLabel(_bossWorldPos + Vector2.up * 1.85f, "!", new Color(1f, 0.72f, 0.74f, 1f));
                visibleCount++;
            }

            int missing = Mathf.Max(0, 3 - visibleCount);
            if (missing > 0)
                SpawnVictoryPanicFleeEnemies(missing);
        }

        private void SpawnVictoryPanicFleeEnemies(int count)
        {
            float halfH = _cam != null ? _cam.orthographicSize : 8.5f;
            float halfW = halfH * (_cam != null ? _cam.aspect : 1.77f);
            Vector2 center = _cam != null
                ? new Vector2(_cam.transform.position.x, _cam.transform.position.y)
                : _playerPos;

            EnemyKind[] panicKinds = { EnemyKind.Hunter, EnemyKind.Werewolf, EnemyKind.HunterElite, EnemyKind.Exorcist };
            float baseAngle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);

            for (int k = 0; k < count; k++)
            {
                float ang = baseAngle + k * (Mathf.PI * 2f / Mathf.Max(1, count)) + UnityEngine.Random.Range(-0.25f, 0.25f);
                Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                Vector2 pos = new Vector2(
                    center.x + dir.x * halfW * 0.56f,
                    center.y + dir.y * halfH * 0.54f);
                pos.x = Mathf.Clamp(pos.x, WorldConfig.BorderPad + 1.4f, WorldConfig.WorldW - WorldConfig.BorderPad - 1.4f);
                pos.y = Mathf.Clamp(pos.y, WorldConfig.BorderPad + 1.4f, WorldConfig.WorldH - WorldConfig.BorderPad - 1.4f);

                if (Vector2.Distance(pos, _playerPos) < 3.2f)
                {
                    pos = _playerPos + dir * 4.2f;
                    pos.x = Mathf.Clamp(pos.x, WorldConfig.BorderPad + 1.4f, WorldConfig.WorldW - WorldConfig.BorderPad - 1.4f);
                    pos.y = Mathf.Clamp(pos.y, WorldConfig.BorderPad + 1.4f, WorldConfig.WorldH - WorldConfig.BorderPad - 1.4f);
                }

                EnemyKind kind = panicKinds[k % panicKinds.Length];
                SpawnEnemyAt(kind, pos, 5f, false, true);
                if (_enemies.Count > 0)
                    StartEnemyVictoryFlee(_enemies[_enemies.Count - 1]);
            }
        }

        private void UpdateVictoryBossFlee(float dt)
        {
            if (!_victoryBossFleeActive || _bossGo == null || _bossSr == null) return;

            _victoryBossFleeTimer += dt;
            float speed = 13.5f;
            _bossWorldPos += _victoryBossFleeDir * speed * dt;
            _bossGo.transform.position = new Vector3(_bossWorldPos.x, _bossWorldPos.y, 0f);
            _bossSr.sortingOrder = Mathf.RoundToInt(-_bossWorldPos.y * 100f);
            _bossSr.flipX = _victoryBossFleeDir.x < -0.1f;

            float alpha = Mathf.Clamp01(1f - Mathf.Max(0f, _victoryBossFleeTimer - 1.4f) / 0.8f);
            _bossSr.color = new Color(1f, 0.72f, 0.76f, alpha);
            if (_bossAuraSr != null)
            {
                Color ac = _bossAuraSr.color;
                _bossAuraSr.color = new Color(ac.r, ac.g, ac.b, alpha * 0.4f);
            }

            if (alpha <= 0.01f || IsEnemyOffScreen(_bossWorldPos, 3.0f))
            {
                _victoryBossFleeActive = false;
                ClearBossEntities();
            }
        }
    }
}
