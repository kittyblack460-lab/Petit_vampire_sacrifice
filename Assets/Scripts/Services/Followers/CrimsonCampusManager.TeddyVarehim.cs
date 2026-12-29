using System;
using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // MECANIQUE PERMANENTE : ETUDIANTE A LA ROSE SCELLEE & TRAQUE VAREHIM
        // =====================================================================
        private const float TeddyCharmTimeMultiplier = 4f;
        private const float TeddyCharmDecayRate = 0.45f;
        private const float VarehimHuntDurationSec = 11.5f;
        private const float VarehimSurvivalStepSec = 1.0f;
        private const float VarehimMaxHuntDurationSec = 19.5f;
        private const float VarehimSpawnRampSec = 0.75f;
        private const float TeddyRespawnDelaySec = 25f;
        private const float RoseRoamSpeed = 3.25f;
        private const float RoseRoamAltarKeepout = 13.5f;
        private const float RoseRoamWaypointArriveDist = 2.2f;

        private bool _teddyVarehimTestEnabled = true;
        private float _teddyRespawnTimer;
        private double _teddyBonusSacrificeBlood;
        private float _activeVarehimMaxDurationSec = VarehimHuntDurationSec;
        private Vector2 _roseRoamTarget;
        private bool _roseRoamHasTarget;
        private float _roseRoamLegTimer;
        private float _roseRoamStuckTimer;
        private Vector2 _roseRoamLastProgressPos;

        private bool IsTeddyVarehimTestEnabled() => true;

        private float GetCurrentVarehimHuntDurationSec()
        {
            int survived = _state != null ? Math.Max(0, _state.varehimSurvivedCount) : 0;
            float dur = VarehimHuntDurationSec + survived * VarehimSurvivalStepSec;
            return Mathf.Min(VarehimMaxHuntDurationSec, Mathf.Round(dur * 10f) / 10f);
        }

        private void OnVarehimSurvived(EnemyEntity e)
        {
            if (e == null || e.Kind != EnemyKind.Varehim || e.VarehimSurvivalCounted) return;
            if (_isDead || IsVictorySequenceActive() || _state == null) return;

            e.VarehimSurvivalCounted = true;
            _state.varehimSurvivedCount++;
            SaveGame(false);
        }

        private void NotifyVarehimImmuneToSuperPower()
        {
            for (int i = 0; i < _enemies.Count; i++)
            {
                EnemyEntity e = _enemies[i];
                if (e == null || e.Kind != EnemyKind.Varehim || e.IsRetreating) continue;
                SpawnBurst(e.Pos + Vector2.up * 0.7f, 6, GameCatalog.Hex("#c026d3"));
                SpawnFloatLabel(
                    e.Pos + Vector2.up * 1.75f,
                    CrimsonLoc.Pick("VAREHIM IMMUNISE !", "VAREHIM IMMUNE!", "VAREHIM INMUNE!"),
                    GameCatalog.Hex("#f472b6"));
            }
        }

        private void InitTeddyVarehimFlag()
        {
            _teddyVarehimTestEnabled = true;
            _teddyRespawnTimer = 0f;
            _teddyBonusSacrificeBlood = 0.0;
        }

        private void ResetRoseRoamState()
        {
            _roseRoamHasTarget = false;
            _roseRoamLegTimer = 0f;
            _roseRoamStuckTimer = 0f;
            _roseRoamTarget = Vector2.zero;
            _roseRoamLastProgressPos = Vector2.zero;
        }

        private void ResetTeddyVarehimRunState(bool spawnIfEnabled)
        {
            CleanupVarehimPortals();
            ResetRoseRoamState();
            _teddyBonusSacrificeBlood = 0.0;
            _teddyRespawnTimer = 0f;
            if (spawnIfEnabled && _teddyVarehimTestEnabled && !_bossActive)
                SpawnTeddyBearGirl(false);
        }

        private bool HasRoamingTeddyBearGirl()
        {
            for (int i = 0; i < _roamingGirls.Count; i++)
            {
                if (_roamingGirls[i] != null && _roamingGirls[i].IsTeddyBearGirl)
                    return true;
            }
            return false;
        }

        private bool HasActiveVarehim()
        {
            for (int i = 0; i < _enemies.Count; i++)
            {
                EnemyEntity e = _enemies[i];
                if (e != null && e.Kind == EnemyKind.Varehim && !e.IsRetreating)
                    return true;
            }
            return false;
        }

        private float GetActiveVarehimTimeLeft()
        {
            float best = 0f;
            for (int i = 0; i < _enemies.Count; i++)
            {
                EnemyEntity e = _enemies[i];
                if (e != null && e.Kind == EnemyKind.Varehim && !e.IsRetreating && e.LifeLeft > best)
                    best = e.LifeLeft;
            }
            return best;
        }

        private bool IsAscensionBlockedByVarehim()
        {
            return HasActiveVarehim() || IsAltarBlockedByVarehim();
        }

        private float GetVarehimAscensionBlockTimeLeft()
        {
            return Mathf.Max(GetActiveVarehimTimeLeft(), GetVarehimAltarLockTimeLeft());
        }

        private void NotifyAscensionBlockedByVarehim()
        {
            int secs = Mathf.Max(1, Mathf.CeilToInt(GetVarehimAscensionBlockTimeLeft()));
            _audio?.Play("altar_sealed_deny");
            SpawnFloatLabel(
                _playerPos + Vector2.up * 1.75f,
                CrimsonLoc.Pick6(
                    $"ASCENSION BLOQUEE ({secs}s) !",
                    $"ASCENSION BLOCKED ({secs}s)!",
                    $"ASCENSION BLOQUEADA ({secs}s)!",
                    $"AUFSTIEG BLOCKIERT ({secs}s)!",
                    $"ASCENSIONE BLOCCATA ({secs}s)!",
                    $"ASCENSAO BLOQUEADA ({secs}s)!"),
                GameCatalog.Hex("#f472b6"));
            ShowToast(CrimsonLoc.Pick6(
                $"Impossible de faire une Ascension tant que Varehim est la ({secs}s) !",
                $"Cannot Ascend while Varehim is here ({secs}s)!",
                $"No puedes Ascender mientras Varehim este aqui ({secs}s)!",
                $"Kein Aufstieg moglich, solange Varehim hier ist ({secs}s)!",
                $"Impossibile ascendere finche Varehim e qui ({secs}s)!",
                $"Impossivel ascender enquanto Varehim estiver aqui ({secs}s)!"));
        }

        private void ClearNonVarehimEnemies()
        {
            for (int i = _enemies.Count - 1; i >= 0; i--)
            {
                EnemyEntity e = _enemies[i];
                if (e == null)
                {
                    _enemies.RemoveAt(i);
                    continue;
                }
                if (e.Kind == EnemyKind.Varehim) continue;
                _wolfTreeStates.Remove(e);
                if (e.Go != null) Destroy(e.Go);
                _enemies.RemoveAt(i);
            }
        }

        private void EnsureTeddyBearGirlOnMap(float dt)
        {
            if (!_teddyVarehimTestEnabled || _bossActive || _isDead)
                return;

            if (HasActiveVarehim())
            {
                _teddyRespawnTimer = TeddyRespawnDelaySec;
                return;
            }

            if (HasRoamingTeddyBearGirl())
            {
                _teddyRespawnTimer = 0f;
                return;
            }

            if (_teddyRespawnTimer > 0f)
            {
                _teddyRespawnTimer = Mathf.Max(0f, _teddyRespawnTimer - dt);
                if (_teddyRespawnTimer > 0f) return;
            }

            SpawnTeddyBearGirl(false);
        }

        private GirlArchetype PickTeddyGirlArchetype()
        {
            int myAllure = GetAllure();
            List<GirlArchetype> unlocked = new List<GirlArchetype>();
            for (int i = 0; i < GameCatalog.GirlTypes.Length; i++)
            {
                GirlArchetype g = GameCatalog.GirlTypes[i];
                if (myAllure >= g.ReqAllure) unlocked.Add(g);
            }
            if (unlocked.Count == 0 && GameCatalog.GirlTypes.Length > 0)
                unlocked.Add(GameCatalog.GirlTypes[0]);
            if (unlocked.Count == 0) return null;
            return unlocked[UnityEngine.Random.Range(0, unlocked.Count)];
        }

        private void SpawnTeddyBearGirl(bool preferNearPlayer)
        {
            GirlArchetype chosen = PickTeddyGirlArchetype();
            if (chosen == null) return;

            Vector2 spawnPos = Vector2.zero;
            bool found = false;

            float currentAuraR = GetCharmAuraRadius();
            float minPlayerDist = Mathf.Max(10.0f, currentAuraR + 4.0f);
            float minX = WorldConfig.BorderPad + 4.0f;
            float maxX = WorldConfig.WorldW - WorldConfig.BorderPad - 4.0f;
            float minY = WorldConfig.BorderPad + 4.0f;
            float maxY = WorldConfig.WorldH - WorldConfig.BorderPad - 4.0f;

            // Fait apparaitre l'etudiante a la Rose n'importe ou sur tout le campus, loin de l'Autel
            for (int tries = 0; tries < 48; tries++)
            {
                Vector2 cand = new Vector2(UnityEngine.Random.Range(minX, maxX), UnityEngine.Random.Range(minY, maxY));
                if (!IsPointBlocked(cand.x, cand.y, 0.9f)
                    && IsNavReachableFromPlayer(cand)
                    && Vector2.Distance(cand, _playerPos) >= minPlayerDist
                    && Vector2.Distance(cand, WorldConfig.AltarPos) >= RoseRoamAltarKeepout)
                {
                    spawnPos = cand;
                    found = true;
                    break;
                }
            }

            if (!found)
            {
                for (int tries = 0; tries < 32; tries++)
                {
                    Vector2 cand = new Vector2(UnityEngine.Random.Range(minX, maxX), UnityEngine.Random.Range(minY, maxY));
                    if (!IsPointBlocked(cand.x, cand.y, 0.9f)
                        && Vector2.Distance(cand, _playerPos) >= currentAuraR + 2.0f
                        && Vector2.Distance(cand, WorldConfig.AltarPos) >= 10.0f)
                    {
                        spawnPos = cand;
                        found = true;
                        break;
                    }
                }
            }

            if (!found)
            {
                for (int tries = 0; tries < 20; tries++)
                {
                    float x = UnityEngine.Random.Range(chosen.SpawnBox.xMin, chosen.SpawnBox.xMax);
                    float y = UnityEngine.Random.Range(chosen.SpawnBox.yMin, chosen.SpawnBox.yMax);
                    if (!IsPointBlocked(x, y, 0.9f))
                    {
                        spawnPos = new Vector2(x, y);
                        found = true;
                        break;
                    }
                }
            }

            if (!found) return;

            GirlEntity g = CreateGirlEntity(chosen, spawnPos, false);
            g.IsTeddyBearGirl = true;
            g.HasCliqueAnchor = false;
            g.CliqueCohesionLeft = 0f;

            GameObject teddyGo = new GameObject("SealedRoseIndicator");
            teddyGo.transform.SetParent(g.Go.transform);
            teddyGo.transform.localPosition = new Vector3(0f, 1.78f, 0f);
            teddyGo.transform.localScale = Vector3.one * 1.02f;
            SpriteRenderer teddySr = teddyGo.AddComponent<SpriteRenderer>();
            teddySr.sprite = PixelSpriteFactory.GetSealedRoseSprite(0, 0);
            teddySr.sortingOrder = Mathf.RoundToInt(-spawnPos.y * 100f) + 55;
            g.TeddyIndicatorSr = teddySr;

            ResetRoseRoamState();
            _roseRoamTarget = PickRoseGirlCampusWaypoint(spawnPos);
            _roseRoamHasTarget = true;
            _roseRoamLegTimer = UnityEngine.Random.Range(12f, 18f);
            _roseRoamLastProgressPos = spawnPos;

            _roamingGirls.Add(g);
            UpdateTeddyBearIndicatorVisual(g, Mathf.RoundToInt(-g.Pos.y * 100f));
        }

        private Vector2 PickRoseGirlCampusWaypoint(Vector2 currentPos)
        {
            float minX = WorldConfig.BorderPad + 4.0f;
            float maxX = WorldConfig.WorldW - WorldConfig.BorderPad - 4.0f;
            float minY = WorldConfig.BorderPad + 4.0f;
            float maxY = WorldConfig.WorldH - WorldConfig.BorderPad - 4.0f;
            bool curRight = currentPos.x >= WorldConfig.AltarPos.x;
            bool curTop = currentPos.y >= WorldConfig.AltarPos.y;

            // Passe 1 : point eloigne sur tout le campus, dans un autre secteur et loin de l'Autel
            for (int tries = 0; tries < 40; tries++)
            {
                Vector2 cand = new Vector2(UnityEngine.Random.Range(minX, maxX), UnityEngine.Random.Range(minY, maxY));
                bool sameQuad = (cand.x >= WorldConfig.AltarPos.x) == curRight && (cand.y >= WorldConfig.AltarPos.y) == curTop;
                if (sameQuad && tries < 28) continue;
                float dist = Vector2.Distance(cand, currentPos);
                if (dist < 20f || dist > 48f) continue;
                if (Vector2.Distance(cand, WorldConfig.AltarPos) < RoseRoamAltarKeepout) continue;
                if (!IsPointBlocked(cand.x, cand.y, 0.85f) && IsNavReachableFromPlayer(cand))
                    return cand;
            }

            // Passe 2 : n'importe quel point libre loin de l'Autel
            for (int tries = 0; tries < 30; tries++)
            {
                Vector2 cand = new Vector2(UnityEngine.Random.Range(minX, maxX), UnityEngine.Random.Range(minY, maxY));
                if (Vector2.Distance(cand, currentPos) < 12f) continue;
                if (Vector2.Distance(cand, WorldConfig.AltarPos) < 10.5f) continue;
                if (!IsPointBlocked(cand.x, cand.y, 0.85f))
                    return cand;
            }

            return new Vector2(
                curRight ? minX + 8f : maxX - 8f,
                curTop ? minY + 8f : maxY - 8f);
        }

        private void UpdateRoseGirlCampusRoam(GirlEntity g, float dt)
        {
            if (g == null || dt <= 0f) return;

            g.HasCliqueAnchor = false;
            g.CliqueCohesionLeft = 0f;

            _roseRoamLegTimer -= dt;
            bool needNewWaypoint = !_roseRoamHasTarget
                || _roseRoamLegTimer <= 0f
                || Vector2.Distance(g.Pos, _roseRoamTarget) <= RoseRoamWaypointArriveDist;

            if (needNewWaypoint)
            {
                _roseRoamTarget = PickRoseGirlCampusWaypoint(g.Pos);
                _roseRoamHasTarget = true;
                _roseRoamLegTimer = UnityEngine.Random.Range(12f, 18f);
                _roseRoamStuckTimer = 0f;
                _roseRoamLastProgressPos = g.Pos;
            }

            Vector2 toTarget = _roseRoamTarget - g.Pos;
            Vector2 desiredDir = toTarget.sqrMagnitude > 0.001f ? toTarget.normalized : Vector2.right;
            Vector2 moveDir = desiredDir;

            if (HasClearLineOfSight(g.Pos, _roseRoamTarget, 0.6f))
            {
                moveDir = desiredDir;
            }
            else if (_navGrid.IsBuilt && _navGrid.TryFindPathDirection(g.Pos, _roseRoamTarget, IsPointBlocked, 0.6f, out Vector2 pathDir))
            {
                moveDir = pathDir;
            }

            // Evite de rester ou de tourner autour de l'Autel de sacrifices
            Vector2 fromAltar = g.Pos - WorldConfig.AltarPos;
            float distAltar = fromAltar.magnitude;
            if (distAltar < 10.5f)
            {
                Vector2 awayAltar = distAltar > 0.01f ? (fromAltar / distAltar) : Vector2.right;
                float weight = Mathf.Clamp01((10.5f - distAltar) / 4.5f) * 0.85f;
                Vector2 blended = moveDir * (1f - weight) + awayAltar * weight;
                if (blended.sqrMagnitude > 0.001f)
                    moveDir = blended.normalized;
            }

            moveDir = AvoidImmediateObstacle(g.Pos, moveDir, 0.6f);

            Vector2 prevPos = g.Pos;
            MoveEntityWithSlide(ref g.Pos, moveDir, RoseRoamSpeed, dt, 0.6f, out bool movedAny);
            Vector2 actualDelta = g.Pos - prevPos;
            bool moved = movedAny && actualDelta.sqrMagnitude > 0.000001f;

            if (moved)
            {
                g.Vel = actualDelta / dt;
                g.Moving = true;
                g.WalkTimer += dt * 7.8f;
                g.Frame = Mathf.FloorToInt(g.WalkTimer) % 4;
                g.Dir = Mathf.Abs(actualDelta.x) > Mathf.Abs(actualDelta.y)
                    ? (actualDelta.x > 0f ? 3 : 2)
                    : (actualDelta.y > 0f ? 1 : 0);
            }
            else
            {
                g.Vel = Vector2.zero;
                g.Moving = false;
            }

            if ((g.Pos - _roseRoamLastProgressPos).sqrMagnitude >= 0.49f)
            {
                _roseRoamLastProgressPos = g.Pos;
                _roseRoamStuckTimer = 0f;
            }
            else
            {
                _roseRoamStuckTimer += dt;
                if (!moved || _roseRoamStuckTimer >= 1.1f)
                {
                    _roseRoamTarget = PickRoseGirlCampusWaypoint(g.Pos);
                    _roseRoamHasTarget = true;
                    _roseRoamLegTimer = UnityEngine.Random.Range(12f, 18f);
                    _roseRoamStuckTimer = 0f;
                    _roseRoamLastProgressPos = g.Pos;
                }
            }
        }

        private static int GetSealedRoseWiltStage(float progress, bool isFollowing)
        {
            if (isFollowing) return 4;
            if (progress < 0.05f) return 0;
            if (progress < 0.30f) return 1;
            if (progress < 0.60f) return 2;
            if (progress < 0.88f) return 3;
            return 4;
        }

        private void UpdateTeddyBearIndicatorVisual(GirlEntity g, int baseOrder, float dt = 0f)
        {
            if (g == null || !g.IsTeddyBearGirl || g.TeddyIndicatorSr == null) return;

            g.TeddyIndicatorSr.enabled = true;
            float progress = g.Following ? 1f : Mathf.Clamp01(g.CharmProgress);
            int wiltStage = GetSealedRoseWiltStage(progress, g.Following);
            bool isDarkRose = wiltStage >= 3;

            float animFps = wiltStage == 0 ? 4.2f : (wiltStage < 4 ? 7.2f : 6.0f);
            int animFrame = Mathf.FloorToInt(Time.time * animFps + g.Seed) & 3;

            g.TeddyIndicatorSr.sprite = PixelSpriteFactory.GetSealedRoseSprite(wiltStage, animFrame);
            g.TeddyIndicatorSr.sortingOrder = baseOrder + 55;

            float bobFreq = isDarkRose ? 6.0f : 3.4f;
            float bob = Mathf.Sin(Time.time * bobFreq + g.Seed) * 0.075f;
            float shakeAmp = (!g.Following && progress > 0.05f) ? Mathf.Lerp(0.012f, 0.060f, progress) : 0f;
            float shakeX = shakeAmp > 0f ? Mathf.Sin(Time.time * 40f + g.Seed) * shakeAmp : 0f;
            float baseY = g.Following ? 1.82f : (progress > 0.01f ? 2.04f : 1.78f);
            g.TeddyIndicatorSr.transform.localPosition = new Vector3(shakeX, baseY + bob, 0f);

            float scale = g.Following
                ? 1.04f
                : Mathf.Lerp(1.00f, 1.18f, progress) + (isDarkRose ? Mathf.Sin(Time.time * 9.5f + g.Seed) * 0.03f : 0f);
            g.TeddyIndicatorSr.transform.localScale = Vector3.one * scale;

            if (wiltStage == 0)
            {
                float shimmer = 0.5f + 0.5f * Mathf.Sin(Time.time * 4.5f + g.Seed);
                g.TeddyIndicatorSr.color = Color.Lerp(Color.white, new Color(1f, 0.97f, 0.86f, 1f), shimmer * 0.45f);
            }
            else if (wiltStage < 4)
            {
                g.TeddyIndicatorSr.color = Color.white;
            }
            else
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 8.5f + g.Seed);
                g.TeddyIndicatorSr.color = Color.Lerp(
                    Color.white,
                    new Color(1f, 0.82f, 0.86f, 1f),
                    pulse * 0.65f);
            }

            if (!g.Following && progress > 0.05f && dt > 0f)
            {
                float rate = Mathf.Lerp(2.5f, 8.5f, progress);
                if (UnityEngine.Random.value < dt * rate)
                {
                    Color pCol = wiltStage >= 3
                        ? GameCatalog.Hex("#ef1d42")
                        : (wiltStage == 2 ? GameCatalog.Hex("#9333ea") : GameCatalog.Hex("#fde047"));
                    SpawnParticle(
                        g.Pos + new Vector2(UnityEngine.Random.Range(-0.42f, 0.42f), 1.65f + UnityEngine.Random.Range(-0.2f, 0.35f)),
                        new Vector2(UnityEngine.Random.Range(-0.45f, 0.45f), UnityEngine.Random.Range(0.7f, 1.5f)),
                        0.52f,
                        pCol,
                        ParticleKind.Spark,
                        0.46f);
                }
            }
        }

        private void OnTeddyFollowerCollected(GirlEntity g)
        {
            if (g == null || !g.IsTeddyBearGirl) return;

            if (g.Type != null)
                _teddyBonusSacrificeBlood += 9.0 * g.Type.SacrificeBlood;
            _teddyRespawnTimer = TeddyRespawnDelaySec;
            ResetRoseRoamState();

            if (g.HeartIndicatorSr != null)
                g.HeartIndicatorSr.enabled = false;
            UpdateTeddyBearIndicatorVisual(g, Mathf.RoundToInt(-g.Pos.y * 100f));

            SpawnFloatLabel(
                g.Pos + Vector2.up * 1.95f,
                CrimsonLoc.Pick("ROSE NOIRE ! (x10 SANG !)", "BLACK ROSE! (x10 BLOOD!)", "ROSA NEGRA! (x10 SANGRE!)"),
                GameCatalog.Hex("#f2cc72"));

            TriggerVarehimFromTeddyGirl(g.Pos);
        }

        private void OnTeddyFollowerRemovedFromPack(GirlEntity f)
        {
            if (f == null || !f.IsTeddyBearGirl || f.Type == null) return;
            _teddyBonusSacrificeBlood = Math.Max(0.0, _teddyBonusSacrificeBlood - 9.0 * f.Type.SacrificeBlood);
        }

        private void TriggerVarehimFromTeddyGirl(Vector2 girlPos)
        {
            // Duel de Morgana : un contre un, Varehim n'a pas le droit d'y entrer
            if (!_teddyVarehimTestEnabled || _bossActive || _isDead || IsMorganaDuelActive()) return;

            bool sanctuaryActive = IsAltarSanctuaryActive();
            const float spawnDistMult = 1.25f; // +25% plus loin du joueur
            Vector2 toCenter = new Vector2(WorldConfig.WorldW * 0.5f, WorldConfig.WorldH * 0.5f) - _playerPos;
            Vector2 fallbackDir = toCenter.sqrMagnitude > 0.01f ? toCenter.normalized : Vector2.right;
            Vector2 spawnPos = _playerPos + fallbackDir * (14f * spawnDistMult);
            bool found = false;

            float refPlayerSpd = CrimsonBalance.CalcPlayerSpeedWithoutBloodMoon(_state);
            float spdT = Mathf.Clamp01((refPlayerSpd - 7.8f) / 13.7f);
            float spawnMinDist = Mathf.Lerp(13.0f, 18.0f, spdT) * spawnDistMult;
            float spawnMaxDist = Mathf.Lerp(15.5f, 22.0f, spdT) * spawnDistMult;
            float spawnSafeFloor = Mathf.Lerp(11.0f, 15.5f, spdT) * spawnDistMult;

            float baseAngle = _playerVelocity.sqrMagnitude > 0.25f
                ? Mathf.Atan2(_playerVelocity.y, _playerVelocity.x) + Mathf.PI
                : UnityEngine.Random.Range(0f, Mathf.PI * 2f);

            for (int tries = 0; tries < 40; tries++)
            {
                float ang = baseAngle + tries * 0.42f + UnityEngine.Random.Range(-0.2f, 0.2f);
                float dist = UnityEngine.Random.Range(spawnMinDist, spawnMaxDist);
                Vector2 cand = _playerPos + new Vector2(Mathf.Cos(ang) * dist, Mathf.Sin(ang) * dist);
                cand.x = Mathf.Clamp(cand.x, WorldConfig.BorderPad + 1.5f, WorldConfig.WorldW - WorldConfig.BorderPad - 1.5f);
                cand.y = Mathf.Clamp(cand.y, WorldConfig.BorderPad + 1.5f, WorldConfig.WorldH - WorldConfig.BorderPad - 1.5f);
                if (Vector2.Distance(cand, _playerPos) >= spawnSafeFloor
                    && !IsPointBlocked(cand.x, cand.y, 0.9f)
                    && (!sanctuaryActive || Vector2.Distance(cand, WorldConfig.AltarPos) > AltarEnemyBarrierRadius + 1.8f))
                {
                    spawnPos = cand;
                    found = true;
                    break;
                }
            }

            if (!found)
            {
                spawnPos.x = Mathf.Clamp(spawnPos.x, WorldConfig.BorderPad + 1.5f, WorldConfig.WorldW - WorldConfig.BorderPad - 1.5f);
                spawnPos.y = Mathf.Clamp(spawnPos.y, WorldConfig.BorderPad + 1.5f, WorldConfig.WorldH - WorldConfig.BorderPad - 1.5f);
                if (sanctuaryActive && Vector2.Distance(spawnPos, WorldConfig.AltarPos) < AltarEnemyBarrierRadius + 1.2f)
                {
                    Vector2 outDir = (spawnPos - WorldConfig.AltarPos).sqrMagnitude > 0.001f
                        ? (spawnPos - WorldConfig.AltarPos).normalized
                        : Vector2.right;
                    spawnPos = WorldConfig.AltarPos + outDir * (AltarEnemyBarrierRadius + 2.5f);
                }
            }

            float huntDuration = GetCurrentVarehimHuntDurationSec();
            _activeVarehimMaxDurationSec = huntDuration;
            SpawnEnemyAt(EnemyKind.Varehim, spawnPos, huntDuration, true, true);

            _crimsonFlashAlpha = Mathf.Max(_crimsonFlashAlpha, 0.48f);
            TriggerShake(0.32f, 0.36f);
            _audio?.PlayAt("varehim_spawn", spawnPos);
            if (_hapticsEnabled && _usingGamepad)
                CrimsonGamepad.TriggerHapticPulse(0.74f, 0.65f, 0.22f);

            SpawnBurst(girlPos + Vector2.up * 0.9f, 8, GameCatalog.Hex("#c026d3"));
            int survived = _state != null ? Math.Max(0, _state.varehimSurvivedCount) : 0;
            string durStr = $"{huntDuration:0.#}s";
            if (survived > 0)
            {
                bool atCap = huntDuration >= VarehimMaxHuntDurationSec - 0.05f;
                int extraSec = Mathf.RoundToInt(huntDuration - VarehimHuntDurationSec);
                string tag = atCap ? "MAX" : $"+{extraSec}s";
                ShowToast(CrimsonLoc.Pick6(
                    $"VAREHIM ARRIVE ! Survivez {durStr} ({tag}) !",
                    $"VAREHIM IS COMING! Survive {durStr} ({tag})!",
                    $"VAREHIM VIENE! Sobrevive {durStr} ({tag})!",
                    $"VAREHIM KOMMT! Uberlebe {durStr} ({tag})!",
                    $"ARRIVA VAREHIM! Sopravvivi {durStr} ({tag})!",
                    $"VAREHIM ESTA VINDO! Sobreviva {durStr} ({tag})!"));
            }
            else
            {
                ShowToast(CrimsonLoc.Pick6(
                    $"VAREHIM ARRIVE ! Survivez {durStr} !",
                    $"VAREHIM IS COMING! Survive {durStr}!",
                    $"VAREHIM VIENE! Sobrevive {durStr}!",
                    $"VAREHIM KOMMT! Uberlebe {durStr}!",
                    $"ARRIVA VAREHIM! Sopravvivi {durStr}!",
                    $"VAREHIM ESTA VINDO! Sobreviva {durStr}!"));
            }
        }

        // Rappels du Cor de Traque des Ombres pendant la poursuite :
        // meme note exacte que l'apparition, intensite plus faible et intervalle de plus en plus court a mesure que Varehim se rapproche.
        private void UpdateVarehimApproachHorn(EnemyEntity e, float distToPlayer, float dt)
        {
            if (e == null || e.Kind != EnemyKind.Varehim || e.IsRetreating || e.LifeLeft <= 0f || _isDead)
                return;

            const float farDist = 21.25f; // +25% aligne avec la nouvelle distance d'apparition de Varehim
            const float closeDist = 2.6f;
            float closeness = Mathf.Clamp01(1f - (distToPlayer - closeDist) / (farDist - closeDist));
            // Progression exponentielle fidele a la simulation validee : 2.10s au loin -> 0.34s proche -> 0.22s au contact
            float targetInterval = 2.10f * Mathf.Pow(0.22f / 2.10f, closeness);

            // Une fois l'appel d'apparition ecoule, si Varehim fonce sur le joueur, on resserre immediatement l'intervalle
            if (e.AliveTime >= 1.80f && e.VarehimHornTimer > targetInterval)
                e.VarehimHornTimer = targetInterval;

            e.VarehimHornTimer -= dt;
            if (e.VarehimHornTimer > 0f)
                return;

            if (closeness < 0.28f)
                _audio?.PlayAt("varehim_chase_far", e.Pos);
            else if (closeness < 0.56f)
                _audio?.PlayAt("varehim_chase_mid", e.Pos);
            else if (closeness < 0.80f)
                _audio?.PlayAt("varehim_chase_near", e.Pos);
            else
                _audio?.PlayAt("varehim_chase_close", e.Pos);

            e.VarehimHornTimer = targetInterval;
        }

        private float DrawVarehimHuntBanner(float cx, float y)
        {
            float timeLeft = GetActiveVarehimTimeLeft();
            if (timeLeft <= 0f || _bossActive || _isDead) return y;

            float pulse = 0.72f + 0.28f * Mathf.Sin(Time.unscaledTime * 11.5f);
            float w = 278f;
            float h = 30f;
            Rect r = new Rect(cx - w * 0.5f, y, w, h);

            Color prev = GUI.color;
            GUI.color = new Color(0.95f, 0.72f + 0.28f * pulse, 0.95f, 0.97f);
            GUI.Box(r, GUIContent.none, _alertBannerStyle);

            // Crimson-violet urgent frame edges
            Color borderCol = Color.Lerp(GameCatalog.Hex("#c026d3"), GameCatalog.Hex("#ef1d42"), pulse);
            GUI.color = new Color(borderCol.r, borderCol.g, borderCol.b, 0.95f);
            GUI.DrawTexture(new Rect(r.x + 2f, r.y + 2f, 3.5f, r.height - 4f), _whiteTex);
            GUI.DrawTexture(new Rect(r.xMax - 5.5f, r.y + 2f, 3.5f, r.height - 4f), _whiteTex);
            GUI.DrawTexture(new Rect(r.x + 4f, r.y + 1.5f, r.width - 8f, 1.5f), _whiteTex);

            // Varehim 16x16 pixel icon
            GUI.color = Color.white;
            Texture2D icon = PixelSpriteFactory.GetUiIcon("varehim");
            if (icon != null)
                GUI.DrawTexture(new Rect(r.x + 9f, r.y + 5f, 16f, 16f), icon);

            // Live countdown text
            GUI.color = Color.Lerp(GameCatalog.Hex("#fda4af"), Color.white, pulse * 0.45f);
            string lbl = CrimsonLoc.Pick6(
                $"VAREHIM  -  {timeLeft:0.0}s",
                $"VAREHIM  -  {timeLeft:0.0}s",
                $"VAREHIM  -  {timeLeft:0.0}s",
                $"VAREHIM  -  {timeLeft:0.0}s",
                $"VAREHIM  -  {timeLeft:0.0}s",
                $"VAREHIM  -  {timeLeft:0.0}s");
            GUI.Label(new Rect(r.x + 28f, r.y + 1f, r.width - 36f, 20f), lbl, _keyStyle);

            // Shrinking time bar at bottom of banner
            float barX = r.x + 10f;
            float barY = r.yMax - 6f;
            float barW = r.width - 20f;
            float frac = Mathf.Clamp01(timeLeft / Mathf.Max(0.1f, _activeVarehimMaxDurationSec));
            GUI.color = new Color(0.14f, 0.04f, 0.18f, 0.92f);
            GUI.DrawTexture(new Rect(barX, barY, barW, 3.5f), _whiteTex);
            GUI.color = borderCol;
            GUI.DrawTexture(new Rect(barX, barY, barW * frac, 3.5f), _whiteTex);

            GUI.color = prev;
            return y + h + 5f;
        }
    }
}
