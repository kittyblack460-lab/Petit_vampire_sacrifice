using System;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        private void SpawnSolarPillarWave(int count)
        {
            for (int i = 0; i < count; i++)
            {
                Vector2 pos = _playerPos;
                if (i == 0)
                {
                    pos = _playerPos;
                }
                else
                {
                    bool found = false;
                    for (int tries = 0; tries < 20; tries++)
                    {
                        float ang = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                        float rad = UnityEngine.Random.Range(3.2f, 8.5f);
                        Vector2 cand = _playerPos + new Vector2(Mathf.Cos(ang) * rad, Mathf.Sin(ang) * rad);
                        if (!IsPointBlocked(cand.x, cand.y, 0.6f))
                        {
                            pos = cand;
                            found = true;
                            break;
                        }
                    }
                    if (!found) pos = WorldConfig.AltarPos + UnityEngine.Random.insideUnitCircle * 6f;
                }

                GameObject go = new GameObject("BossSolarPillar");
                go.transform.position = new Vector3(pos.x, pos.y, 0f);
                go.transform.localScale = Vector3.one * 1.4f;
                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = BossMysterySpriteAtlas.GetSolarPillarTelegraphSprite();
                sr.color = new Color(1f, 0.78f, 0.30f, 0.78f);
                sr.sortingOrder = -9940;

                _bossHazards.Add(new BossHazard
                {
                    Kind = BossHazardKind.SolarPillar,
                    Go = go,
                    Sr = sr,
                    Pos = pos,
                    Elapsed = 0f,
                    WarningDuration = 1.15f,
                    ActiveDuration = 0.42f,
                    MaxRadius = 2.15f,
                    BurstTriggered = false,
                    HitPlayer = false
                });
            }
        }

        private void SpawnBossShockwave(Vector2 center, float maxRadius, Color color)
        {
            GameObject go = new GameObject("BossShockwaveRing");
            go.transform.position = new Vector3(center.x, center.y, 0f);
            go.transform.localScale = Vector3.one * 0.8f;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = PixelSpriteFactory.GetRingSprite("boss_shockwave_" + _bossSealIndex, 64, Color.clear, color, 4f);
            sr.color = color;
            sr.sortingOrder = 5150;

            _bossHazards.Add(new BossHazard
            {
                Kind = BossHazardKind.ShockwaveRing,
                Go = go,
                Sr = sr,
                Pos = center,
                Elapsed = 0f,
                WarningDuration = 0f,
                ActiveDuration = 0.85f,
                MaxRadius = maxRadius,
                BurstTriggered = true,
                HitPlayer = false
            });

            TriggerShake(0.18f, 0.22f);
            SpawnBurst(center + Vector2.up * 0.3f, 8, color);
        }

        private void SpawnBossProjectile(Vector2 origin, Vector2 dir, float speed, float life, bool useSolarBeam, bool spinOrb, Color tint)
        {
            Vector2 norm = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector2.right;
            GameObject go = new GameObject("BossProjectile");
            go.transform.position = new Vector3(origin.x, origin.y, 0f);
            if (!spinOrb)
            {
                float ang = Mathf.Atan2(norm.y, norm.x) * Mathf.Rad2Deg;
                go.transform.rotation = Quaternion.Euler(0f, 0f, ang);
            }

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            if (useSolarBeam)
            {
                sr.sprite = BossMysterySpriteAtlas.GetSolarBeamSprite();
                go.transform.localScale = Vector3.one * 1.15f;
            }
            else if (spinOrb)
            {
                sr.sprite = PixelSpriteFactory.GetRingSprite("boss_orb_" + _bossSealIndex, 24, tint, Color.white, 2.5f);
                go.transform.localScale = Vector3.one * 0.48f;
            }
            else
            {
                sr.sprite = PixelSpriteFactory.GetSilverBoltSprite();
                go.transform.localScale = Vector3.one * 1.15f;
            }
            sr.color = tint;
            sr.sortingOrder = 5420;

            _bossProjectiles.Add(new BossProjectile
            {
                Go = go,
                Sr = sr,
                Pos = origin,
                Vel = norm * speed,
                LifeLeft = life,
                HitRadius = useSolarBeam ? 0.62f : 0.48f,
                Spin = spinOrb
            });
        }

        private void UpdateBossProjectiles(float bossDt)
        {
            Vector2 playerCenter = _playerPos + Vector2.up * 0.35f;
            for (int i = _bossProjectiles.Count - 1; i >= 0; i--)
            {
                BossProjectile p = _bossProjectiles[i];
                if (p == null || p.Go == null)
                {
                    _bossProjectiles.RemoveAt(i);
                    continue;
                }

                p.LifeLeft -= bossDt;
                p.Pos += p.Vel * bossDt;

                if (p.LifeLeft <= 0f || IsPointBlocked(p.Pos.x, p.Pos.y, 0.22f))
                {
                    Destroy(p.Go);
                    _bossProjectiles.RemoveAt(i);
                    continue;
                }

                p.Go.transform.position = new Vector3(p.Pos.x, p.Pos.y, 0f);
                if (p.Spin) p.Go.transform.Rotate(0f, 0f, bossDt * 320f);

                float hitDist = (_dashInvulnTimer > 0f ? 0.75f : 0.48f) + p.HitRadius;
                if (Vector2.Distance(p.Pos, playerCenter) < hitDist)
                {
                    Vector2 hitPos = p.Pos;
                    Destroy(p.Go);
                    _bossProjectiles.RemoveAt(i);

                    HandleBossThreatHitPlayer(hitPos, false, true);
                    if (!_bossActive || _isDead) return;
                }
            }
        }

        private void UpdateBossHazards(float bossDt)
        {
            for (int i = _bossHazards.Count - 1; i >= 0; i--)
            {
                BossHazard h = _bossHazards[i];
                if (h == null || h.Go == null)
                {
                    _bossHazards.RemoveAt(i);
                    continue;
                }

                h.Elapsed += bossDt;

                if (h.Kind == BossHazardKind.SolarPillar)
                {
                    if (!h.BurstTriggered)
                    {
                        float warnT = Mathf.Clamp01(h.Elapsed / Mathf.Max(0.05f, h.WarningDuration));
                        h.Go.transform.Rotate(0f, 0f, bossDt * Mathf.Lerp(40f, 220f, warnT));
                        float s = Mathf.Lerp(1.25f, 1.48f, warnT) + Mathf.Sin(Time.time * 24f) * 0.06f * warnT;
                        h.Go.transform.localScale = Vector3.one * s;
                        if (h.Sr != null)
                        {
                            Color warnCol = Color.Lerp(GameCatalog.Hex("#f59e0b"), GameCatalog.Hex("#ff3855"), warnT);
                            warnCol.a = Mathf.Lerp(0.48f, 0.96f, warnT);
                            h.Sr.color = warnCol;
                        }

                        if (h.Elapsed >= h.WarningDuration)
                        {
                            h.BurstTriggered = true;
                            _audio?.Play("boss_hit");
                            TriggerShake(0.14f, 0.16f);
                            SpawnParticle(h.Pos, Vector2.zero, 0.44f, GameCatalog.Hex("#fde047"), ParticleKind.AscensionBeam, 1.35f);
                            SpawnBurst(h.Pos + Vector2.up * 0.4f, 8, GameCatalog.Hex("#fbbf24"));
                            if (h.Sr != null) h.Sr.sortingOrder = 5160;
                        }
                    }
                    else
                    {
                        float activeElapsed = h.Elapsed - h.WarningDuration;
                        float actT = Mathf.Clamp01(activeElapsed / Mathf.Max(0.05f, h.ActiveDuration));
                        h.Go.transform.localScale = Vector3.one * Mathf.Lerp(1.50f, 1.85f, actT);
                        if (h.Sr != null)
                            h.Sr.color = new Color(1f, 0.95f, 0.72f, 1f - actT);

                        // Fenetre d'impact de la colonne solaire
                        if (!h.HitPlayer && activeElapsed <= 0.26f)
                        {
                            float hitR = _dashInvulnTimer > 0f ? h.MaxRadius + 0.35f : h.MaxRadius;
                            if (Vector2.Distance(_playerPos, h.Pos) <= hitR)
                            {
                                h.HitPlayer = true;
                                HandleBossThreatHitPlayer(h.Pos + Vector2.up * 0.5f, false, false);
                                if (!_bossActive || _isDead) return;
                            }
                        }

                        if (activeElapsed >= h.ActiveDuration)
                        {
                            Destroy(h.Go);
                            _bossHazards.RemoveAt(i);
                        }
                    }
                }
                else // ShockwaveRing (Fenrir)
                {
                    float t = Mathf.Clamp01(h.Elapsed / Mathf.Max(0.05f, h.ActiveDuration));
                    float curRadius = Mathf.Lerp(0.8f, h.MaxRadius, t);
                    h.Go.transform.localScale = Vector3.one * curRadius;
                    if (h.Sr != null)
                    {
                        Color c = _bossDef != null ? _bossDef.AuraColor : GameCatalog.Hex("#f97316");
                        c.a = Mathf.Clamp01(1f - t * 0.95f);
                        h.Sr.color = c;
                    }

                    if (!h.HitPlayer && t < 0.90f)
                    {
                        float dPlayer = Vector2.Distance(_playerPos, h.Pos);
                        float ringBand = _dashInvulnTimer > 0f ? 0.95f : 0.62f;
                        if (Mathf.Abs(dPlayer - curRadius) <= ringBand)
                        {
                            h.HitPlayer = true;
                            HandleBossThreatHitPlayer(_playerPos + Vector2.up * 0.4f, false, false);
                            if (!_bossActive || _isDead) return;
                        }
                    }

                    if (t >= 1f)
                    {
                        Destroy(h.Go);
                        _bossHazards.RemoveAt(i);
                    }
                }
            }
        }

        private void HandleBossThreatHitPlayer(Vector2 hitPos, bool isBossBody, bool isProjectile)
        {
            if (!_bossActive || _isDead) return;

            if (_dashInvulnTimer > 0f)
            {
                if (isBossBody)
                {
                    if (_bossDodgedThisDash) return;
                    _bossDodgedThisDash = true;
                }

                float pct = isProjectile ? 0.08f : 0.16f;
                int dmg = Math.Max(1, Mathf.RoundToInt(_bossMaxHp * pct));

                _bossStunTimer = Mathf.Max(_bossStunTimer, 1.35f);
                _bossTelegraphTimer = 0f;
                _bossLungeTimer = 0f;
                _bossLungeChainLeft = 0;
                _bossSpiralShotsLeft = 0;
                _bossPendingAction = BossPendingAction.None;
                if (_bossTelegraphSr != null) _bossTelegraphSr.enabled = false;

                if (_state != null)
                {
                    _state.runPerfectDodges++;
                    _state.lifetimePerfectDodges++;
                }

                SpawnParticle(hitPos, Vector2.zero, 0.52f, GameCatalog.Hex("#fde047"), ParticleKind.PerfectDodgeRing, 1.15f);
                SpawnFloatLabel(_bossWorldPos + Vector2.up * 2.0f, CrimsonLoc.Pick6("ESQUIVE !", "DODGE!", "ESQUIVE!", "AUSGEWICHEN!", "SCHIVATA!", "ESQUIVA!") + $" -{dmg} HP", GameCatalog.Hex("#fde047"));
                _audio?.Play("boss_hit");
                _audio?.Play("perfect_dodge");
                NotifyMissionEvent(MissionEventType.PerfectDodge, 1);

                DamageBoss(dmg);
                return;
            }

            if (IsGodModeActive())
            {
                TriggerGodModeBlockFx(hitPos);
                return;
            }

            // Mort face au Boss : sang de La Lune Eternelle 100% intact
            string bossName = _bossDef != null ? T(_bossDef.Name) : CrimsonLoc.Pick("Le Gardien du Sceau", "The Seal Guardian", "El Guardian del Sello");
            Vector2 bossPos = _bossWorldPos;
            ClearBossEntities();
            TriggerDeath(EnemyKind.HunterElite, "boss", bossName, bossPos);
            _deathReason = CrimsonLoc.Pick6(
                $"{bossName} vous a terrasse ! Votre sang offert a La Lune Eternelle est 100% en securite. Revenez le defier !",
                $"{bossName} defeated you! Your blood offered to The Eternal Moon is 100% safe. Come back and challenge them!",
                $"{bossName} te derroto! Tu sangre ofrecida a La Luna Eterna esta 100% segura. Vuelve a desafiarlo!",
                $"{bossName} hat dich besiegt! Dein dem Ewigen Mond geopfertes Blut ist 100% sicher. Komm zuruck und fordere erneut heraus!",
                $"{bossName} ti ha sconfitto! Il Sangue offerto alla Luna Eterna e al sicuro al 100%. Torna a sfidarlo!",
                $"{bossName} derrotou voce! O Sangue oferecido a Lua Eterna esta 100% seguro. Volte para um novo desafio!");
        }

        private void DamageBoss(int amount)
        {
            if (!_bossActive || _bossDef == null || amount <= 0) return;

            _bossHp = Math.Max(0, _bossHp - amount);
            _bossHitFlashTimer = 0.18f;
            TriggerShake(0.18f, 0.22f);
            SpawnBurst(_bossWorldPos + Vector2.up * 0.8f, 6, GameCatalog.Hex("#fde047"));

            // Declenchement de la Phase II a <= 50% HP
            if (!_bossPhase2 && _bossHp > 0 && _bossHp <= _bossMaxHp * 0.5f)
            {
                _bossPhase2 = true;
                _bossPhaseBannerTimer = 2.6f;
                _crimsonFlashAlpha = 0.44f;
                TriggerShake(0.40f, 0.42f);
                _audio?.Play("boss_spawn");
                SpawnParticle(_bossWorldPos + Vector2.up * 0.6f, Vector2.zero, 0.65f, GameCatalog.Hex("#ef1d42"), ParticleKind.PerfectDodgeRing, 1.8f);
                SpawnBurst(_bossWorldPos + Vector2.up * 0.9f, 16, _bossDef.AuraColor);
                SpawnFloatLabel(_bossWorldPos + Vector2.up * 2.4f, CrimsonLoc.Pick6("PHASE II !", "PHASE II!", "FASE II!", "PHASE II!", "FASE II!", "FASE II!"), GameCatalog.Hex("#ff4563"));
                ShowToast(CrimsonLoc.Pick6(
                    $"PHASE II ! {T(_bossDef.Name)} accelere ses attaques !",
                    $"PHASE II! {T(_bossDef.Name)} speeds up attacks!",
                    $"FASE II! {T(_bossDef.Name)} acelera sus ataques!",
                    $"PHASE II! {T(_bossDef.Name)} greift schneller an!",
                    $"FASE II! {T(_bossDef.Name)} accelera gli attacchi!",
                    $"FASE II! {T(_bossDef.Name)} acelera os ataques!"));

                // Boss 4 (Avatar de l'Aube) : 3 Runes simultanees en Phase II
                if (_bossSealIndex == 4 && _bossRunes.Count < 3)
                    SpawnBossArenaRune();
            }

            if (_bossHp <= 0)
            {
                int defeatedSeal = _bossSealIndex;
                Vector2 defeatPos = _bossWorldPos;
                Color auraCol = _bossDef.AuraColor;
                string bossName = _bossDef.Name;

                SpawnBurst(defeatPos + Vector2.up * 0.8f, 22, auraCol);
                SpawnBurst(defeatPos + Vector2.up * 0.8f, 14, GameCatalog.Hex("#fde047"));
                SpawnParticle(defeatPos + Vector2.up * 0.6f, Vector2.zero, 0.75f, GameCatalog.Hex("#fde047"), ParticleKind.PerfectDodgeRing, 2.2f);
                SpawnParticle(defeatPos + Vector2.up * 0.6f, Vector2.zero, 0.85f, auraCol, ParticleKind.AscensionBeam, 1.6f);
                SpawnFloatLabel(defeatPos + Vector2.up * 2.2f, bossName.ToUpperInvariant() + CrimsonLoc.Pick6(" VAINCU !", " DEFEATED!", " DERROTADO!", " BESIEGT!", " SCONFITTO!", " DERROTADO!"), GameCatalog.Hex("#f2cc72"));
                TriggerShake(0.55f, 0.50f);
                _crimsonFlashAlpha = 0.55f;
                _audio?.Play("boss_defeat");

                ClearBossEntities();
                OnSealBossDefeated(defeatedSeal);
            }
        }
    }
}
