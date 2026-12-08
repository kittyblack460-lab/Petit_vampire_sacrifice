using System;
using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // MECANIQUE EXPERIMENTALE (FLAG) : ETUDIANTE TEDDY BEAR & TRAQUE VAREHIM
        // =====================================================================
        private const string PrefTeddyVarehimTest = "cc_flag_teddy_varehim";
        private const float TeddyCharmTimeMultiplier = 4f;
        private const float TeddyCharmDecayRate = 0.45f;
        private const float VarehimHuntDurationSec = 10f;
        private const float VarehimSurvivalStepSec = 1.0f;
        private const float VarehimMaxHuntDurationSec = 18.0f;
        private const float VarehimSpawnRampSec = 0.75f;
        private const float TeddyRespawnDelaySec = 25f;

        private bool _teddyVarehimTestEnabled;
        private float _teddyRespawnTimer;
        private double _teddyBonusSacrificeBlood;
        private float _activeVarehimMaxDurationSec = VarehimHuntDurationSec;

        private bool IsTeddyVarehimTestEnabled() => _teddyVarehimTestEnabled;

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
            _teddyVarehimTestEnabled = PlayerPrefs.GetInt(PrefTeddyVarehimTest, 0) == 1;
            _teddyRespawnTimer = 0f;
            _teddyBonusSacrificeBlood = 0.0;
        }

        private void ToggleTeddyVarehimTestFlag()
        {
            _teddyVarehimTestEnabled = !_teddyVarehimTestEnabled;
            PlayerPrefs.SetInt(PrefTeddyVarehimTest, _teddyVarehimTestEnabled ? 1 : 0);
            PlayerPrefs.Save();

            if (_teddyVarehimTestEnabled)
            {
                _teddyRespawnTimer = 0f;
                if (!HasRoamingTeddyBearGirl() && !HasActiveVarehim())
                    SpawnTeddyBearGirl(true);
                ShowToast(CrimsonLoc.Pick(
                    "Test Rose Scellee & Varehim ACTIVE : une etudiante a la Rose Blanche apparait sur la carte !",
                    "Test Sealed Rose & Varehim ON: a White Rose student appeared on the map!",
                    "Prueba Rosa Sellada y Varehim ACTIVA: aparecio una estudiante con Rosa Blanca!"));
            }
            else
            {
                CleanupTeddyVarehimEntities();
                ShowToast(CrimsonLoc.Pick(
                    "Test Rose Scellee & Varehim DESACTIVE.",
                    "Test Sealed Rose & Varehim OFF.",
                    "Prueba Rosa Sellada y Varehim DESACTIVADA."));
            }
        }

        private void ResetTeddyVarehimRunState(bool spawnIfEnabled)
        {
            _teddyBonusSacrificeBlood = 0.0;
            _teddyRespawnTimer = 0f;
            if (spawnIfEnabled && _teddyVarehimTestEnabled && !_bossActive)
                SpawnTeddyBearGirl(true);
        }

        private void CleanupTeddyVarehimEntities()
        {
            for (int i = _roamingGirls.Count - 1; i >= 0; i--)
            {
                GirlEntity g = _roamingGirls[i];
                if (g != null && g.IsTeddyBearGirl)
                {
                    _panickedGirls.Remove(g);
                    if (g.Go != null) Destroy(g.Go);
                    _roamingGirls.RemoveAt(i);
                }
            }

            for (int i = 0; i < _followers.Count; i++)
            {
                GirlEntity f = _followers[i];
                if (f != null && f.IsTeddyBearGirl)
                {
                    f.IsTeddyBearGirl = false;
                    if (f.TeddyIndicatorSr != null)
                    {
                        Destroy(f.TeddyIndicatorSr.gameObject);
                        f.TeddyIndicatorSr = null;
                    }
                    if (f.HeartIndicatorSr != null)
                        f.HeartIndicatorSr.enabled = true;
                }
            }
            _teddyBonusSacrificeBlood = 0.0;

            for (int i = _enemies.Count - 1; i >= 0; i--)
            {
                EnemyEntity e = _enemies[i];
                if (e != null && e.Kind == EnemyKind.Varehim)
                {
                    _wolfTreeStates.Remove(e);
                    if (e.Go != null) Destroy(e.Go);
                    _enemies.RemoveAt(i);
                }
            }
            _teddyRespawnTimer = 0f;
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
                CrimsonLoc.Pick(
                    $"ASCENSION BLOQUEE ({secs}s) !",
                    $"ASCENSION BLOCKED ({secs}s)!",
                    $"ASCENSION BLOQUEADA ({secs}s)!"),
                GameCatalog.Hex("#f472b6"));
            ShowToast(CrimsonLoc.Pick(
                $"Impossible de faire une Ascension tant que Varehim est la ({secs}s) !",
                $"Cannot Ascend while Varehim is here ({secs}s)!",
                $"No puedes Ascender mientras Varehim este aqui ({secs}s)!"));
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
            float nearMinDist = Mathf.Max(8.0f, currentAuraR + 2.5f);
            float nearMaxDist = Mathf.Max(14.5f, nearMinDist + 5.5f);
            float farMinDist = Mathf.Max(14.0f, currentAuraR + 4.0f);
            float farMaxDist = Mathf.Max(32.0f, farMinDist + 12.0f);

            if (preferNearPlayer)
            {
                for (int tries = 0; tries < 28; tries++)
                {
                    float ang = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                    float dist = UnityEngine.Random.Range(nearMinDist, nearMaxDist);
                    Vector2 cand = _playerPos + new Vector2(Mathf.Cos(ang) * dist, Mathf.Sin(ang) * dist);
                    cand.x = Mathf.Clamp(cand.x, WorldConfig.BorderPad + 1.5f, WorldConfig.WorldW - WorldConfig.BorderPad - 1.5f);
                    cand.y = Mathf.Clamp(cand.y, WorldConfig.BorderPad + 1.5f, WorldConfig.WorldH - WorldConfig.BorderPad - 1.5f);
                    if (!IsPointBlocked(cand.x, cand.y, 0.9f)
                        && Vector2.Distance(cand, _playerPos) >= nearMinDist - 0.5f
                        && Vector2.Distance(cand, WorldConfig.AltarPos) >= 8.5f)
                    {
                        spawnPos = cand;
                        found = true;
                        break;
                    }
                }
            }

            if (!found)
            {
                for (int tries = 0; tries < 36; tries++)
                {
                    float ang = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                    float dist = UnityEngine.Random.Range(farMinDist, farMaxDist);
                    Vector2 cand = _playerPos + new Vector2(Mathf.Cos(ang) * dist, Mathf.Sin(ang) * dist);
                    cand.x = Mathf.Clamp(cand.x, WorldConfig.BorderPad + 1.5f, WorldConfig.WorldW - WorldConfig.BorderPad - 1.5f);
                    cand.y = Mathf.Clamp(cand.y, WorldConfig.BorderPad + 1.5f, WorldConfig.WorldH - WorldConfig.BorderPad - 1.5f);
                    if (!IsPointBlocked(cand.x, cand.y, 0.9f)
                        && Vector2.Distance(cand, _playerPos) >= farMinDist - 0.5f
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
                for (int tries = 0; tries < 25; tries++)
                {
                    float x = UnityEngine.Random.Range(chosen.SpawnBox.xMin, chosen.SpawnBox.xMax);
                    float y = UnityEngine.Random.Range(chosen.SpawnBox.yMin, chosen.SpawnBox.yMax);
                    Vector2 cand = new Vector2(x, y);
                    if (!IsPointBlocked(x, y, 0.9f)
                        && Vector2.Distance(cand, _playerPos) >= currentAuraR + 2.0f
                        && Vector2.Distance(cand, WorldConfig.AltarPos) >= 8.0f)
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

            GameObject teddyGo = new GameObject("SealedRoseIndicator");
            teddyGo.transform.SetParent(g.Go.transform);
            teddyGo.transform.localPosition = new Vector3(0f, 1.78f, 0f);
            teddyGo.transform.localScale = Vector3.one * 1.02f;
            SpriteRenderer teddySr = teddyGo.AddComponent<SpriteRenderer>();
            teddySr.sprite = PixelSpriteFactory.GetSealedRoseSprite(0, 0);
            teddySr.sortingOrder = Mathf.RoundToInt(-spawnPos.y * 100f) + 55;
            g.TeddyIndicatorSr = teddySr;

            _roamingGirls.Add(g);
            UpdateTeddyBearIndicatorVisual(g, Mathf.RoundToInt(-g.Pos.y * 100f));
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
                        ParticleKind.Heart,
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
            if (!_teddyVarehimTestEnabled || _bossActive || _isDead) return;

            bool sanctuaryActive = IsAltarSanctuaryActive();
            Vector2 spawnPos = _playerPos + Vector2.right * 14f;
            bool found = false;

            float refPlayerSpd = CrimsonBalance.CalcPlayerSpeedWithoutBloodMoon(_state);
            float spdT = Mathf.Clamp01((refPlayerSpd - 7.8f) / 13.7f);
            float spawnMinDist = Mathf.Lerp(13.0f, 18.0f, spdT);
            float spawnMaxDist = Mathf.Lerp(15.5f, 22.0f, spdT);
            float spawnSafeFloor = Mathf.Lerp(11.0f, 15.5f, spdT);

            float baseAngle = _playerVelocity.sqrMagnitude > 0.25f
                ? Mathf.Atan2(_playerVelocity.y, _playerVelocity.x) + Mathf.PI
                : UnityEngine.Random.Range(0f, Mathf.PI * 2f);

            for (int tries = 0; tries < 32; tries++)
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
            SpawnBurst(spawnPos + Vector2.up * 0.8f, 10, GameCatalog.Hex("#ef1d42"));
            int survived = _state != null ? Math.Max(0, _state.varehimSurvivedCount) : 0;
            string durStr = $"{huntDuration:0.#}s";
            if (survived > 0)
            {
                bool atCap = huntDuration >= VarehimMaxHuntDurationSec - 0.05f;
                int extraSec = Mathf.RoundToInt(huntDuration - VarehimHuntDurationSec);
                string tag = atCap ? "MAX" : $"+{extraSec}s";
                ShowToast(CrimsonLoc.Pick(
                    $"VAREHIM ARRIVE ! Survivez {durStr} ({tag}) !",
                    $"VAREHIM IS COMING! Survive {durStr} ({tag})!",
                    $"VAREHIM VIENE! Sobrevive {durStr} ({tag})!"));
            }
            else
            {
                ShowToast(CrimsonLoc.Pick(
                    $"VAREHIM ARRIVE ! Survivez {durStr} !",
                    $"VAREHIM IS COMING! Survive {durStr}!",
                    $"VAREHIM VIENE! Sobrevive {durStr}!"));
            }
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
            string lbl = CrimsonLoc.Pick(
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
