using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Core Post-Game / Map-Challenge coordinator (1 signature extra challenge per map):
    /// - Map 1 (classic): Varehim "Despierto" seals the Altar 15s every 30s.
    /// - Map 2 (cloister): Lethal Holy Water Fountains + balanced wolves / 1 Priest / 1 Hunter.
    /// - Map 3 (alleys): Lethal Floor Wooden Spikes + balanced wolves / 1 Priest / 1 Hunter.
    /// - Map 4 (ballroom): Lethal Solar Rays descending from the sky + balanced wolves / 1 Priest / 1 Hunter.
    /// Maps 2..4 remain active even after Eternal Night victory for Post-Game replayability.
    /// </summary>
    public partial class CrimsonCampusManager
    {
        private float _ngTrioSpawnTimer;

        private NgPlusScenarioKind GetActiveNgPlusScenario()
        {
            MapVariantDefinition map = GetActiveMap();
            return map != null ? map.NgPlusScenario : NgPlusScenarioKind.VarehimAltar;
        }

        private bool IsVarehimAltarMap()
        {
            return GetActiveNgPlusScenario() == NgPlusScenarioKind.VarehimAltar;
        }

        private bool IsNgPlusMapActive()
        {
            return GetActiveNgPlusScenario() != NgPlusScenarioKind.VarehimAltar;
        }

        /// <summary>
        /// Eternal Night only makes Map 1 peaceful; Maps 2..4 stay active in Post-Game so players can keep playing.
        /// </summary>
        private bool IsPeacefulEternalNightActive()
        {
            return _state != null && _state.eternalNightAchieved && !IsNgPlusMapActive();
        }

        private void InitNgPlusForActiveMap()
        {
            ClearNgPlusEntities();
            _ngTrioSpawnTimer = 5.0f;
            ResetNgPlusVarehimState();
            BuildNgPlusMapHazards();
        }

        private void ClearNgPlusEntities()
        {
            CleanupNgPlusVarehimVisuals();
            ClearNgPlusHazards();
        }

        private void UpdateNgPlusSystems(float worldDt, float realDt)
        {
            if (_isDead || IsVictorySequenceActive() || _bossActive || IsTutorialSafePhase())
            {
                if (_bossActive || IsVictorySequenceActive())
                    CleanupNgPlusVarehimVisuals();
                return;
            }

            if (IsVarehimAltarMap())
            {
                if (IsPeacefulEternalNightActive())
                {
                    if (_varehimAltarLockLeft > 0f || _varehimAltarGo != null)
                        ResetNgPlusVarehimState();
                    return;
                }
                UpdateNgPlusVarehim(realDt);
            }
            else
            {
                UpdateNgPlusHazards(worldDt);
                UpdateNgPlusBaseTrioPresence(worldDt);
            }
        }

        /// <summary>
        /// Ensures Maps 2, 3, and 4 always feature wolves + 1 Priest (Exorcist) + 1 Hunter (Cazador)
        /// without spawning swarms of extra enemies.
        /// </summary>
        private void UpdateNgPlusBaseTrioPresence(float dt)
        {
            if (IsPlayerClimbingOrDropping()) return;
            if (_postSacrificeSpawnGraceTimer > 0f && !IsInquisitionRaidActive())
            {
                _ngTrioSpawnTimer = Mathf.Max(_ngTrioSpawnTimer, 3.5f);
                return;
            }

            _ngTrioSpawnTimer -= dt;
            if (_ngTrioSpawnTimer > 0f) return;
            _ngTrioSpawnTimer = 4.5f;

            int activeWolves = CountActiveNonRetreatingWolves();
            int activePriests = 0;
            int activeCoreHunters = 0;
            for (int i = 0; i < _enemies.Count; i++)
            {
                EnemyEntity e = _enemies[i];
                if (e == null || e.IsRetreating || IsEnemyTreeRetreating(e)) continue;
                if (e.Kind == EnemyKind.Exorcist) activePriests++;
                else if (e.Kind == EnemyKind.Hunter || e.Kind == EnemyKind.HunterElite) activeCoreHunters++;
            }

            if (activeWolves < 1)
            {
                SpawnEnemy(EnemyKind.Werewolf);
            }
            else if (activePriests < 1)
            {
                SpawnEnemy(EnemyKind.Exorcist);
            }
            else if (activeCoreHunters < 1)
            {
                SpawnEnemy(EnemyKind.Hunter);
            }
        }

        private bool IsNgPlusGuaranteedTrioSlot(EnemyKind kind)
        {
            if (!IsNgPlusMapActive()) return false;
            if (kind == EnemyKind.Exorcist)
            {
                for (int i = 0; i < _enemies.Count; i++)
                {
                    EnemyEntity e = _enemies[i];
                    if (e != null && !e.IsRetreating && !IsEnemyTreeRetreating(e) && e.Kind == EnemyKind.Exorcist)
                        return false;
                }
                return true;
            }
            if (kind == EnemyKind.Hunter)
            {
                for (int i = 0; i < _enemies.Count; i++)
                {
                    EnemyEntity e = _enemies[i];
                    if (e != null && !e.IsRetreating && !IsEnemyTreeRetreating(e) &&
                        (e.Kind == EnemyKind.Hunter || e.Kind == EnemyKind.HunterElite))
                        return false;
                }
                return true;
            }
            return false;
        }

        private int CountActiveWerewolfBosses()
        {
            int n = 0;
            for (int i = 0; i < _enemies.Count; i++)
            {
                EnemyEntity e = _enemies[i];
                if (e != null && !e.IsRetreating && !IsEnemyTreeRetreating(e) && e.Kind == EnemyKind.WerewolfBoss)
                    n++;
            }
            return n;
        }
    }
}
