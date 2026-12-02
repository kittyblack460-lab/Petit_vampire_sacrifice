using System;
using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        private void SpawnSilverBolt(Vector2 origin, Vector2 dir, bool playSfx = true)
        {
            Vector2 norm = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector2.right;
            GameObject go = new GameObject("SilverBolt");
            go.transform.position = new Vector3(origin.x, origin.y, 0f);
            float ang = Mathf.Atan2(norm.y, norm.x) * Mathf.Rad2Deg;
            go.transform.rotation = Quaternion.Euler(0f, 0f, ang);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = PixelSpriteFactory.GetSilverBoltSprite();
            sr.sortingOrder = 5400;

            float boltSpeed = CrimsonBalance.CalcRankSilverBoltSpeed(CrimsonBalance.CalcVampireRank(_state));
            _projectiles.Add(new ProjectileEntity
            {
                Go = go,
                Sr = sr,
                Pos = origin,
                Vel = norm * boltSpeed,
                LifeLeft = 1.9f
            });
            if (playSfx) _audio.Play("hunter_alert");
        }

        private void UpdateProjectiles(float dt)
        {
            for (int i = _projectiles.Count - 1; i >= 0; i--)
            {
                ProjectileEntity p = _projectiles[i];
                p.LifeLeft -= dt;
                p.Pos += p.Vel * dt;

                if (p.LifeLeft <= 0f || IsPointBlocked(p.Pos.x, p.Pos.y, 0.22f))
                {
                    if (p.Go != null) Destroy(p.Go);
                    _projectiles.RemoveAt(i);
                    continue;
                }

                // L'aura sanctuaire de l'autel intercepte et desintegre les carreaux d'argent
                if (IsAltarSanctuaryActive() && Vector2.Distance(p.Pos, WorldConfig.AltarPos) <= WorldConfig.AltarSanctuaryRadius)
                {
                    TriggerAltarSanctuaryRepelFx(p.Pos, true);
                    if (p.Go != null) Destroy(p.Go);
                    _projectiles.RemoveAt(i);
                    continue;
                }

                p.Go.transform.position = new Vector3(p.Pos.x, p.Pos.y, 0f);

                float hitDist = _dashInvulnTimer > 0f ? 1.15f : 0.85f;
                if (!IsPlayerInTree() && !HasPostTreeDropInvuln()
                    && Vector2.Distance(p.Pos, _playerPos + Vector2.up * 0.35f) < hitDist)
                {
                    if (p.Go != null) Destroy(p.Go);
                    _projectiles.RemoveAt(i);

                    if (IsPlayerInAltarSanctuary())
                    {
                        TriggerAltarSanctuaryRepelFx(p.Pos, true);
                    }
                    else if (_dashInvulnTimer > 0f)
                    {
                        TriggerPerfectDodge(p.Pos, null);
                    }
                    else
                    {
                        TriggerDeath(EnemyKind.HunterElite, "silver_bolt");
                        return;
                    }
                }
            }
        }

        private void TriggerPerfectDodge(Vector2 fxPos, EnemyEntity enemy)
        {
            if (enemy != null)
            {
                if (enemy.PerfectDodgedThisDash) return;
                enemy.PerfectDodgedThisDash = true;
                enemy.StunTimer = Mathf.Max(enemy.StunTimer, 1.1f);
                enemy.TelegraphTimer = 0f;
                enemy.LungeActive = 0f;
                if (enemy.TelegraphSr != null) enemy.TelegraphSr.enabled = false;
            }

            _state.runPerfectDodges++;
            _state.lifetimePerfectDodges++;
            NotifyMissionEvent(MissionEventType.PerfectDodge, 1.0);
            NotifyMysteryChallengeProgress(false, true);
            if (_state.moonTimeLeft <= 0f)
            {
                _state.moonCharge = Mathf.Min(100f, _state.moonCharge + 15f);
                if (_state.moonCharge >= 100f)
                {
                    _state.moonCharge = 100f;
                    _state.moonTimeLeft = 18f;
                    _state.lifetimeBloodMoons++;
                    TelemetryOnBloodMoonStarted();
                    _audio.Play("moon");
                    ShowToast(CrimsonLoc.Pick("LUNE DE SANG (FRENESIE) ! x2 Sang & Vitesse, mais les Loups s'enragent (18s) !", "BLOOD MOON FRENZY! x2 Blood & Speed, but Werewolves go berserk (18s)!", "LUNA DE SANGRE (FRENESI)! x2 Sangre y Velocidad, pero los Lobos se enfurecen (18s)!"));
                    NotifyMissionEvent(MissionEventType.BloodMoonStarted, 1.0);
                }
            }

            double adrenaline = 1.0 + 0.20 * CrimsonBalance.GetMetaLevel(_state, "meta_adrenaline");
            double bounty = Math.Round(Math.Max(18.0, 22.0 * GetBloodMultiplier()) * adrenaline);
            _state.blood += bounty;
            _state.runBlood += bounty;
            _state.lifetimeBlood += bounty;
            if (_state.runBlood > _state.bestRunBlood)
                _state.bestRunBlood = _state.runBlood;

            SpawnParticle(fxPos, Vector2.zero, 0.48f, GameCatalog.Hex("#fde047"), ParticleKind.PerfectDodgeRing, 1.0f);
            _audio.Play("perfect_dodge");
            TriggerShake(0.14f, 0.16f);
            SpawnFloatLabel(_playerPos + Vector2.up * 1.55f, $"{T("ESQUIVE PARFAITE !")} +{GameCatalog.FormatNumber(bounty)}", GameCatalog.Hex("#fde047"));
        }

        private void TriggerBloodShieldBreak()
        {
            _state.bloodShieldsLeft = Math.Max(0, _state.bloodShieldsLeft - 1);
            TelemetryOnShieldBroken();
            _dashInvulnTimer = Mathf.Max(_dashInvulnTimer, 1.6f);
            _audio.Play("shield_break");
            TriggerShake(0.35f, 0.42f);
            _crimsonFlashAlpha = 0.55f;

            for (int i = 0; i < _enemies.Count; i++)
            {
                EnemyEntity other = _enemies[i];
                Vector2 away = other.Pos - _playerPos;
                float d = away.magnitude;
                if (d < 8f)
                {
                    other.StunTimer = Mathf.Max(other.StunTimer, 2.0f);
                    other.TelegraphTimer = 0f;
                    other.LungeActive = 0f;
                    if (other.TelegraphSr != null) other.TelegraphSr.enabled = false;

                    Vector2 pushDir = d > 0.01f ? away / d : Vector2.right;
                    float pushDist = Mathf.Lerp(3.8f, 1.4f, d / 8f);
                    Vector2 cand = other.Pos + pushDir * pushDist;
                    if (!IsPointBlocked(cand.x, other.Pos.y, 0.5f)) other.Pos.x = cand.x;
                    if (!IsPointBlocked(other.Pos.x, cand.y, 0.5f)) other.Pos.y = cand.y;
                }
            }

            for (int i = _projectiles.Count - 1; i >= 0; i--)
            {
                if (Vector2.Distance(_projectiles[i].Pos, _playerPos) < 8f)
                {
                    if (_projectiles[i].Go != null) Destroy(_projectiles[i].Go);
                    _projectiles.RemoveAt(i);
                }
            }

            SpawnParticle(_playerPos + Vector2.up * 0.45f, Vector2.zero, 0.55f, GameCatalog.Hex("#ff4563"), ParticleKind.PerfectDodgeRing, 1.35f);
            SpawnFloatLabel(_playerPos + Vector2.up * 1.7f, T("BOUCLIER DE SANG !"), GameCatalog.Hex("#ff8095"));
            ShowToast(CrimsonLoc.Pick(
                $"Bouclier de Sang brise ! ({_state.bloodShieldsLeft} restant(s))",
                $"Blood Shield shattered! ({_state.bloodShieldsLeft} left)",
                $"Escudo de Sangre roto! ({_state.bloodShieldsLeft} restante(s))"));
            UpdateBloodShieldVisual(0f);
        }
    }
}
