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

        private void ComputeSpeedAndCapTelemetry(int threatTier, bool raidActive,
            out float playerSpd, out float wolfSpd, out float speedRatio, out int maxEnemiesCap)
        {
            playerSpd = SafeFloat(CrimsonBalance.CalcPlayerSpeed(_state));
            float nonMoonSpd = SafeFloat(CrimsonBalance.CalcPlayerSpeedWithoutBloodMoon(_state));
            int rank = CrimsonBalance.CalcVampireRank(_state);
            bool isNgPlus = IsNgPlusMapActive();
            wolfSpd = SafeFloat(CrimsonBalance.CalcAdaptiveWolfSpeed(nonMoonSpd, false, threatTier, rank, _state.runSurvivalTimeSec, 0f, isNgPlus));
            if (_state.moonTimeLeft > 0f && !_state.eternalNightAchieved)
                wolfSpd *= 1.08f;
            speedRatio = playerSpd > 0.01f ? (wolfSpd / playerSpd) : 0f;
            maxEnemiesCap = CrimsonBalance.CalcMaxTotalEnemies(_state, raidActive, GetTotalGirls(), isNgPlus);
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

            int threatTier = CrimsonBalance.CalcEffectiveThreatTier(_state, GetTotalGirls());
            bool raidActive = IsInquisitionRaidActive();
            ComputeSpeedAndCapTelemetry(threatTier, raidActive,
                out float playerSpd, out float wolfSpd, out float speedRatio, out int maxEnemiesCap);

            _telTimeline.Add(new RunTimelineSample
            {
                tSec = Round2(_state.runSurvivalTimeSec),
                bloodInPocket = SafeDouble(_state.blood),
                runBloodTotal = SafeDouble(_state.runBlood),
                followers = GetTotalGirls(),
                threatTier = threatTier,
                nightPhase = _currentNightPhase,
                activeEnemies = _enemies.Count,
                enemiesWithin10u = within10,
                nearestEnemyDist = nearest < 0f ? -1f : Round2(nearest),
                hunterHeat = Round2(_hunterHeat),
                shieldsLeft = _state.bloodShieldsLeft,
                raidActive = raidActive,
                bloodMoonActive = _state.moonTimeLeft > 0f,
                zone = GetCurrentZoneName(),
                distToAltar = Round2(Vector2.Distance(_playerPos, WorldConfig.AltarPos)),
                playerSpeed = Round2(playerSpd),
                wolfSpeed = Round2(wolfSpd),
                wolfToPlayerSpeedRatio = Round3(speedRatio),
                maxTotalEnemiesCap = maxEnemiesCap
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
    }
}
