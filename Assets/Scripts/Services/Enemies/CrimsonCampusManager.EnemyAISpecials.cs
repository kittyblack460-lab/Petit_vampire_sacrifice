using System;
using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        private const float AltarEnemyBarrierRadius = WorldConfig.AltarSanctuaryRadius + 0.55f;

        private void TriggerAltarSanctuaryRepelFx(Vector2 impactPos, bool strong)
        {
            _altarSanctuaryPulse = Mathf.Max(_altarSanctuaryPulse, strong ? 1.0f : 0.45f);
            if (!strong && _altarRepelFxCooldown > 0f) return;

            _altarRepelFxCooldown = strong ? 0.22f : 0.48f;
            SpawnBurst(impactPos, strong ? 6 : 3, GameCatalog.Hex("#f2cc72"));
            if (strong)
            {
                SpawnParticle(impactPos, Vector2.zero, 0.36f, GameCatalog.Hex("#f2cc72"), ParticleKind.PerfectDodgeRing, 0.65f);
                _audio?.PlayAt("pulse", impactPos);
            }
        }

        private void EnforceAltarSanctuaryBarrier(EnemyEntity e, Vector2 moveDir, float moveSpeed, float dt, ref bool wolfLunging)
        {
            if (!IsAltarSanctuaryActive()) return;

            Vector2 fromAltar = e.Pos - WorldConfig.AltarPos;
            float dist = fromAltar.magnitude;
            if (dist >= AltarEnemyBarrierRadius) return;

            Vector2 outDir = dist > 0.001f ? fromAltar / dist : Vector2.up;
            Vector2 rimPos = WorldConfig.AltarPos + outDir * WorldConfig.AltarSanctuaryRadius;

            if (wolfLunging || e.LungeActive > 0f)
            {
                wolfLunging = false;
                e.LungeActive = 0f;
                e.TelegraphTimer = 0f;
                ResetEnemyPatternState(e);
                e.StunTimer = Mathf.Max(e.StunTimer, 0.55f);

                Vector2 bouncePos = WorldConfig.AltarPos + outDir * (AltarEnemyBarrierRadius + 0.45f);
                e.Pos = !IsPointBlocked(bouncePos.x, bouncePos.y, 0.5f)
                    ? bouncePos
                    : WorldConfig.AltarPos + outDir * AltarEnemyBarrierRadius;

                TriggerAltarSanctuaryRepelFx(rimPos, true);
                return;
            }

            Vector2 perimeterPos = WorldConfig.AltarPos + outDir * AltarEnemyBarrierRadius;
            Vector2 tangent = new Vector2(-outDir.y, outDir.x);
            float tangSign = Vector2.Dot(moveDir, tangent);
            if (Mathf.Abs(tangSign) < 0.08f) tangSign = 1f;
            Vector2 slidePos = perimeterPos + tangent * (Mathf.Sign(tangSign) * moveSpeed * 0.45f * dt);
            Vector2 slideFromAltar = slidePos - WorldConfig.AltarPos;
            if (slideFromAltar.sqrMagnitude > 0.001f)
                slidePos = WorldConfig.AltarPos + slideFromAltar.normalized * AltarEnemyBarrierRadius;

            e.Pos = !IsPointBlocked(slidePos.x, slidePos.y, 0.5f) ? slidePos : perimeterPos;
            TriggerAltarSanctuaryRepelFx(rimPos, false);
        }

        private void FireInquisitorVolley(Vector2 origin, Vector2 aimDir, int threatTier)
        {
            Vector2 baseDir = aimDir.sqrMagnitude > 0.001f ? aimDir.normalized : Vector2.right;
            if (threatTier >= 5)
            {
                // T5+ : Eventail de 5 carreaux (-30, -15, 0, +15, +30 deg) avec couloirs lisibles
                SpawnSilverBolt(origin, RotateVec2(baseDir, -30f), true);
                SpawnSilverBolt(origin, RotateVec2(baseDir, -15f), false);
                SpawnSilverBolt(origin, baseDir, false);
                SpawnSilverBolt(origin, RotateVec2(baseDir, 15f), false);
                SpawnSilverBolt(origin, RotateVec2(baseDir, 30f), false);
            }
            else if (threatTier >= 3)
            {
                // T3-4 : Eventail de 3 carreaux (-16, 0, +16 deg)
                SpawnSilverBolt(origin, RotateVec2(baseDir, -16f), true);
                SpawnSilverBolt(origin, baseDir, false);
                SpawnSilverBolt(origin, RotateVec2(baseDir, 16f), false);
            }
            else
            {
                // T1-2 : Eventail de 2 carreaux (-8, +8 deg)
                SpawnSilverBolt(origin, RotateVec2(baseDir, -8f), true);
                SpawnSilverBolt(origin, RotateVec2(baseDir, 8f), false);
            }
        }

        private static Vector2 RotateVec2(Vector2 v, float deg)
        {
            float rad = deg * Mathf.Deg2Rad;
            float c = Mathf.Cos(rad);
            float s = Mathf.Sin(rad);
            return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
        }

        private float GetBaseEnemySpeed(EnemyKind kind, float refPlayerSpd, int threatTier, int rank, bool bloodMoonFrenzy, float survivalTimeSec = 0f, bool isNgPlus = false)
        {
            switch (kind)
            {
                case EnemyKind.Varehim:
                    return CrimsonBalance.CalcVarehimSpeed(_state, refPlayerSpd, bloodMoonFrenzy);
                case EnemyKind.PackHound:
                    return CrimsonBalance.CalcAdaptiveHoundSpeed(refPlayerSpd, threatTier, rank, survivalTimeSec, 0f, isNgPlus);
                case EnemyKind.Exorcist:
                    return CrimsonBalance.CalcAdaptiveExorcistSpeed(refPlayerSpd, threatTier, rank, survivalTimeSec, 0f, isNgPlus);
                case EnemyKind.Hunter:
                    return CrimsonBalance.CalcAdaptiveHunterSpeed(refPlayerSpd, false, threatTier, rank, survivalTimeSec, 0f, isNgPlus);
                case EnemyKind.HunterElite:
                    return CrimsonBalance.CalcAdaptiveHunterSpeed(refPlayerSpd, true, threatTier, rank, survivalTimeSec, 0f, isNgPlus);
                case EnemyKind.WerewolfBoss:
                {
                    float bossSpd = CrimsonBalance.CalcAdaptiveWolfSpeed(refPlayerSpd, true, threatTier, rank, survivalTimeSec, 0f, isNgPlus) * 1.06f;
                    if (!isNgPlus)
                        bossSpd = CrimsonBalance.ApplyBaseModeWolfBossSpeedCap(bossSpd, refPlayerSpd);
                    return bossSpd * (bloodMoonFrenzy ? 1.08f : 1f);
                }
                case EnemyKind.WerewolfAlpha:
                    return CrimsonBalance.CalcAdaptiveWolfSpeed(refPlayerSpd, true, threatTier, rank, survivalTimeSec, 0f, isNgPlus) * (bloodMoonFrenzy ? 1.08f : 1f);
                default:
                    return CrimsonBalance.CalcAdaptiveWolfSpeed(refPlayerSpd, false, threatTier, rank, survivalTimeSec, 0f, isNgPlus) * (bloodMoonFrenzy ? 1.08f : 1f);
            }
        }

        private static float GetFlankSlotAngleDeg(int index, bool enragedPack)
        {
            int slot = Mathf.Abs(index) % 5;
            float deg;
            switch (slot)
            {
                case 0: deg = 0f; break;
                case 1: deg = 24f; break;
                case 2: deg = -24f; break;
                case 3: deg = 42f; break;
                default: deg = -42f; break;
            }
            return enragedPack ? deg * 0.75f : deg;
        }

        private Vector2 ComputeEnemySeparation(int selfIndex, Vector2 selfPos)
        {
            Vector2 sep = Vector2.zero;
            const float sepRadius = 2.4f;
            const float sepRadiusSq = sepRadius * sepRadius;
            for (int j = 0; j < _enemies.Count; j++)
            {
                if (j == selfIndex) continue;
                Vector2 diff = selfPos - _enemies[j].Pos;
                float sq = diff.sqrMagnitude;
                if (sq > 0.0001f && sq < sepRadiusSq)
                {
                    float d = Mathf.Sqrt(sq);
                    float weight = (sepRadius - d) / sepRadius;
                    sep += (diff / d) * weight;
                }
                else if (sq <= 0.0001f)
                {
                    float a = (selfIndex * 1.618f) * Mathf.PI * 2f;
                    sep += new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.5f;
                }
            }
            if (sep.sqrMagnitude > 1f) sep.Normalize();
            return sep;
        }

        private void UpdateEnemyInvisibleWander(EnemyEntity e, int idx, float baseSpd, float dt)
        {
            e.TelegraphTimer = 0f;
            e.LungeActive = 0f;
            ResetEnemyPatternState(e);

            float wanderAngle = idx * 2.39996f + Mathf.Sin(Time.time * 0.75f + idx * 1.7f) * 1.15f;
            Vector2 wanderDir = new Vector2(Mathf.Cos(wanderAngle), Mathf.Sin(wanderAngle));
            Vector2 away = e.Pos - _playerPos;
            if (away.sqrMagnitude > 0.01f && away.sqrMagnitude < 36f)
                wanderDir = (wanderDir * 0.55f + away.normalized * 0.45f).normalized;

            float wSpd = baseSpd * 0.48f;
            float nx = e.Pos.x + wanderDir.x * wSpd * dt;
            float ny = e.Pos.y + wanderDir.y * wSpd * dt;
            if (!IsPointBlocked(nx, e.Pos.y, 0.5f)) e.Pos.x = nx;
            if (!IsPointBlocked(e.Pos.x, ny, 0.5f)) e.Pos.y = ny;
            bool dummyLunge = false;
            EnforceAltarSanctuaryBarrier(e, wanderDir, wSpd, dt, ref dummyLunge);

            bool isVarehim = e.Kind == EnemyKind.Varehim;
            bool isHound = e.Kind == EnemyKind.PackHound;
            bool isExorcist = e.Kind == EnemyKind.Exorcist;
            bool isElite = e.Kind == EnemyKind.HunterElite;
            bool isHunter = e.Kind == EnemyKind.Hunter;
            bool isAlpha = e.Kind == EnemyKind.WerewolfAlpha;

            e.WalkTimer += dt * (isVarehim ? 14f : (isHound ? 9.5f : 6.8f));
            int frame = Mathf.FloorToInt(e.WalkTimer) % 4;
            e.Go.transform.position = new Vector3(e.Pos.x, e.Pos.y, 0f);
            e.Sr.sortingOrder = Mathf.RoundToInt(-e.Pos.y * 100f);
            e.Sr.color = Color.white;
            if (isVarehim) e.Sr.sprite = PixelSpriteFactory.GetVarehimSprite(frame);
            else if (isHound) e.Sr.sprite = PixelSpriteFactory.GetPackHoundSprite(frame, false);
            else if (isExorcist) e.Sr.sprite = PixelSpriteFactory.GetExorcistSprite(frame, false, e.VisualPowerTier);
            else if (isElite) e.Sr.sprite = PixelSpriteFactory.GetHunterEliteSprite(frame, false, e.VisualPowerTier);
            else if (isHunter) e.Sr.sprite = PixelSpriteFactory.GetHunterSprite(frame, false, e.VisualPowerTier);
            else if (e.Kind == EnemyKind.WerewolfBoss) e.Sr.sprite = BossMysterySpriteAtlas.GetBossSprite(1, frame, false);
            else if (isAlpha) e.Sr.sprite = PixelSpriteFactory.GetWerewolfAlphaSprite(frame, false, e.VisualPowerTier);
            else e.Sr.sprite = PixelSpriteFactory.GetWerewolfSprite(frame, false, e.VisualPowerTier);
            ApplyEnemyDesign(e, false, dt);
            e.Sr.flipX = EnemyFacesLeft(e, wanderDir.x < -0.1f);

            if (e.AuraSr != null)
            {
                e.AuraSr.transform.Rotate(0f, 0f, dt * 32f);
                e.AuraSr.sortingOrder = e.Sr.sortingOrder - 1;
            }
            if (e.AlertRingSr != null)
                e.AlertRingSr.transform.localScale = Vector3.one * 1.10f;
            UpdateEnemyRing(e, dt);
        }

        private Vector2 ChooseExorcistZoneTarget()
        {
            // Si le joueur porte une meute, coupe la ligne droite entre le joueur et l'Autel
            Vector2 toAltar = WorldConfig.AltarPos - _playerPos;
            float distAltar = toAltar.magnitude;
            if (GetTotalGirls() > 0 && distAltar > 4.5f && distAltar < 24f)
            {
                return _playerPos + toAltar.normalized * Mathf.Min(5.0f, distAltar * 0.45f);
            }
            // Sinon, anticipe legerement devant le deplacement du joueur
            Vector2 ahead = new Vector2(Mathf.Cos(_facingAngle), Mathf.Sin(_facingAngle));
            return _playerPos + ahead * 2.4f;
        }

        private bool IsEnemyOffScreen(Vector2 pos, float margin = 2.0f)
        {
            if (_cam == null)
                return Vector2.Distance(pos, _playerPos) > 22f;

            Vector3 cp = _cam.transform.position;
            float halfH = _cam.orthographicSize + margin;
            float halfW = _cam.orthographicSize * _cam.aspect + margin;
            return Mathf.Abs(pos.x - cp.x) > halfW || Mathf.Abs(pos.y - cp.y) > halfH;
        }

        private void StartEnemyRetreat(EnemyEntity e, bool showToast)
        {
            if (e == null || e.IsRetreating) return;

            e.IsRetreating = true;
            e.RetreatTimer = 0f;
            e.LifeLeft = 0.65f;
            e.TelegraphTimer = 0f;
            e.LungeActive = 0f;
            ResetEnemyPatternState(e);
            if (e.AlertRingSr != null) e.AlertRingSr.enabled = false;
            if (e.PowerCrestSr != null) e.PowerCrestSr.enabled = false;

            e.RetreatDir = ComputeWolfBorderFleeDir(e.Pos, _playerPos);
            if (showToast)
                ShowEnemyRetreatToast(e.Kind);
        }

        private bool UpdateEnemyRetreat(EnemyEntity e, float baseSpd, float dt)
        {
            if (e == null || e.Go == null || e.Sr == null) return true;

            e.RetreatTimer += dt;
            e.TelegraphTimer = 0f;
            e.LungeActive = 0f;
            HideEnemyAimLine(e);
            if (e.TelegraphSr != null) e.TelegraphSr.enabled = false;
            if (e.AlertRingSr != null) e.AlertRingSr.enabled = false;
            if (e.PowerCrestSr != null) e.PowerCrestSr.enabled = false;

            Vector2 moveDir = e.RetreatDir.sqrMagnitude > 0.001f
                ? e.RetreatDir.normalized
                : ComputeWolfBorderFleeDir(e.Pos, _playerPos);

            float spd = baseSpd * 1.32f;
            Vector2 steeredRetreat = AvoidImmediateObstacle(e.Pos, moveDir, 0.50f);
            MoveEnemyWithSmartSlide(ref e.Pos, steeredRetreat, spd, dt, 0.50f, true, out bool moved);
            if (!moved)
            {
                e.RetreatDir = RotateVec2(moveDir, 38f).normalized;
                moveDir = e.RetreatDir;
            }
            else
            {
                moveDir = steeredRetreat;
            }

            bool isVarehim = e.Kind == EnemyKind.Varehim;
            bool isHound = e.Kind == EnemyKind.PackHound;
            bool isExorcist = e.Kind == EnemyKind.Exorcist;
            bool isElite = e.Kind == EnemyKind.HunterElite;
            bool isHunter = e.Kind == EnemyKind.Hunter;
            bool isAlpha = e.Kind == EnemyKind.WerewolfAlpha;

            e.WalkTimer += dt * (isVarehim ? 18f : (isHound ? 15f : 12f));
            int frame = Mathf.FloorToInt(e.WalkTimer) % 4;
            e.Go.transform.position = new Vector3(e.Pos.x, e.Pos.y, 0f);
            e.Sr.sortingOrder = Mathf.RoundToInt(-e.Pos.y * 100f);
            if (isVarehim) e.Sr.sprite = PixelSpriteFactory.GetVarehimSprite(frame);
            else if (isHound) e.Sr.sprite = PixelSpriteFactory.GetPackHoundSprite(frame, false);
            else if (isExorcist) e.Sr.sprite = PixelSpriteFactory.GetExorcistSprite(frame, false, e.VisualPowerTier);
            else if (isElite) e.Sr.sprite = PixelSpriteFactory.GetHunterEliteSprite(frame, false, e.VisualPowerTier);
            else if (isHunter) e.Sr.sprite = PixelSpriteFactory.GetHunterSprite(frame, false, e.VisualPowerTier);
            else if (e.Kind == EnemyKind.WerewolfBoss) e.Sr.sprite = BossMysterySpriteAtlas.GetBossSprite(1, frame, false);
            else if (isAlpha) e.Sr.sprite = PixelSpriteFactory.GetWerewolfAlphaSprite(frame, false, e.VisualPowerTier);
            else e.Sr.sprite = PixelSpriteFactory.GetWerewolfSprite(frame, false, e.VisualPowerTier);
            ApplyEnemyDesign(e, false, dt);
            e.Sr.flipX = EnemyFacesLeft(e, moveDir.x < -0.1f);

            if (IsEnemyOffScreen(e.Pos, 2.0f))
                return true;

            bool nearBorder = e.Pos.x <= WorldConfig.BorderPad + 1.0f
                || e.Pos.x >= WorldConfig.WorldW - WorldConfig.BorderPad - 1.0f
                || e.Pos.y <= WorldConfig.BorderPad + 1.0f
                || e.Pos.y >= WorldConfig.WorldH - WorldConfig.BorderPad - 1.0f;

            float alpha = 1f;
            if (nearBorder)
            {
                // Reached campus border while still visible on camera: smoothly fade into the shadows
                e.LifeLeft = Mathf.Min(e.LifeLeft, 0.65f);
                e.LifeLeft -= dt;
                alpha = Mathf.Clamp01(e.LifeLeft / 0.65f);
                if (e.LifeLeft <= 0f)
                    return true;
            }
            else if (e.RetreatTimer >= 8.0f)
            {
                alpha = Mathf.Clamp01(1f - (e.RetreatTimer - 8.0f) / 0.8f);
                if (alpha <= 0.01f)
                    return true;
            }
            else
            {
                e.LifeLeft = 0.65f;
            }

            e.Sr.color = new Color(0.84f, 0.86f, 0.96f, alpha);
            if (e.AuraSr != null)
            {
                e.AuraSr.transform.Rotate(0f, 0f, dt * 36f);
                e.AuraSr.sortingOrder = e.Sr.sortingOrder - 1;
                Color ac = e.AuraSr.color;
                e.AuraSr.color = new Color(ac.r, ac.g, ac.b, alpha * 0.55f);
            }

            return false;
        }

        private void StartEnemyVictoryFlee(EnemyEntity e)
        {
            if (e == null || e.Go == null) return;

            e.IsVictoryFleeing = true;
            e.IsRetreating = true;
            e.RetreatTimer = 0f;
            e.LifeLeft = 0.70f;
            e.StunTimer = 0f;
            e.TelegraphTimer = 0f;
            e.LungeActive = 0f;
            e.VictoryPanicDustTimer = UnityEngine.Random.Range(0.02f, 0.12f);

            ResetEnemyPatternState(e);
            if (e.AlertRingSr != null) e.AlertRingSr.enabled = false;
            if (e.IceBlockSr != null) e.IceBlockSr.enabled = false;
            if (e.PowerCrestSr != null) e.PowerCrestSr.enabled = false;

            // Radial panic direction away from camera center / player straight toward nearest off-screen edge
            Vector2 refCenter = _cam != null
                ? Vector2.Lerp(_playerPos, new Vector2(_cam.transform.position.x, _cam.transform.position.y), 0.5f)
                : _playerPos;
            Vector2 away = e.Pos - refCenter;
            if (away.sqrMagnitude < 0.04f)
            {
                float randAng = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                away = new Vector2(Mathf.Cos(randAng), Mathf.Sin(randAng));
            }
            e.RetreatDir = away.normalized;

            SpawnFloatLabel(e.Pos + Vector2.up * 1.35f, "!", new Color(1.00f, 0.74f, 0.76f, 1f));
        }

        private bool UpdateEnemyVictoryFlee(EnemyEntity e, float baseSpd, float dt)
        {
            if (e == null || e.Go == null || e.Sr == null) return true;

            e.RetreatTimer += dt;
            e.TelegraphTimer = 0f;
            e.LungeActive = 0f;
            HideEnemyAimLine(e);
            if (e.TelegraphSr != null) e.TelegraphSr.enabled = false;
            if (e.AlertRingSr != null) e.AlertRingSr.enabled = false;
            if (e.IceBlockSr != null) e.IceBlockSr.enabled = false;
            if (e.PowerCrestSr != null) e.PowerCrestSr.enabled = false;

            Vector2 moveDir = e.RetreatDir.sqrMagnitude > 0.001f
                ? e.RetreatDir.normalized
                : ((e.Pos - _playerPos).sqrMagnitude > 0.001f ? (e.Pos - _playerPos).normalized : Vector2.right);

            float spd = Mathf.Max(9.5f, baseSpd * 2.05f);
            float nx = e.Pos.x + moveDir.x * spd * dt;
            float ny = e.Pos.y + moveDir.y * spd * dt;
            bool moved = false;
            if (!IsPointBlocked(nx, e.Pos.y, 0.4f)) { e.Pos.x = nx; moved = true; }
            if (!IsPointBlocked(e.Pos.x, ny, 0.4f)) { e.Pos.y = ny; moved = true; }
            if (!moved)
            {
                // Keep sprinting even if pressed near a building/border during panic
                e.Pos.x = Mathf.Clamp(nx, WorldConfig.BorderPad * 0.4f, WorldConfig.WorldW - WorldConfig.BorderPad * 0.4f);
                e.Pos.y = Mathf.Clamp(ny, WorldConfig.BorderPad * 0.4f, WorldConfig.WorldH - WorldConfig.BorderPad * 0.4f);
            }

            e.VictoryPanicDustTimer -= dt;
            if (e.VictoryPanicDustTimer <= 0f)
            {
                e.VictoryPanicDustTimer = 0.14f;
                _fx?.SpawnFootstepDust(e.Pos, new Color(0.95f, 0.62f, 0.66f, 0.72f));
            }

            bool isVarehim = e.Kind == EnemyKind.Varehim;
            bool isHound = e.Kind == EnemyKind.PackHound;
            bool isExorcist = e.Kind == EnemyKind.Exorcist;
            bool isElite = e.Kind == EnemyKind.HunterElite;
            bool isHunter = e.Kind == EnemyKind.Hunter;
            bool isAlpha = e.Kind == EnemyKind.WerewolfAlpha;

            e.WalkTimer += dt * (isHound ? 22f : 18f);
            int frame = Mathf.FloorToInt(e.WalkTimer) % 4;
            float panicBob = Mathf.Abs(Mathf.Sin(e.RetreatTimer * 24f)) * 0.12f;
            e.Go.transform.position = new Vector3(e.Pos.x, e.Pos.y + panicBob, 0f);
            e.Sr.sortingOrder = Mathf.RoundToInt(-e.Pos.y * 100f);
            if (isVarehim) e.Sr.sprite = PixelSpriteFactory.GetVarehimSprite(frame);
            else if (isHound) e.Sr.sprite = PixelSpriteFactory.GetPackHoundSprite(frame, true);
            else if (isExorcist) e.Sr.sprite = PixelSpriteFactory.GetExorcistSprite(frame, false, e.VisualPowerTier);
            else if (isElite) e.Sr.sprite = PixelSpriteFactory.GetHunterEliteSprite(frame, false, e.VisualPowerTier);
            else if (isHunter) e.Sr.sprite = PixelSpriteFactory.GetHunterSprite(frame, false, e.VisualPowerTier);
            else if (e.Kind == EnemyKind.WerewolfBoss) e.Sr.sprite = BossMysterySpriteAtlas.GetBossSprite(1, frame, false);
            else if (isAlpha) e.Sr.sprite = PixelSpriteFactory.GetWerewolfAlphaSprite(frame, false, e.VisualPowerTier);
            else e.Sr.sprite = PixelSpriteFactory.GetWerewolfSprite(frame, false, e.VisualPowerTier);
            ApplyEnemyDesign(e, false, dt);
            e.Sr.flipX = EnemyFacesLeft(e, moveDir.x < -0.1f);

            if (IsEnemyOffScreen(e.Pos, 2.4f))
                return true;

            bool nearBorder = e.Pos.x <= WorldConfig.BorderPad + 0.9f
                || e.Pos.x >= WorldConfig.WorldW - WorldConfig.BorderPad - 0.9f
                || e.Pos.y <= WorldConfig.BorderPad + 0.9f
                || e.Pos.y >= WorldConfig.WorldH - WorldConfig.BorderPad - 0.9f;

            float alpha = 1f;
            if (nearBorder)
            {
                e.LifeLeft = Mathf.Min(e.LifeLeft, 0.55f);
                e.LifeLeft -= dt;
                alpha = Mathf.Clamp01(e.LifeLeft / 0.55f);
                if (e.LifeLeft <= 0f)
                    return true;
            }
            else if (e.RetreatTimer >= 2.8f)
            {
                alpha = Mathf.Clamp01(1f - (e.RetreatTimer - 2.8f) / 0.75f);
                if (alpha <= 0.01f)
                    return true;
            }

            e.Sr.color = new Color(1.00f, 0.76f, 0.78f, alpha);
            if (e.AuraSr != null)
            {
                Color ac = e.AuraSr.color;
                e.AuraSr.color = new Color(ac.r, ac.g, ac.b, alpha * 0.30f);
            }

            return false;
        }

        private static float GetEnemyContactRadius(EnemyKind kind, bool isDashInvuln)
        {
            if (kind == EnemyKind.Varehim)
                return isDashInvuln ? 1.30f : 0.94f;
            if (kind == EnemyKind.WerewolfBoss)
                return isDashInvuln ? 1.48f : 1.08f;
            if (isDashInvuln)
                return kind == EnemyKind.WerewolfAlpha ? 1.32f : 1.22f;
            return kind == EnemyKind.WerewolfAlpha ? 0.96f : 0.86f;
        }

        private static float DistPointToSegmentSq(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float lenSq = ab.sqrMagnitude;
            if (lenSq <= 0.000001f)
                return (p - a).sqrMagnitude;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq);
            Vector2 closest = a + ab * t;
            return (p - closest).sqrMagnitude;
        }

        private void ShowEnemyRetreatToast(EnemyKind kind)
        {
            if (kind == EnemyKind.Varehim)
            {
                float nextDur = GetCurrentVarehimHuntDurationSec();
                bool atCap = nextDur >= VarehimMaxHuntDurationSec - 0.05f;
                string suffix = atCap ? " (MAX)" : " (+1s)";
                ShowToast(CrimsonLoc.Pick6(
                    $"Varehim s'est evanoui ! Prochaine traque : {nextDur:0.#}s{suffix} !",
                    $"Varehim vanished! Next hunt: {nextDur:0.#}s{suffix}!",
                    $"Varehim se desvanecio! Proxima caza: {nextDur:0.#}s{suffix}!",
                    $"Varehim ist verschwunden! Nachste Jagd: {nextDur:0.#}s{suffix}!",
                    $"Varehim e svanito! Prossima caccia: {nextDur:0.#}s{suffix}!",
                    $"Varehim desapareceu! Proxima caca: {nextDur:0.#}s{suffix}!"));
            }
            else if (kind == EnemyKind.HunterElite)
                ShowToast(CrimsonLoc.Pick("L'Inquisiteur d'Argent a perdu ta trace.", "The Silver Inquisitor lost your trail.", "El Inquisidor de Plata perdio tu rastro."));
            else if (kind == EnemyKind.Hunter)
                ShowToast(CrimsonLoc.Pick("Le Chasseur de Vampire a perdu ta trace.", "The Vampire Hunter lost your trail.", "El Cazador de Vampiros perdio tu rastro."));
            else if (kind == EnemyKind.PackHound)
                ShowToast(CrimsonLoc.Pick("Le Limier de Meute a abandonne la poursuite.", "The Pack Hound broke off the chase.", "El Sabueso de Manada abandono la persecucion."));
            else if (kind == EnemyKind.Exorcist)
                ShowToast(CrimsonLoc.Pick("L'Exorciste s'est retire du campus.", "The Exorcist withdrew from campus.", "El Exorcista se retiro del campus."));
            else if (kind == EnemyKind.WerewolfBoss)
                ShowToast(CrimsonLoc.Pick("Un Chef Loup-Garou (Fenrir) s'est retire dans la nuit.", "A Werewolf Boss (Fenrir) retreated into the night.", "Un Jefe Hombre Lobo (Fenrir) se retiro en la noche."));
            else if (kind == EnemyKind.WerewolfAlpha)
                ShowToast(CrimsonLoc.Pick("Un Loup-Garou Alpha s'est retire dans la nuit.", "An Alpha Werewolf retreated into the night.", "Un Hombre Lobo Alfa se retiro en la noche."));
            else
                ShowToast(CrimsonLoc.Pick("Un Loup-Garou s'est retire dans la nuit.", "A Werewolf retreated into the night.", "Un Hombre Lobo se retiro en la noche."));
        }

        private static readonly float[] MultiDirSectorOffsetsDeg =
        {
            45f, -45f, 90f, -90f, 135f, -135f, 0f, 180f
        };

        private int PickBalancedSpawnSector(float baseAngleRad)
        {
            int bestSector = 0;
            float bestScore = float.MaxValue;
            for (int s = 0; s < MultiDirSectorOffsetsDeg.Length; s++)
            {
                float sectorAng = baseAngleRad + MultiDirSectorOffsetsDeg[s] * Mathf.Deg2Rad;
                Vector2 sectorDir = new Vector2(Mathf.Cos(sectorAng), Mathf.Sin(sectorAng));
                int occupants = 0;
                for (int i = 0; i < _enemies.Count; i++)
                {
                    Vector2 toEnemy = _enemies[i].Pos - _playerPos;
                    if (toEnemy.sqrMagnitude > 0.01f && Vector2.Dot(toEnemy.normalized, sectorDir) > 0.72f)
                        occupants++;
                }

                // Favorise les flancs et les cotes vides, evite de repeter le meme secteur ou d'empiler derriere
                float score = occupants * 3.0f
                    + (s == _lastSpawnSector ? 2.6f : 0f)
                    + (s == 7 ? 0.65f : 0f)
                    + UnityEngine.Random.Range(0f, 1.35f);
                if (score < bestScore)
                {
                    bestScore = score;
                    bestSector = s;
                }
            }
            _lastSpawnSector = bestSector;
            return bestSector;
        }

        private void SpawnEnemy(EnemyKind kind)
        {
            if (!IsUnderStrictRosterCap(kind)) return;

            bool isNgPlus = IsNgPlusMapActive();
            bool tutorialMode = IsTutorialEnemiesMode();
            int followers = GetTotalGirls();
            int maxTotal = tutorialMode
                ? GetTutorialMaxEnemies(followers)
                : CrimsonBalance.CalcMaxTotalEnemies(_state, IsInquisitionRaidActive(), followers, isNgPlus);
            bool isGuaranteedMinWolf = IsWolfKind(kind) && CountActiveNonRetreatingWolves() == 0;
            if (CountActiveNonRetreatingEnemies() >= maxTotal && !isGuaranteedMinWolf) return;

            float survivalTime = _state != null ? Mathf.Max(0f, _state.runSurvivalTimeSec) : 0f;
            int rank = CrimsonBalance.CalcVampireRank(_state);
            int hunterThresh = CrimsonBalance.CalcHunterThreshold(_state);
            int packExcess = Math.Max(0, followers - hunterThresh);

            if (tutorialMode)
            {
                if (kind == EnemyKind.WerewolfAlpha || kind == EnemyKind.WerewolfBoss)
                    kind = EnemyKind.Werewolf;
                if (kind == EnemyKind.HunterElite)
                    kind = EnemyKind.Hunter;
            }
            if (kind == EnemyKind.WerewolfBoss)
                kind = EnemyKind.Werewolf;
            if (kind == EnemyKind.WerewolfAlpha && !CrimsonBalance.ShouldSpawnAlphaWerewolf(_state, followers, isNgPlus))
                kind = EnemyKind.Werewolf;
            if (kind == EnemyKind.HunterElite && !(survivalTime >= 210f || (survivalTime >= 75f && (rank >= 2 || packExcess >= 5))))
                kind = EnemyKind.Hunter;

            bool sanctuaryActive = IsAltarSanctuaryActive();
            float baseAngle = _playerVelocity.sqrMagnitude > 0.25f
                ? Mathf.Atan2(_playerVelocity.y, _playerVelocity.x)
                : _facingAngle;

            int preferredSector = PickBalancedSpawnSector(baseAngle);
            float preferredRad = baseAngle + MultiDirSectorOffsetsDeg[preferredSector] * Mathf.Deg2Rad;
            Vector2 spawnPos = _playerPos + new Vector2(Mathf.Cos(preferredRad) * 16.5f, Mathf.Sin(preferredRad) * 16.5f);
            bool found = false;

            for (int tries = 0; tries < 28; tries++)
            {
                int sectorIdx = (preferredSector + (tries / 3)) % MultiDirSectorOffsetsDeg.Length;
                float relDeg = MultiDirSectorOffsetsDeg[sectorIdx] + UnityEngine.Random.Range(-18f, 18f);
                float ang = baseAngle + relDeg * Mathf.Deg2Rad;
                // Distance de reaction plus genereuse devant le joueur pour rester equitable
                bool isAhead = Mathf.Abs(Mathf.DeltaAngle(0f, relDeg)) < 55f;
                float dist = isAhead ? UnityEngine.Random.Range(17.5f, 21.5f) : UnityEngine.Random.Range(15.0f, 19.5f);
                Vector2 cand = _playerPos + new Vector2(Mathf.Cos(ang) * dist, Mathf.Sin(ang) * dist);
                cand.x = Mathf.Clamp(cand.x, WorldConfig.BorderPad + 1.5f, WorldConfig.WorldW - WorldConfig.BorderPad - 1.5f);
                cand.y = Mathf.Clamp(cand.y, WorldConfig.BorderPad + 1.5f, WorldConfig.WorldH - WorldConfig.BorderPad - 1.5f);
                if (Vector2.Distance(cand, _playerPos) >= 12.5f &&
                    !IsPointBlocked(cand.x, cand.y, 0.9f) &&
                    IsNavReachableFromPlayer(cand) &&
                    (!sanctuaryActive || Vector2.Distance(cand, WorldConfig.AltarPos) > AltarEnemyBarrierRadius + 1.8f))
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
                spawnPos = FindSafeWalkablePos(spawnPos, 0.9f);
            }
            if (sanctuaryActive && Vector2.Distance(spawnPos, WorldConfig.AltarPos) < AltarEnemyBarrierRadius + 1.2f)
            {
                Vector2 outDir = (spawnPos - WorldConfig.AltarPos).sqrMagnitude > 0.001f
                    ? (spawnPos - WorldConfig.AltarPos).normalized
                    : Vector2.right;
                spawnPos = WorldConfig.AltarPos + outDir * (AltarEnemyBarrierRadius + 2.5f);
            }

            SpawnEnemyAt(kind, spawnPos, -1f, false, false);
        }

        private void SpawnEnemyAt(EnemyKind kind, Vector2 spawnPos, float lifeOverride, bool isRaidUnit, bool silentToast)
        {
            if (kind == EnemyKind.PackHound) kind = EnemyKind.Werewolf; // chien de meute retire du jeu
            bool isHunter = kind == EnemyKind.Hunter || kind == EnemyKind.HunterElite;
            bool isElite = kind == EnemyKind.HunterElite;
            bool isWolfBoss = kind == EnemyKind.WerewolfBoss;
            bool isAlpha = kind == EnemyKind.WerewolfAlpha;
            bool isHound = kind == EnemyKind.PackHound;
            bool isExorcist = kind == EnemyKind.Exorcist;
            bool isVarehim = kind == EnemyKind.Varehim;

            string goName = isVarehim ? "Varehim"
                : (isWolfBoss ? "WerewolfBoss"
                : (isElite ? "HunterElite"
                : (isHound ? "PackHound"
                : (isExorcist ? "Exorcist"
                : (isHunter ? "VampireHunter"
                : (isAlpha ? "WerewolfAlpha" : "Werewolf"))))));

            GameObject go = new GameObject(goName);
            go.transform.position = new Vector3(spawnPos.x, spawnPos.y, 0f);
            if (isWolfBoss) go.transform.localScale = Vector3.one * 1.22f;
            else if (isVarehim) go.transform.localScale = Vector3.one * 1.15f;
            else if (isAlpha) go.transform.localScale = Vector3.one * 1.10f;

            float initSurvival = _state != null ? Mathf.Max(0f, _state.runSurvivalTimeSec) : 0f;
            int initRank = CrimsonBalance.CalcVampireRank(_state);
            int initThreat = CrimsonBalance.CalcEffectiveThreatTier(_state, GetTotalGirls(), IsNgPlusMapActive());
            bool initRaidOrHunt = isRaidUnit || IsInquisitionRaidActive() || CrimsonBalance.HasPact(_state, BloodPactFlags.PermanentHunt);
            int initialPowerTier = CalcEnemyPatternPowerTier(
                kind, initThreat, initRank, _currentNightPhase, IsTutorialEnemiesMode(), initSurvival, initRaidOrHunt);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            if (isVarehim) sr.sprite = PixelSpriteFactory.GetVarehimSprite(0);
            else if (isWolfBoss) sr.sprite = BossMysterySpriteAtlas.GetBossSprite(1, 0, false);
            else if (isHound) sr.sprite = PixelSpriteFactory.GetPackHoundSprite(0, false);
            else if (isExorcist) sr.sprite = PixelSpriteFactory.GetExorcistSprite(0, false, initialPowerTier);
            else if (isElite) sr.sprite = PixelSpriteFactory.GetHunterEliteSprite(0, false, initialPowerTier);
            else if (isHunter) sr.sprite = PixelSpriteFactory.GetHunterSprite(0, false, initialPowerTier);
            else if (isAlpha) sr.sprite = PixelSpriteFactory.GetWerewolfAlphaSprite(0, false, initialPowerTier);
            else sr.sprite = PixelSpriteFactory.GetWerewolfSprite(0, false, initialPowerTier);

            GameObject ringGo = new GameObject("ThreatRing");
            ringGo.transform.SetParent(go.transform);
            ringGo.transform.localPosition = isVarehim ? new Vector3(0f, 0.06f, 0f) : Vector3.zero;
            SpriteRenderer ringSr = ringGo.AddComponent<SpriteRenderer>();
            if (isVarehim)
            {
                ringSr.sprite = PixelSpriteFactory.GetVarehimRunicCircleSprite(0);
            }
            else
            {
                ringSr.sprite = EnemyRingArt.Get(isWolfBoss);
                ringSr.color = EnemyRingArt.Tint(0f);
            }
            ringSr.sortingOrder = -9960;

            GameObject teleGo = new GameObject("Telegraph");
            teleGo.transform.SetParent(go.transform);
            teleGo.transform.localPosition = Vector3.zero;
            SpriteRenderer teleSr = teleGo.AddComponent<SpriteRenderer>();
            teleSr.sprite = PixelSpriteFactory.GetLungeTelegraphSprite();
            teleSr.sortingOrder = 5200;
            teleSr.enabled = false;

            SpriteRenderer auraSr = null;
            if (isWolfBoss || isElite || isAlpha || isExorcist)
            {
                GameObject auraGo = new GameObject("ThreatAura");
                auraGo.transform.SetParent(go.transform);
                auraGo.transform.localPosition = new Vector3(0f, 0.55f, 0f);
                auraSr = auraGo.AddComponent<SpriteRenderer>();
                auraSr.sprite = PixelSpriteFactory.GetThreatSkullAuraSprite();
                auraSr.color = isWolfBoss ? new Color(1f, 0.42f, 0.14f, 0.95f) : new Color(0.50f, 0.40f, 0.48f, 0.60f); // discret : seul le cercle s'allume
                auraSr.sortingOrder = -9958;
            }

            GameObject iceGo = new GameObject("IcePrison");
            iceGo.transform.SetParent(go.transform);
            iceGo.transform.localPosition = new Vector3(0f, 0.38f, 0f);
            iceGo.transform.localScale = Vector3.one * (isWolfBoss ? 1.45f : (isVarehim ? 1.22f : (isAlpha ? 1.25f : 1.05f)));
            SpriteRenderer iceSr = iceGo.AddComponent<SpriteRenderer>();
            iceSr.sprite = GetIcePrisonSprite();
            iceSr.sortingOrder = sr.sortingOrder + 2;
            iceSr.enabled = false;

            SpriteRenderer aimLineSr = null;
            if (isHunter)
            {
                GameObject aimGo = new GameObject("AimLine");
                aimGo.transform.SetParent(go.transform);
                aimGo.transform.localPosition = new Vector3(0f, 0.55f, 0f);
                aimLineSr = aimGo.AddComponent<SpriteRenderer>();
                aimLineSr.sprite = VfxSpriteAtlas.GetAimLineSprite();
                aimLineSr.sortingOrder = 5210;
                aimLineSr.enabled = false;
            }

            SpriteRenderer powerCrestSr = null;
            if (isWolfBoss)
            {
                GameObject crestGo = new GameObject("PowerCrest");
                crestGo.transform.SetParent(go.transform);
                crestGo.transform.localPosition = new Vector3(0f, 1.38f, 0f);
                powerCrestSr = crestGo.AddComponent<SpriteRenderer>();
                powerCrestSr.sprite = VfxSpriteAtlas.GetBossPowerCrestSprite();
                powerCrestSr.sortingOrder = sr.sortingOrder + 3;
                powerCrestSr.enabled = initialPowerTier >= 1;
            }

            float defaultLife = isVarehim ? VarehimHuntDurationSec
                : (isWolfBoss ? werewolfHuntDuration + 18f
                : (isHound ? 21f
                : (isExorcist ? 24f
                : (isHunter ? (isElite ? hunterHuntDuration + 5f : hunterHuntDuration)
                : (isAlpha ? werewolfHuntDuration + 6f : werewolfHuntDuration)))));

            EnemySpotlightRig spotlightRig = EnemySpotlightService.AttachForEnemy(go.transform, kind.ToString(), isRaidUnit, sr);

            EnemyEntity spawnedEnemy = new EnemyEntity
            {
                Kind = kind,
                Go = go,
                Sr = sr,
                AlertRingSr = ringSr,
                TelegraphSr = teleSr,
                AuraSr = auraSr,
                IceBlockSr = iceSr,
                AimLineSr = aimLineSr,
                PowerCrestSr = powerCrestSr,
                SpotlightRig = spotlightRig,
                VisualPowerTier = initialPowerTier,
                Pos = spawnPos,
                PrevPos = spawnPos,
                LifeLeft = lifeOverride > 0f ? lifeOverride : defaultLife,
                LungeTimer = IsTutorialEnemiesMode() ? 4.5f : (isWolfBoss ? 2.1f : (isAlpha ? 2.4f : 3.0f)),
                AttackTimer = isHound ? 0f : (isExorcist ? 1.8f : 2.2f),
                VarehimHornTimer = isVarehim ? 2.00f : 0f,
                IsRaidUnit = isRaidUnit
            };
            _enemies.Add(spawnedEnemy);
            if (!isVarehim)
            {
                spawnedEnemy.Walk.LastPos = spawnPos;
                ApplyEnemyDesign(spawnedEnemy); // bon dessin des la premiere image, meme fige ou etourdi
            }

            if (isVarehim)
            {
                Vector2 toPlayer = _playerPos - spawnPos;
                Vector2 faceDir = toPlayer.sqrMagnitude > 0.001f ? toPlayer.normalized : Vector2.right;
                sr.flipX = faceDir.x < -0.1f;
                sr.sortingOrder = Mathf.RoundToInt(-spawnPos.y * 100f);
                SpawnVarehimDemonicPortal(spawnPos, faceDir, spawnedEnemy);
            }

            if (silentToast) return;

            if (isWolfBoss)
            {
                _audio?.PlayAt("alpha_howl", spawnPos, 1.12f);
                ShowToast(CrimsonLoc.Pick("BOSS LOUP-GAROU ! Un Chef Fenrir entre en chasse !", "WEREWOLF BOSS! A Fenrir Pack Lord joins the hunt!", "JEFE HOMBRE LOBO! Un Senor Fenrir entra en caza!"));
            }
            else if (isElite)
            {
                _audio?.PlayAt("inquisitor_spawn", spawnPos);
                ShowToast(CrimsonLoc.Pick("DANGER : Un Inquisiteur d'Argent traque ta meute !", "DANGER: A Silver Inquisitor is hunting your pack!", "PELIGRO: Un Inquisidor de Plata caza tu manada!"));
            }
            else if (isHound)
            {
                _audio?.PlayAt("hound_bark", spawnPos);
                ShowToast(CrimsonLoc.Pick("DANGER : Un Limier de Meute fonce sur tes fideles !", "DANGER: A Pack Hound is charging your followers!", "PELIGRO: Un Sabueso de Manada carga contra tus fieles!"));
            }
            else if (isExorcist)
            {
                _audio?.PlayAt("exorcist_spawn", spawnPos);
                ShowToast(CrimsonLoc.Pick("DANGER : Un Exorciste t'asperge d'eau benite !", "DANGER: An Exorcist is hunting you with holy water!", "PELIGRO: Un Exorcista te lanza agua bendita!"));
            }
            else if (isHunter)
            {
                _audio?.PlayAt("hunter_alert", spawnPos);
                ShowToast(CrimsonLoc.Pick("DANGER : Un Chasseur de Vampire a repere ta meute !", "DANGER: A Vampire Hunter spotted your pack!", "PELIGRO: Un Cazador de Vampiros avisto tu manada!"));
            }
            else if (isAlpha)
            {
                _audio?.PlayAt("alpha_howl", spawnPos);
                ShowToast(CrimsonLoc.Pick("DANGER : Un Loup-Garou ALPHA entre en chasse !", "DANGER: An ALPHA Werewolf joins the hunt!", "PELIGRO: Un Hombre Lobo ALFA entra en caza!"));
            }
            else
            {
                _audio?.PlayAt("wolf_howl", spawnPos);
                ShowToast(CrimsonLoc.Pick("DANGER : Un Loup-Garou est attire par ton sang !", "DANGER: A Werewolf is drawn to your blood!", "PELIGRO: Un Hombre Lobo es atraido por tu sangre!"));
            }
        }
    }
}
