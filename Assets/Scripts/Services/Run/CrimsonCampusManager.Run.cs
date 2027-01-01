using System;
using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        private void TriggerDeath(EnemyKind killer, string deathSource = "melee", string bossName = null, Vector2? killerPos = null)
        {
            if (IsAscensionAnimActive() || _isDead || IsVictorySequenceActive() || IsGodModeActive()) return;
            RecordRunEndTelemetry("death", killer, deathSource, bossName);
            ResetTreeClimbState();
            ResetSuperPowersState();
            _isDead = true;
            _deathPadRepeatH = 0f;
            _pointerTarget = null;
            _dashTimer = 0f;
            _dashInvulnTimer = 0f;
            _crimsonFlashAlpha = 0.78f;
            TriggerShake(0.45f, 0.55f);
            TriggerHapticDeath();
            _audio.Play("death");
            StartDeathFallSequence(killerPos);

            _deathTitle = "GAME OVER";
            string morganaReason = GetMorganaDeathReason(deathSource);
            if (morganaReason != null)
            {
                _deathReason = morganaReason;
            }
            else if (deathSource == "holy_fountain")
            {
                _deathReason = CrimsonLoc.Pick(
                    "Une Fontaine d'Eau Benite vous a purifie ! Esquivez les jets ou passez au Bat Dash !",
                    "A Holy Water Fountain purified you! Dodge the sprays or Bat Dash through them!",
                    "Una Fuente de Agua Bendita te purifico! Esquiva los chorros o cruza con Bat Dash!");
            }
            else if (deathSource == "holy_water_jet")
            {
                _deathReason = CrimsonLoc.Pick(
                    "Un jet d'Eau Benite vous a touche ! Esquivez les projectiles des Pretres et des Fontaines !",
                    "A Holy Water jet struck you! Dodge projectiles from Priests and Fountains!",
                    "Un chorro de Agua Bendita te alcanzo! Esquiva los ataques de Sacerdotes y Fuentes!");
            }
            else if (deathSource == "wood_spikes")
            {
                _deathReason = CrimsonLoc.Pick(
                    "Des Piques en Bois ont jailli du sol sous vos pieds ! Esquivez au signal ou utilisez le Bat Dash !",
                    "Floor Wooden Spikes impaled you! Dodge on the warning telegraph or Bat Dash over them!",
                    "Los Picos de Madera del piso te atravesaron! Esquiva con el aviso o usa Bat Dash!");
            }
            else if (deathSource == "wooden_arrow")
            {
                _deathReason = CrimsonLoc.Pick(
                    "Une fleche en bois de Chasseur vous a transperce ! Esquivez les tirs au Bat Dash !",
                    "A Hunter's wooden arrow pierced you! Dodge incoming arrows with Bat Dash!",
                    "Una flecha de madera de Cazador te atraveso! Esquiva las flechas con Bat Dash!");
            }
            else if (deathSource == "wooden_spear")
            {
                _deathReason = CrimsonLoc.Pick(
                    "Une lance en bois de Chasseur vous a empale ! Esquivez ses salves au Bat Dash !",
                    "A Hunter's wooden spear impaled you! Dodge the spear volleys with Bat Dash!",
                    "Una lanza de madera de Cazador te empalo! Esquiva sus rafagas con Bat Dash!");
            }
            else if (deathSource == "solar_ray")
            {
                _deathReason = CrimsonLoc.Pick(
                    "Un Rayon de Soleil vous a reduit en cendres ! Esquivez au signal dore ou traversez au Bat Dash !",
                    "A Solar Ray burned you to ashes! Dodge on the golden telegraph or Bat Dash through it!",
                    "Un Rayo de Sol te redujo a cenizas! Esquiva con el aviso dorado o cruza con Bat Dash!");
            }
            else if (deathSource == "wolf_claw")
            {
                _deathReason = CrimsonLoc.Pick(
                    "Dechiquete par un Coup de Griffe de Loup-Garou ! Esquivez ses bonds et griffes au Bat Dash !",
                    "Ripped apart by a Werewolf Claw Slash! Dodge its leaps and claw arcs with Bat Dash!",
                    "Desgarrado por un Zarpazo de Hombre Lobo! Esquiva sus saltos y garras con Bat Dash!");
            }
            else if (deathSource == "alpha_howl_wave")
            {
                _deathReason = CrimsonLoc.Pick(
                    "Pulverise par le Hurlement de Meute de l'Alpha ! Traversez son onde de choc au Bat Dash !",
                    "Shattered by the Alpha's Pack Howl Shockwave! Bat Dash through the shockwave ring!",
                    "Destrozado por el Aullido de Manada del Alfa! Cruza su onda de choque con Bat Dash!");
            }
            else if (deathSource == "werewolf_boss_shockwave" || killer == EnemyKind.WerewolfBoss)
            {
                _deathReason = CrimsonLoc.Pick(
                    "Un Boss Loup-Garou (Fenrir) vous a aneanti ! Esquivez ses doubles bonds et ondes de choc au Bat Dash !",
                    "A Werewolf Boss (Fenrir) crushed you! Dodge its chained leaps and shockwaves with Bat Dash!",
                    "Un Jefe Hombre Lobo (Fenrir) te destrozo! Esquiva sus saltos dobles y ondas de choque con Bat Dash!");
            }
            else if (killer == EnemyKind.Varehim)
            {
                float huntDur = Mathf.Max(VarehimHuntDurationSec, _activeVarehimMaxDurationSec);
                _deathReason = CrimsonLoc.Pick6(
                    $"Varehim vous a rattrape et execute ! Fuyez ou esquivez au Bat Dash pendant {huntDur:0.#}s !",
                    $"Varehim caught and executed you! Flee or dodge with Bat Dash for {huntDur:0.#}s!",
                    $"Varehim te alcanzo y ejecuto! Huye o esquiva con Bat Dash durante {huntDur:0.#}s!",
                    $"Varehim hat dich eingeholt und hingerichtet! Flieh oder weiche {huntDur:0.#}s lang mit dem Dash aus!",
                    $"Varehim ti ha raggiunto e giustiziato! Fuggi o schiva con lo Scatto per {huntDur:0.#}s!",
                    $"Varehim alcancou e executou voce! Fuja ou desvie com o Dash por {huntDur:0.#}s!");
            }
            else if (killer == EnemyKind.HunterElite)
                _deathReason = CrimsonLoc.Pick(
                    "Un Inquisiteur d'Argent vous a transperce. Esquivez ses salves d'argent au Bat Dash !",
                    "A Silver Inquisitor pierced you. Dodge his silver volleys with Bat Dash!",
                    "Un Inquisidor de Plata te atraveso. Esquiva sus rafagas de plata con el Bat Dash!");
            else if (killer == EnemyKind.Exorcist)
                _deathReason = CrimsonLoc.Pick(
                    "Un Exorciste vous a purifie par l'eau benite. Esquivez son jet ou traversez-le au Bat Dash !",
                    "An Exorcist purified you with holy water. Sidestep the drop or Bat Dash right through it!",
                    "Un Exorcista te purifico con agua bendita. Esquiva su gota o cruzala con Bat Dash!");
            else if (killer == EnemyKind.PackHound)
                _deathReason = CrimsonLoc.Pick(
                    "Un Limier de Meute vous a rattrape et dechiquete. Esquivez ses charges au Bat Dash !",
                    "A Pack Hound caught up and tore you apart. Dodge its charges with Bat Dash!",
                    "Un Sabueso de Manada te alcanzo y desgarro. Esquiva sus cargas con Bat Dash!");
            else if (killer == EnemyKind.Hunter)
                _deathReason = CrimsonLoc.Pick(
                    "Un Chasseur de Vampire vous a rattrape. Sacrifiez votre meute avant que la notoriete n'explose !",
                    "A Vampire Hunter caught you. Sacrifice your pack before notoriety explodes!",
                    "Un Cazador de Vampiros te alcanzo. Sacrifica tu manada antes de que explote la notoriedad!");
            else if (killer == EnemyKind.WerewolfAlpha)
                _deathReason = CrimsonLoc.Pick(
                    "Un Loup-Garou Alpha vous a dechiquete. Esquivez ses bonds telegraphies ou tentez l'Ascension !",
                    "An Alpha Werewolf tore you apart. Dodge its telegraphed leaps or try Ascension!",
                    "Un Hombre Lobo Alfa te desgarro. Esquiva sus saltos telegrafiados o intenta la Ascension!");
            else
                _deathReason = CrimsonLoc.Pick(
                    "Un Loup-Garou attire par votre sang vous a devore. Depensez votre sang ou declenchez une Ascension !",
                    "A Werewolf drawn by your blood devoured you. Spend your blood or trigger an Ascension!",
                    "Un Hombre Lobo atraido por tu sangre te devoro. Gasta tu sangre o inicia una Ascension!");

            // Duel de Morgana atteint : la mort ne coute que le duel (MorganaRetry.cs)
            if (TryKeepRunForMorganaRetry()) return;

            int potential = CrimsonBalance.CalcRunPrestigePoints(_state, false, false);
            int bankedRoses = Math.Max(0, _state.roses);
            int ownedRelicLevels = CrimsonBalance.CalcTotalMetaLevelsBought(_state);

            // Mort punitive : perte totale des ameliorations (Boutique + Reliques) et de toutes les Roses
            // (seule une Ascension / resurrection volontaire permet de conserver Reliques et Roses)
            _deathSalvagedRoses = 0;
            _deathLostRoses = bankedRoses + potential;
            _deathLostRelics = ownedRelicLevels;

            _state.roses = 0;
            _state.lifetimeRoses = 0;
            if (_state.metaUpgrades != null) _state.metaUpgrades.Clear();
            _state.semesters = 0;
            _state.activeBloodPacts = 0;
            _state.pendingBloodPacts = 0;
            _state.eternalNightAchieved = false;
            _state.morganaTauntStage = 0;
            _state.morganaPendingTauntStage = 0;
            _state.morganaFinalDuelPending = false;
            ClearMorganaDuelHazards();
            _state.varehimSurvivedCount = 0;
            _state.totalRuns++;
            _state.runInProgressAlive = false;
            _state.hasSavedPlayerPos = false;
            _state.savedHunterHeat = 0f;
            _state.EnsureValid();

            SaveGame(false);
        }

        private void RestartAfterDeath(bool openEternalGrimoire = false)
        {
            if (_deathRetriesMorganaDuel)
            {
                RestartMorganaDuelAfterDeath();
                return;
            }
            _isDead = false;
            ResetRunKeepMeta();
            SaveGame(false);
            if (openEternalGrimoire && IsSeleneAwake())
            {
                OpenGrimoireTab(GrimoireTabEternal, 0);
                ShowToast(CrimsonLoc.Pick("Grimoire Eternel ouvert. Investis tes Roses Eternelles !", "Eternal Grimoire opened. Invest your Eternal Roses!", "Grimorio Eterno abierto. Invierte tus Rosas Eternas!"));
            }
            else
            {
                ShowToast(CrimsonLoc.Pick(
                    "Nouvelle run a zero ! Fais une Ascension volontaire avant de mourir pour garder tes Roses.",
                    "Fresh run from scratch! Trigger a voluntary Ascension before dying to keep your Roses.",
                    "Nueva partida desde cero! Haz una Ascension voluntaria antes de morir para conservar tus Rosas."));
            }
        }

        private void ResetRunKeepMeta()
        {
            ResetTouch();
            _touchZoom = 1f;
            StopTrailerMode(false);
            _showVictoryOverlay = false;
            _fx?.DryGround();
            _state.EnsureValid();
            _state.blood = CrimsonBalance.CalcStartBlood(_state);
            _state.runBlood = 0.0;
            for (int i = 0; i < _state.girlCounts.Length; i++)
            {
                _state.girlCounts[i] = 0;
                _state.sacrificedCounts[i] = 0;
            }
            _state.upgrades.Clear();
            _state.equippedSuperPowerId = "";
            _state.repGlamour = 0;
            _state.repBoots = 0;
            _state.repParty = 0;
            _state.repLure = 0;
            _state.repRitual = 0;
            _state.repWard = 0;
            _state.repTithe = 0;
            _state.moonCharge = 0f;
            _state.moonTimeLeft = 0f;
            _state.runMaxThreatTier = 0;
            _state.runMaxRank = 1;
            _state.runSacrificeCount = 0;
            _state.runHuntedSacrifices = 0;
            _state.runPerfectDodges = 0;
            _state.runSurvivalTimeSec = 0f;
            _state.runInProgressAlive = false;
            _state.hasSavedPlayerPos = false;
            _state.savedPlayerPosX = 0f;
            _state.savedPlayerPosY = 0f;
            _state.savedPlayerDir = 0;
            _state.savedHunterHeat = 0f;
            _state.activeBloodPacts = _state.pendingBloodPacts;
            _state.bloodShieldsLeft = 0;
            _state.morganaFinalDuelPending = false;
            _state.runAltarMemoryMinor = 0;
            _state.runAltarMemoryMajor = 0;
            _state.runAltarMemoryEclipse = 0;
            _state.EnsureValid();

            ClearList(_followers);
            ClearList(_roamingGirls);
            _girlSpawnSeq = 0;
            ClearEnemies();
            ClearHolyWaterZones();
            ClearProjectiles();
            ClearBossEntities();
            ResetMorganaAntagonistState();
            if (_ascResetInProgress)
                ArmMorganaVisitIfPendingAfterAscension();
            ClearRitualsAndParticles();
            CancelAscensionAnim();
            CleanupDeathVisuals();
            CleanupVictorySequence();
            ResetTreeClimbState();
            ResetTreeReactionsState();
            ResetNightAndRaidsState();
            ResetSolarSpotlightsForRun();
            InitNgPlusForActiveMap();
            _specialEnemyCheckTimer = 8f;
            _postSacrificeSpawnGraceTimer = 0f;
            _rebirthGrace = 0f;
            _pendingRebirthHunt = null;
            _packWarningShownForCycle = false;
            _packCriticalWarningShownForCycle = false;

            _playerPos = WorldConfig.PlayerStartPos;
            _prevPlayerPosForVel = _playerPos;
            _playerVelocity = Vector2.zero;
            SyncCompanionVisuals(snapToPlayer: true);
            _pointerTarget = null;
            _altarTimer = 0f;
            _pulseCooldown = 0f;
            _dashTimer = 0f;
            _dashInvulnTimer = 0f;
            _dashCooldown = 0f;
            _dashCharges = GetMaxDashCharges();
            ResetDashFormState();
            ResetSuperPowersState();
            ResetPowerLights();
            ResetCharmKissPose();
            _hunterHeat = 0f;
            _hunterCheckTimer = hunterCheckInterval;
            _werewolfCheckTimer = werewolfCheckInterval;
            _passiveBloodAccum = 0.0;
            _passiveBloodTickTimer = 0f;
            _lastThreatTier = CrimsonBalance.CalcEffectiveThreatTier(_state);
            _followerRedIntensity = 0f;
            _sacrificeHitstopLeft = 0f;
            _sacrificeAftershockTimer = 0f;
            _sacZoomTimer = 0f;
            _altarGroundMemory?.Clear();
            _altarEvolution?.ResetForRun(0f, false);
            _isDead = false;
            _deathRetriesMorganaDuel = false;
            _deathSalvagedRoses = 0;
            _deathLostRoses = 0;
            _deathLostRelics = 0;
            CrimsonGamepad.StopHaptics();
            CrimsonGamepad.ClearLightFlash();

            UpdateAltarAscensionVisual(true);
            UpdateBloodShieldVisual(0f);
            ResetHudAnimationsOnRestart();
            ResetRankVisualState();
            ResetBloodGoalVisualState();
            ResetSpiderChartVisualState();

            int initialGirls = Math.Min(GetMaxRoamingGirls(), 14 + CrimsonBalance.GetMetaLevel(_state, "meta_bloom") * 2);
            for (int i = 0; i < initialGirls; i++) SpawnRoamingGirl();
            ReconcileTutorialAfterReset();
            ResetTeddyVarehimRunState(true);
            ResetGirlCliquesState();
            RefreshPlayerSprite();
            ResetRunTelemetry();
        }

        /// <summary>
        /// Demarre une nouvelle partie propre sur une carte (apres une victoire) :
        /// reinitialise Sang, Ameliorations, Roses, Reliques, Ascensions et Pactes,
        /// tout en conservant les recompenses permanentes debloquees (Roi Vampire,
        /// compagnons NG+, Costume Dore, Armoire, tutoriel et records).
        /// </summary>
        private void ResetMapChallengeKeepRewards()
        {
            if (_state != null)
            {
                _state.roses = 0;
                if (_state.metaUpgrades != null) _state.metaUpgrades.Clear();
                _state.semesters = 0;
                _state.activeBloodPacts = 0;
                _state.pendingBloodPacts = 0;
                _state.activeContractProgress = 0;
                _state.varehimSurvivedCount = 0;
                _state.eternalNightAchieved = false;
                _state.morganaTauntStage = 0;
                _state.morganaPendingTauntStage = 0;
                _state.victoryModalDismissed = false;
                _state.lunarSealsBroken = 0;
                _state.eternalMoonBlood = 0.0;
                _state.totalRuns++;
            }
            ResetRunKeepMeta();
        }

        private void ResetEverythingInternal()
        {
            PlayerPrefs.DeleteKey(WorldConfig.SaveKey);
            PlayerPrefs.DeleteKey(WorldConfig.LegacySaveKeyV3);
            PlayerPrefs.DeleteKey(WorldConfig.LegacySaveKeyV2);
            PlayerPrefs.DeleteKey(PrefIntroStorySeen);
            PlayerPrefs.Save();
            DeleteCloudSaveFile();

            bool keepSound = _state != null ? _state.soundOn : true;
            _state = new SaveState { soundOn = keepSound, introStorySeen = false };
            _state.EnsureValid();
            _showVictoryOverlay = false;
            _drawerOpen = false;
            _drawerAnimT = 0f;
            _toasts.Clear();

            MapVariantDefinition classicMap = MapVariantCatalog.GetById("classic");
            if (classicMap != null && (_activeMap == null || !string.Equals(_activeMap.Id, classicMap.Id, StringComparison.OrdinalIgnoreCase)))
            {
                _activeMap = classicMap;
                _fx?.PrepareWorldRebuild();
                if (_campusWorldRoot != null)
                {
                    Destroy(_campusWorldRoot);
                    _campusWorldRoot = null;
                }
                BuildCampusWorld();
                UpdateEnemyNavFlowField(true);
                if (_cam != null)
                    _cam.backgroundColor = CrimsonDisplayProfile.GetBackdropColor(classicMap.CameraBgColor);
            }

            ResetRunKeepMeta();
            InitTutorial();
            InitEternalMoon();
            InitMissions();
            InitBossSystem();
            InitCampusMerchants();
            InitMorganaAntagonist();
            InitProgressiveUnlocks();
            SaveGame(false);
        }

        private void ClearList(List<GirlEntity> list)
        {
            foreach (GirlEntity g in list) if (g.Go != null) Destroy(g.Go);
            list.Clear();
        }

        private void ClearEnemies()
        {
            foreach (EnemyEntity e in _enemies) if (e.Go != null) Destroy(e.Go);
            _enemies.Clear();
            ClearEnemyAttackEffects();
            ClearNgShockwaves();
            CleanupVarehimPortals();
        }

        private void ClearProjectiles()
        {
            foreach (ProjectileEntity p in _projectiles) if (p.Go != null) Destroy(p.Go);
            _projectiles.Clear();
        }

        private void ClearRitualsAndParticles()
        {
            foreach (SacrificeGhost g in _sacrificeGhosts) { if (g.Go) Destroy(g.Go); if (g.BeamGo) Destroy(g.BeamGo); }
            _sacrificeGhosts.Clear();
            foreach (RitualSigilFx fx in _ritualFx) if (fx.Go) Destroy(fx.Go);
            _ritualFx.Clear();
            _sacrificeShow.Clear();
            _audio?.StopSacrificeCascade();
            foreach (ParticleFx p in _particles) if (p.Go) Destroy(p.Go);
            _particles.Clear();
            _floatLabels.Clear();
            CleanupVarehimPortals();
            ClearHypnoWave();
            _fx?.ClearTransientFx();
            _fx?.ResetDecorLife();
        }

        private string GetCurrentZoneName()
        {
            return GetZoneNameAt(_playerPos);
        }

        private string GetZoneNameAt(Vector2 pos)
        {
            MapVariantDefinition map = GetActiveMap();
            if (map != null && map.Zones != null)
            {
                for (int i = 0; i < map.Zones.Length; i++)
                {
                    MapZoneLabel z = map.Zones[i];
                    if (z != null && z.Bounds.Contains(pos))
                        return z.NameDe != null
                            ? CrimsonLoc.Pick6(z.NameFr, z.NameEn, z.NameEs, z.NameDe, z.NameIt, z.NamePt)
                            : CrimsonLoc.Pick(z.NameFr, z.NameEn, z.NameEs);
                }
                return CrimsonLoc.Pick(map.DefaultZoneFr, map.DefaultZoneEn, map.DefaultZoneEs);
            }
            return CrimsonLoc.Pick("COUR CENTRALE", "CENTRAL COURTYARD", "PATIO CENTRAL");
        }

        private bool HasAffordableUpgrade()
        {
            if (!_touchMode && !IsCharmPulseUnlocked() && _state.blood >= CharmPulseUnlockCost) return true;
            if (!IsDashUnlocked() && _state.blood >= BatDashUnlockCost) return true;
            foreach (PowerEvolutionDef evo in GameCatalog.PowerEvolutions)
            {
                if (!IsPowerEvolutionOwned(evo.Id) &&
                    CrimsonBalance.IsRankUnlocked(_state, evo.RequiredRank) &&
                    IsPowerEvolutionPrereqMet(evo) &&
                    _state.blood >= evo.Cost)
                    return true;
            }
            foreach (SuperPowerDef sp in GameCatalog.SuperPowers)
            {
                if (!IsSuperPowerOwned(sp.Id) &&
                    CrimsonBalance.IsRankUnlocked(_state, sp.RequiredRank) &&
                    _state.blood >= sp.Cost)
                    return true;
            }
            foreach (RepeatableUpgrade rep in GameCatalog.RepeatableUpgrades)
            {
                if (CrimsonBalance.IsRankUnlocked(_state, rep.RequiredRank) &&
                    GetRepLevel(rep.Id) < rep.MaxLevel &&
                    _state.blood >= GetRepCost(rep))
                    return true;
            }
            foreach (SexyUpgrade u in GameCatalog.SexyUpgrades)
            {
                if (CrimsonBalance.IsRankUnlocked(_state, u.RequiredRank) &&
                    !_state.upgrades.Contains(u.Id) &&
                    _state.blood >= u.Cost)
                    return true;
            }
            if (CrimsonBalance.CalcRunPrestigePoints(_state, IsPlayerAtAltar(), false) >= 1) return true;
            foreach (MetaUpgradeDef m in GameCatalog.MetaUpgrades)
            {
                int lvl = CrimsonBalance.GetMetaLevel(_state, m.Id);
                if (lvl < m.MaxLevel && _state.roses >= CrimsonBalance.GetMetaUpgradeCost(m, lvl)) return true;
            }
            return false;
        }

        private Rect GetTopLeftHudRect()
        {
            if (_touchMode) return new Rect(HudLeft + 14f, 14f - (1f - EaseOutCubic(_hudIntroT)) * 70f, 252f, 54f);
            double passive = _state != null ? CrimsonBalance.CalcPassiveBloodPerSec(_state, GetBloodMultiplier()) : 0.0;
            int girls = _state != null ? GetTotalGirls() : 0;

            float w = 188f;
            if (passive > 0.0) w += 68f;
            if (girls >= 2) w += 66f;

            float introSlide = (1f - EaseOutCubic(_hudIntroT)) * -64f;
            return new Rect(HudLeft + 14f, 14f + introSlide, w, 46f);
        }

        private Rect GetEternalMoonMiniBarRect()
        {
            float introSlide = (1f - EaseOutCubic(_hudIntroT)) * -64f;
            return new Rect(HudLeft + 14f, 66f + introSlide, 188f, 26f);
        }

        private Rect GetBottomDockRect()
        {
            float dockW = 168f;
            float dockH = _touchMode ? 26f : 14f;
            float shopW = GetDrawerWidth();
            float cx = Mathf.Lerp(HudCenterX, HudLeft + (HudSafeW - shopW) * 0.5f, EaseOutCubic(_drawerAnimT));
            float introSlide = (1f - EaseOutCubic(_hudIntroT)) * 98f;
            return new Rect(cx - dockW * 0.5f, UiH - dockH - 12f + introSlide, dockW, dockH);
        }

        private bool IsPointerOverUi()
        {
            if (_onSplashScreen || _onStoryScreen || _onLandingScreen || _paused || _isDead || _showVictoryOverlay || _showConfirmModal || _showMapSelectorModal || _showWardrobeModal)
                return true;
            if (IsTrailerView()) return false;
            if (ShowTouchControls()) return true;
            return IsHudPoint(ScreenToUi(Input.mousePosition));
        }

        private bool IsHudPoint(Vector2 m)
        {
            if (_drawerAnimT > 0.05f)
            {
                float shopW = GetDrawerWidth();
                float drawerSlideX = Mathf.Lerp(HudRight + 16f, HudRight - shopW - 10f, EaseOutCubic(_drawerAnimT));
                if (m.x >= drawerSlideX - 4f && m.x <= drawerSlideX + shopW + 4f) return true;
            }
            if (GetTopLeftHudRect().Contains(m)) return true;
            if (!_isDead && !_showVictoryOverlay && GetSurvivalTimerRect().Contains(m)) return true;
            if (!_isDead && !_showVictoryOverlay && IsMapSwitcherAvailable() && GetMapQuickSwitcherRect().Contains(m)) return true;
            Rect varehimR = GetNgPlusVarehimCountdownRect();
            if (varehimR.width > 1f && varehimR.Contains(m)) return true;
            Rect godR = GetGodModeBadgeRect();
            if (godR.width > 1f && godR.Contains(m)) return true;
            if (!IsMorganaDuelActive() && !_bossActive && GetBloodGoalBarRect().Contains(m)) return true;
            Rect firstAscR = GetFirstAscensionIndicatorRect();
            if (firstAscR.width > 1f && firstAscR.Contains(m)) return true;
            if (!_touchMode && HasAnySuperPowerOwned())
            {
                Rect spR = GetSuperPowersDockRect();
                if (new Rect(spR.x - 4f, spR.y - 6f, spR.width + 8f, spR.height + 10f).Contains(m)) return true;
            }
            Rect tutoRect = GetTutorialOverlayRect();
            if (tutoRect.width > 1f && tutoRect.Contains(m)) return true;
            Rect tipRect = GetTutorialContextTipRect();
            if (tipRect.width > 1f && tipRect.Contains(m)) return true;
            if ((ShouldShowUpgradeIncentive() || _upgradeIncentiveAnimT > 0.01f) && GetUpgradeIncentiveRect(GetBottomDockRect()).Contains(m)) return true;
            if (GetMinimapRect().Contains(m)) return true;
            return false;
        }
    }
}
