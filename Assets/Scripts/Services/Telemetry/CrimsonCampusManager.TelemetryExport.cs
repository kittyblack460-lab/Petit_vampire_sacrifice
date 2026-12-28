using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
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
            bool raidActiveAtEnd = IsInquisitionRaidActive();
            ComputeSpeedAndCapTelemetry(threatTier, raidActiveAtEnd,
                out float endPlayerSpd, out float endWolfSpd, out float endSpeedRatio, out int endMaxEnemiesCap);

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
                    case EnemyKind.WerewolfAlpha:
                    case EnemyKind.WerewolfBoss:
                        alphas++;
                        break;
                    case EnemyKind.PackHound: hounds++; break;
                    case EnemyKind.Exorcist: exorcists++; break;
                    case EnemyKind.Varehim: break;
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
                raidActiveAtEnd = raidActiveAtEnd,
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
                playerSpeed = Round2(endPlayerSpd),
                wolfSpeed = Round2(endWolfSpd),
                wolfToPlayerSpeedRatio = Round3(endSpeedRatio),
                maxTotalEnemiesCap = endMaxEnemiesCap,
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
                repLure = _state.repLure,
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
                _telemetryLastStatusNote = CrimsonLoc.Pick6(
                    $"Historique enregistre : Run #{_telemetryLoggedRunCount}",
                    $"History logged: Run #{_telemetryLoggedRunCount}",
                    $"Historial guardado: Partida #{_telemetryLoggedRunCount}",
                    $"Verlauf gespeichert: Lauf #{_telemetryLoggedRunCount}",
                    $"Cronologia salvata: Partita #{_telemetryLoggedRunCount}",
                    $"Historico salvo: Partida #{_telemetryLoggedRunCount}");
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

        private static float Round3(float v)
        {
            v = SafeFloat(v);
            return Mathf.Round(v * 1000f) / 1000f;
        }

        private static double SafeDouble(double v)
        {
            if (double.IsNaN(v) || double.IsInfinity(v)) return 0.0;
            return Math.Round(v, 2);
        }
    }
}
