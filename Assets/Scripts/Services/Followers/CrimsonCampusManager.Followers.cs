using System;
using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // ETUDIANTES LIBRES & MEUTE 180 DEGRES (COEURS DANS LES YEUX)
        // =====================================================================
        private int _girlSpawnSeq;

        private void UpdateSpawning(float dt)
        {
            _spawnTimer -= dt;
            if (_spawnTimer <= 0f)
            {
                _spawnTimer = Mathf.Max(0.35f, 1.25f - _state.repParty * 0.07f);
                if (_roamingGirls.Count < GetMaxRoamingGirls())
                    SpawnRoamingGirl();
            }
        }

        private void SpawnRoamingGirl()
        {
            int myAllure = GetAllure();
            List<GirlArchetype> unlocked = new List<GirlArchetype>();
            GirlArchetype lockedNext = null;

            foreach (GirlArchetype g in GameCatalog.GirlTypes)
            {
                if (myAllure >= g.ReqAllure) unlocked.Add(g);
                else if (lockedNext == null || g.ReqAllure < lockedNext.ReqAllure) lockedNext = g;
            }
            unlocked.Sort((a, b) => a.ReqAllure != b.ReqAllure ? a.ReqAllure.CompareTo(b.ReqAllure) : a.Index.CompareTo(b.Index));

            GirlArchetype chosen;
            int lockedRoamingCount = 0;
            for (int i = 0; i < _roamingGirls.Count; i++)
            {
                if (_roamingGirls[i].Type != null && myAllure < _roamingGirls[i].Type.ReqAllure)
                    lockedRoamingCount++;
            }

            if (_girlSpawnSeq < 15 && unlocked.Count > 1)
            {
                // Ensure the opening campus crowd showcases every unlocked starter archetype (Etudiante, Pom-Pom, Geek, Gothique, Hipster)
                chosen = unlocked[_girlSpawnSeq % unlocked.Count];
            }
            else if (lockedNext != null && !IsTutorialSafePhase() && lockedRoamingCount < 2 && UnityEngine.Random.value < 0.12f)
            {
                chosen = lockedNext;
            }
            else
            {
                // Weight by ReqAllure tier so equal-tier starters (Etudiante & Pom-Pom Girl) spawn evenly
                float totalW = 0f;
                int tier = 0;
                int prevAllure = unlocked[0].ReqAllure;
                float[] weights = new float[unlocked.Count];
                for (int i = 0; i < unlocked.Count; i++)
                {
                    if (unlocked[i].ReqAllure > prevAllure)
                    {
                        tier++;
                        prevAllure = unlocked[i].ReqAllure;
                    }
                    weights[i] = Mathf.Pow(1.45f, tier);
                    totalW += weights[i];
                }

                float r = UnityEngine.Random.Range(0f, totalW);
                chosen = unlocked[0];
                for (int i = 0; i < unlocked.Count; i++)
                {
                    r -= weights[i];
                    if (r <= 0f) { chosen = unlocked[i]; break; }
                }
            }

            for (int tries = 0; tries < 25; tries++)
            {
                float x = UnityEngine.Random.Range(chosen.SpawnBox.xMin, chosen.SpawnBox.xMax);
                float y = UnityEngine.Random.Range(chosen.SpawnBox.yMin, chosen.SpawnBox.yMax);
                Vector2 p = new Vector2(x, y);
                if (!IsPointBlocked(x, y, 0.9f) && Vector2.Distance(p, _playerPos) > 6f)
                {
                    _roamingGirls.Add(CreateGirlEntity(chosen, p, false));
                    return;
                }
            }
        }

        private GirlEntity CreateGirlEntity(GirlArchetype type, Vector2 pos, bool following, int variant = -1)
        {
            int resolvedVariant = variant >= 0
                ? GirlDiversity.Wrap(variant, GirlDiversity.TotalVariantCount)
                : GirlDiversity.PickDiverseVariant(_girlSpawnSeq++);
            GameObject go = new GameObject("Girl_" + type.Id);
            go.transform.position = new Vector3(pos.x, pos.y, 0f);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = PixelSpriteFactory.GetGirlSprite(type, following, 0, 0, resolvedVariant);

            GameObject hGo = new GameObject("HeartIcon");
            hGo.transform.SetParent(go.transform);
            hGo.transform.localPosition = new Vector3(0f, 1.75f, 0f);
            SpriteRenderer hsr = hGo.AddComponent<SpriteRenderer>();
            hsr.sprite = PixelSpriteFactory.GetPixelHeartSprite(GameCatalog.Hex("#fb7185"));
            hsr.enabled = following;

            GameObject bgGo = new GameObject("CharmBg");
            bgGo.transform.SetParent(go.transform);
            bgGo.transform.localPosition = new Vector3(0f, 1.72f, 0f);
            bgGo.transform.localScale = new Vector3(1.1f, 0.18f, 1f);
            SpriteRenderer bgSr = bgGo.AddComponent<SpriteRenderer>();
            bgSr.sprite = PixelSpriteFactory.GetSolidRectSprite("bar_bg", 8, 8, GameCatalog.Hex("#1f0b2e"), 8f);
            bgSr.enabled = false;

            GameObject fillGo = new GameObject("CharmFill");
            fillGo.transform.SetParent(go.transform);
            fillGo.transform.localPosition = new Vector3(0f, 1.72f, 0f);
            fillGo.transform.localScale = new Vector3(1.0f, 0.12f, 1f);
            SpriteRenderer fillSr = fillGo.AddComponent<SpriteRenderer>();
            fillSr.sprite = PixelSpriteFactory.GetSolidRectSprite("bar_fill", 8, 8, GameCatalog.Hex("#f43f5e"), 8f);
            fillSr.enabled = false;

            return new GirlEntity
            {
                Type = type,
                Go = go,
                Sr = sr,
                HeartIndicatorSr = hsr,
                BarBgSr = bgSr,
                BarFillSr = fillSr,
                Pos = pos,
                WanderTimer = UnityEngine.Random.Range(0.5f, 2.2f),
                Following = following,
                Seed = UnityEngine.Random.Range(0f, 100f),
                Variant = resolvedVariant
            };
        }

        private void UpdateRoamingGirls(float dt)
        {
            float auraR = GetCharmAuraRadius();
            int myAllure = GetAllure();
            float charmSpeed = GetCharmSpeedMult();

            for (int i = _roamingGirls.Count - 1; i >= 0; i--)
            {
                GirlEntity g = _roamingGirls[i];
                if (UpdatePanickedRoamingGirl(g, dt))
                    continue;
                float dist = Vector2.Distance(g.Pos, _playerPos);
                bool lockedByAllure = g.Type != null && myAllure < g.Type.ReqAllure;
                bool canWoo = !lockedByAllure && !IsPlayerInTree();

                if (g.LockedFeedbackCooldown > 0f)
                    g.LockedFeedbackCooldown = Mathf.Max(0f, g.LockedFeedbackCooldown - dt);

                if (lockedByAllure && !IsPlayerInTree() && dist <= auraR && g.LockedFeedbackCooldown <= 0f)
                {
                    g.LockedFeedbackCooldown = 2.6f;
                    NotifyLockedGirlAttempt(g, myAllure);
                }

                if (canWoo && dist <= auraR)
                {
                    g.Moving = false;
                    g.CharmProgress += (dt / g.Type.CharmTime) * charmSpeed;
                    if (UnityEngine.Random.value < dt * 5f)
                        SpawnParticle(g.Pos + new Vector2(UnityEngine.Random.Range(-0.35f, 0.35f), 0.9f), new Vector2(0f, 1.4f), 0.55f, GameCatalog.Hex("#fda4af"), ParticleKind.Heart, 0.6f);
                    if (UnityEngine.Random.value < dt * 7f)
                        _fx?.SpawnCharmSparkle(g.Pos + new Vector2(UnityEngine.Random.Range(-0.4f, 0.4f), UnityEngine.Random.Range(0.4f, 1.3f)));

                    if (g.CharmProgress >= 1f)
                    {
                        CollectGirl(g, i);
                        continue;
                    }
                }
                else
                {
                    if (g.CharmProgress > 0f)
                        g.CharmProgress = Mathf.Max(0f, g.CharmProgress - dt * 0.35f);

                    g.WanderTimer -= dt;
                    if (g.WanderTimer <= 0f)
                    {
                        g.WanderTimer = UnityEngine.Random.Range(1.2f, 3.4f);
                        if (UnityEngine.Random.value < 0.35f) g.Vel = Vector2.zero;
                        else
                        {
                            float ang = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                            g.Vel = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * 1.7f;
                        }
                    }

                    Vector2 next = g.Pos + g.Vel * dt;
                    if (!IsPointBlocked(next.x, next.y, 0.8f))
                    {
                        g.Pos = next;
                        g.Moving = g.Vel.magnitude > 0.1f;
                        if (g.Moving)
                        {
                            g.WalkTimer += dt * 7f;
                            g.Frame = Mathf.FloorToInt(g.WalkTimer) % 4;
                            g.Dir = Mathf.Abs(g.Vel.x) > Mathf.Abs(g.Vel.y) ? (g.Vel.x > 0 ? 3 : 2) : (g.Vel.y > 0 ? 1 : 0);
                        }
                    }
                    else
                    {
                        g.Vel = -g.Vel;
                    }
                }

                g.Go.transform.position = new Vector3(g.Pos.x, g.Pos.y, 0f);
                if (g.CharmProgress > 0.01f)
                {
                    float bob = Mathf.Sin(Time.time * 12f + g.Seed) * 0.05f;
                    g.Go.transform.localScale = new Vector3(1f - bob * 0.5f, 1f + bob, 1f);
                }
                else
                {
                    g.Go.transform.localScale = Vector3.one;
                }
                int order = Mathf.RoundToInt(-g.Pos.y * 100f);
                g.Sr.sortingOrder = order;
                g.Sr.sprite = PixelSpriteFactory.GetGirlSprite(g.Type, false, g.Dir, g.Moving ? g.Frame : 0, g.Variant);
                g.Sr.color = lockedByAllure ? new Color(0.76f, 0.70f, 0.86f, 0.94f) : Color.white;

                bool showBar = g.CharmProgress > 0.01f;
                g.BarBgSr.enabled = showBar;
                g.BarFillSr.enabled = showBar;
                if (showBar)
                {
                    g.BarBgSr.sortingOrder = order + 50;
                    g.BarFillSr.sortingOrder = order + 51;
                    g.BarFillSr.transform.localScale = new Vector3(Mathf.Clamp01(g.CharmProgress), 0.12f, 1f);
                }
            }
        }

        private void NotifyLockedGirlAttempt(GirlEntity g, int myAllure)
        {
            if (g == null || g.Type == null) return;
            int req = g.Type.ReqAllure;
            string label = CrimsonLoc.Pick(
                $"CHARME {req} REQUIS ({myAllure}/{req})",
                $"CHARM {req} REQ. ({myAllure}/{req})",
                $"ENCANTO {req} REQ. ({myAllure}/{req})");
            SpawnFloatLabel(g.Pos + Vector2.up * 1.55f, label, GameCatalog.Hex("#f2cc72"));
            _audio?.Play("click");
        }

    }
}
