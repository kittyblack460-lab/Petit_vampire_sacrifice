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
                _spawnTimer = CrimsonBalance.CalcGirlSpawnInterval(_state);
                int maxGirls = GetMaxRoamingGirls();
                if (_roamingGirls.Count < maxGirls)
                {
                    SpawnRoamingGirl();
                    float extraChance = CrimsonBalance.CalcGirlExtraSpawnChance(_state);
                    if (extraChance > 0f && _roamingGirls.Count < maxGirls && UnityEngine.Random.value < extraChance)
                        SpawnRoamingGirl();
                }
            }
            EnsureTeddyBearGirlOnMap(dt);
            UpdateGirlCliques(dt);
        }

        private void SpawnRoamingGirl(GirlArchetype forcedType = null)
        {
            GirlArchetype chosen = forcedType;
            if (chosen == null)
            {
                int myAllure = GetAllure();
                List<GirlArchetype> unlocked = new List<GirlArchetype>();

                foreach (GirlArchetype g in GameCatalog.GirlTypes)
                {
                    if (myAllure >= g.ReqAllure) unlocked.Add(g);
                }
                if (unlocked.Count == 0 && GameCatalog.GirlTypes.Length > 0)
                    unlocked.Add(GameCatalog.GirlTypes[0]);
                unlocked.Sort((a, b) => a.ReqAllure != b.ReqAllure ? a.ReqAllure.CompareTo(b.ReqAllure) : a.Index.CompareTo(b.Index));

                if (_girlSpawnSeq < 15 && unlocked.Count > 1)
                {
                    // Ensure the opening campus crowd showcases every unlocked starter archetype (Etudiante, Pom-Pom, Geek, Gothique, Hipster)
                    chosen = unlocked[_girlSpawnSeq % unlocked.Count];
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
                        weights[i] = Mathf.Pow(1.35f, tier);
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
            }

            if (chosen == null) return;

            if (IsMorganaDuelActive() && TryFindMorganaArenaGirlSpawnPos(out Vector2 arenaPos))
            {
                _roamingGirls.Add(CreateGirlEntity(chosen, arenaPos, false));
                return;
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

        private void NotifyNewGirlArchetypesUnlocked(int prevAllure)
        {
            int newAllure = GetAllure();
            if (newAllure <= prevAllure) return;

            for (int i = 0; i < GameCatalog.GirlTypes.Length; i++)
            {
                GirlArchetype g = GameCatalog.GirlTypes[i];
                if (g.ReqAllure > prevAllure && g.ReqAllure <= newAllure)
                {
                    if (_roamingGirls.Count < GetMaxRoamingGirls() + 2)
                        SpawnRoamingGirl(g);
                    ShowToast(CrimsonLoc.Pick(
                        $"Nouvelles etudiantes sur le campus : {g.Name} !",
                        $"New students on campus: {T(g.Name)}!",
                        $"Nuevas estudiantes en el campus: {T(g.Name)}!"));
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

        private void UpdateRoamingGirls(float dt, float charmDt = -1f)
        {
            float effectiveCharmDt = charmDt >= 0f ? charmDt : dt;
            bool slowMoActive = IsSlowMoSuperActive();
            float auraR = GetCharmAuraRadius();
            float charmSpeed = GetCharmSpeedMult();
            float attractSpeed = CrimsonBalance.CalcGirlAttractionSpeed(_state);
            bool attractActive = attractSpeed > 0.01f && !IsPlayerInTree() && !_isDead;

            for (int i = _roamingGirls.Count - 1; i >= 0; i--)
            {
                GirlEntity g = _roamingGirls[i];
                if (UpdatePanickedRoamingGirl(g, dt))
                    continue;
                float dist = Vector2.Distance(g.Pos, _playerPos);
                bool canWoo = !IsPlayerInTree();

                if (canWoo && dist <= auraR)
                {
                    g.Moving = false;
                    float effectiveCharmTime = g.Type.CharmTime * (g.IsTeddyBearGirl ? TeddyCharmTimeMultiplier : 1f);
                    float effectiveCharmSpeed = g.IsTeddyBearGirl ? Mathf.Min(1f, charmSpeed) : charmSpeed;
                    g.CharmProgress += (effectiveCharmDt / effectiveCharmTime) * effectiveCharmSpeed;
                    if (UnityEngine.Random.value < effectiveCharmDt * 5f)
                        SpawnParticle(g.Pos + new Vector2(UnityEngine.Random.Range(-0.35f, 0.35f), 0.9f), new Vector2(0f, 1.4f), 0.55f, g.IsTeddyBearGirl ? GameCatalog.Hex("#c026d3") : GameCatalog.Hex("#fda4af"), ParticleKind.Heart, 0.6f);
                    if (UnityEngine.Random.value < effectiveCharmDt * 7f)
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
                    {
                        float decay = g.IsTeddyBearGirl ? TeddyCharmDecayRate : 0.20f;
                        g.CharmProgress = Mathf.Max(0f, g.CharmProgress - dt * decay);
                    }

                    if (attractActive)
                    {
                        MoveAttractedRoamingGirl(g, i, dist, auraR, attractSpeed, dt);
                    }
                    else
                    {
                        bool cliqueCohesive = false;
                        if (g.HasCliqueAnchor)
                        {
                            g.CliqueCohesionLeft -= dt;
                            if (g.CliqueCohesionLeft <= 0f)
                            {
                                g.HasCliqueAnchor = false;
                                g.CliqueCohesionLeft = 0f;
                            }
                            else
                            {
                                cliqueCohesive = true;
                            }
                        }

                        g.WanderTimer -= dt;
                        if (g.WanderTimer <= 0f)
                        {
                            g.WanderTimer = cliqueCohesive
                                ? UnityEngine.Random.Range(1.0f, 2.6f)
                                : UnityEngine.Random.Range(1.2f, 3.4f);

                            Vector2 toAnchor = cliqueCohesive ? (g.CliqueAnchor - g.Pos) : Vector2.zero;
                            float distAnchor = cliqueCohesive ? toAnchor.magnitude : 0f;
                            if (cliqueCohesive && distAnchor > CliqueCohesionRadius)
                            {
                                Vector2 backDir = RotateVec2(toAnchor / distAnchor, UnityEngine.Random.Range(-28f, 28f)).normalized;
                                g.Vel = backDir * 1.6f;
                            }
                            else if (UnityEngine.Random.value < (cliqueCohesive ? 0.50f : 0.35f))
                            {
                                g.Vel = Vector2.zero;
                            }
                            else
                            {
                                float ang = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                                Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                                if (cliqueCohesive && distAnchor > CliqueCohesionRadius * 0.65f)
                                    dir = (dir * 0.45f + (toAnchor / Mathf.Max(0.001f, distAnchor)) * 0.55f).normalized;
                                g.Vel = dir * (cliqueCohesive ? 1.35f : 1.7f);
                            }
                        }

                        float spd = g.Vel.magnitude;
                        if (spd > 0.1f)
                        {
                            Vector2 moveDir = g.Vel / spd;
                            MoveEntityWithSlide(ref g.Pos, moveDir, spd, dt, 0.6f, out bool movedAny);
                            if (movedAny)
                            {
                                g.Moving = true;
                                g.WalkTimer += dt * 7f;
                                g.Frame = Mathf.FloorToInt(g.WalkTimer) % 4;
                                g.Dir = Mathf.Abs(g.Vel.x) > Mathf.Abs(g.Vel.y) ? (g.Vel.x > 0 ? 3 : 2) : (g.Vel.y > 0 ? 1 : 0);
                            }
                            else
                            {
                                g.Moving = false;
                                g.Vel = RotateVec2(-moveDir, UnityEngine.Random.Range(-45f, 45f)).normalized * spd;
                            }
                        }
                        else
                        {
                            g.Moving = false;
                        }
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
                g.Sr.color = slowMoActive ? Color.Lerp(Color.white, new Color(1.0f, 0.88f, 0.54f, 1f), 0.32f) : Color.white;

                bool showBar = g.CharmProgress > 0.01f;
                g.BarBgSr.enabled = showBar;
                g.BarFillSr.enabled = showBar;
                if (showBar)
                {
                    g.BarBgSr.sortingOrder = order + 50;
                    g.BarFillSr.sortingOrder = order + 51;
                    g.BarFillSr.transform.localScale = new Vector3(Mathf.Clamp01(g.CharmProgress), 0.12f, 1f);
                    g.BarFillSr.color = g.IsTeddyBearGirl
                        ? Color.Lerp(GameCatalog.Hex("#9333ea"), GameCatalog.Hex("#be123c"), Mathf.Clamp01(g.CharmProgress))
                        : Color.white;
                }
                if (g.IsTeddyBearGirl)
                    UpdateTeddyBearIndicatorVisual(g, order, dt);
            }
        }

        private void MoveAttractedRoamingGirl(GirlEntity g, int selfIndex, float dist, float auraR, float attractSpeed, float dt)
        {
            Vector2 toPlayer = _playerPos - g.Pos;
            if (toPlayer.sqrMagnitude < 0.0001f)
            {
                g.Moving = false;
                g.Vel = Vector2.zero;
                return;
            }

            Vector2 dirToPlayer = toPlayer / Mathf.Max(0.0001f, dist);

            // Legere ondulation naturelle de loin pour un deplacement fluide vers le vampire
            Vector2 moveDir = dirToPlayer;
            if (dist > auraR + 1.8f)
            {
                float swayDeg = Mathf.Sin(Time.time * 1.15f + g.Seed) * 14f;
                moveDir = RotateVec2(dirToPlayer, swayDeg);
            }

            // Douce separation entre etudiantes attirees pour eviter qu'elles ne s'empilent
            Vector2 sep = Vector2.zero;
            for (int j = 0; j < _roamingGirls.Count; j++)
            {
                if (j == selfIndex) continue;
                Vector2 diff = g.Pos - _roamingGirls[j].Pos;
                float sqr = diff.sqrMagnitude;
                if (sqr > 0.0004f && sqr < 0.64f)
                {
                    float d = Mathf.Sqrt(sqr);
                    sep += (diff / d) * ((0.80f - d) * 0.55f);
                }
            }

            Vector2 desired = moveDir + sep;
            if (desired.sqrMagnitude > 0.001f)
                moveDir = desired.normalized;

            Vector2 prevPos = g.Pos;
            float step = attractSpeed * dt;
            float nx = g.Pos.x + moveDir.x * step;
            float ny = g.Pos.y + moveDir.y * step;
            bool movedX = false;
            bool movedY = false;

            if (!IsPointBlocked(nx, g.Pos.y, 0.6f)) { g.Pos.x = nx; movedX = true; }
            if (!IsPointBlocked(g.Pos.x, ny, 0.6f)) { g.Pos.y = ny; movedY = true; }

            // Contournement doux si un batiment ou un arbre bloque le chemin direct
            if (!movedX || !movedY)
            {
                float side = ((int)g.Seed % 2 == 0) ? 1f : -1f;
                Vector2 tangent = new Vector2(-dirToPlayer.y * side, dirToPlayer.x * side);
                if (!movedX && !movedY)
                {
                    float tx = g.Pos.x + tangent.x * step;
                    float ty = g.Pos.y + tangent.y * step;
                    if (!IsPointBlocked(tx, g.Pos.y, 0.6f)) { g.Pos.x = tx; movedX = true; }
                    if (!IsPointBlocked(g.Pos.x, ty, 0.6f)) { g.Pos.y = ty; movedY = true; }
                    if (!movedX && !movedY)
                    {
                        tangent = -tangent;
                        tx = g.Pos.x + tangent.x * step;
                        ty = g.Pos.y + tangent.y * step;
                        if (!IsPointBlocked(tx, g.Pos.y, 0.6f)) { g.Pos.x = tx; movedX = true; }
                        if (!IsPointBlocked(g.Pos.x, ty, 0.6f)) { g.Pos.y = ty; movedY = true; }
                    }
                }
                else if (!movedX && Mathf.Abs(dirToPlayer.x) > 0.15f)
                {
                    float sy = g.Pos.y + (Mathf.Abs(dirToPlayer.y) > 0.1f ? Mathf.Sign(dirToPlayer.y) : side) * step * 0.7f;
                    if (!IsPointBlocked(g.Pos.x, sy, 0.6f)) { g.Pos.y = sy; movedY = true; }
                }
                else if (!movedY && Mathf.Abs(dirToPlayer.y) > 0.15f)
                {
                    float sx = g.Pos.x + (Mathf.Abs(dirToPlayer.x) > 0.1f ? Mathf.Sign(dirToPlayer.x) : side) * step * 0.7f;
                    if (!IsPointBlocked(sx, g.Pos.y, 0.6f)) { g.Pos.x = sx; movedX = true; }
                }
            }

            Vector2 actualDelta = g.Pos - prevPos;
            bool moved = actualDelta.sqrMagnitude > 0.000001f;
            g.Vel = moved && dt > 0.0001f ? (actualDelta / dt) : Vector2.zero;
            g.Moving = moved;
            if (moved)
            {
                g.WalkTimer += dt * (4.2f + attractSpeed * 1.5f);
                g.Frame = Mathf.FloorToInt(g.WalkTimer) % 4;
                g.Dir = Mathf.Abs(actualDelta.x) > Mathf.Abs(actualDelta.y)
                    ? (actualDelta.x > 0f ? 3 : 2)
                    : (actualDelta.y > 0f ? 1 : 0);

                if (dist < 18f && UnityEngine.Random.value < dt * 0.35f)
                    _fx?.SpawnCharmSparkle(g.Pos + new Vector2(UnityEngine.Random.Range(-0.3f, 0.3f), UnityEngine.Random.Range(0.75f, 1.35f)));
            }
            else
            {
                g.Dir = Mathf.Abs(dirToPlayer.x) > Mathf.Abs(dirToPlayer.y)
                    ? (dirToPlayer.x > 0f ? 3 : 2)
                    : (dirToPlayer.y > 0f ? 1 : 0);
            }
        }

    }
}
