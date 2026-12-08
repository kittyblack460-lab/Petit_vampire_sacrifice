using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // SUPER POUVOIR 3 : GEL GLACIAL (GIVRE GOTHIQUE)
        // =====================================================================
        private float _freezeTimeLeft;
        private float _freezeSnowAccum;
        private Vector2 _freezeWaveOrigin;
        private float _freezeWaveElapsed;
        private int _freezeCrackStage;
        private bool _freezeWindPlayed;
        private float _freezeCrackPulseTimer;

        private bool _bossFreezeWaveHit;
        private float _bossFreezeAnimElapsed;
        private float _bossFreezeCrackJoltTimer;
        private float _bossFreezeCrackJoltDir = 1f;

        private const float FreezeCrackJoltDuration = 0.09f;
        private const float FreezeEruptDuration = 0.14f;
        private const float BossIceBlockBaseScale = 1.65f;

        private static Sprite _icePrisonSprite;
        private static Sprite _icePrisonCrackedSprite;
        private static Sprite _projectileFrostHaloSprite;

        private bool IsFreezeSuperActive()
        {
            return _freezeTimeLeft > 0f && !_isDead;
        }

        private bool IsFreezeCrackingPhase()
        {
            return IsFreezeSuperActive() && _freezeTimeLeft <= 1.0f;
        }

        private float GetFreezeCrackProgress01()
        {
            return IsFreezeCrackingPhase() ? Mathf.Clamp01(1f - _freezeTimeLeft) : 0f;
        }

        private float GetFreezeCrackPulse01()
        {
            return _freezeCrackPulseTimer > 0f ? Mathf.Clamp01(_freezeCrackPulseTimer / FreezeCrackJoltDuration) : 0f;
        }

        private static float GetEnemyIceBlockBaseScale(EnemyKind kind)
        {
            switch (kind)
            {
                case EnemyKind.WerewolfBoss: return 1.45f;
                case EnemyKind.WerewolfAlpha: return 1.25f;
                case EnemyKind.HunterElite: return 1.12f;
                case EnemyKind.PackHound: return 0.94f;
                default: return 1.05f;
            }
        }

        private static Vector3 EvaluateIceEruptionScale(float elapsed, float baseScale)
        {
            if (elapsed >= FreezeEruptDuration)
                return new Vector3(baseScale, baseScale, 1f);

            float sx;
            float sy;
            if (elapsed <= 0.085f)
            {
                float u = Mathf.Clamp01(elapsed / 0.085f);
                float easeOut = 1f - (1f - u) * (1f - u);
                sy = Mathf.Lerp(0.22f, 1.08f, easeOut);
                sx = Mathf.Lerp(1.16f, 0.96f, easeOut);
            }
            else
            {
                float u = Mathf.Clamp01((elapsed - 0.085f) / (FreezeEruptDuration - 0.085f));
                float smooth = u * u * (3f - 2f * u);
                sy = Mathf.Lerp(1.08f, 1.0f, smooth);
                sx = Mathf.Lerp(0.96f, 1.0f, smooth);
            }
            return new Vector3(sx * baseScale, sy * baseScale, 1f);
        }

        private bool IsPositionReachedByFreezeWave(Vector2 worldPos)
        {
            if (!IsFreezeSuperActive() || _freezeWaveElapsed >= 0.45f) return true;
            return Vector2.Distance(_freezeWaveOrigin, worldPos) <= _freezeWaveElapsed * 48f + 1.5f;
        }

        private void TriggerFreezeCrackJolt(int stage)
        {
            _freezeCrackPulseTimer = FreezeCrackJoltDuration;
            float stageSign = (stage % 2 == 1) ? 1f : -1f;
            int chipCount = stage >= 3 ? 3 : 2;
            int chipsSpawned = 0;

            for (int i = 0; i < _enemies.Count; i++)
            {
                EnemyEntity e = _enemies[i];
                if (e == null || e.Kind == EnemyKind.Varehim || !e.FreezeWaveHit) continue;
                e.FreezeCrackJoltTimer = FreezeCrackJoltDuration;
                e.FreezeCrackJoltDir = ((i & 1) == 0 ? 1f : -1f) * stageSign;

                if (chipsSpawned < 6 && (e.Pos - _playerPos).sqrMagnitude <= 18f * 18f)
                {
                    _fx?.SpawnFrostCrackChip(e.Pos + Vector2.up * 0.55f, chipCount);
                    chipsSpawned++;
                }
            }

            if (_bossActive && _bossGo != null && _bossFreezeWaveHit)
            {
                _bossFreezeCrackJoltTimer = FreezeCrackJoltDuration;
                _bossFreezeCrackJoltDir = stageSign;
                _fx?.SpawnFrostCrackChip(_bossWorldPos + Vector2.up * 0.70f, stage >= 3 ? 4 : 3);
            }
        }

        private void TriggerSuperFreeze()
        {
            if (_state == null || _isDead || IsPlayerClimbingOrDropping()) return;
            if (!IsSuperPowerOwned("super_freeze")) return;
            if (IsAnySuperPowerActive()) return;
            if (_superPowerCooldownLeft > 0f)
            {
                ShowSuperCooldownToast("Gel Glacial", "Glacial Freeze", "Hielo Glacial", _superPowerCooldownLeft);
                return;
            }

            _freezeTimeLeft = GetSuperPowerMaxDuration("super_freeze");
            _superPowerCooldownLeft = GetSuperPowerMaxCooldown("super_freeze");
            NotifyContextTipSuperPowerUsed();
            _freezeSnowAccum = 0f;
            _freezeWaveOrigin = _playerPos;
            _freezeWaveElapsed = 0f;
            _freezeCrackStage = 0;
            _freezeWindPlayed = false;
            _freezeCrackPulseTimer = 0f;
            _bossFreezeWaveHit = false;
            _bossFreezeAnimElapsed = 0f;
            _bossFreezeCrackJoltTimer = 0f;
            _bossFreezeCrackJoltDir = 1f;
            _freezeZoomPunch = 1f;

            _audio?.Play("ice_freeze");
            _audio?.SetSuperPowerAudioState(false, false, true);
            _fx?.SpawnFrostWave(_playerPos + Vector2.up * 0.4f);
            TriggerShake(0.20f, 0.22f);

            Color iceBlue = GameCatalog.Hex("#38bdf8");

            for (int i = 0; i < _enemies.Count; i++)
            {
                EnemyEntity e = _enemies[i];
                if (e == null || e.Kind == EnemyKind.Varehim) continue;
                e.TelegraphTimer = 0f;
                e.LungeActive = 0f;
                e.FreezeWaveHit = false;
                e.FreezeAnimElapsed = 0f;
                e.FreezeCrackJoltTimer = 0f;
                e.FreezeCrackJoltDir = 1f;
                if (e.TelegraphSr != null) e.TelegraphSr.enabled = false;
                if (e.IceBlockSr != null)
                {
                    e.IceBlockSr.enabled = false;
                    e.IceBlockSr.flipX = false;
                    e.IceBlockSr.transform.localScale = Vector3.one * GetEnemyIceBlockBaseScale(e.Kind);
                }
            }
            NotifyVarehimImmuneToSuperPower();

            if (_bossActive && _bossGo != null)
            {
                _bossTelegraphTimer = 0f;
                _bossLungeTimer = 0f;
                _bossLungeChainLeft = 0;
                _bossSpiralShotsLeft = 0;
                _bossPendingAction = BossPendingAction.None;
                if (_bossTelegraphSr != null) _bossTelegraphSr.enabled = false;
                if (_bossIceSr != null)
                {
                    _bossIceSr.enabled = false;
                    _bossIceSr.flipX = false;
                    _bossIceSr.transform.localScale = Vector3.one * BossIceBlockBaseScale;
                }
            }

            SpawnFloatLabel(
                _playerPos + Vector2.up * 2.0f,
                CrimsonLoc.Pick("GEL GLACIAL ! (5s)", "GLACIAL FREEZE! (5s)", "HIELO GLACIAL! (5s)"),
                iceBlue);
            ShowToast(CrimsonLoc.Pick(
                "Gel Glacial : tous les ennemis et projectiles sont figes dans la glace (5s) !",
                "Glacial Freeze: all enemies and projectiles are frozen solid (5s)!",
                "Hielo Glacial: todos los enemigos y proyectiles quedan congelados (5s)!"));
        }

        private void ShatterAllFrozenIceFx()
        {
            _audio?.Play("ice_shatter");
            _freezeCrackPulseTimer = 0f;

            for (int i = 0; i < _enemies.Count; i++)
            {
                EnemyEntity e = _enemies[i];
                if (e == null || e.Kind == EnemyKind.Varehim) continue;
                e.FreezeWaveHit = false;
                e.FreezeAnimElapsed = 0f;
                e.FreezeCrackJoltTimer = 0f;
                if (e.IceBlockSr != null)
                {
                    e.IceBlockSr.enabled = false;
                    e.IceBlockSr.flipX = false;
                    e.IceBlockSr.transform.localScale = Vector3.one * GetEnemyIceBlockBaseScale(e.Kind);
                }
                if (e.Sr != null) e.Sr.color = Color.white;
                if (e.Go != null) e.Go.transform.position = new Vector3(e.Pos.x, e.Pos.y, 0f);
                int shardCount = (e.Kind == EnemyKind.WerewolfBoss || e.Kind == EnemyKind.WerewolfAlpha) ? 6 : 5;
                _fx?.SpawnIceShardsBurst(e.Pos + Vector2.up * 0.5f, shardCount, true);
            }

            _bossFreezeWaveHit = false;
            _bossFreezeAnimElapsed = 0f;
            _bossFreezeCrackJoltTimer = 0f;
            if (_bossActive && _bossGo != null)
            {
                if (_bossIceSr != null)
                {
                    _bossIceSr.enabled = false;
                    _bossIceSr.flipX = false;
                    _bossIceSr.transform.localScale = Vector3.one * BossIceBlockBaseScale;
                }
                if (_bossSr != null) _bossSr.color = Color.white;
                _bossGo.transform.position = new Vector3(_bossWorldPos.x, _bossWorldPos.y, 0f);
                _fx?.SpawnIceShardsBurst(_bossWorldPos + Vector2.up * 0.7f, 10, true);
            }

            int projShards = 0;
            for (int i = 0; i < _projectiles.Count; i++)
            {
                ProjectileEntity p = _projectiles[i];
                if (p == null) continue;
                if (p.Sr != null) p.Sr.color = Color.white;
                if (p.Go != null) p.Go.transform.position = new Vector3(p.Pos.x, p.Pos.y, 0f);
                if (projShards < 6)
                {
                    _fx?.SpawnIceShardsBurst(p.Pos, 3, false);
                    projShards++;
                }
            }
        }

        private void ResetSuperFreezeState()
        {
            _freezeTimeLeft = 0f;
            _freezeSnowAccum = 0f;
            _freezeWaveOrigin = Vector2.zero;
            _freezeWaveElapsed = 0f;
            _freezeCrackStage = 0;
            _freezeWindPlayed = false;
            _freezeCrackPulseTimer = 0f;
            _bossFreezeWaveHit = false;
            _bossFreezeAnimElapsed = 0f;
            _bossFreezeCrackJoltTimer = 0f;
            _bossFreezeCrackJoltDir = 1f;

            for (int i = 0; i < _enemies.Count; i++)
            {
                EnemyEntity e = _enemies[i];
                if (e == null) continue;
                e.FreezeWaveHit = false;
                e.FreezeAnimElapsed = 0f;
                e.FreezeCrackJoltTimer = 0f;
                if (e.IceBlockSr != null)
                {
                    e.IceBlockSr.enabled = false;
                    e.IceBlockSr.flipX = false;
                    e.IceBlockSr.transform.localScale = Vector3.one * GetEnemyIceBlockBaseScale(e.Kind);
                }
            }
            if (_bossIceSr != null)
            {
                _bossIceSr.enabled = false;
                _bossIceSr.flipX = false;
                _bossIceSr.transform.localScale = Vector3.one * BossIceBlockBaseScale;
            }
        }

        private void UpdateSuperFreeze(float dt)
        {
            if (_freezeTimeLeft <= 0f) return;
            _freezeTimeLeft = Mathf.Max(0f, _freezeTimeLeft - dt);
            _freezeWaveElapsed += dt;
            if (_freezeCrackPulseTimer > 0f)
                _freezeCrackPulseTimer = Mathf.Max(0f, _freezeCrackPulseTimer - Time.unscaledDeltaTime);

            if (!_freezeWindPlayed && _freezeTimeLeft > 0f && _freezeTimeLeft <= 3.6f)
            {
                _freezeWindPlayed = true;
                _audio?.Play("ice_wind_gust");
            }

            if (_freezeTimeLeft > 0f && IsFreezeCrackingPhase())
            {
                if (_freezeCrackStage < 1 && _freezeTimeLeft <= 0.95f)
                {
                    _freezeCrackStage = 1;
                    _audio?.Play("ice_crack");
                    TriggerFreezeCrackJolt(1);
                }
                else if (_freezeCrackStage < 2 && _freezeTimeLeft <= 0.55f)
                {
                    _freezeCrackStage = 2;
                    _audio?.Play("ice_crack");
                    TriggerFreezeCrackJolt(2);
                }
                else if (_freezeCrackStage < 3 && _freezeTimeLeft <= 0.22f)
                {
                    _freezeCrackStage = 3;
                    _audio?.Play("ice_crack");
                    TriggerFreezeCrackJolt(3);
                }
            }

            _freezeSnowAccum += dt;
            if (_freezeSnowAccum >= 0.22f)
            {
                _freezeSnowAccum = 0f;
                Vector2 camCenter = _cam != null
                    ? new Vector2(_cam.transform.position.x, _cam.transform.position.y)
                    : _playerPos;
                Vector2 snowOff = new Vector2(UnityEngine.Random.Range(-7.5f, 7.5f), UnityEngine.Random.Range(-3.2f, 4.8f));
                _fx?.SpawnFrostCrystalFlake(camCenter + snowOff, false);
            }

            if (_freezeTimeLeft <= 0f)
                ShatterAllFrozenIceFx();
        }

        private void EnsureFreezeWorldVeils() { }
        private void HideFreezeWorldVeils() { }
        private void UpdateFreezeWorldVeils(bool freezeOn, Vector3 camPos, float camW, float camH, float t) { }

        private static Sprite GetIcePrisonSprite()
        {
            if (_icePrisonSprite != null) return _icePrisonSprite;
            _icePrisonSprite = BuildIcePrisonSprite(false);
            return _icePrisonSprite;
        }

        private static Sprite GetIcePrisonCrackedSprite()
        {
            if (_icePrisonCrackedSprite != null) return _icePrisonCrackedSprite;
            _icePrisonCrackedSprite = BuildIcePrisonSprite(true);
            return _icePrisonCrackedSprite;
        }

        private static Sprite BuildIcePrisonSprite(bool cracked)
        {
            const int w = 40;
            const int h = 48;
            Texture2D tex = PixelDraw.CreateBlank(w, h, FilterMode.Point);

            Color borderAbyss = PixelDraw.Hex("#082f49");
            Color borderDeep = PixelDraw.Hex("#0284c7");
            Color borderMid = PixelDraw.Hex("#38bdf8");
            Color borderHi = PixelDraw.Hex("#cffafe");
            Color facetLight = PixelDraw.Hex("#cffafe");
            Color facetMid = PixelDraw.Hex("#7dd3fc");
            Color facetShade = PixelDraw.Hex("#0ea5e9");
            Color diamondWhite = Color.white;

            PixelDraw.FillEllipse(tex, 20f, 6.5f, 16.5f, 4.2f, PixelDraw.Alpha(borderMid, 0.34f), true);
            PixelDraw.FillEllipse(tex, 20f, 7.2f, 13.8f, 3.0f, PixelDraw.Alpha(facetLight, 0.48f), true);

            bool[,] mask = new bool[w, h];
            for (int y = 6; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    bool inside = false;
                    if (y >= 7 && y <= 38)
                    {
                        int left = y < 11 ? 6 + (11 - y) : (y > 30 ? 6 + (y - 30) / 2 : 6);
                        int right = y < 11 ? 33 - (11 - y) : (y > 30 ? 33 - (y - 30) / 2 : 33);
                        if (x >= left && x <= right) inside = true;
                    }
                    if (y >= 37 && y <= 43 && Mathf.Abs(x - 12f) <= Mathf.Max(0f, (43.5f - y) * 0.55f)) inside = true;
                    if (y >= 37 && y <= 46 && Mathf.Abs(x - 20f) <= Mathf.Max(0f, (46.5f - y) * 0.60f)) inside = true;
                    if (y >= 37 && y <= 44 && Mathf.Abs(x - 28f) <= Mathf.Max(0f, (44.5f - y) * 0.55f)) inside = true;
                    if (y >= 6 && y <= 14)
                    {
                        if (Mathf.Abs(x - 4.5f) <= Mathf.Max(0f, (14.5f - y) * 0.34f)) inside = true;
                        if (Mathf.Abs(x - 34.5f) <= Mathf.Max(0f, (13.8f - y) * 0.34f)) inside = true;
                    }
                    mask[x, y] = inside;
                }
            }

            float glintBoost = cracked ? 0.14f : 0f;
            for (int y = 6; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    if (!mask[x, y]) continue;

                    Color fill;
                    if (y >= 38)
                        fill = x <= 19 ? PixelDraw.Alpha(facetLight, 0.56f) : PixelDraw.Alpha(facetMid, 0.50f);
                    else if (y <= 11)
                        fill = PixelDraw.Alpha(facetLight, 0.56f);
                    else if (x <= 10)
                        fill = PixelDraw.Alpha(facetLight, 0.48f);
                    else if (x >= 29)
                        fill = PixelDraw.Alpha(facetShade, 0.48f);
                    else
                        fill = (x - y) < -6 ? PixelDraw.Alpha(facetLight, 0.42f) : PixelDraw.Alpha(facetMid, 0.36f);

                    if (x == 11 && y >= 10 && y <= 37)
                        fill = PixelDraw.Alpha(borderHi, 0.68f + glintBoost);
                    else if (x == 28 && y >= 10 && y <= 37)
                        fill = PixelDraw.Alpha(borderMid, 0.62f + glintBoost);
                    else if (y == 37 && x >= 10 && x <= 29)
                        fill = PixelDraw.Alpha(borderHi, 0.64f + glintBoost);

                    int diag = x + y;
                    if (y >= 18 && y <= 36 && diag >= 42 && diag <= 44)
                        fill = PixelDraw.Alpha(diamondWhite, Mathf.Clamp01((diag == 43 ? 0.88f : 0.68f) + glintBoost));
                    else if (y >= 22 && y <= 36 && diag == 47)
                        fill = PixelDraw.Alpha(borderHi, Mathf.Clamp01(0.76f + glintBoost));
                    else if (y >= 11 && y <= 19 && diag == 29)
                        fill = PixelDraw.Alpha(borderHi, Mathf.Clamp01(0.68f + glintBoost));
                    else if (y >= 13 && y <= 24 && diag == 36)
                        fill = PixelDraw.Alpha(diamondWhite, Mathf.Clamp01(0.52f + glintBoost));

                    PixelDraw.BlendPx(tex, x, y, fill);
                }
            }

            if (cracked)
            {
                Color crackGlow = PixelDraw.Alpha(borderMid, 0.80f);
                Color crackCore = PixelDraw.Alpha(diamondWhite, 0.98f);
                Color crackMint = PixelDraw.Alpha(borderHi, 0.94f);

                DrawIceCrackSeg(tex, mask, 8, 34, 14, 28, crackGlow, crackCore);
                DrawIceCrackSeg(tex, mask, 14, 28, 21, 24, crackGlow, crackCore);
                DrawIceCrackSeg(tex, mask, 14, 28, 12, 21, crackGlow, crackMint);
                DrawIceCrackSeg(tex, mask, 20, 41, 19, 34, crackGlow, crackCore);
                DrawIceCrackSeg(tex, mask, 19, 34, 22, 27, crackGlow, crackCore);
                DrawIceCrackSeg(tex, mask, 22, 27, 18, 19, crackGlow, crackMint);
                DrawIceCrackSeg(tex, mask, 31, 31, 26, 25, crackGlow, crackCore);
                DrawIceCrackSeg(tex, mask, 26, 25, 21, 22, crackGlow, crackCore);
                DrawIceCrackSeg(tex, mask, 26, 25, 29, 17, crackGlow, crackMint);
                DrawIceCrackSeg(tex, mask, 10, 16, 17, 14, crackGlow, crackCore);
                DrawIceCrackSeg(tex, mask, 17, 14, 24, 10, crackGlow, crackMint);
                PixelDraw.SetPx(tex, 14, 28, diamondWhite);
                PixelDraw.SetPx(tex, 21, 24, diamondWhite);
                PixelDraw.SetPx(tex, 26, 25, diamondWhite);
                PixelDraw.SetPx(tex, 19, 34, diamondWhite);
            }

            for (int y = 6; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    if (!mask[x, y]) continue;
                    bool edgeLeft = x == 0 || !mask[x - 1, y];
                    bool edgeRight = x == w - 1 || !mask[x + 1, y];
                    bool edgeTop = y == h - 1 || !mask[x, y + 1];
                    bool edgeBot = y == 0 || !mask[x, y - 1];
                    if (!edgeLeft && !edgeRight && !edgeTop && !edgeBot) continue;

                    Color rim = (edgeTop || edgeLeft)
                        ? PixelDraw.Alpha(borderHi, 0.96f)
                        : (edgeBot ? PixelDraw.Alpha(borderDeep, 0.92f) : PixelDraw.Alpha(borderMid, 0.94f));
                    tex.SetPixel(x, y, rim);

                    if (edgeRight && x + 1 < w && !mask[x + 1, y])
                        PixelDraw.BlendPx(tex, x + 1, y, PixelDraw.Alpha(borderAbyss, 0.80f));
                    if (edgeBot && y - 1 >= 0 && !mask[x, y - 1])
                        PixelDraw.BlendPx(tex, x, y - 1, PixelDraw.Alpha(borderAbyss, 0.80f));
                }
            }

            int[] tipX = { 12, 20, 28, 4, 35, 11, 8 };
            int[] tipY = { 43, 46, 44, 14, 13, 37, 28 };
            for (int i = 0; i < tipX.Length; i++) PixelDraw.SetPx(tex, tipX[i], tipY[i], diamondWhite);
            PixelDraw.SetPx(tex, 20, 45, borderHi);
            PixelDraw.SetPx(tex, 28, 37, borderHi);
            PixelDraw.SetPx(tex, 31, 18, borderHi);

            tex.Apply(false, false);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.28f), 26f, 0, SpriteMeshType.FullRect);
        }

        private static void DrawIceCrackSeg(Texture2D tex, bool[,] mask, int x0, int y0, int x1, int y1, Color glowCol, Color coreCol)
        {
            int w = tex.width;
            int h = tex.height;
            int steps = Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0));
            if (steps <= 0) return;

            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                int px = Mathf.RoundToInt(Mathf.Lerp(x0, x1, t));
                int py = Mathf.RoundToInt(Mathf.Lerp(y0, y1, t));
                if (px < 1 || px >= w - 1 || py < 7 || py >= h - 1 || !mask[px, py]) continue;

                if (mask[px - 1, py]) PixelDraw.BlendPx(tex, px - 1, py, glowCol);
                if (mask[px + 1, py]) PixelDraw.BlendPx(tex, px + 1, py, glowCol);
                if (mask[px, py - 1]) PixelDraw.BlendPx(tex, px, py - 1, glowCol);
                if (mask[px, py + 1]) PixelDraw.BlendPx(tex, px, py + 1, glowCol);
                PixelDraw.BlendPx(tex, px, py, coreCol);
            }
        }

        private static Sprite GetProjectileFrostHaloSprite()
        {
            if (_projectileFrostHaloSprite != null) return _projectileFrostHaloSprite;
            const int s = 24;
            Texture2D tex = PixelDraw.CreateBlank(s, s, FilterMode.Point);
            Color abyssBlue = PixelDraw.Hex("#082f49");
            Color borealIce = PixelDraw.Hex("#38bdf8");
            Color mintWhite = PixelDraw.Hex("#cffafe");
            Color diamondWhite = Color.white;
            float cx = (s - 1) * 0.5f;
            float cy = (s - 1) * 0.5f;

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dx = x - cx;
                    float dy = y - cy;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r < 3.4f || r > 11.4f) continue;

                    float adx = Mathf.Abs(dx);
                    float ady = Mathf.Abs(dy);
                    float ringDist = Mathf.Abs(r - 6.8f);
                    bool inRing = ringDist <= 1.25f;
                    bool cardinalSpike = (adx <= 1.15f && ady >= 5.2f && ady <= 11.0f)
                        || (ady <= 1.15f && adx >= 5.2f && adx <= 11.0f);
                    float diagDiff = Mathf.Abs(adx - ady);
                    bool diagSpike = diagDiff <= 1.05f && r >= 5.5f && r <= 9.6f;
                    if (!inRing && !cardinalSpike && !diagSpike) continue;

                    Color c;
                    if (cardinalSpike && (adx <= 0.6f || ady <= 0.6f))
                    {
                        float tipT = Mathf.Clamp01((r - 6.0f) / 4.8f);
                        c = PixelDraw.Alpha(Color.Lerp(mintWhite, diamondWhite, tipT), Mathf.Lerp(0.82f, 0.98f, tipT));
                    }
                    else if (diagSpike && diagDiff <= 0.55f)
                    {
                        float tipT = Mathf.Clamp01((r - 5.5f) / 4.0f);
                        c = PixelDraw.Alpha(Color.Lerp(borealIce, mintWhite, tipT), Mathf.Lerp(0.66f, 0.90f, tipT));
                    }
                    else if (inRing)
                    {
                        float rim = 1f - ringDist / 1.25f;
                        c = PixelDraw.Alpha(Color.Lerp(abyssBlue, borealIce, 0.55f + 0.45f * rim), 0.28f + 0.36f * rim);
                    }
                    else
                    {
                        c = PixelDraw.Alpha(borealIce, 0.54f);
                    }
                    PixelDraw.BlendPx(tex, x, y, c);
                }
            }

            for (int k = 11; k <= 12; k++)
            {
                PixelDraw.SetPx(tex, k, 0, diamondWhite);
                PixelDraw.SetPx(tex, k, 23, diamondWhite);
                PixelDraw.SetPx(tex, 0, k, diamondWhite);
                PixelDraw.SetPx(tex, 23, k, diamondWhite);
            }

            tex.Apply(false, false);
            _projectileFrostHaloSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 26f, 0, SpriteMeshType.FullRect);
            return _projectileFrostHaloSprite;
        }
    }
}
