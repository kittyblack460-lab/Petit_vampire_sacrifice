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
                    SpawnCrackChips(e.Pos, GetIcePrisonSize(e.Kind), chipCount + 1);
                    chipsSpawned++;
                }
            }

            if (_bossActive && _bossGo != null && _bossFreezeWaveHit)
            {
                _bossFreezeCrackJoltTimer = FreezeCrackJoltDuration;
                _bossFreezeCrackJoltDir = stageSign;
                SpawnCrackChips(_bossWorldPos, FreezeArt.Giant, stage + 3);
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
            _fx?.SpawnFrostWave(_playerPos);
            StartFrostWorld(_playerPos);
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
                if (e.IceBlockSr != null) e.IceBlockSr.enabled = false;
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
                if (_bossIceSr != null) _bossIceSr.enabled = false;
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
            SyncIcePrisonBacks(true);
            RestoreFrozenRings();
            MeltFrostWorld();

            for (int i = 0; i < _enemies.Count; i++)
            {
                EnemyEntity e = _enemies[i];
                if (e == null || e.Kind == EnemyKind.Varehim) continue;
                e.FreezeWaveHit = false;
                e.FreezeAnimElapsed = 0f;
                e.FreezeCrackJoltTimer = 0f;
                if (e.IceBlockSr != null) e.IceBlockSr.enabled = false;
                if (e.Sr != null) e.Sr.color = Color.white;
                if (e.Go != null) e.Go.transform.position = new Vector3(e.Pos.x, e.Pos.y, 0f);
                if ((e.Pos - _playerPos).sqrMagnitude <= 18f * 18f)
                {
                    int size = GetIcePrisonSize(e.Kind);
                    SpawnPrisonBurst(e.Pos, size, e.IceBlockSr != null && e.IceBlockSr.flipX);
                    SpawnPrisonDebris(e.Pos, size, size == FreezeArt.Giant ? 16 : (size == FreezeArt.Wide ? 13 : 10));
                }
            }

            _bossFreezeWaveHit = false;
            _bossFreezeAnimElapsed = 0f;
            _bossFreezeCrackJoltTimer = 0f;
            if (_bossActive && _bossGo != null)
            {
                if (_bossIceSr != null) _bossIceSr.enabled = false;
                if (_bossSr != null) _bossSr.color = Color.white;
                _bossGo.transform.position = new Vector3(_bossWorldPos.x, _bossWorldPos.y, 0f);
                SpawnPrisonBurst(_bossWorldPos, FreezeArt.Giant, _bossIceSr != null && _bossIceSr.flipX);
                SpawnPrisonDebris(_bossWorldPos, FreezeArt.Giant, 18);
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
                    SpawnBoltDebris(p.Pos);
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
            if (_bossFreezeWaveHit && _bossSr != null) _bossSr.color = Color.white;
            _bossFreezeWaveHit = false;
            _bossFreezeAnimElapsed = 0f;
            _bossFreezeCrackJoltTimer = 0f;
            _bossFreezeCrackJoltDir = 1f;
            _freezeAuraBlend = 0f;
            SyncIcePrisonBacks(true);
            RestoreFrozenRings();
            HideFrostWorld();
            ClearFrozenProjectileHalos();
            for (int i = 0; i < _projectiles.Count; i++)
                if (_projectiles[i] != null && _projectiles[i].Sr != null) _projectiles[i].Sr.color = Color.white;

            for (int i = 0; i < _enemies.Count; i++)
            {
                EnemyEntity e = _enemies[i];
                if (e == null) continue;
                if (e.FreezeWaveHit && e.Sr != null) e.Sr.color = Color.white;
                e.FreezeWaveHit = false;
                e.FreezeAnimElapsed = 0f;
                e.FreezeCrackJoltTimer = 0f;
                if (e.IceBlockSr != null) e.IceBlockSr.enabled = false;
            }
            if (_bossIceSr != null) _bossIceSr.enabled = false;
        }

        private void UpdateSuperFreeze(float dt)
        {
            UpdateFrostWorld(dt);
            SyncIcePrisonBacks(false);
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
                // Jamais devant le visage du vampire
                if ((camCenter + snowOff - _playerPos - Vector2.up * 0.8f).sqrMagnitude > 2.2f * 2.2f)
                    _fx?.SpawnFrostCrystalFlake(camCenter + snowOff, false);
            }

            if (_freezeTimeLeft <= 0f)
                ShatterAllFrozenIceFx();
        }

        private void EnsureFreezeWorldVeils() { }
        private void HideFreezeWorldVeils() { }
        private void UpdateFreezeWorldVeils(bool freezeOn, Vector3 camPos, float camW, float camH, float t) { }

        private static Sprite GetProjectileFrostHaloSprite() => FreezeArt.Casing(0f, false, 0f);

        private Sprite GetFrozenBoltSprite(Vector2 pos)
        {
            return FreezeArt.Casing(_freezeWaveElapsed - FrostCrestArrival(pos), _freezeCrackStage > 0, pos.x * 0.7f);
        }
    }
}
