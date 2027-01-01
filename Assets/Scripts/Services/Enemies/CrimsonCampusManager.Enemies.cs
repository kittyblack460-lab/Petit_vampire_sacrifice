using System;
using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // CHASSEURS EVOLUTIFS, MEUTE DE LOUPS-GAROUS, LIMIERS & EXORCISTES
        // =====================================================================
        private float _specialEnemyCheckTimer;
        private int _lastSpawnSector = -1;
        private float _postSacrificeSpawnGraceTimer;
        private bool _packWarningShownForCycle;
        private bool _packCriticalWarningShownForCycle;

        private int CountActiveNonRetreatingEnemies()
        {
            int n = 0;
            for (int i = 0; i < _enemies.Count; i++)
            {
                if (!_enemies[i].IsRetreating && _enemies[i].Kind != EnemyKind.Varehim) n++;
            }
            return n;
        }

        private static int GetSacrificeRetreatPriority(EnemyEntity e)
        {
            if (e.IsRaidUnit) return 4;
            switch (e.Kind)
            {
                case EnemyKind.Hunter:
                case EnemyKind.PackHound:
                    return 0;
                case EnemyKind.HunterElite:
                case EnemyKind.WerewolfAlpha:
                    return 1;
                case EnemyKind.Exorcist:
                case EnemyKind.Werewolf:
                    return 2;
                default:
                    return 3;
            }
        }

        private int DisperseEnemiesAfterSacrifice(int sacrificedCount, bool atAltar, Vector2 ritualCenter)
        {
            if (_state == null || IsPeacefulEternalNightActive() || _bossActive || IsMorganaDuelActive() || sacrificedCount <= 0)
                return 0;

            bool permHunt = CrimsonBalance.HasPact(_state, BloodPactFlags.PermanentHunt);
            float minHeat = permHunt ? 35f : 0f;
            _hunterHeat = minHeat;
            _packWarningShownForCycle = false;
            _packCriticalWarningShownForCycle = false;
            _postSacrificeSpawnGraceTimer = Mathf.Clamp(2.5f + sacrificedCount * 0.25f, 3.0f, 6.0f);

            const float minDisperseDistSq = 4.8f * 4.8f;
            List<EnemyEntity> candidates = new List<EnemyEntity>();
            int remainingWolves = 0;
            for (int i = 0; i < _enemies.Count; i++)
            {
                EnemyEntity e = _enemies[i];
                if (e == null || e.IsRetreating || e.Kind == EnemyKind.Varehim) continue;
                if (IsWolfKind(e.Kind))
                    remainingWolves++;
                // Ne jamais annuler un ennemi en plein bond/attaque ou deja au contact du joueur
                if (e.LungeActive > 0f || e.TelegraphTimer > 0f || (e.Pos - _playerPos).sqrMagnitude < minDisperseDistSq)
                    continue;
                candidates.Add(e);
            }
            if (candidates.Count == 0) return 0;

            int toRetreat = CrimsonBalance.CalcSacrificeRetreatCount(candidates.Count, sacrificedCount, atAltar, permHunt);
            if (toRetreat <= 0) return 0;

            candidates.Sort((a, b) =>
            {
                int pa = GetSacrificeRetreatPriority(a);
                int pb = GetSacrificeRetreatPriority(b);
                if (pa != pb) return pa.CompareTo(pb);
                float da = (a.Pos - _playerPos).sqrMagnitude;
                float db = (b.Pos - _playerPos).sqrMagnitude;
                return db.CompareTo(da);
            });

            int retreated = 0;
            for (int i = 0; i < candidates.Count && retreated < toRetreat; i++)
            {
                EnemyEntity e = candidates[i];
                // Toujours conserver au minimum un loup-garou en chasse sur le campus
                if (IsWolfKind(e.Kind) && remainingWolves <= 1)
                    continue;
                if (IsWolfKind(e.Kind))
                    remainingWolves--;
                StartEnemyRetreat(e, false);
                SpawnBurst(e.Pos + Vector2.up * 0.5f, 4, GameCatalog.Hex("#fb7185"));
                retreated++;
            }

            if (!_touchMode && retreated > 0)
            {
                SpawnFloatLabel(
                    _playerPos + Vector2.up * 2.55f,
                    CrimsonLoc.Pick6($"-{retreated} ENNEMI(S) REPOUSSE(S) !", $"-{retreated} ENEMY(S) DISPERSED!", $"-{retreated} ENEMIGO(S) DISPERSADO(S)!", $"-{retreated} FEIND(E) VERTRIEBEN!", $"-{retreated} NEMICO(I) RESPINTO(I)!", $"-{retreated} INIMIGO(S) DISPERSADO(S)!"),
                    GameCatalog.Hex("#86efac"));
            }

            return retreated;
        }

        private static bool IsHunterKind(EnemyKind k)
        {
            return k == EnemyKind.Hunter || k == EnemyKind.HunterElite || k == EnemyKind.PackHound || k == EnemyKind.Exorcist;
        }

        private static bool IsWolfKind(EnemyKind k)
        {
            return k == EnemyKind.Werewolf || k == EnemyKind.WerewolfAlpha || k == EnemyKind.WerewolfBoss;
        }

        private int CountActiveNonRetreatingWolves()
        {
            int n = 0;
            for (int i = 0; i < _enemies.Count; i++)
            {
                EnemyEntity e = _enemies[i];
                if (e == null || e.IsRetreating || IsEnemyTreeRetreating(e)) continue;
                if (IsWolfKind(e.Kind)) n++;
            }
            return n;
        }

        private void CountActivePredators(out int activeHunters, out int activeWolves, out int activeElites, out int activeAlphas)
        {
            activeHunters = 0;
            activeWolves = 0;
            activeElites = 0;
            activeAlphas = 0;
            for (int i = 0; i < _enemies.Count; i++)
            {
                if (_enemies[i].IsRetreating || IsEnemyTreeRetreating(_enemies[i])) continue;
                EnemyKind k = _enemies[i].Kind;
                if (k == EnemyKind.Hunter || k == EnemyKind.PackHound || k == EnemyKind.Exorcist) activeHunters++;
                else if (k == EnemyKind.HunterElite) { activeHunters++; activeElites++; }
                else if (k == EnemyKind.Werewolf) activeWolves++;
                else if (k == EnemyKind.WerewolfAlpha || k == EnemyKind.WerewolfBoss) { activeWolves++; activeAlphas++; }
            }
        }

        private int CountActiveCoreHunters()
        {
            int n = 0;
            for (int i = 0; i < _enemies.Count; i++)
            {
                EnemyEntity e = _enemies[i];
                if (e == null || e.IsRetreating || IsEnemyTreeRetreating(e)) continue;
                if (e.Kind == EnemyKind.Hunter || e.Kind == EnemyKind.HunterElite) n++;
            }
            return n;
        }

        private int CountActiveExorcists()
        {
            int n = 0;
            for (int i = 0; i < _enemies.Count; i++)
            {
                EnemyEntity e = _enemies[i];
                if (e == null || e.IsRetreating || IsEnemyTreeRetreating(e)) continue;
                if (e.Kind == EnemyKind.Exorcist) n++;
            }
            return n;
        }

        private int CountActiveAlphaWolves()
        {
            int n = 0;
            for (int i = 0; i < _enemies.Count; i++)
            {
                EnemyEntity e = _enemies[i];
                if (e == null || e.IsRetreating || IsEnemyTreeRetreating(e)) continue;
                if (e.Kind == EnemyKind.WerewolfAlpha || e.Kind == EnemyKind.WerewolfBoss) n++;
            }
            return n;
        }

        private bool IsUnderStrictRosterCap(EnemyKind kind)
        {
            if (kind == EnemyKind.PackHound) return false;
            if (kind == EnemyKind.Exorcist) return CountActiveExorcists() < 1;
            if (kind == EnemyKind.Hunter || kind == EnemyKind.HunterElite) return CountActiveCoreHunters() < 1;
            if (kind == EnemyKind.WerewolfBoss) return false;
            if (kind == EnemyKind.WerewolfAlpha) return CountActiveAlphaWolves() < 1;
            return true;
        }

        private void CountSpecialEnemies(out int activeHounds, out int activeExorcists)
        {
            activeHounds = 0;
            activeExorcists = 0;
            for (int i = 0; i < _enemies.Count; i++)
            {
                if (_enemies[i].IsRetreating) continue;
                if (_enemies[i].Kind == EnemyKind.PackHound) activeHounds++;
                else if (_enemies[i].Kind == EnemyKind.Exorcist) activeExorcists++;
            }
        }

        private void UpdateThreatsAndEnemies(float dt, float varehimDt = -1f)
        {
            if (AreThreatsHeldByRebirth()) return;
            if (IsMorganaEnemyIceActive())
            {
                UpdateMorganaEnemyIce(varehimDt >= 0f ? varehimDt : dt);
                return;
            }
            bool morganaVisitQuiet = ShouldPauseEnemiesForMorganaVisit();
            if (!morganaVisitQuiet)
                UpdateNightEscalationAndRaids(dt);

            // Pendant le climax de victoire, les ennemis restent animes pour fuir hors de l'ecran
            if (IsVictorySequenceActive())
            {
                _hunterHeat = 0f;
                UpdateActiveEnemies(dt, GetTotalGirls(), 0, varehimDt);
                return;
            }

            // Pendant le duel final contre Morgana, zero ennemi classique ou invoque n'est autorise
            if (IsMorganaDuelActive())
            {
                _hunterHeat = 0f;
                if (_enemies.Count > 0) ClearEnemies();
                if (_holyWaterZones.Count > 0) ClearHolyWaterZones();
                if (_projectiles.Count > 0) ClearProjectiles();
                UpdateSolarSpotlights(dt, 0);
                return;
            }

            // Nuit Eternelle (uniquement paisible sur la carte normale) ou duel de Boss : aucun predateur classique
            bool isNgPlus = IsNgPlusMapActive();
            bool peacefulEternal = IsPeacefulEternalNightActive();
            if (peacefulEternal || _bossActive)
            {
                _hunterHeat = 0f;
                bool keepVarehim = _teddyVarehimTestEnabled && !_bossActive && HasActiveVarehim();
                if (keepVarehim)
                {
                    ClearNonVarehimEnemies();
                    if (_holyWaterZones.Count > 0) ClearHolyWaterZones();
                    UpdateSolarSpotlights(dt, 0);
                    if (_projectiles.Count > 0 && peacefulEternal) ClearProjectiles();
                    UpdateActiveEnemies(dt, GetTotalGirls(), 0, varehimDt);
                    return;
                }
                if (_enemies.Count > 0) ClearEnemies();
                if (_holyWaterZones.Count > 0) ClearHolyWaterZones();
                UpdateSolarSpotlights(dt, 0);
                if (_projectiles.Count > 0 && peacefulEternal) ClearProjectiles();
                return;
            }

            // Visite physique courte de Morgana apres Ascension (4s) : aucun ennemi pour laisser lire tranquillement
            if (morganaVisitQuiet)
            {
                _hunterHeat = 0f;
                UpdateHolyWaterZones(dt);
                UpdateSolarSpotlights(dt, 0);
                UpdateActiveEnemies(dt, GetTotalGirls(), 0, varehimDt);
                return;
            }

            // Pendant le tutoriel : presence progressive d'ennemis doux (1 Loup-Garou lent au depart, puis +1 Chasseur apres le Dash)
            if (IsTutorialEnemiesMode())
            {
                UpdateTutorialEnemies(dt, varehimDt);
                return;
            }

            CountActivePredators(out int activeHunters, out int activeWolves, out _, out int activeAlphas);
            CountSpecialEnemies(out _, out int activeExorcists);
            int activeTotal = activeHunters + activeWolves;

            if (_postSacrificeSpawnGraceTimer > 0f)
                _postSacrificeSpawnGraceTimer = Mathf.Max(0f, _postSacrificeSpawnGraceTimer - dt);
            bool spawnPausedAfterSacrifice = _postSacrificeSpawnGraceTimer > 0f && !IsInquisitionRaidActive();

            bool inTree = IsPlayerClimbingOrDropping();
            int followersCount = GetTotalGirls();
            int hunterThresh = CrimsonBalance.CalcHunterThreshold(_state);
            int packExcess = Math.Max(0, followersCount - hunterThresh);
            if (followersCount < hunterThresh)
            {
                _packWarningShownForCycle = false;
                _packCriticalWarningShownForCycle = false;
            }
            else
            {
                if (!_packWarningShownForCycle && packExcess >= 4)
                {
                    _packWarningShownForCycle = true;
                    ShowToast(CrimsonLoc.Pick(
                        "Meute nombreuse ! Les ennemis affluent : sacrifie a l'Autel pour calmer la traque !",
                        "Large pack! Enemies are swarming in: sacrifice at the Altar to calm the hunt!",
                        "Manada grande! Llegan mas enemigos: sacrifica en el Altar para calmar la caza!"));
                }
                if (!_packCriticalWarningShownForCycle && packExcess >= 10)
                {
                    _packCriticalWarningShownForCycle = true;
                    ShowToast(CrimsonLoc.Pick(
                        "MEUTE CRITIQUE ! Les predateurs s'agitent et accelerent : fonce sacrifier a l'Autel !",
                        "CRITICAL PACK! Predators are agitated and speeding up: rush to sacrifice at the Altar!",
                        "MANADA CRITICA! Los depredadores se agitan y aceleran: corre a sacrificar al Altar!"));
                }
            }

            float heatRate = CrimsonBalance.CalcHunterHeatRate(followersCount, hunterThresh, _state);
            bool permHunt = CrimsonBalance.HasPact(_state, BloodPactFlags.PermanentHunt);
            float minHeat = permHunt ? 35f : 0f;
            if (!inTree && (!spawnPausedAfterSacrifice || heatRate < 0f))
                _hunterHeat = Mathf.Clamp(_hunterHeat + heatRate * dt, minHeat, 100f);

            int maxTotal = CrimsonBalance.CalcMaxTotalEnemies(_state, IsInquisitionRaidActive(), followersCount, isNgPlus);
            int activeCoreHunters = CountActiveCoreHunters();
            int maxHunters = Math.Min(1, CrimsonBalance.CalcMaxHunters(followersCount, hunterThresh, _state, isNgPlus));
            if (!inTree && !spawnPausedAfterSacrifice && _hunterHeat >= 100f && activeCoreHunters < maxHunters && activeTotal < maxTotal)
            {
                bool spawnElite = CrimsonBalance.ShouldSpawnEliteHunter(followersCount, hunterThresh, _state);
                _hunterHeat = minHeat;
                SpawnEnemy(spawnElite ? EnemyKind.HunterElite : EnemyKind.Hunter);
                activeCoreHunters++;
                activeHunters++;
                activeTotal++;
            }

            int rank = CrimsonBalance.CalcVampireRank(_state);
            int rankTier = Math.Max(0, rank - 1);
            int highRankTier = CrimsonBalance.CalcHighRankDifficultyTier(rank);
            float powerPressure = CrimsonBalance.CalcPlayerPowerPressure(_state, isNgPlus);
            float survivalTime = Mathf.Max(0f, _state.runSurvivalTimeSec);
            int threatTier = CrimsonBalance.CalcEffectiveThreatTier(_state, followersCount, isNgPlus);
            if (threatTier > _state.runMaxThreatTier) _state.runMaxThreatTier = threatTier;
            if (_state.runMaxThreatTier > _state.bestThreatTier) _state.bestThreatTier = _state.runMaxThreatTier;

            if (threatTier > _lastThreatTier && threatTier > 0)
            {
                TelemetryOnThreatTierChanged(threatTier);
                _audio.Play("threat_up");
                ShowToast(CrimsonLoc.Pick6(
                    $"MENACE NIV.{threatTier} ! La meute de Loups-Garous s'intensifie !",
                    $"THREAT LV.{threatTier}! The Werewolf pack intensifies!",
                    $"AMENAZA NV.{threatTier}! La manada de Hombres Lobo se intensifica!",
                    $"GEFAHR ST.{threatTier}! Das Werwolfsrudel wird starker!",
                    $"MINACCIA LIV.{threatTier}! Il branco di Lupi Mannari si intensifica!",
                    $"AMEACA NV.{threatTier}! A alcateia de Lobisomens se intensifica!"));
                NotifyMissionEvent(MissionEventType.ThreatChanged, threatTier);
            }
            _lastThreatTier = threatTier;

            // Toujours au minimum un Loup-Garou en chasse (meme lent au debut) ; meute complete apres 45s (ou des qu'une meute depasse le seuil Chasseur)
            bool bloodMoonFrenzy = _state.moonTimeLeft > 0f;
            bool packScentActive = packExcess >= 3;
            bool ensureSecondWolf = CrimsonBalance.ShouldEnsureSecondWerewolf(_state, followersCount, isNgPlus);
            bool alphaWolfTriggered = CrimsonBalance.ShouldSpawnAlphaWerewolf(_state, followersCount, isNgPlus);
            bool needAlphaWolf = !spawnPausedAfterSacrifice && alphaWolfTriggered && activeAlphas < 1;
            bool needSecondWolf = !spawnPausedAfterSacrifice && ensureSecondWolf && activeWolves < 2;
            bool werewolfGracePassed = survivalTime >= 45f || permHunt || packExcess >= 1 || ensureSecondWolf || alphaWolfTriggered;
            int maxWolves = CrimsonBalance.CalcMaxWerewolves(threatTier, _state, isNgPlus, followersCount);
            int targetAlphas = Math.Min(1, CrimsonBalance.CalcTargetAlphaWolves(threatTier, _state, isNgPlus, followersCount));
            bool needGuaranteedWolf = activeWolves == 0 && maxWolves >= 1;
            bool canSpawnAdditionalWolf = !spawnPausedAfterSacrifice && werewolfGracePassed && activeWolves < maxWolves && activeTotal < maxTotal;
            if (!inTree && (needGuaranteedWolf || canSpawnAdditionalWolf))
            {
                if (needGuaranteedWolf)
                    _werewolfCheckTimer = Mathf.Min(_werewolfCheckTimer, 1.25f);
                else if (needAlphaWolf)
                    _werewolfCheckTimer = Mathf.Min(_werewolfCheckTimer, 1.50f);
                else if (needSecondWolf)
                    _werewolfCheckTimer = Mathf.Min(_werewolfCheckTimer, 2.00f);

                float packRateBoost = packExcess >= 1 ? (1f + Mathf.Min(2.0f, packExcess * 0.10f)) : 1.0f;
                float powerRateBoost = 1f + powerPressure * 0.045f + highRankTier * 0.14f;
                float moonRateBoost = bloodMoonFrenzy ? 1.45f : 1.0f;
                _werewolfCheckTimer -= dt * Mathf.Max(moonRateBoost, packRateBoost) * powerRateBoost;
                if (_werewolfCheckTimer <= 0f)
                {
                    float minWolfCd = highRankTier >= 2 ? 0.85f : (highRankTier == 1 ? 0.98f : 1.10f);
                    _werewolfCheckTimer = Mathf.Max(minWolfCd, werewolfCheckInterval * 0.78f - threatTier * 0.26f - rankTier * 0.28f);
                    float packChanceBonus = packExcess >= 1 ? Mathf.Min(0.32f, packExcess * 0.02f) : 0f;
                    float chance = Mathf.Min(0.96f, werewolfSpawnChance + threatTier * 0.05f + rankTier * 0.045f + (bloodMoonFrenzy ? 0.12f : 0f) + packChanceBonus);
                    bool guaranteedSpawn = needGuaranteedWolf || needAlphaWolf || needSecondWolf;
                    if (needGuaranteedWolf || (activeTotal < maxTotal && (guaranteedSpawn || UnityEngine.Random.value < chance)))
                    {
                        bool spawnAlpha = needAlphaWolf && activeWolves >= 1 && activeAlphas < targetAlphas;
                        EnemyKind wolfKind = spawnAlpha ? EnemyKind.WerewolfAlpha : EnemyKind.Werewolf;
                        SpawnEnemy(wolfKind);
                        activeWolves++;
                        activeTotal++;
                        if (spawnAlpha)
                        {
                            activeAlphas++;
                        }
                    }
                }
            }
            else if (!inTree && !spawnPausedAfterSacrifice)
            {
                _werewolfCheckTimer = Mathf.Max(0.80f, werewolfCheckInterval * 0.34f - rankTier * 0.14f);
            }

            // Apparition dynamique : uniquement 1 Exorciste (Pretre) maximum (pas de Limiers)
            if (!inTree && !spawnPausedAfterSacrifice)
            {
                _specialEnemyCheckTimer -= dt * (1f + powerPressure * 0.04f + highRankTier * 0.15f + (packExcess >= 6 ? 0.25f : 0f));
                if (_specialEnemyCheckTimer <= 0f)
                {
                    float minSpecCd = highRankTier >= 2 ? 1.75f : (highRankTier == 1 ? 1.95f : 2.2f);
                    _specialEnemyCheckTimer = Mathf.Max(minSpecCd, 7.2f - threatTier * 0.45f - rankTier * 0.42f - _currentNightPhase * 0.70f);

                    bool exorcistReady = survivalTime >= 300f || (survivalTime >= 90f && rank >= 3);
                    int maxExorcists = (exorcistReady && (threatTier >= 2 || _currentNightPhase >= 1 || packScentActive || rank >= 3 || permHunt))
                        ? 1
                        : 0;

                    if (activeTotal < maxTotal && activeExorcists < maxExorcists && UnityEngine.Random.value < 0.72f)
                    {
                        SpawnEnemy(EnemyKind.Exorcist);
                        activeExorcists++;
                        activeTotal++;
                    }
                }
            }

            UpdateHolyWaterZones(dt);
            UpdateSolarSpotlights(dt, threatTier);
            UpdateActiveEnemies(dt, followersCount, threatTier, varehimDt);
        }

        private void UpdateTutorialEnemies(float dt, float varehimDt = -1f)
        {
            _hunterHeat = 0f;
            if (_holyWaterZones.Count > 0) ClearHolyWaterZones();
            UpdateSolarSpotlights(dt, 0);

            if (_postSacrificeSpawnGraceTimer > 0f)
                _postSacrificeSpawnGraceTimer = Mathf.Max(0f, _postSacrificeSpawnGraceTimer - dt);

            CountActivePredators(out int activeHunters, out int activeWolves, out _, out _);
            int activeCoreHunters = CountActiveCoreHunters();
            int activeTotal = activeHunters + activeWolves;
            int followersCount = GetTotalGirls();

            int step = _state != null ? Mathf.Clamp(_state.tutorialStep, 0, TutorialTotalSteps - 1) : 0;
            bool largePack = followersCount > 5 && step >= (int)TutorialStep.CharmGirl && step <= (int)TutorialStep.AscendAtAltar;
            if (!largePack)
            {
                _packWarningShownForCycle = false;
                _packCriticalWarningShownForCycle = false;
            }
            else if (!_packWarningShownForCycle)
            {
                _packWarningShownForCycle = true;
                ShowToast(CrimsonLoc.Pick(
                    "Plus de 5 filles a la fois ! Des renforts arrivent : sacrifie a l'Autel pour calmer la traque !",
                    "Over 5 girls at once! Reinforcements incoming: sacrifice at the Altar to calm the hunt!",
                    "Llevas mas de 5 chicas! Llegan refuerzos: sacrifica en el Altar para calmar la caza!"));
            }

            int maxTotal = GetTutorialMaxEnemies(followersCount);
            bool canSpawnNow = !_drawerOpen && !IsPlayerClimbingOrDropping() && !IsAscensionAnimActive();

            // Loup-Garou d'initiation : 1 loup doux par defaut (garanti des ClimbTree) ; si la meute depasse 5 filles, renforts progressifs
            bool wolfReady = step == (int)TutorialStep.Move
                ? (_tutorialMoveAccum >= 0.45f || _tutorialStepElapsed >= 3.2f)
                : (step == (int)TutorialStep.BuyRelic ? _tutorialStepElapsed >= 3.5f : true);
            int targetWolves = largePack ? Math.Max(1, maxTotal - 1) : 1;
            bool needFirstWolf = activeWolves == 0;
            bool canSpawnExtraPackWolf = activeWolves < targetWolves && activeTotal < maxTotal && _postSacrificeSpawnGraceTimer <= 0f;

            if (step == (int)TutorialStep.ClimbTree && needFirstWolf && canSpawnNow)
                _tutorialWolfSpawnTimer = Mathf.Min(_tutorialWolfSpawnTimer, 0.35f);

            if (canSpawnNow && wolfReady && (needFirstWolf || canSpawnExtraPackWolf))
            {
                _tutorialWolfSpawnTimer -= dt;
                if (_tutorialWolfSpawnTimer <= 0f)
                {
                    SpawnEnemy(EnemyKind.Werewolf);
                    activeWolves++;
                    activeTotal++;
                    float extraWolfCd = Mathf.Max(2.8f, 6.5f - Math.Max(0, followersCount - 6) * 0.16f);
                    _tutorialWolfSpawnTimer = activeWolves < targetWolves ? extraWolfCd : 2.8f;
                }
            }
            else if (activeWolves >= targetWolves)
            {
                float extraWolfCd = Mathf.Max(2.8f, 6.5f - Math.Max(0, followersCount - 6) * 0.16f);
                _tutorialWolfSpawnTimer = targetWolves > 1 ? extraWolfCd : 2.8f;
            }

            // Chasseur doux : apres le Bat Dash (UseDash..AscendAtAltar) OU des que le joueur porte plus de 5 filles a la fois
            bool hunterAllowed = ((step >= (int)TutorialStep.UseDash && step <= (int)TutorialStep.AscendAtAltar) || largePack) && _postSacrificeSpawnGraceTimer <= 0f;
            if (canSpawnNow && hunterAllowed && activeCoreHunters == 0 && activeTotal < maxTotal)
            {
                float rate = followersCount > 5 ? 1.35f : (followersCount >= 2 ? 1.25f : 1.0f);
                _tutorialHunterSpawnTimer -= dt * rate;
                if (_tutorialHunterSpawnTimer <= 0f)
                {
                    SpawnEnemy(EnemyKind.Hunter);
                    activeCoreHunters++;
                    activeHunters++;
                    activeTotal++;
                    _tutorialHunterSpawnTimer = 8.5f;
                }
            }
            else if (activeCoreHunters > 0)
            {
                _tutorialHunterSpawnTimer = 8.5f;
            }
            else if (!hunterAllowed)
            {
                _tutorialHunterSpawnTimer = 5.5f;
            }

            UpdateActiveEnemies(dt, followersCount, 0, varehimDt);
        }
    }
}
