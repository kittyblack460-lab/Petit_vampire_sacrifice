using System;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // DUEL FINAL DE RITUEL CONTRE MORGANA (A 100% / 10T SANG)
        // - 4 Sceaux Lunaires a briser par sacrifices a l'Autel Cramoisi
        // - 3 phases croissantes : orbes lunaires, cercles maudits & invocations
        // - Sa defaite declenche la cinematique de victoire & le chateau
        // =====================================================================
        private void TryStartMorganaFinalDuel()
        {
            if (_state == null || _isDead || _state.eternalNightAchieved || IsVictorySequenceActive()) return;
            if (IsMorganaDuelActive()) return;

            _state.morganaFinalDuelPending = true;
            _drawerOpen = false;
            _showConfirmModal = false;
            _showMapSelectorModal = false;
            _showWardrobeModal = false;

            // Nettoie les dangers precedents pour un duel final propre et lisible
            ClearEnemies();
            ClearProjectiles();
            ClearHolyWaterZones();
            ClearMorganaDuelHazards();

            _morganaMode = MorganaMode.DuelIntro;
            _morganaModeElapsed = 0f;
            _morganaShieldSeals = MorganaShieldMaxSeals;
            _morganaDuelPhase = 1;
            _morganaHitFlashTimer = 0f;
            _morganaOrbitAngle = Mathf.PI * 0.5f;
            _morganaOrbCooldown = 1.75f;
            _morganaCurseCooldown = 3.60f;
            _morganaSummonCooldown = 2.50f;
            _morganaCastPoseTimer = 0.8f;

            Vector2 startSpot = WorldConfig.AltarPos + new Vector2(0f, 5.4f);
            EnsureMorganaVisualsSpawned(startSpot, true);

            _audio?.Play("boss_spawn");
            _crimsonFlashAlpha = 0.45f;
            TriggerShake(0.36f, 0.34f);
            SpawnBurst(startSpot + Vector2.up * 0.8f, 24, GameCatalog.Hex("#c084fc"));
            SpawnBurst(startSpot + Vector2.up * 0.6f, 14, GameCatalog.Hex("#ef1d42"));
            SpawnParticle(startSpot, Vector2.zero, 0.90f, GameCatalog.Hex("#c084fc"), ParticleKind.AscensionBeam, 1.45f);

            ShowMorganaDialogue(
                CrimsonLoc.Pick(
                    "\"10T de sang ?! Jamais je ne te cederai la Lune Eternelle ! Viens la prendre !\"",
                    "\"10T Blood?! I will NEVER surrender the Eternal Moon! Come take it from me!\"",
                    "\"10T de sangre?! No te dare la Luna Eterna! Tendras que arrancarmela!\""),
                CrimsonLoc.Pick(
                    "DUEL FINAL - SACRIFIE A L'AUTEL POUR BRISER SON BOUCLIER",
                    "FINAL DUEL - SACRIFICE AT THE ALTAR TO SHATTER HER SHIELD",
                    "DUELO FINAL - SACRIFICA EN EL ALTAR PARA ROMPER SU ESCUDO"),
                6.0f,
                true);

            ShowToast(CrimsonLoc.Pick(
                "MORGANA DESCEND SUR LE CAMPUS ! Sacrifie a l'Autel Cramoisi pour briser ses 4 Sceaux Lunaires !",
                "MORGANA DESCENDS ON THE CAMPUS! Sacrifice at the Crimson Altar to shatter her 4 Lunar Seals!",
                "MORGANA DESCIENDE AL CAMPUS! Sacrifica en el Altar Carmesi para romper sus 4 Sellos Lunares!"));

            SaveGame(false);
        }

        private void UpdateMorganaFinalDuel(float worldDt, float realDt)
        {
            _morganaModeElapsed += worldDt;

            if (_morganaMode == MorganaMode.DuelIntro)
            {
                float t = Mathf.Clamp01(_morganaModeElapsed / MorganaDuelIntroSec);
                float ease = EaseOutCubic(t);
                Vector2 targetPos = WorldConfig.AltarPos + new Vector2(0f, 5.4f);
                _morganaPos = targetPos;
                UpdateMorganaDuelVisuals(realDt, ease, (1f - ease) * 2.2f);

                if (_morganaModeElapsed >= MorganaDuelIntroSec)
                {
                    _morganaMode = MorganaMode.DuelActive;
                    _morganaModeElapsed = 0f;
                    TriggerShake(0.20f, 0.22f);
                    SpawnParticle(_morganaPos, Vector2.zero, 0.65f, GameCatalog.Hex("#e879f9"), ParticleKind.PerfectDodgeRing, 2.2f);
                }
                return;
            }

            if (_morganaMode == MorganaMode.DuelDefeat)
            {
                float t = Mathf.Clamp01(_morganaModeElapsed / MorganaDuelDefeatSec);
                float fade = 1f - t * t;
                Vector2 jitter = UnityEngine.Random.insideUnitCircle * (0.20f * (1f - t * 0.4f));
                UpdateMorganaDuelVisuals(realDt, fade, t * 2.8f, jitter);

                if (UnityEngine.Random.value < realDt * 14f)
                {
                    Color burstCol = UnityEngine.Random.value < 0.5f ? GameCatalog.Hex("#ff2a55") : GameCatalog.Hex("#fde047");
                    SpawnBurst(_morganaPos + Vector2.up * (0.6f + t * 2.2f) + UnityEngine.Random.insideUnitCircle * 0.8f, 4, burstCol);
                }

                if (_morganaModeElapsed >= MorganaDuelDefeatSec)
                {
                    SpawnBurst(_morganaPos + Vector2.up * 2.0f, 32, GameCatalog.Hex("#fde047"));
                    SpawnBurst(_morganaPos + Vector2.up * 1.8f, 28, GameCatalog.Hex("#ef1d42"));
                    DestroyMorganaVisuals();
                    ClearMorganaDuelHazards();
                    _morganaMode = MorganaMode.Inactive;
                    if (_state != null) _state.morganaFinalDuelPending = false;
                    TriggerEternalNightVictory();
                }
                return;
            }

            // DuelActive : Morgana gravite autour de la place de l'Autel sans jamais bloquer le cercle central
            float orbitSpeed = _morganaDuelPhase == 3 ? 0.58f : (_morganaDuelPhase == 2 ? 0.44f : 0.32f);
            if (!IsFreezeSuperActive())
                _morganaOrbitAngle += worldDt * orbitSpeed;

            float orbitRx = 6.2f;
            float orbitRy = 5.1f;
            Vector2 desired = WorldConfig.AltarPos + new Vector2(
                Mathf.Cos(_morganaOrbitAngle) * orbitRx,
                Mathf.Sin(_morganaOrbitAngle) * orbitRy);
            if (!IsPointBlocked(desired.x, desired.y, 0.8f))
                _morganaPos = Vector2.Lerp(_morganaPos, desired, Mathf.Min(1f, worldDt * 4.5f));

            UpdateMorganaDuelVisuals(realDt, 1f, 0f);
            UpdateMorganaDuelPatterns(worldDt);
            UpdateMorganaOrbs(worldDt);
            UpdateMorganaCurseCircles(worldDt);

            // S'assure qu'il y a toujours des etudiantes a charmer autour du campus pour les sacrifices
            if (_roamingGirls.Count + _followers.Count < 8)
                SpawnRoamingGirl();
        }

        private void UpdateMorganaDuelVisuals(float dt, float alpha, float extraLift, Vector2 extraOffset = default)
        {
            float hover = Mathf.Sin(_morganaAnimT * 3.8f) * 0.20f + extraLift;
            Vector2 drawPos = _morganaPos + extraOffset;

            if (_morganaAntagGo != null && _morganaAntagSr != null)
            {
                _morganaAntagGo.transform.position = new Vector3(drawPos.x, drawPos.y + hover, 0f);
                float baseScale = _morganaDuelPhase >= 3 ? 1.38f : 1.30f;
                float hitScale = _morganaHitFlashTimer > 0f ? (1f + 0.14f * Mathf.Sin(_morganaHitFlashTimer * 40f)) : 1f;
                _morganaAntagGo.transform.localScale = Vector3.one * (baseScale * hitScale * Mathf.Lerp(0.45f, 1f, alpha));
                _morganaAntagSr.sprite = MorganaMageSprite.GetSprite(_morganaCastPoseTimer > 0f ? 1 : _morganaAnimFrame);
                _morganaAntagSr.flipX = _playerPos.x < _morganaPos.x;
                _morganaAntagSr.sortingOrder = Mathf.RoundToInt(-_morganaPos.y * 100f) + 12;

                Color tint = _morganaHitFlashTimer > 0f
                    ? Color.Lerp(GameCatalog.Hex("#ff4563"), GameCatalog.Hex("#fde047"), 0.5f + 0.5f * Mathf.Sin(_morganaHitFlashTimer * 35f))
                    : (_morganaDuelPhase >= 3 ? GameCatalog.Hex("#ffe4e6") : Color.white);
                _morganaAntagSr.color = new Color(tint.r, tint.g, tint.b, alpha);
            }

            if (_morganaPortalGo != null && _morganaPortalSr != null)
            {
                _morganaPortalGo.transform.position = new Vector3(drawPos.x, drawPos.y - 0.18f, 0f);
                _morganaPortalGo.transform.Rotate(0f, 0f, dt * (_morganaDuelPhase >= 3 ? 135f : 78f));
                float ps = (1.65f + 0.16f * Mathf.Sin(_morganaAnimT * 5.2f)) * alpha;
                _morganaPortalGo.transform.localScale = new Vector3(ps, ps * 0.60f, 1f);
                Color pCol = _morganaDuelPhase >= 3 ? GameCatalog.Hex("#ef1d42") : (_morganaDuelPhase == 2 ? GameCatalog.Hex("#e879f9") : GameCatalog.Hex("#a855f7"));
                _morganaPortalSr.color = new Color(pCol.r, pCol.g, pCol.b, 0.88f * alpha);
            }

            if (_morganaAntagAuraGo != null && _morganaAntagAuraSr != null)
            {
                _morganaAntagAuraGo.transform.position = new Vector3(drawPos.x, drawPos.y + 0.45f + hover * 0.4f, 0f);
                float shieldScale = (_morganaShieldSeals > 0 ? 2.25f : 1.1f) + 0.22f * Mathf.Sin(_morganaAnimT * 6.5f);
                _morganaAntagAuraGo.transform.localScale = Vector3.one * (shieldScale * alpha);
                Color aCol = _morganaHitFlashTimer > 0f
                    ? GameCatalog.Hex("#fde047")
                    : (_morganaDuelPhase >= 3 ? GameCatalog.Hex("#fb7185") : GameCatalog.Hex("#c084fc"));
                _morganaAntagAuraSr.color = new Color(aCol.r, aCol.g, aCol.b, (_morganaShieldSeals > 0 ? 0.56f : 0.25f) * alpha);
            }

            // Cristaux du Bouclier Lunaire en orbite autour de Morgana
            for (int i = 0; i < _morganaCrystalGos.Count; i++)
            {
                GameObject cGo = _morganaCrystalGos[i];
                SpriteRenderer cSr = _morganaCrystalSrs[i];
                if (cGo == null || cSr == null) continue;

                bool intact = i < _morganaShieldSeals && _morganaMode != MorganaMode.DuelDefeat;
                cGo.SetActive(intact);
                if (!intact) continue;

                float baseAng = _morganaAnimT * (1.8f + _morganaDuelPhase * 0.45f) + i * (Mathf.PI * 2f / Mathf.Max(1, _morganaShieldSeals));
                float rx = 1.65f;
                float ry = 1.10f;
                Vector3 cPos = new Vector3(
                    drawPos.x + Mathf.Cos(baseAng) * rx,
                    drawPos.y + 0.72f + hover + Mathf.Sin(baseAng) * ry,
                    0f);
                cGo.transform.position = cPos;
                float pulse = 0.54f + 0.08f * Mathf.Sin(_morganaAnimT * 7f + i * 1.4f);
                cGo.transform.localScale = Vector3.one * (pulse * alpha);
                Color cCol = _morganaDuelPhase >= 3 ? GameCatalog.Hex("#fb7185") : GameCatalog.Hex("#d8b4fe");
                cSr.color = new Color(cCol.r, cCol.g, cCol.b, alpha);
                cSr.sortingOrder = Mathf.RoundToInt(-cPos.y * 100f) + 18;
            }
        }

        private void UpdateMorganaDuelPatterns(float dt)
        {
            if (IsFreezeSuperActive()) return;

            // 1. Salves d'orbes lunaires esquivables (Bat Dash = Esquive Parfaite)
            _morganaOrbCooldown -= dt;
            if (_morganaOrbCooldown <= 0f)
            {
                _morganaCastPoseTimer = 0.45f;
                Vector2 toPlayer = (_playerPos + Vector2.up * 0.35f) - (_morganaPos + Vector2.up * 0.65f);
                float baseAng = toPlayer.sqrMagnitude > 0.01f ? Mathf.Atan2(toPlayer.y, toPlayer.x) : 0f;

                int orbCount = _morganaDuelPhase == 3 ? 7 : (_morganaDuelPhase == 2 ? 5 : 3);
                float spreadDeg = _morganaDuelPhase == 3 ? 115f : (_morganaDuelPhase == 2 ? 78f : 44f);
                float orbSpeed = _morganaDuelPhase == 3 ? 9.6f : (_morganaDuelPhase == 2 ? 8.6f : 7.8f);
                Vector2 origin = _morganaPos + Vector2.up * 0.68f;

                for (int i = 0; i < orbCount; i++)
                {
                    float frac = orbCount > 1 ? ((float)i / (orbCount - 1) - 0.5f) : 0f;
                    float ang = baseAng + frac * spreadDeg * Mathf.Deg2Rad;
                    SpawnMorganaOrb(origin, new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)), orbSpeed);
                }

                _audio?.PlayAt("morgana_orb_cast", _morganaPos);
                SpawnBurst(origin, 6, _morganaDuelPhase >= 3 ? GameCatalog.Hex("#fb7185") : GameCatalog.Hex("#c084fc"));
                _morganaOrbCooldown = _morganaDuelPhase == 3 ? 2.05f : (_morganaDuelPhase == 2 ? 2.35f : 2.65f);
            }

            // 2. Cercles lunaires maudits au sol (a partir de la Phase 2, telegraphies 1.3s)
            if (_morganaDuelPhase >= 2)
            {
                _morganaCurseCooldown -= dt;
                if (_morganaCurseCooldown <= 0f)
                {
                    _morganaCastPoseTimer = 0.55f;
                    int circleCount = _morganaDuelPhase >= 3 ? 3 : 2;
                    SpawnMorganaCurseWave(circleCount);
                    _morganaCurseCooldown = _morganaDuelPhase >= 3 ? 3.85f : 4.55f;
                }
            }

            // 3. Invocations controlees (max 2 sbires actifs pour garder le duel clair et dynamique)
            _morganaSummonCooldown -= dt;
            if (_morganaSummonCooldown <= 0f)
            {
                int activeMinions = CountActiveNonRetreatingEnemies();
                int maxMinions = _morganaDuelPhase >= 2 ? 2 : 1;
                if (activeMinions < maxMinions)
                {
                    Vector2 spot = FindSafeSummonPointAround(_morganaPos, 3.0f, 6.0f);
                    EnemyKind minion;
                    if (_morganaDuelPhase >= 3)
                        minion = activeMinions == 0 ? EnemyKind.WerewolfAlpha : EnemyKind.HunterElite;
                    else if (_morganaDuelPhase == 2)
                        minion = activeMinions == 0 ? EnemyKind.Werewolf : EnemyKind.Hunter;
                    else
                        minion = EnemyKind.Werewolf;

                    SpawnBurst(spot + Vector2.up * 0.5f, 10, GameCatalog.Hex("#c084fc"));
                    SpawnEnemyAt(minion, spot, 22f, false, true);
                }
                _morganaSummonCooldown = _morganaDuelPhase >= 3 ? 6.2f : 7.8f;
            }
        }

        private void SpawnMorganaOrb(Vector2 origin, Vector2 dir, float speed)
        {
            Vector2 norm = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector2.right;
            GameObject go = new GameObject("MorganaLunarOrb");
            go.transform.position = new Vector3(origin.x, origin.y, 0f);
            go.transform.localScale = Vector3.one * 0.54f;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            Color coreCol = _morganaDuelPhase >= 3 ? GameCatalog.Hex("#ff3855") : GameCatalog.Hex("#c084fc");
            sr.sprite = PixelSpriteFactory.GetRingSprite(
                _morganaDuelPhase >= 3 ? "morgana_orb_p3" : "morgana_orb_p1",
                24,
                coreCol,
                GameCatalog.Hex("#fef08a"),
                2.5f);
            sr.sortingOrder = 5430;

            _morganaOrbs.Add(new MorganaOrb
            {
                Go = go,
                Sr = sr,
                Pos = origin,
                Vel = norm * speed,
                LifeLeft = 3.2f,
                HitRadius = 0.54f
            });
        }

        private void SpawnMorganaCurseWave(int count)
        {
            Color rimCol = _morganaDuelPhase >= 3 ? GameCatalog.Hex("#ff2a55") : GameCatalog.Hex("#c084fc");
            string ringKey = _morganaDuelPhase >= 3 ? "morgana_curse_p3" : "morgana_curse_p2";
            Sprite outerSp = PixelSpriteFactory.GetRingSprite(ringKey, 64, new Color(rimCol.r, rimCol.g, rimCol.b, 0.14f), rimCol, 3.5f);
            Sprite innerSp = PixelSpriteFactory.GetRingSprite(ringKey + "_in", 48, new Color(rimCol.r, rimCol.g, rimCol.b, 0.34f), GameCatalog.Hex("#fef08a"), 2.0f);

            for (int i = 0; i < count; i++)
            {
                Vector2 pos = _playerPos + UnityEngine.Random.insideUnitCircle * (i == 0 ? 1.1f : 4.6f);
                // Laisse toujours le centre de l'Autel libre pour que le joueur puisse sacrifier proprement
                if (Vector2.Distance(pos, WorldConfig.AltarPos) < 3.4f)
                {
                    Vector2 push = (pos - WorldConfig.AltarPos).sqrMagnitude > 0.05f
                        ? (pos - WorldConfig.AltarPos).normalized
                        : Vector2.right;
                    pos = WorldConfig.AltarPos + push * 4.0f;
                }
                if (IsPointBlocked(pos.x, pos.y, 0.6f)) continue;

                GameObject go = new GameObject("MorganaCurseCircle");
                go.transform.position = new Vector3(pos.x, pos.y, 0f);
                go.transform.localScale = Vector3.one * 1.18f;
                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = outerSp;
                sr.sortingOrder = -9938;

                GameObject innerGo = new GameObject("MorganaCurseInner");
                innerGo.transform.position = new Vector3(pos.x, pos.y, 0f);
                innerGo.transform.localScale = Vector3.one * 0.10f;
                SpriteRenderer innerSr = innerGo.AddComponent<SpriteRenderer>();
                innerSr.sprite = innerSp;
                innerSr.sortingOrder = -9937;

                _morganaCurseCircles.Add(new MorganaCurseCircle
                {
                    Go = go,
                    Sr = sr,
                    InnerGo = innerGo,
                    InnerSr = innerSr,
                    Pos = pos,
                    Elapsed = 0f,
                    WarningDuration = 1.32f,
                    ActiveDuration = 0.36f,
                    Radius = 2.05f,
                    Detonated = false,
                    HitPlayer = false
                });
            }
            _audio?.PlayAt("morgana_curse_warn", _morganaPos);
        }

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
                if (o.Sr != null) o.Sr.color = Color.white;

                o.LifeLeft -= dt;
                o.Pos += o.Vel * dt;

                if (o.LifeLeft <= 0f || IsPointBlocked(o.Pos.x, o.Pos.y, 0.22f))
                {
                    Destroy(o.Go);
                    _morganaOrbs.RemoveAt(i);
                    continue;
                }

                // L'aura sanctuaire de l'autel protege aussi contre les orbes de Morgana
                if (IsAltarSanctuaryActive() && Vector2.Distance(o.Pos, WorldConfig.AltarPos) <= WorldConfig.AltarSanctuaryRadius)
                {
                    TriggerAltarSanctuaryRepelFx(o.Pos, true);
                    Destroy(o.Go);
                    _morganaOrbs.RemoveAt(i);
                    continue;
                }

                o.Go.transform.position = new Vector3(o.Pos.x, o.Pos.y, 0f);
                o.Go.transform.Rotate(0f, 0f, dt * 320f);

                float hitDist = _dashInvulnTimer > 0f ? (o.HitRadius + 0.32f) : o.HitRadius;
                if (!IsPlayerInTree() && !HasPostTreeDropInvuln()
                    && Vector2.Distance(o.Pos, playerCenter) < hitDist)
                {
                    Vector2 hitPos = o.Pos;
                    Destroy(o.Go);
                    _morganaOrbs.RemoveAt(i);

                    if (IsPlayerInAltarSanctuary())
                    {
                        TriggerAltarSanctuaryRepelFx(hitPos, true);
                    }
                    else if (_dashInvulnTimer > 0f)
                    {
                        TriggerPerfectDodge(hitPos, null);
                    }
                    else if (IsGodModeActive())
                    {
                        TriggerGodModeBlockFx(hitPos);
                    }
                    else
                    {
                        TriggerDeath(EnemyKind.Exorcist, "morgana_orb", "Morgana", hitPos);
                        return;
                    }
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
                        c.InnerGo.transform.localScale = Vector3.one * Mathf.Lerp(0.12f, 1.48f, wt);
                    if (c.Sr != null)
                    {
                        float blink = 0.65f + 0.35f * Mathf.Sin(wt * 26f);
                        c.Sr.color = new Color(1f, 1f, 1f, blink);
                    }
                }
                else
                {
                    if (!c.Detonated)
                    {
                        c.Detonated = true;
                        Color burstCol = _morganaDuelPhase >= 3 ? GameCatalog.Hex("#ff2a55") : GameCatalog.Hex("#d946ef");
                        SpawnBurst(c.Pos + Vector2.up * 0.3f, 12, burstCol);
                        SpawnParticle(c.Pos, Vector2.zero, 0.45f, burstCol, ParticleKind.PerfectDodgeRing, 1.35f);
                        _audio?.PlayAt("morgana_curse_boom", c.Pos);
                    }

                    float at = Mathf.Clamp01((c.Elapsed - c.WarningDuration) / Mathf.Max(0.05f, c.ActiveDuration));
                    if (c.Sr != null) c.Sr.color = new Color(1f, 0.9f, 0.6f, 1f - at);
                    if (c.InnerSr != null) c.InnerSr.color = new Color(1f, 0.9f, 0.6f, 1f - at);

                    if (!c.HitPlayer && !IsPlayerInTree() && !HasPostTreeDropInvuln()
                        && Vector2.Distance(playerCenter, c.Pos) <= c.Radius)
                    {
                        c.HitPlayer = true;
                        if (_dashInvulnTimer > 0f)
                        {
                            TriggerPerfectDodge(c.Pos, null);
                        }
                        else if (IsGodModeActive())
                        {
                            TriggerGodModeBlockFx(c.Pos);
                        }
                        else if (!IsPlayerInAltarSanctuary())
                        {
                            TriggerDeath(EnemyKind.Exorcist, "morgana_curse", "Morgana", c.Pos);
                            return;
                        }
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

        // =====================================================================
        // FRAPPE DE RITUEL : CHAQUE SACRIFICE BRISE LE BOUCLIER DE MORGANA
        // =====================================================================
        private void OnMorganaSacrificeTriggered(int sacrificedCount, bool atAltar, Vector2 ritualCenter)
        {
            if (sacrificedCount <= 0) return;
            if (_morganaMode != MorganaMode.DuelActive && _morganaMode != MorganaMode.DuelIntro) return;

            // Un grand cortege sacrifie a l'Autel (6+ fideles) brise 2 Sceaux d'un coup !
            int sealsBrokenNow = (atAltar && sacrificedCount >= 6) ? 2 : 1;
            _morganaShieldSeals = Math.Max(0, _morganaShieldSeals - sealsBrokenNow);
            _morganaHitFlashTimer = 0.72f;
            _morganaOrbCooldown = Mathf.Max(_morganaOrbCooldown, 1.55f);

            // Rayon cramoisi-or de l'Autel jusqu'a Morgana + nuee d'ames
            Vector2 strikeTarget = _morganaPos + Vector2.up * 0.85f;
            SpawnMorganaBloodStrikeBeam(ritualCenter + Vector2.up * 0.45f, strikeTarget);

            int wispCount = Mathf.Clamp(sacrificedCount + 4, 5, 12);
            for (int i = 0; i < wispCount; i++)
            {
                Vector2 offset = UnityEngine.Random.insideUnitCircle * 1.1f;
                Color wCol = (i % 2 == 0) ? GameCatalog.Hex("#ff2a55") : GameCatalog.Hex("#fde047");
                _fx?.SpawnSoulWisp(ritualCenter + offset + Vector2.up * 0.4f, strikeTarget, wCol);
            }

            SpawnBurst(strikeTarget, 22, GameCatalog.Hex("#fde047"));
            SpawnBurst(strikeTarget, 16, GameCatalog.Hex("#c084fc"));
            SpawnParticle(strikeTarget, Vector2.zero, 0.70f, GameCatalog.Hex("#fde047"), ParticleKind.PerfectDodgeRing, 1.85f);
            TriggerShake(0.38f, 0.36f);
            _crimsonFlashAlpha = 0.42f;
            _audio?.Play("boss_hit");

            // Nettoie les orbes trop proches pour offrir une respiration apres un beau sacrifice
            for (int i = _morganaOrbs.Count - 1; i >= 0; i--)
            {
                if (_morganaOrbs[i]?.Go != null) Destroy(_morganaOrbs[i].Go);
                _morganaOrbs.RemoveAt(i);
            }

            string hitLabel = sealsBrokenNow >= 2
                ? CrimsonLoc.Pick("RITUEL CRITIQUE ! -2 SCEAUX", "CRITICAL RITUAL! -2 SEALS", "RITUAL CRITICO! -2 SELLOS")
                : CrimsonLoc.Pick("BOUCLIER FISSURE ! -1 SCEAU", "SHIELD CRACKED! -1 SEAL", "ESCUDO AGRIETADO! -1 SELLO");
            SpawnFloatLabel(_morganaPos + Vector2.up * 2.55f, hitLabel, GameCatalog.Hex("#fde047"));

            if (_morganaShieldSeals <= 0)
            {
                StartMorganaDefeatSequence();
                return;
            }

            // Mise a jour de la phase & replique de Morgana qui perd son sang-froid
            int prevPhase = _morganaDuelPhase;
            if (_morganaShieldSeals <= 1) _morganaDuelPhase = 3;
            else if (_morganaShieldSeals <= 3) _morganaDuelPhase = 2;

            if (_morganaDuelPhase == 3 && prevPhase < 3)
            {
                ShowMorganaDialogue(
                    CrimsonLoc.Pick(
                        "\"NON ! Si ce dernier sceau cede, le soleil mourra a jamais ! ARRETE !\"",
                        "\"NO! If this last seal falls, the sun dies forever! STOP!\"",
                        "\"NO! Si cae este ultimo sello, el sol morira para siempre! DETENTE!\""),
                    CrimsonLoc.Pick("PHASE III - ECLIPSE DESESPERE (1 SCEAU RESTANT)", "PHASE III - DESPERATE ECLIPSE (1 SEAL LEFT)", "FASE III - ECLIPSE DESESPERADO (1 SELLO)"),
                    5.2f,
                    true);
            }
            else if (_morganaDuelPhase == 2 && prevPhase < 2)
            {
                ShowMorganaDialogue(
                    CrimsonLoc.Pick(
                        "\"Mon bouclier...! Comment oses-tu retourner MA magie lunaire contre moi ?!\"",
                        "\"My shield...! How dare you turn MY lunar magic against me?!\"",
                        "\"Mi escudo...! Como te atreves a usar MI magia lunar contra mi?!\""),
                    CrimsonLoc.Pick("PHASE II - FUREUR LUNAIRE", "PHASE II - LUNAR FURY", "FASE II - FURIA LUNAR"),
                    4.8f,
                    true);
            }
            else
            {
                ShowMorganaDialogue(
                    CrimsonLoc.Pick(
                        "\"Tch... un coup de chance ! Mes sortileges vont te reduire en poussiere !\"",
                        "\"Tch... lucky strike! My spells will turn you to dust!\"",
                        "\"Tch... golpe de suerte! Mis hechizos te haran polvo!\""),
                    CrimsonLoc.Pick($"SCEAUX RESTANTS : {_morganaShieldSeals} / {MorganaShieldMaxSeals}", $"SEALS LEFT: {_morganaShieldSeals} / {MorganaShieldMaxSeals}", $"SELLOS RESTANTES: {_morganaShieldSeals} / {MorganaShieldMaxSeals}"),
                    3.8f,
                    true);
            }
        }

        private void StartMorganaDefeatSequence()
        {
            _morganaMode = MorganaMode.DuelDefeat;
            _morganaModeElapsed = 0f;
            ClearMorganaDuelHazards();
            ClearProjectiles();
            ClearHolyWaterZones();
            DestroyMorganaShieldCrystals();

            _audio?.Play("boss_defeat");
            _crimsonFlashAlpha = 0.68f;
            TriggerShake(0.55f, 0.50f);
            SpawnBurst(_morganaPos + Vector2.up * 0.9f, 30, GameCatalog.Hex("#fde047"));
            SpawnBurst(_morganaPos + Vector2.up * 0.8f, 24, GameCatalog.Hex("#c084fc"));
            SpawnParticle(_morganaPos, Vector2.zero, 1.4f, GameCatalog.Hex("#fde047"), ParticleKind.AscensionBeam, 1.9f);

            ShowMorganaDialogue(
                CrimsonLoc.Pick(
                    "\"Impossible... la Lune de Sang te repond a toi... NOOON !\"",
                    "\"Impossible... the Blood Moon answers to YOU... NOOO!\"",
                    "\"Imposible... la Luna de Sangre te responde a ti... NOOO!\""),
                CrimsonLoc.Pick("MORGANA VAINCUE - LA LUNE ETERNELLE S'EVEILLE !", "MORGANA DEFEATED - THE ETERNAL MOON AWAKENS!", "MORGANA DERROTADA - LA LUNA ETERNA DESPIERTA!"),
                4.2f,
                true);
        }
    }
}
