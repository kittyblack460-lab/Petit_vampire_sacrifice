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

            int upgradeStage = CrimsonBalance.CalcUpgradeEnemyStage(_state);
            int threatTier = CrimsonBalance.CalcEffectiveThreatTier(_state);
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

            // Lune de Sang "Frenesie" : les loups-garous sentent aussi la Lune de Sang (cadence d'apparition accrue)
            // Periode de grace de 45s en debut de run (sauf Pacte Traque Permanente)
            bool bloodMoonFrenzy = _state.moonTimeLeft > 0f;
            bool werewolfGracePassed = _state.runSurvivalTimeSec >= 45f || CrimsonBalance.HasPact(_state, BloodPactFlags.PermanentHunt);
            int maxWolves = CrimsonBalance.CalcMaxWerewolves(threatTier, _state);
            int targetAlphas = CrimsonBalance.CalcTargetAlphaWolves(threatTier, _state);
            if (!inTree && werewolfGracePassed && activeWolves < maxWolves)
            {
                _werewolfCheckTimer -= dt * (bloodMoonFrenzy ? 1.45f : 1.0f);
                if (_werewolfCheckTimer <= 0f)
                {
                    // Cadence progressive et equitable : les loups-garous arrivent par vagues lisibles
                    _werewolfCheckTimer = Mathf.Max(1.65f, werewolfCheckInterval * 0.85f - threatTier * 0.32f - upgradeStage * 0.22f);
                    float chance = Mathf.Min(0.95f, werewolfSpawnChance + threatTier * 0.07f + upgradeStage * 0.04f + (bloodMoonFrenzy ? 0.12f : 0f));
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
                _werewolfCheckTimer = Mathf.Max(1.0f, werewolfCheckInterval * 0.40f - upgradeStage * 0.15f);
            }

            // Apparition organique des nouveaux archetypes : Limier (Chasseur de Meute) & Exorciste de Zone (jamais en arbre)
            if (!inTree)
            {
                _specialEnemyCheckTimer -= dt;
                if (_specialEnemyCheckTimer <= 0f)
                {
                    _specialEnemyCheckTimer = Mathf.Max(3.2f, 8.8f - threatTier * 0.65f - _currentNightPhase * 1.1f);

                    bool enragedPack = CrimsonBalance.HasPact(_state, BloodPactFlags.NoShield);
                    bool houndTimeReady = _state.runSurvivalTimeSec >= 120f || CrimsonBalance.HasPact(_state, BloodPactFlags.PermanentHunt);
                    bool exorcistTimeReady = _state.runSurvivalTimeSec >= 180f || CrimsonBalance.HasPact(_state, BloodPactFlags.PermanentHunt);
                    int maxHounds = (houndTimeReady && followersCount >= Math.Max(2, hunterThresh - 2) && (threatTier >= 2 || _currentNightPhase >= 1))
                        ? (threatTier >= 4 || _currentNightPhase >= 2 ? 2 : 1) + (enragedPack ? 1 : 0)
                        : 0;
                    int maxExorcists = (exorcistTimeReady && (threatTier >= 2 || _currentNightPhase >= 1))
                        ? (threatTier >= 5 || _currentNightPhase >= 2 ? 2 : 1) + (enragedPack && (threatTier >= 4 || _currentNightPhase >= 2) ? 1 : 0)
                        : 0;

                    if (activeHounds < maxHounds && UnityEngine.Random.value < 0.68f)
                    {
                        SpawnEnemy(EnemyKind.PackHound);
                        activeHounds++;
                    }
                    else if (activeExorcists < maxExorcists && UnityEngine.Random.value < 0.64f)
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
