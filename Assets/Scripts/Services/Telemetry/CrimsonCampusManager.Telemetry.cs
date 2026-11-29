using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // TELEMETRIE & HISTORIQUE DES RUNS (JSONL dans persistentDataPath)
        // =====================================================================
        private const string RunHistoryFileName = "run_history.jsonl";
        private const float TelemetrySampleIntervalSec = 15f;
        private const float MovementSampleIntervalSec = 2f;
        private const int MaxTelemetryEventsPerRun = 150;
        private const int MaxTelemetrySamplesPerRun = 240;
        private const int MaxMovementSamplesPerRun = 1200; // 40 min a 2s d'intervalle

        private string _telemetryRunId;
        private string _telemetryStartedAtUtc;
        private bool _telemetryRunFinalized;
        private float _telemetrySampleTimer;
        private float _telemetryMoveSampleTimer;
        private int _telemetryLoggedRunCount;
        private string _telemetryLastStatusNote = "";

        // Compteurs & pics de la run en cours
        private int _telPeakFollowers;
        private double _telPeakBloodInPocket;
        private int _telPeakActiveEnemies;
        private int _telPeakThreatTier;
        private int _telTotalDashes;
        private int _telTotalTreeClimbs;
        private int _telTotalShieldBreaks;
        private int _telTotalSacrifices;
        private int _telTotalGirlsSacrificed;
        private int _telTotalRaidsStarted;
        private int _telTotalRaidsSurvived;
        private int _telTotalBloodMoons;
        private int _telTotalUpgradesBought;
        private int _telTotalFollowersDispersed;
        private float _telTimeInHolyWaterSec;
        private float _telTimeInSolarBeamSec;
        private float _telTimeInTreeSec;
        private float _telTimeInMenuSlowMoSec;

        // Suivi deplacement & zones
        private Vector2 _telLastPlayerPos;
        private Vector2 _telLastMoveDir;
        private bool _telHasLastPos;
        private float _telTotalDistanceMoved;
        private float _telTimeMovingSec;
        private float _telTimeStandingSec;
        private int _telDirectionChanges;
        private float _telTimeKitingAwaySec;
        private float _telTimeMovingTowardEnemySec;
        private float _telTimeUsingGamepadSec;
        private float _telTimeUsingMouseMoveSec;
        private float _telTimeUsingKeyboardMoveSec;
        private float _telTimeCourSec;
        private float _telTimeBiblioSec;
        private float _telTimeCafeSec;
        private float _telTimeSororiteSec;
        private float _telTimeObsSec;
        private float _telTimeAltarSanctuarySec;

        // Suivi fideles & sacrifices
        private double _telFollowerWeightedSum;
        private float _telFollowerWeightedTime;
        private float _telTimeZeroFollowersSec;
        private float _telTimeAboveHunterThreshSec;
        private float _telLastSacrificeTimeSec = -1f;
        private float _telFirstSacrificeTimeSec = -1f;
        private int _telAltarSacrificesCount;

        // Suivi menus (temps reel wall-clock)
        private string _telActiveMenuType = "";
        private float _telActiveMenuOpenedAtSec;
        private float _telActiveMenuRealDurSec;
        private int _telActiveMenuEnemiesAtOpen;
        private float _telActiveMenuNearestAtOpen;
        private double _telActiveMenuBloodAtOpen;
        private int _telActiveMenuFollowersAtOpen;
        private readonly List<string> _telActiveMenuBuys = new List<string>();
        private int _telGrimoireOpens;
        private int _telPauseOpens;
        private int _telMysteryOpens;
        private float _telTotalRealMenuSec;
        private float _telTotalRealGrimoireSec;
        private float _telTotalRealPauseSec;

        // Jalons temporels
        private float _telFirstEnemySpawnSec = -1f;
        private float _telFirstShieldBreakSec = -1f;
        private float _telDashUnlockSec = -1f;
        private float _telCharmPulseUnlockSec = -1f;
        private int _telStartingShields;

        private readonly List<MovementSample> _telMoveSamples = new List<MovementSample>();
        private readonly List<MenuSessionRecord> _telMenuSessions = new List<MenuSessionRecord>();
        private readonly List<PurchaseRecord> _telPurchases = new List<PurchaseRecord>();
        private readonly List<SacrificeRecord> _telSacrifices = new List<SacrificeRecord>();
        private readonly List<RunTimelineSample> _telTimeline = new List<RunTimelineSample>();
        private readonly List<RunEventRecord> _telEvents = new List<RunEventRecord>();

        private static string GetRunHistoryFilePath()
        {
            return Path.Combine(Application.persistentDataPath, RunHistoryFileName);
        }

        private void InitTelemetry()
        {
            _telemetryLoggedRunCount = CountLoggedRunsOnDisk();
            ResetRunTelemetry();
        }

        private int CountLoggedRunsOnDisk()
        {
            try
            {
                string path = GetRunHistoryFilePath();
                if (!File.Exists(path)) return 0;
                int count = 0;
                using (StreamReader sr = new StreamReader(path, Encoding.UTF8))
                {
                    while (sr.ReadLine() != null) count++;
                }
                return count;
            }
            catch
            {
                return 0;
            }
        }

        private void ResetRunTelemetry()
        {
            _telemetryRunId = Guid.NewGuid().ToString("N").Substring(0, 12);
            _telemetryStartedAtUtc = DateTime.UtcNow.ToString("o");
            _telemetryRunFinalized = false;
            _telemetrySampleTimer = TelemetrySampleIntervalSec;
            _telemetryMoveSampleTimer = MovementSampleIntervalSec;
            _telemetryLastStatusNote = "";

            _telPeakFollowers = 0;
            _telPeakBloodInPocket = _state != null ? _state.blood : 0.0;
            _telPeakActiveEnemies = 0;
            _telPeakThreatTier = 0;
            _telTotalDashes = 0;
            _telTotalTreeClimbs = 0;
            _telTotalShieldBreaks = 0;
            _telTotalSacrifices = 0;
            _telTotalGirlsSacrificed = 0;
            _telTotalRaidsStarted = 0;
            _telTotalRaidsSurvived = 0;
            _telTotalBloodMoons = 0;
            _telTotalUpgradesBought = 0;
            _telTotalFollowersDispersed = 0;
            _telTimeInHolyWaterSec = 0f;
            _telTimeInSolarBeamSec = 0f;
            _telTimeInTreeSec = 0f;
            _telTimeInMenuSlowMoSec = 0f;

            _telLastPlayerPos = _playerPos;
            _telLastMoveDir = Vector2.zero;
            _telHasLastPos = false;
            _telTotalDistanceMoved = 0f;
            _telTimeMovingSec = 0f;
            _telTimeStandingSec = 0f;
            _telDirectionChanges = 0;
            _telTimeKitingAwaySec = 0f;
            _telTimeMovingTowardEnemySec = 0f;
            _telTimeUsingGamepadSec = 0f;
            _telTimeUsingMouseMoveSec = 0f;
            _telTimeUsingKeyboardMoveSec = 0f;
            _telTimeCourSec = 0f;
            _telTimeBiblioSec = 0f;
            _telTimeCafeSec = 0f;
            _telTimeSororiteSec = 0f;
            _telTimeObsSec = 0f;
            _telTimeAltarSanctuarySec = 0f;

            _telFollowerWeightedSum = 0.0;
            _telFollowerWeightedTime = 0f;
            _telTimeZeroFollowersSec = 0f;
            _telTimeAboveHunterThreshSec = 0f;
            _telLastSacrificeTimeSec = -1f;
            _telFirstSacrificeTimeSec = -1f;
            _telAltarSacrificesCount = 0;

            _telActiveMenuType = "";
            _telActiveMenuOpenedAtSec = 0f;
            _telActiveMenuRealDurSec = 0f;
            _telActiveMenuBuys.Clear();
            _telGrimoireOpens = 0;
            _telPauseOpens = 0;
            _telMysteryOpens = 0;
            _telTotalRealMenuSec = 0f;
            _telTotalRealGrimoireSec = 0f;
            _telTotalRealPauseSec = 0f;

            _telFirstEnemySpawnSec = -1f;
            _telFirstShieldBreakSec = -1f;
            _telDashUnlockSec = IsDashUnlocked() ? 0f : -1f;
            _telCharmPulseUnlockSec = IsCharmPulseUnlocked() ? 0f : -1f;
            _telStartingShields = _state != null ? CrimsonBalance.CalcStartShields(_state) : 0;

            _telMoveSamples.Clear();
            _telMenuSessions.Clear();
            _telPurchases.Clear();
            _telSacrifices.Clear();
            _telTimeline.Clear();
            _telEvents.Clear();
        }

        private string DetectCurrentMenuType()
        {
            if (_paused) return "pause";
            if (_mysteryModalOpen) return "mystery";
            if (_showConfirmModal) return "confirm";
            if (_drawerOpen) return "grimoire";
            return "";
        }

        private void UpdateTelemetryMenuState(float unscaledDt)
        {
            if (_state == null || _isDead || _showVictoryOverlay || _telemetryRunFinalized || _onLandingScreen) return;
            float udt = Mathf.Min(0.25f, Mathf.Max(0f, unscaledDt));
            string curMenu = DetectCurrentMenuType();

            if (curMenu != _telActiveMenuType)
            {
                if (!string.IsNullOrEmpty(_telActiveMenuType))
                    CloseActiveMenuSession();

                if (!string.IsNullOrEmpty(curMenu))
                {
                    _telActiveMenuType = curMenu;
                    _telActiveMenuOpenedAtSec = Round2(_state.runSurvivalTimeSec);
                    _telActiveMenuRealDurSec = 0f;
                    _telActiveMenuEnemiesAtOpen = _enemies.Count;
                    _telActiveMenuNearestAtOpen = ComputeNearestEnemyDist();
                    _telActiveMenuBloodAtOpen = SafeDouble(_state.blood);
                    _telActiveMenuFollowersAtOpen = GetTotalGirls();
                    _telActiveMenuBuys.Clear();

                    if (curMenu == "grimoire") _telGrimoireOpens++;
                    else if (curMenu == "pause") _telPauseOpens++;
                    else if (curMenu == "mystery") _telMysteryOpens++;
                }
            }

            if (!string.IsNullOrEmpty(_telActiveMenuType) && udt > 0f)
            {
                _telActiveMenuRealDurSec += udt;
                _telTotalRealMenuSec += udt;
                if (_telActiveMenuType == "grimoire") _telTotalRealGrimoireSec += udt;
                else if (_telActiveMenuType == "pause") _telTotalRealPauseSec += udt;
            }
        }

        private void CloseActiveMenuSession()
        {
            if (string.IsNullOrEmpty(_telActiveMenuType) || _state == null) return;
            _telMenuSessions.Add(new MenuSessionRecord
            {
                menuType = _telActiveMenuType,
                openedAtSec = _telActiveMenuOpenedAtSec,
                closedAtSec = Round2(_state.runSurvivalTimeSec),
                realDurationSec = Round2(_telActiveMenuRealDurSec),
                enemiesAtOpen = _telActiveMenuEnemiesAtOpen,
                nearestEnemyAtOpen = _telActiveMenuNearestAtOpen < 0f ? -1f : Round2(_telActiveMenuNearestAtOpen),
                bloodAtOpen = _telActiveMenuBloodAtOpen,
                followersAtOpen = _telActiveMenuFollowersAtOpen,
                itemsBought = _telActiveMenuBuys.Count > 0 ? string.Join(",", _telActiveMenuBuys) : ""
            });
            _telActiveMenuType = "";
            _telActiveMenuRealDurSec = 0f;
            _telActiveMenuBuys.Clear();
        }

        private void UpdateRunTelemetry(float dt, bool inMenuSlowMo = false)
        {
            if (_state == null || _isDead || _showVictoryOverlay || _telemetryRunFinalized || dt <= 0f) return;

            if (inMenuSlowMo)
                _telTimeInMenuSlowMoSec += dt;

            int followers = GetTotalGirls();
            if (followers > _telPeakFollowers) _telPeakFollowers = followers;
            if (_state.blood > _telPeakBloodInPocket) _telPeakBloodInPocket = _state.blood;
            if (_enemies.Count > _telPeakActiveEnemies) _telPeakActiveEnemies = _enemies.Count;

            int tier = CrimsonBalance.CalcEffectiveThreatTier(_state);
            if (tier > _telPeakThreatTier) _telPeakThreatTier = tier;

            if (_inHolyWater) _telTimeInHolyWaterSec += dt;
            if (_inSolarBeam) _telTimeInSolarBeamSec += dt;
            if (IsPlayerInTree()) _telTimeInTreeSec += dt;
            if (IsPlayerInAltarSanctuary()) _telTimeAltarSanctuarySec += dt;

            // Suivi fideles en continu
            _telFollowerWeightedSum += followers * dt;
            _telFollowerWeightedTime += dt;
            if (followers == 0) _telTimeZeroFollowersSec += dt;
            if (followers >= CrimsonBalance.CalcHunterThreshold(_state)) _telTimeAboveHunterThreshSec += dt;

            // Suivi zones
            string z = GetCurrentZoneName();
            if (z == "BIBLIOTHEQUE") _telTimeBiblioSec += dt;
            else if (z == "CAFE LUNAIRE") _telTimeCafeSec += dt;
            else if (z == "SORORITE") _telTimeSororiteSec += dt;
            else if (z == "OBSERVATOIRE") _telTimeObsSec += dt;
            else _telTimeCourSec += dt;

            // Suivi deplacement (hors ralenti menu)
            if (!inMenuSlowMo)
            {
                if (_telHasLastPos)
                {
                    Vector2 delta = _playerPos - _telLastPlayerPos;
                    float dist = delta.magnitude;
                    if (dist > 0.002f)
                    {
                        _telTotalDistanceMoved += dist;
                        _telTimeMovingSec += dt;

                        Vector2 moveDir = delta / dist;
                        if (_telLastMoveDir.sqrMagnitude > 0.5f && Vector2.Angle(_telLastMoveDir, moveDir) > 60f)
                            _telDirectionChanges++;
                        _telLastMoveDir = moveDir;

                        if (_usingGamepad) _telTimeUsingGamepadSec += dt;
                        else if (_pointerTarget.HasValue) _telTimeUsingMouseMoveSec += dt;
                        else _telTimeUsingKeyboardMoveSec += dt;

                        // Kiting vs approche du plus proche ennemi (< 12u)
                        EnemyEntity nearest = FindNearestEnemy(out float nearestD);
                        if (nearest != null && nearestD <= 12f)
                        {
                            Vector2 toEnemy = (nearest.Pos - _playerPos).normalized;
                            float dot = Vector2.Dot(moveDir, toEnemy);
                            if (dot < -0.25f) _telTimeKitingAwaySec += dt;
                            else if (dot > 0.25f) _telTimeMovingTowardEnemySec += dt;
                        }
                    }
                    else
                    {
                        _telTimeStandingSec += dt;
                    }
                }
                _telLastPlayerPos = _playerPos;
                _telHasLastPos = true;
            }

            if (_telFirstEnemySpawnSec < 0f && _enemies.Count > 0)
                _telFirstEnemySpawnSec = SafeFloat(_state.runSurvivalTimeSec);

            _telemetryMoveSampleTimer -= dt;
            if (_telemetryMoveSampleTimer <= 0f)
            {
                _telemetryMoveSampleTimer = MovementSampleIntervalSec;
                CaptureMovementSample(inMenuSlowMo);
            }

            _telemetrySampleTimer -= dt;
            if (_telemetrySampleTimer <= 0f)
            {
                _telemetrySampleTimer = TelemetrySampleIntervalSec;
                CaptureTimelineSample();
            }
        }

        private EnemyEntity FindNearestEnemy(out float bestDist)
        {
            bestDist = -1f;
            EnemyEntity best = null;
            for (int i = 0; i < _enemies.Count; i++)
            {
                float d = Vector2.Distance(_enemies[i].Pos, _playerPos);
                if (best == null || d < bestDist)
                {
                    bestDist = d;
                    best = _enemies[i];
                }
            }
            return best;
        }

        private float ComputeNearestEnemyDist()
        {
            FindNearestEnemy(out float d);
            return d;
        }

        private void CaptureMovementSample(bool inMenu)
        {
            if (_state == null || _telMoveSamples.Count >= MaxMovementSamplesPerRun) return;
            float nearest = ComputeNearestEnemyDist();
            _telMoveSamples.Add(new MovementSample
            {
                tSec = Round2(_state.runSurvivalTimeSec),
                x = Round2(_playerPos.x),
                y = Round2(_playerPos.y),
                speed = Round2(GetPlayerSpeed()),
                moving = _playerMoving && !inMenu,
                followers = GetTotalGirls(),
                activeEnemies = _enemies.Count,
                nearestEnemyDist = nearest < 0f ? -1f : Round2(nearest),
                bloodInPocket = SafeDouble(_state.blood),
                inMenu = inMenu || !string.IsNullOrEmpty(_telActiveMenuType),
                zone = GetCurrentZoneName()
            });
        }

        private void CaptureTimelineSample()
        {
            if (_state == null || _telTimeline.Count >= MaxTelemetrySamplesPerRun) return;

            float nearest = -1f;
            int within10 = 0;
            for (int i = 0; i < _enemies.Count; i++)
            {
                float d = Vector2.Distance(_enemies[i].Pos, _playerPos);
                if (nearest < 0f || d < nearest) nearest = d;
                if (d <= 10f) within10++;
            }

            _telTimeline.Add(new RunTimelineSample
            {
                tSec = Round2(_state.runSurvivalTimeSec),
                bloodInPocket = SafeDouble(_state.blood),
                runBloodTotal = SafeDouble(_state.runBlood),
                followers = GetTotalGirls(),
                threatTier = CrimsonBalance.CalcEffectiveThreatTier(_state),
                nightPhase = _currentNightPhase,
                activeEnemies = _enemies.Count,
                enemiesWithin10u = within10,
                nearestEnemyDist = nearest < 0f ? -1f : Round2(nearest),
                hunterHeat = Round2(_hunterHeat),
                shieldsLeft = _state.bloodShieldsLeft,
                raidActive = IsInquisitionRaidActive(),
                bloodMoonActive = _state.moonTimeLeft > 0f,
                zone = GetCurrentZoneName(),
                distToAltar = Round2(Vector2.Distance(_playerPos, WorldConfig.AltarPos))
            });
        }

        private void RecordTelemetryEvent(string type, string detail)
        {
            if (_state == null || _telEvents.Count >= MaxTelemetryEventsPerRun) return;

            float nearest = ComputeNearestEnemyDist();
            _telEvents.Add(new RunEventRecord
            {
                tSec = Round2(_state.runSurvivalTimeSec),
                type = type ?? "",
                detail = detail ?? "",
                bloodInPocket = SafeDouble(_state.blood),
                followers = GetTotalGirls(),
                activeEnemies = _enemies.Count,
                nearestEnemyDist = nearest < 0f ? -1f : Round2(nearest)
            });
        }

        // --- Hooks legers appeles depuis les systemes existants ---
        private void TelemetryOnDashUsed()
        {
            _telTotalDashes++;
        }

        private void TelemetryOnTreeClimbed()
        {
            _telTotalTreeClimbs++;
            RecordTelemetryEvent("tree_climb", $"enemies={_enemies.Count};followers={GetTotalGirls()}");
        }

        private void TelemetryOnShieldBroken()
        {
            _telTotalShieldBreaks++;
            if (_telFirstShieldBreakSec < 0f && _state != null)
                _telFirstShieldBreakSec = SafeFloat(_state.runSurvivalTimeSec);
            RecordTelemetryEvent("shield_break", $"shields_left={(_state != null ? _state.bloodShieldsLeft : 0)}");
        }

        private void TelemetryOnSacrifice(int count, double payout, bool atAltar, bool wasHunted)
        {
            if (_state == null) return;
            float t = SafeFloat(_state.runSurvivalTimeSec);
            float interval = _telLastSacrificeTimeSec >= 0f ? Mathf.Max(0f, t - _telLastSacrificeTimeSec) : -1f;
            if (_telFirstSacrificeTimeSec < 0f) _telFirstSacrificeTimeSec = t;
            _telLastSacrificeTimeSec = t;

            _telTotalSacrifices++;
            _telTotalGirlsSacrificed += Math.Max(0, count);
            if (atAltar) _telAltarSacrificesCount++;

            float nearest = ComputeNearestEnemyDist();
            _telSacrifices.Add(new SacrificeRecord
            {
                tSec = Round2(t),
                followersSacrificed = Math.Max(0, count),
                bloodGained = SafeDouble(payout),
                bloodBefore = SafeDouble(Math.Max(0.0, _state.blood - payout)),
                atAltar = atAltar,
                wasHunted = wasHunted,
                activeEnemies = _enemies.Count,
                nearestEnemyDist = nearest < 0f ? -1f : Round2(nearest),
                hunterHeat = Round2(_hunterHeat),
                timeSincePrevSacrificeSec = interval < 0f ? -1f : Round2(interval)
            });

            RecordTelemetryEvent("sacrifice", $"count={count};payout={Math.Round(payout)};altar={atAltar};hunted={wasHunted}");
        }

        private void TelemetryOnPurchase(string itemId, string category, double cost, string currency, int newLevel)
        {
            if (_state == null) return;
            _telTotalUpgradesBought++;

            bool inMenu = !string.IsNullOrEmpty(_telActiveMenuType) || _drawerOpen || _paused;
            if (!string.IsNullOrEmpty(_telActiveMenuType))
                _telActiveMenuBuys.Add(itemId);

            _telPurchases.Add(new PurchaseRecord
            {
                tSec = Round2(_state.runSurvivalTimeSec),
                itemId = itemId ?? "",
                category = category ?? "",
                cost = SafeDouble(cost),
                currency = currency ?? "blood",
                newLevel = newLevel,
                bloodAfter = SafeDouble(_state.blood),
                inMenu = inMenu
            });

            if (itemId == "bat_dash" && _telDashUnlockSec < 0f)
            {
                _telDashUnlockSec = SafeFloat(_state.runSurvivalTimeSec);
                RecordTelemetryEvent("dash_unlocked", itemId);
            }
            else if (itemId == "charm_pulse" && _telCharmPulseUnlockSec < 0f)
            {
                _telCharmPulseUnlockSec = SafeFloat(_state.runSurvivalTimeSec);
                RecordTelemetryEvent("charm_pulse_unlocked", itemId);
            }
        }

        private void TelemetryOnRaidStarted(int nightPhase, int squadSize)
        {
            _telTotalRaidsStarted++;
            RecordTelemetryEvent("raid_start", $"phase={nightPhase};squad={squadSize}");
        }

        private void TelemetryOnRaidSurvived()
        {
            _telTotalRaidsSurvived++;
            RecordTelemetryEvent("raid_survived", $"phase={_currentNightPhase}");
        }

        private void TelemetryOnNightPhaseChanged(int newPhase)
        {
            RecordTelemetryEvent("night_phase", $"phase={newPhase};label={CrimsonBalance.GetNightPhaseShortLabel(newPhase)}");
        }

        private void TelemetryOnThreatTierChanged(int newTier)
        {
            RecordTelemetryEvent("threat_tier", $"tier={newTier}");
        }

        private void TelemetryOnBloodMoonStarted()
        {
            _telTotalBloodMoons++;
            RecordTelemetryEvent("blood_moon", "started");
        }

        private void TelemetryOnFollowersDispersed(int count)
        {
            _telTotalFollowersDispersed += Math.Max(0, count);
        }

        private void RecordRunEndTelemetry(string outcome, EnemyKind killer, string deathSource, string bossName)
        {
            if (_state == null || _telemetryRunFinalized) return;
            _telemetryRunFinalized = true;

            if (!string.IsNullOrEmpty(_telActiveMenuType))
                CloseActiveMenuSession();

            CaptureMovementSample(false);
            CaptureTimelineSample();
            if (outcome == "death")
                RecordTelemetryEvent("death", $"killer={killer};source={deathSource}");
            else
                RecordTelemetryEvent(outcome, "completed");

            double wolfThresh = CrimsonBalance.CalcWerewolfBloodThreshold(_state);
            float ratio = wolfThresh > 0.0 ? (float)(_state.blood / wolfThresh) : 0f;
            int threatTier = CrimsonBalance.CalcEffectiveThreatTier(_state);
            int bloodTier = CrimsonBalance.CalcBloodThreatTier(_state);
            int nightTier = CrimsonBalance.CalcNightThreatTier(_state);
            int upgradeStage = CrimsonBalance.CalcUpgradeEnemyStage(_state);

            Vector2 facingVec = new Vector2(Mathf.Cos(_facingAngle), Mathf.Sin(_facingAngle));
            if (facingVec.sqrMagnitude < 0.001f) facingVec = Vector2.down;
            else facingVec.Normalize();

            var enemySnaps = new List<EnemyTelemetrySnapshot>(_enemies.Count);
            int behindCount = 0, within5 = 0, within10 = 0, within15 = 0;
            float nearestDist = -1f, distSum = 0f;
            int hunters = 0, elites = 0, wolves = 0, alphas = 0, hounds = 0, exorcists = 0;

            for (int i = 0; i < _enemies.Count; i++)
            {
                EnemyEntity e = _enemies[i];
                Vector2 fromPlayer = e.Pos - _playerPos;
                float dist = fromPlayer.magnitude;
                distSum += dist;
                if (nearestDist < 0f || dist < nearestDist) nearestDist = dist;
                if (dist <= 5f) within5++;
                if (dist <= 10f) within10++;
                if (dist <= 15f) within15++;

                float angleDeg = 0f;
                bool isBehind = false;
                if (dist > 0.001f)
                {
                    angleDeg = Vector2.SignedAngle(facingVec, fromPlayer / dist);
                    isBehind = Mathf.Abs(angleDeg) > 90f;
                    if (isBehind) behindCount++;
                }

                string aiState = e.StunTimer > 0f ? "stunned"
                    : (e.LungeActive > 0f ? "lunging"
                    : (e.TelegraphTimer > 0f ? "telegraphing" : "chasing"));

                switch (e.Kind)
                {
                    case EnemyKind.Hunter: hunters++; break;
                    case EnemyKind.HunterElite: elites++; break;
                    case EnemyKind.Werewolf: wolves++; break;
                    case EnemyKind.WerewolfAlpha: alphas++; break;
                    case EnemyKind.PackHound: hounds++; break;
                    case EnemyKind.Exorcist: exorcists++; break;
                }

                enemySnaps.Add(new EnemyTelemetrySnapshot
                {
                    kind = e.Kind.ToString(),
                    distance = Round2(dist),
                    angleDeg = Round2(angleDeg),
                    isBehindPlayer = isBehind,
                    aiState = aiState,
                    isRaidUnit = e.IsRaidUnit,
                    lifeLeftSec = Round2(e.LifeLeft),
                    posX = Round2(e.Pos.x),
                    posY = Round2(e.Pos.y)
                });
            }

            enemySnaps.Sort((a, b) => a.distance.CompareTo(b.distance));

            float survSec = SafeFloat(_state.runSurvivalTimeSec);
            float activeMoveTime = _telTimeMovingSec + _telTimeStandingSec;
            float pctMoving = activeMoveTime > 0.01f ? (_telTimeMovingSec / activeMoveTime * 100f) : 0f;
            float avgMoveSpd = _telTimeMovingSec > 0.01f ? (_telTotalDistanceMoved / _telTimeMovingSec) : 0f;
            float avgFollowers = _telFollowerWeightedTime > 0.01f ? (float)(_telFollowerWeightedSum / _telFollowerWeightedTime) : 0f;
            float avgFollPerSac = _telTotalSacrifices > 0 ? ((float)_telTotalGirlsSacrificed / _telTotalSacrifices) : 0f;
            float altarSacPct = _telTotalSacrifices > 0 ? ((float)_telAltarSacrificesCount / _telTotalSacrifices * 100f) : 0f;

            float sacIntervalSum = 0f;
            int sacIntervalCount = 0;
            for (int i = 0; i < _telSacrifices.Count; i++)
            {
                if (_telSacrifices[i].timeSincePrevSacrificeSec >= 0f)
                {
                    sacIntervalSum += _telSacrifices[i].timeSincePrevSacrificeSec;
                    sacIntervalCount++;
                }
            }
            float avgSacInterval = sacIntervalCount > 0 ? (sacIntervalSum / sacIntervalCount) : -1f;
            float avgGrimoireDur = _telGrimoireOpens > 0 ? (_telTotalRealGrimoireSec / _telGrimoireOpens) : 0f;

            RunHistoryEntry entry = new RunHistoryEntry
            {
                schemaVersion = 2,
                runId = _telemetryRunId,
                startedAtUtc = _telemetryStartedAtUtc,
                endedAtUtc = DateTime.UtcNow.ToString("o"),
                outcome = outcome,
                runNumberInLog = _telemetryLoggedRunCount + 1,
                totalRunsSaveCounter = _state.totalRuns,

                survivalTimeSec = Round2(survSec),
                survivalTimeFormatted = FormatSurvivalTime(survSec, false),
                nightPhase = _currentNightPhase,
                nightPhaseLabel = CrimsonBalance.GetNightPhaseShortLabel(_currentNightPhase),
                timeInMenuSlowMoSec = Round2(_telTimeInMenuSlowMoSec),

                killerKind = outcome == "death" ? (string.IsNullOrEmpty(bossName) ? killer.ToString() : "Boss") : "None",
                deathSource = outcome == "death" ? (deathSource ?? "melee") : "none",
                bossName = bossName ?? "",
                zoneAtEnd = GetCurrentZoneName(),
                playerPosX = Round2(_playerPos.x),
                playerPosY = Round2(_playerPos.y),
                distToAltarAtEnd = Round2(Vector2.Distance(_playerPos, WorldConfig.AltarPos)),
                inAltarSanctuaryAtEnd = IsPlayerInAltarSanctuary(),
                inHolyWaterAtEnd = _inHolyWater,
                inSolarBeamAtEnd = _inSolarBeam,
                inTreeAtEnd = IsPlayerInTree(),
                channelingAltarAtEnd = IsChannelingAltarSacrifice(),
                raidActiveAtEnd = IsInquisitionRaidActive(),
                bloodMoonActiveAtEnd = _state.moonTimeLeft > 0f,

                bloodInPocket = SafeDouble(_state.blood),
                runBloodTotal = SafeDouble(_state.runBlood),
                werewolfBloodThreshold = SafeDouble(wolfThresh),
                bloodToThresholdRatio = Round2(ratio),
                followersAtEnd = GetTotalGirls(),
                hunterThreshold = CrimsonBalance.CalcHunterThreshold(_state),
                hunterHeatAtEnd = Round2(_hunterHeat),
                threatTierAtEnd = threatTier,
                bloodThreatTierAtEnd = bloodTier,
                nightThreatTierAtEnd = nightTier,
                upgradeEnemyStageAtEnd = upgradeStage,
                activeBloodPactsMask = _state.activeBloodPacts,
                activeBloodPactsNames = FormatActivePactsNames(_state.activeBloodPacts),

                playerSpeedAtEnd = Round2(GetPlayerSpeed()),
                dashUnlocked = IsDashUnlocked(),
                dashCooldownLeftSec = Round2(Mathf.Max(0f, _dashCooldown)),
                dashActiveAtEnd = _dashTimer > 0f,
                charmPulseUnlocked = IsCharmPulseUnlocked(),
                startingShields = _telStartingShields,
                shieldsLeftAtEnd = _state.bloodShieldsLeft,
                lunarSealsBroken = _state.lunarSealsBroken,
                semesters = _state.semesters,
                totalMetaLevels = CrimsonBalance.CalcTotalMetaLevelsBought(_state),
                metaShieldLevel = CrimsonBalance.GetMetaLevel(_state, "meta_shield"),
                metaVeilLevel = CrimsonBalance.GetMetaLevel(_state, "meta_veil"),
                metaReflexLevel = CrimsonBalance.GetMetaLevel(_state, "meta_reflex"),
                metaSpeedLevel = CrimsonBalance.GetMetaLevel(_state, "meta_shield"),

                upgradesOwned = _state.upgrades != null ? new List<string>(_state.upgrades) : new List<string>(),
                repGlamour = _state.repGlamour,
                repBoots = _state.repBoots,
                repParty = _state.repParty,
                repRitual = _state.repRitual,
                repWard = _state.repWard,
                repTithe = _state.repTithe,

                totalDistanceMoved = Round2(_telTotalDistanceMoved),
                timeMovingSec = Round2(_telTimeMovingSec),
                timeStandingStillSec = Round2(_telTimeStandingSec),
                pctTimeMoving = Round2(pctMoving),
                avgMoveSpeedWhileMoving = Round2(avgMoveSpd),
                directionChangesCount = _telDirectionChanges,
                timeKitingAwaySec = Round2(_telTimeKitingAwaySec),
                timeMovingTowardEnemySec = Round2(_telTimeMovingTowardEnemySec),
                timeUsingGamepadSec = Round2(_telTimeUsingGamepadSec),
                timeUsingMouseClickMoveSec = Round2(_telTimeUsingMouseMoveSec),
                timeUsingKeyboardMoveSec = Round2(_telTimeUsingKeyboardMoveSec),
                timeInCourCentraleSec = Round2(_telTimeCourSec),
                timeInBibliothequeSec = Round2(_telTimeBiblioSec),
                timeInCafeLunaireSec = Round2(_telTimeCafeSec),
                timeInSororiteSec = Round2(_telTimeSororiteSec),
                timeInObservatoireSec = Round2(_telTimeObsSec),
                timeInAltarSanctuarySec = Round2(_telTimeAltarSanctuarySec),

                totalMenuOpens = _telMenuSessions.Count,
                grimoireOpens = _telGrimoireOpens,
                pauseOpens = _telPauseOpens,
                mysteryOpens = _telMysteryOpens,
                totalRealTimeInMenuSec = Round2(_telTotalRealMenuSec),
                totalRealTimeInGrimoireSec = Round2(_telTotalRealGrimoireSec),
                totalRealTimeInPauseSec = Round2(_telTotalRealPauseSec),
                avgGrimoireSessionRealSec = Round2(avgGrimoireDur),

                avgFollowersOverRun = Round2(avgFollowers),
                timeWithZeroFollowersSec = Round2(_telTimeZeroFollowersSec),
                timeAboveHunterThresholdSec = Round2(_telTimeAboveHunterThreshSec),
                avgFollowersPerSacrifice = Round2(avgFollPerSac),
                avgIntervalBetweenSacrificesSec = avgSacInterval < 0f ? -1f : Round2(avgSacInterval),
                firstSacrificeTimeSec = _telFirstSacrificeTimeSec < 0f ? -1f : Round2(_telFirstSacrificeTimeSec),
                altarSacrificePct = Round2(altarSacPct),

                activeEnemiesAtEnd = _enemies.Count,
                enemiesBehindPlayerAtEnd = behindCount,
                enemiesWithin5uAtEnd = within5,
                enemiesWithin10uAtEnd = within10,
                enemiesWithin15uAtEnd = within15,
                nearestEnemyDistAtEnd = nearestDist < 0f ? -1f : Round2(nearestDist),
                avgEnemyDistAtEnd = _enemies.Count > 0 ? Round2(distSum / _enemies.Count) : -1f,
                activeProjectilesAtEnd = _projectiles.Count,
                activeHolyWaterZonesAtEnd = _holyWaterZones.Count,
                huntersAtEnd = hunters,
                hunterElitesAtEnd = elites,
                werewolvesAtEnd = wolves,
                werewolfAlphasAtEnd = alphas,
                packHoundsAtEnd = hounds,
                exorcistsAtEnd = exorcists,
                enemiesAtEnd = enemySnaps,

                peakFollowers = _telPeakFollowers,
                peakBloodInPocket = SafeDouble(_telPeakBloodInPocket),
                peakActiveEnemies = _telPeakActiveEnemies,
                peakThreatTier = _telPeakThreatTier,
                totalDashes = _telTotalDashes,
                totalPerfectDodges = _state.runPerfectDodges,
                totalShieldBreaks = _telTotalShieldBreaks,
                totalSacrifices = _telTotalSacrifices,
                totalGirlsSacrificed = _telTotalGirlsSacrificed,
                totalHuntedSacrifices = _state.runHuntedSacrifices,
                totalRaidsStarted = _telTotalRaidsStarted,
                totalRaidsSurvived = _telTotalRaidsSurvived,
                totalBloodMoons = _telTotalBloodMoons,
                totalUpgradesBought = _telTotalUpgradesBought,
                totalFollowersDispersedByHounds = _telTotalFollowersDispersed,
                timeInHolyWaterSec = Round2(_telTimeInHolyWaterSec),
                timeInSolarBeamSec = Round2(_telTimeInSolarBeamSec),
                timeInTreeSec = Round2(_telTimeInTreeSec),
                totalTreeClimbs = _telTotalTreeClimbs,

                firstEnemySpawnTimeSec = _telFirstEnemySpawnSec < 0f ? -1f : Round2(_telFirstEnemySpawnSec),
                firstShieldBreakTimeSec = _telFirstShieldBreakSec < 0f ? -1f : Round2(_telFirstShieldBreakSec),
                dashUnlockTimeSec = _telDashUnlockSec < 0f ? -1f : Round2(_telDashUnlockSec),
                charmPulseUnlockTimeSec = _telCharmPulseUnlockSec < 0f ? -1f : Round2(_telCharmPulseUnlockSec),

                movementSamples = new List<MovementSample>(_telMoveSamples),
                menuSessions = new List<MenuSessionRecord>(_telMenuSessions),
                purchases = new List<PurchaseRecord>(_telPurchases),
                sacrifices = new List<SacrificeRecord>(_telSacrifices),
                timeline = new List<RunTimelineSample>(_telTimeline),
                events = new List<RunEventRecord>(_telEvents)
            };

            try
            {
                string path = GetRunHistoryFilePath();
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

                string jsonLine = JsonUtility.ToJson(entry, false);
                File.AppendAllText(path, jsonLine + "\n", new UTF8Encoding(false));

                _telemetryLoggedRunCount++;
                _telemetryLastStatusNote = CrimsonLoc.Pick(
                    $"Historique enregistre : Run #{_telemetryLoggedRunCount}",
                    $"History logged: Run #{_telemetryLoggedRunCount}",
                    $"Historial guardado: Partida #{_telemetryLoggedRunCount}");
            }
            catch (Exception ex)
            {
                Debug.LogWarning("CrimsonCampus Telemetry write failed: " + ex.Message);
                _telemetryLastStatusNote = "";
            }
        }

        private static string FormatActivePactsNames(int mask)
        {
            if (mask == 0) return "None";
            var parts = new List<string>(3);
            BloodPactFlags f = (BloodPactFlags)mask;
            if ((f & BloodPactFlags.NoShield) != 0) parts.Add("NoShield");
            if ((f & BloodPactFlags.FastDawn) != 0) parts.Add("FastDawn");
            if ((f & BloodPactFlags.PermanentHunt) != 0) parts.Add("PermanentHunt");
            return parts.Count > 0 ? string.Join(",", parts) : "None";
        }

        private static float SafeFloat(float v)
        {
            if (float.IsNaN(v) || float.IsInfinity(v)) return 0f;
            return v;
        }

        private static float Round2(float v)
        {
            v = SafeFloat(v);
            return Mathf.Round(v * 100f) / 100f;
        }

        private static double SafeDouble(double v)
        {
            if (double.IsNaN(v) || double.IsInfinity(v)) return 0.0;
            return Math.Round(v, 2);
        }
    }
}
