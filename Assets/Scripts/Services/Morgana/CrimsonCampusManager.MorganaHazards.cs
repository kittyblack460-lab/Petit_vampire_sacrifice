using System;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // MISES A JOUR DES PROJECTILES, CERCLES, RAYONS, MIRAGES & ONDES DE MORGANA
        // + RESOLUTION D'IMPACT : CONTRE-ECLIPSE / GOD MODE LUDIQUE / MORT
        // =====================================================================
        private void UpdateMorganaOrbs(float dt)
        {
            bool frozen = IsFreezeSuperActive();
            Vector2 playerCenter = _playerPos + Vector2.up * 0.35f;

            for (int i = _morganaOrbs.Count - 1; i >= 0; i--)
            {
                MorganaOrb o = _morganaOrbs[i];
                if (o == null || o.Go == null)
                {
                    _morganaOrbs.RemoveAt(i);
                    continue;
                }

                if (frozen)
                {
                    if (o.Sr != null) o.Sr.color = GameCatalog.Hex("#bae6fd");
                    continue;
                }
                if (o.Sr != null) o.Sr.color = o.BaseColor;

                o.LifeLeft -= dt;
                o.Pos += o.Vel * dt;

                if (o.LifeLeft <= 0f || Vector2.Distance(o.Pos, WorldConfig.AltarPos) > MorganaArenaRadius + 1.8f || IsPointBlocked(o.Pos.x, o.Pos.y, 0.22f))
                {
                    Destroy(o.Go);
                    _morganaOrbs.RemoveAt(i);
                    continue;
                }

                o.Go.transform.position = new Vector3(o.Pos.x, o.Pos.y, 0f);
                if (!o.IsLance)
                    o.Go.transform.Rotate(0f, 0f, dt * 340f);

                float hitDist = _dashInvulnTimer > 0f ? (o.HitRadius + 0.38f) : o.HitRadius;
                if (Vector2.Distance(o.Pos, playerCenter) < hitDist)
                {
                    Vector2 hitPos = o.Pos;
                    bool isLance = o.IsLance;
                    Destroy(o.Go);
                    _morganaOrbs.RemoveAt(i);

                    if (HandleMorganaPlayerHit(hitPos, isLance, isLance ? "morgana_lance" : "morgana_orb"))
                        return;
                }
            }
        }

        private void UpdateMorganaCurseCircles(float dt)
        {
            bool frozen = IsFreezeSuperActive();
            Vector2 playerCenter = _playerPos + Vector2.up * 0.25f;

            for (int i = _morganaCurseCircles.Count - 1; i >= 0; i--)
            {
                MorganaCurseCircle c = _morganaCurseCircles[i];
                if (c == null || c.Go == null)
                {
                    _morganaCurseCircles.RemoveAt(i);
                    continue;
                }

                if (frozen) continue;

                c.Elapsed += dt;
                float total = c.WarningDuration + c.ActiveDuration;

                if (c.Elapsed < c.WarningDuration)
                {
                    float wt = Mathf.Clamp01(c.Elapsed / c.WarningDuration);
                    if (c.InnerGo != null)
                        c.InnerGo.transform.localScale = Vector3.one * ((c.Radius / 0.96f) * Mathf.Lerp(0.10f, 1.0f, wt));
                    if (c.Sr != null)
                    {
                        float blink = 0.65f + 0.35f * Mathf.Sin(wt * 28f);
                        c.Sr.color = new Color(1f, 1f, 1f, blink);
                    }
                }
                else
                {
                    if (!c.Detonated)
                    {
                        c.Detonated = true;
                        GetMorganaThemeColors(out Color primary, out Color secondary, out Color accent);
                        Color burstCol = c.IsComet ? accent : (_morganaDuelPhase >= 3 ? secondary : primary);
                        SpawnBurst(c.Pos + Vector2.up * 0.3f, c.IsComet ? 16 : 12, burstCol);
                        SpawnParticle(c.Pos, Vector2.zero, 0.48f, burstCol, ParticleKind.PerfectDodgeRing, c.IsComet ? 1.65f : 1.35f);
                        _audio?.PlayAt("morgana_curse_boom", c.Pos);
                        if (c.IsComet) TriggerShake(0.16f, 0.16f);
                    }

                    float at = Mathf.Clamp01((c.Elapsed - c.WarningDuration) / Mathf.Max(0.05f, c.ActiveDuration));
                    if (c.Sr != null) c.Sr.color = new Color(1f, 0.92f, 0.65f, 1f - at);
                    if (c.InnerSr != null) c.InnerSr.color = new Color(1f, 0.92f, 0.65f, 1f - at);

                    float checkR = _dashInvulnTimer > 0f ? (c.Radius + 0.25f) : c.Radius;
                    if (!c.HitPlayer && Vector2.Distance(playerCenter, c.Pos) <= checkR)
                    {
                        c.HitPlayer = true;
                        if (HandleMorganaPlayerHit(c.Pos, true, c.IsComet ? "morgana_comet" : "morgana_curse"))
                            return;
                    }
                }

                if (c.Elapsed >= total)
                {
                    if (c.Go != null) Destroy(c.Go);
                    if (c.InnerGo != null) Destroy(c.InnerGo);
                    _morganaCurseCircles.RemoveAt(i);
                }
            }
        }

        private void UpdateMorganaEclipseBeams(float worldDt, float bossDt)
        {
            bool frozen = IsFreezeSuperActive() && !_morganaFreezeBroken;
            GetMorganaThemeColors(out Color primary, out Color secondary, out Color accent);
            Vector2 origin = _morganaPos + Vector2.up * 0.55f;
            Vector2 playerCenter = _playerPos + Vector2.up * 0.35f;

            for (int i = _morganaEclipseBeams.Count - 1; i >= 0; i--)
            {
                MorganaEclipseBeam b = _morganaEclipseBeams[i];
                if (b == null || b.Go == null)
                {
                    _morganaEclipseBeams.RemoveAt(i);
                    continue;
                }

                if (!frozen)
                {
                    b.Elapsed += bossDt > 0f ? bossDt : worldDt;
                    if (b.HitCooldown > 0f) b.HitCooldown = Mathf.Max(0f, b.HitCooldown - worldDt);
                }

                bool active = b.Elapsed >= b.WarnDuration;
                float total = b.WarnDuration + b.ActiveDuration;
                if (active && !frozen)
                    b.BaseAngle += b.AngularSpeed * (bossDt > 0f ? bossDt : worldDt);

                Vector2 dir = new Vector2(Mathf.Cos(b.BaseAngle), Mathf.Sin(b.BaseAngle));
                Vector2 end = origin + dir * b.Length;
                Vector2 mid = (origin + end) * 0.5f;
                float deg = b.BaseAngle * Mathf.Rad2Deg;

                float visualW;
                float alpha;
                if (!active)
                {
                    float wt = Mathf.Clamp01(b.Elapsed / Mathf.Max(0.05f, b.WarnDuration));
                    visualW = Mathf.Lerp(0.10f, 0.26f, wt);
                    alpha = 0.30f + 0.35f * Mathf.Abs(Mathf.Sin(wt * 22f));
                }
                else
                {
                    float at = Mathf.Clamp01((b.Elapsed - b.WarnDuration) / Mathf.Max(0.05f, b.ActiveDuration));
                    float fadeOut = at > 0.85f ? (1f - (at - 0.85f) / 0.15f) : 1f;
                    visualW = b.Width * (0.92f + 0.12f * Mathf.Sin(_morganaAnimT * 24f)) * fadeOut;
                    alpha = 0.86f * fadeOut;
                }

                b.Go.transform.position = new Vector3(mid.x, mid.y, 0f);
                b.Go.transform.rotation = Quaternion.Euler(0f, 0f, deg);
                b.Go.transform.localScale = new Vector3(b.Length, Mathf.Max(0.04f, visualW), 1f);
                if (b.Sr != null)
                {
                    Color c = _morganaDuelPhase >= 3 ? secondary : primary;
                    b.Sr.color = new Color(c.r, c.g, c.b, alpha);
                }

                if (b.CoreGo != null && b.CoreSr != null)
                {
                    b.CoreGo.transform.position = new Vector3(mid.x, mid.y, 0f);
                    b.CoreGo.transform.rotation = Quaternion.Euler(0f, 0f, deg);
                    b.CoreGo.transform.localScale = new Vector3(b.Length, Mathf.Max(0.02f, visualW * 0.42f), 1f);
                    b.CoreSr.color = new Color(accent.r, accent.g, accent.b, active ? alpha : alpha * 0.7f);
                }

                if (active && b.HitCooldown <= 0f && !frozen)
                {
                    float distToSeg = DistancePointToSegment(playerCenter, origin, end);
                    float hitR = _dashInvulnTimer > 0f ? (b.Width * 0.65f + 0.35f) : (b.Width * 0.56f);
                    if (distToSeg <= hitR)
                    {
                        b.HitCooldown = 0.55f;
                        if (HandleMorganaPlayerHit(playerCenter, true, "morgana_beam"))
                            return;
                    }
                }

                if (b.Elapsed >= total)
                {
                    if (b.Go != null) Destroy(b.Go);
                    if (b.CoreGo != null) Destroy(b.CoreGo);
                    _morganaEclipseBeams.RemoveAt(i);
                }
            }
        }

        private void UpdateMorganaMirages(float bossDt, float worldDt)
        {
            GetMorganaThemeColors(out Color primary, out _, out _);
            for (int i = _morganaMirages.Count - 1; i >= 0; i--)
            {
                MorganaMirage m = _morganaMirages[i];
                if (m == null || m.Go == null)
                {
                    _morganaMirages.RemoveAt(i);
                    continue;
                }

                m.LifeLeft -= worldDt;
                float fade = m.LifeLeft < 0.8f ? Mathf.Clamp01(m.LifeLeft / 0.8f) : 1f;
                float hover = Mathf.Sin(_morganaAnimT * 4.5f + m.Index * 2.1f) * 0.18f;
                m.Go.transform.position = new Vector3(m.Pos.x, m.Pos.y + hover, 0f);
                if (m.Sr != null)
                {
                    m.Sr.sprite = MorganaMageSprite.GetSprite(_morganaAnimFrame);
                    m.Sr.flipX = _playerPos.x < m.Pos.x;
                    m.Sr.color = new Color(primary.r, primary.g, primary.b, 0.72f * fade);
                }
                if (m.AuraGo != null && m.AuraSr != null)
                {
                    m.AuraGo.transform.position = new Vector3(m.Pos.x, m.Pos.y + 0.35f + hover * 0.5f, 0f);
                    m.AuraGo.transform.Rotate(0f, 0f, worldDt * 75f);
                    m.AuraSr.color = new Color(primary.r, primary.g, primary.b, 0.48f * fade);
                }

                if (bossDt > 0f)
                {
                    m.FireCooldown -= bossDt;
                    if (m.FireCooldown <= 0f)
                    {
                        Vector2 origin = m.Pos + Vector2.up * 0.6f;
                        Vector2 target = IsPlayerInvisible() ? WorldConfig.AltarPos : _playerPos;
                        Vector2 dir = (target - origin).sqrMagnitude > 0.01f ? (target - origin).normalized : Vector2.down;
                        float baseAng = Mathf.Atan2(dir.y, dir.x);
                        int shots = _morganaIsNgPlusDuel ? 3 : 2;
                        float spread = _morganaIsNgPlusDuel ? 28f : 18f;
                        for (int k = 0; k < shots; k++)
                        {
                            float frac = shots > 1 ? ((float)k / (shots - 1) - 0.5f) : 0f;
                            float ang = baseAng + frac * spread * Mathf.Deg2Rad;
                            SpawnMorganaOrb(origin, new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)), _morganaIsNgPlusDuel ? 11.4f : 10.4f, false);
                        }
                        _audio?.PlayAt("boss_seraphina_orb", m.Pos);
                        m.FireCooldown = _morganaIsNgPlusDuel ? 2.15f : 2.75f;
                    }
                }

                if (m.LifeLeft <= 0f)
                {
                    SpawnBurst(m.Pos + Vector2.up * 0.5f, 8, primary);
                    if (m.Go != null) Destroy(m.Go);
                    if (m.AuraGo != null) Destroy(m.AuraGo);
                    _morganaMirages.RemoveAt(i);
                }
            }
        }

        private void UpdateMorganaShockwaves(float dt)
        {
            bool frozen = IsFreezeSuperActive();
            Vector2 playerCenter = _playerPos + Vector2.up * 0.25f;

            for (int i = _morganaShockwaves.Count - 1; i >= 0; i--)
            {
                MorganaShockwave w = _morganaShockwaves[i];
                if (w == null || w.Go == null)
                {
                    _morganaShockwaves.RemoveAt(i);
                    continue;
                }

                if (!frozen)
                    w.CurrentRadius += w.Speed * dt;

                float prog = Mathf.Clamp01(w.CurrentRadius / Mathf.Max(1f, w.MaxRadius));
                w.Go.transform.localScale = Vector3.one * (w.CurrentRadius / 0.96f);
                if (w.Sr != null)
                {
                    Color c = w.Sr.color;
                    c.a = Mathf.Clamp01((1f - prog * prog) * 0.92f);
                    w.Sr.color = c;
                }

                if (!w.HitPlayer && !frozen)
                {
                    float dist = Vector2.Distance(playerCenter, w.Center);
                    float band = _dashInvulnTimer > 0f ? 1.05f : 0.68f;
                    if (Mathf.Abs(dist - w.CurrentRadius) <= band)
                    {
                        w.HitPlayer = true;
                        if (HandleMorganaPlayerHit(playerCenter, true, "morgana_shockwave"))
                            return;
                    }
                }

                if (w.CurrentRadius >= w.MaxRadius)
                {
                    Destroy(w.Go);
                    _morganaShockwaves.RemoveAt(i);
                }
            }
        }

        private bool HandleMorganaPlayerHit(Vector2 hitPos, bool isHeavyAttack, string deathKey)
        {
            if (IsPlayerInTree() || HasPostTreeDropInvuln()) return false;

            if (_dashInvulnTimer > 0f)
            {
                TriggerMorganaCounterEclipse(hitPos);
                return false;
            }

            if (IsGodModeActive())
            {
                HandleMorganaGodModeImpact(hitPos, isHeavyAttack);
                return false;
            }

            TriggerDeath(EnemyKind.Exorcist, deathKey, "Morgana", hitPos);
            return true;
        }

        private void TriggerMorganaCounterEclipse(Vector2 fxPos)
        {
            TriggerPerfectDodge(fxPos, null);

            // 1) Si une Ancre d'Eclipse est active -> Eclair Dore qui la brise immediatement !
            if (TryBreakOneMorganaAnchorByCounterEclipse(fxPos))
                return;

            // 2) Sinon : Eclair Dore vers Morgana -> etourdit 0.85s + charge +4 fideles virtuels !
            _morganaStunTimer = Mathf.Max(_morganaStunTimer, 0.85f);
            _morganaHitFlashTimer = Mathf.Max(_morganaHitFlashTimer, 0.45f);
            _morganaCounterStacks = Math.Min(2, _morganaCounterStacks + 1);
            int bonusTotal = _morganaCounterStacks * 4;

            Vector2 target = _morganaPos + Vector2.up * 0.85f;
            SpawnMorganaBloodStrikeBeam(_playerPos + Vector2.up * 0.5f, target, GameCatalog.Hex("#fef08a"), GameCatalog.Hex("#f59e0b"), 0.48f);
            SpawnBurst(target, 14, GameCatalog.Hex("#fde047"));
            SpawnFloatLabel(
                _playerPos + Vector2.up * 2.1f,
                CrimsonLoc.Pick($"CONTRE-ECLIPSE ! +{bonusTotal} FIDELES", $"COUNTER-ECLIPSE! +{bonusTotal} FOLLOWERS", $"CONTRA-ECLIPSE! +{bonusTotal} FIELES"),
                GameCatalog.Hex("#fde047"));
        }

        private void HandleMorganaGodModeImpact(Vector2 hitPos, bool isHeavyAttack)
        {
            TriggerGodModeBlockFx(hitPos);
            if (!isHeavyAttack || _morganaGodModeKnockCd > 0f) return;

            _morganaGodModeKnockCd = 1.15f;

            // Recul arcanique doux
            Vector2 pushDir = (_playerPos - hitPos).sqrMagnitude > 0.04f
                ? (_playerPos - hitPos).normalized
                : ((_playerPos - _morganaPos).sqrMagnitude > 0.04f ? (_playerPos - _morganaPos).normalized : Vector2.down);
            Vector2 pushed = _playerPos + pushDir * 2.2f;
            if (!IsPointBlocked(pushed.x, pushed.y, 0.55f))
            {
                _playerPos = pushed;
                ClampPlayerInsideMorganaArena();
                if (_playerGo != null)
                    _playerGo.transform.position = new Vector3(_playerPos.x, _playerPos.y, 0f);
            }

            TriggerShake(0.20f, 0.22f);
            int dispersed = DisperseFollowersByMorganaHit(UnityEngine.Random.Range(2, 4));
            if (dispersed > 0)
            {
                SpawnFloatLabel(
                    _playerPos + Vector2.up * 2.2f,
                    CrimsonLoc.Pick($"ECLIPSE ! -{dispersed} FIDELES", $"ECLIPSE! -{dispersed} FOLLOWERS", $"ECLIPSE! -{dispersed} FIELES"),
                    GameCatalog.Hex("#fb7185"));
            }
        }

        private int DisperseFollowersByMorganaHit(int maxToDisperse)
        {
            if (_followers.Count <= 0 || maxToDisperse <= 0) return 0;
            int toDrop = Math.Min(maxToDisperse, _followers.Count);
            int dropped = 0;

            for (int k = 0; k < toDrop && _followers.Count > 0; k++)
            {
                int idx = _followers.Count - 1;
                GirlEntity g = _followers[idx];
                _followers.RemoveAt(idx);
                if (g == null) continue;

                if (_state != null && g.Type != null && g.Type.Index >= 0 && g.Type.Index < _state.girlCounts.Length)
                    _state.girlCounts[g.Type.Index] = Math.Max(0, _state.girlCounts[g.Type.Index] - 1);

                g.Following = false;
                g.CharmProgress = 0f;
                if (g.HeartIndicatorSr != null) g.HeartIndicatorSr.enabled = false;
                Vector2 away = (g.Pos - _playerPos).sqrMagnitude > 0.04f ? (g.Pos - _playerPos).normalized : UnityEngine.Random.insideUnitCircle.normalized;
                _roamingGirls.Add(g);
                _panickedGirls[g] = new GirlPanicState
                {
                    PanicTimer = 2.8f,
                    RecharmLockTimer = 1.0f,
                    ZigZagTimer = 0.4f,
                    FleeDir = away,
                    LabelCooldown = 0.4f,
                    DustTimer = 0.1f
                };
                SpawnBurst(g.Pos + Vector2.up * 0.6f, 4, GameCatalog.Hex("#fb7185"));
                dropped++;
            }

            return dropped;
        }

        private static float DistancePointToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float lenSq = ab.sqrMagnitude;
            if (lenSq < 0.0001f) return Vector2.Distance(p, a);
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq);
            Vector2 proj = a + ab * t;
            return Vector2.Distance(p, proj);
        }
    }
}
