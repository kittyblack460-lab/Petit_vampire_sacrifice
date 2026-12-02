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

        private static bool IsHunterKind(EnemyKind k)
        {
            return k == EnemyKind.Hunter || k == EnemyKind.HunterElite || k == EnemyKind.PackHound || k == EnemyKind.Exorcist;
        }

        private void CountActivePredators(out int activeHunters, out int activeWolves, out int activeElites, out int activeAlphas)
        {
            activeHunters = 0;
            activeWolves = 0;
            activeElites = 0;
            activeAlphas = 0;
            for (int i = 0; i < _enemies.Count; i++)
            {
                EnemyKind k = _enemies[i].Kind;
                if (k == EnemyKind.Hunter || k == EnemyKind.PackHound || k == EnemyKind.Exorcist) activeHunters++;
                else if (k == EnemyKind.HunterElite) { activeHunters++; activeElites++; }
                else if (k == EnemyKind.Werewolf) activeWolves++;
                else if (k == EnemyKind.WerewolfAlpha) { activeWolves++; activeAlphas++; }
            }
        }

        private void CountSpecialEnemies(out int activeHounds, out int activeExorcists)
        {
            activeHounds = 0;
            activeExorcists = 0;
            for (int i = 0; i < _enemies.Count; i++)
            {
                if (_enemies[i].Kind == EnemyKind.PackHound) activeHounds++;
                else if (_enemies[i].Kind == EnemyKind.Exorcist) activeExorcists++;
            }
        }

        private void UpdateThreatsAndEnemies(float dt)
        {
            UpdateNightEscalationAndRaids(dt);

            // Nuit Eternelle (plus aucun danger!), Tutoriel etapes 0..3, ou duel de Boss : aucun predateur classique
            if (_state.eternalNightAchieved || IsTutorialSafePhase() || _bossActive)
            {
                _hunterHeat = 0f;
                if (_enemies.Count > 0) ClearEnemies();
                if (_holyWaterZones.Count > 0) ClearHolyWaterZones();
                UpdateSolarSpotlights(dt, 0);
                if (_projectiles.Count > 0 && _state.eternalNightAchieved) ClearProjectiles();
                return;
            }

            CountActivePredators(out int activeHunters, out int activeWolves, out _, out int activeAlphas);
            CountSpecialEnemies(out int activeHounds, out int activeExorcists);

            bool inTree = IsPlayerClimbingOrDropping();
            int followersCount = GetTotalGirls();
            int hunterThresh = CrimsonBalance.CalcHunterThreshold(_state);
            float heatRate = CrimsonBalance.CalcHunterHeatRate(followersCount, hunterThresh, _state);
            float minHeat = CrimsonBalance.HasPact(_state, BloodPactFlags.PermanentHunt) ? 35f : 0f;
            if (!inTree)
                _hunterHeat = Mathf.Clamp(_hunterHeat + heatRate * dt, minHeat, 100f);

            int maxHunters = CrimsonBalance.CalcMaxHunters(followersCount, hunterThresh, _state);
            if (!inTree && _hunterHeat >= 100f && activeHunters < maxHunters)
            {
                bool spawnElite = CrimsonBalance.ShouldSpawnEliteHunter(followersCount, hunterThresh, _state);
                _hunterHeat = activeHunters == 0 ? Mathf.Max(minHeat, 20f) : minHeat;
                SpawnEnemy(spawnElite ? EnemyKind.HunterElite : EnemyKind.Hunter);
                activeHunters++;
            }

            int rank = CrimsonBalance.CalcVampireRank(_state);
            int rankTier = Math.Max(0, rank - 1);
            int upgradeStage = CrimsonBalance.CalcUpgradeEnemyStage(_state);
            int threatTier = CrimsonBalance.CalcEffectiveThreatTier(_state, followersCount);
            if (threatTier > _state.runMaxThreatTier) _state.runMaxThreatTier = threatTier;
            if (_state.runMaxThreatTier > _state.bestThreatTier) _state.bestThreatTier = _state.runMaxThreatTier;

            if (threatTier > _lastThreatTier && threatTier > 0)
            {
                TelemetryOnThreatTierChanged(threatTier);
                _audio.Play("threat_up");
                ShowToast(CrimsonLoc.Pick(
                    $"MENACE NIV.{threatTier} ! La meute de Loups-Garous s'intensifie !",
                    $"THREAT LV.{threatTier}! The Werewolf pack intensifies!",
                    $"AMENAZA NV.{threatTier}! La manada de Hombres Lobo se intensifica!"));
                NotifyMissionEvent(MissionEventType.ThreatChanged, threatTier);
            }
            _lastThreatTier = threatTier;

            // Lune de Sang "Frenesie" + Rang 2+ + grosse meute attirent les Loups-Garous plus vite
            bool bloodMoonFrenzy = _state.moonTimeLeft > 0f;
            bool packScentActive = followersCount >= hunterThresh + 4;
            bool werewolfGracePassed = _state.runSurvivalTimeSec >= 18f
                || rank >= 2
                || packScentActive
                || CrimsonBalance.HasPact(_state, BloodPactFlags.PermanentHunt);
            int maxWolves = CrimsonBalance.CalcMaxWerewolves(threatTier, _state);
            int targetAlphas = CrimsonBalance.CalcTargetAlphaWolves(threatTier, _state);
            if (!inTree && werewolfGracePassed && activeWolves < maxWolves)
            {
                _werewolfCheckTimer -= dt * (bloodMoonFrenzy ? 1.50f : (packScentActive ? 1.25f : 1.0f));
                if (_werewolfCheckTimer <= 0f)
                {
                    _werewolfCheckTimer = Mathf.Max(1.15f, werewolfCheckInterval * 0.78f - threatTier * 0.28f - rankTier * 0.40f);
                    float chance = Mathf.Min(0.96f, werewolfSpawnChance + threatTier * 0.06f + rankTier * 0.06f + (bloodMoonFrenzy ? 0.14f : 0f));
                    if (activeWolves == 0 || UnityEngine.Random.value < chance)
                    {
                        bool spawnAlpha = activeAlphas < targetAlphas;
                        SpawnEnemy(spawnAlpha ? EnemyKind.WerewolfAlpha : EnemyKind.Werewolf);
                        activeWolves++;
                        if (spawnAlpha) activeAlphas++;
                    }
                }
            }
            else if (!inTree)
            {
                _werewolfCheckTimer = Mathf.Max(0.85f, werewolfCheckInterval * 0.35f - rankTier * 0.16f);
            }

            // Apparition organique des Limiers (Chasseurs de Meute) & Exorcistes des le Rang 2 ou grosse meute
            if (!inTree)
            {
                _specialEnemyCheckTimer -= dt;
                if (_specialEnemyCheckTimer <= 0f)
                {
                    _specialEnemyCheckTimer = Mathf.Max(2.4f, 7.6f - threatTier * 0.52f - rankTier * 0.70f - _currentNightPhase * 0.85f);

                    bool enragedPack = CrimsonBalance.HasPact(_state, BloodPactFlags.NoShield);
                    bool permHunt = CrimsonBalance.HasPact(_state, BloodPactFlags.PermanentHunt);
                    bool houndReady = rank >= 2 || followersCount >= hunterThresh + 2 || _state.runSurvivalTimeSec >= 75f || permHunt;
                    bool exorcistReady = rank >= 2 || followersCount >= hunterThresh + 5 || _state.runSurvivalTimeSec >= 110f || permHunt;

                    int maxHounds = (houndReady && followersCount >= Math.Max(2, hunterThresh - 1))
                        ? Mathf.Min(3, 1 + (rank >= 3 || followersCount >= hunterThresh + 6 ? 1 : 0) + (rank >= 5 || followersCount >= hunterThresh + 12 ? 1 : 0) + (enragedPack ? 1 : 0))
                        : 0;
                    int maxExorcists = (exorcistReady && (rank >= 2 || threatTier >= 2 || _currentNightPhase >= 1 || packScentActive))
                        ? Mathf.Min(3, 1 + (rank >= 3 || threatTier >= 4 || _currentNightPhase >= 2 ? 1 : 0) + (enragedPack && (rank >= 4 || threatTier >= 5) ? 1 : 0))
                        : 0;

                    if (activeHounds < maxHounds && UnityEngine.Random.value < 0.74f)
                    {
                        SpawnEnemy(EnemyKind.PackHound);
                        activeHounds++;
                    }
                    else if (activeExorcists < maxExorcists && UnityEngine.Random.value < 0.70f)
                    {
                        SpawnEnemy(EnemyKind.Exorcist);
                        activeExorcists++;
                    }
                }
            }

            UpdateHolyWaterZones(dt);
            UpdateSolarSpotlights(dt, threatTier);
            UpdateActiveEnemies(dt, followersCount, threatTier);
        }
    }
}
