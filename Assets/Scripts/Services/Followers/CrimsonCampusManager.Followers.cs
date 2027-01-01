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
                    ShowToast(CrimsonLoc.Pick6(
                        $"Nouvelles etudiantes sur le campus : {g.Name} !",
                        $"New students on campus: {T(g.Name)}!",
                        $"Nuevas estudiantes en el campus: {T(g.Name)}!",
                        $"Neue Studentinnen auf dem Campus: {T(g.Name)}!",
                        $"Nuove studentesse nel campus: {T(g.Name)}!",
                        $"Novas estudantes no campus: {T(g.Name)}!"));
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
            go.transform.localScale = GirlSquash(1f, 1f);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = PixelSpriteFactory.GetGirlSprite(type, following, 0, 0, resolvedVariant);

            GameObject hGo = new GameObject("HeartIcon");
            hGo.transform.SetParent(go.transform);
            hGo.transform.localPosition = new Vector3(0f, 1.75f, 0f);
            SpriteRenderer hsr = hGo.AddComponent<SpriteRenderer>();
            hsr.sprite = PixelSpriteFactory.GetPixelHeartSprite(GameCatalog.Hex("#fb7185"));
            hsr.enabled = false; // coeurs uniquement dans les yeux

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
                FadeAlpha = 1f,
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
            if (attractActive && _roamingGirls.Count > 0)
                UpdateEnemyNavFlowField();

            CrowdGrid grid = attractActive ? BeginCrowdGrid(_roamingGirls) : null;
            bool cullSprites = _touchMode && _cam != null;
            Rect visibleArea = default;
            if (cullSprites)
            {
                Vector2 center = _cam.transform.position;
                float halfH = _cam.orthographicSize;
                // Marge pour la taille des personnages, le dash et le mouvement de camera.
                Vector2 half = new Vector2(halfH * _cam.aspect + 6f, halfH + 6f);
                visibleArea = new Rect(center - half, 2f * half);
            }
            for (int i = _roamingGirls.Count - 1; i >= 0; i--)
            {
                GirlEntity g = _roamingGirls[i];
                if (InAscensionClearing(g.Pos)) continue;
                if (UpdatePanickedRoamingGirl(g, dt))
                {
                    grid?.Move(i, g.Pos);
                    continue;
                }
                float dist = Vector2.Distance(g.Pos, _playerPos);
                bool canWoo = !IsPlayerInTree();

                if (canWoo && dist <= auraR)
                {
                    g.Moving = false;
                    float effectiveCharmTime = g.Type.CharmTime * (g.IsTeddyBearGirl ? TeddyCharmTimeMultiplier : 1f);
                    float effectiveCharmSpeed = g.IsTeddyBearGirl ? Mathf.Min(1f, charmSpeed) : charmSpeed;
                    g.CharmProgress += (effectiveCharmDt / effectiveCharmTime) * effectiveCharmSpeed;
                    if (UnityEngine.Random.value < effectiveCharmDt * 5f)
                        SpawnParticle(g.Pos + new Vector2(UnityEngine.Random.Range(-0.35f, 0.35f), 0.9f), new Vector2(0f, 1.4f), 0.55f, g.IsTeddyBearGirl ? GameCatalog.Hex("#c026d3") : GameCatalog.Hex("#fda4af"), ParticleKind.Spark, 0.6f);
                    if (UnityEngine.Random.value < effectiveCharmDt * 7f)
                        _fx?.SpawnCharmSparkle(g.Pos + new Vector2(UnityEngine.Random.Range(-0.4f, 0.4f), UnityEngine.Random.Range(0.4f, 1.3f)));

                    if (g.CharmProgress >= 1f)
                    {
                        grid?.Remove(i);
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

                    if (g.IsTeddyBearGirl)
                    {
                        UpdateRoseGirlCampusRoam(g, dt);
                    }
                    else if (attractActive)
                    {
                        MoveAttractedRoamingGirl(g, i, dist, auraR, attractSpeed, dt, grid);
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
                            float prefSide = (((int)g.Seed) & 1) == 0 ? 1f : -1f;
                            if (TryAvoidImmediateObstacleAdaptive(g.Pos, moveDir, RoamingGirlNavPad, 1.15f, prefSide, out Vector2 clearDir))
                            {
                                moveDir = clearDir;
                                g.Vel = moveDir * spd;
                            }
                            Vector2 prevPos = g.Pos;
                            MoveGirlSafely(ref g.Pos, moveDir, spd, dt, RoamingGirlNavPad, false, out bool movedAny);
                            Vector2 actualDelta = g.Pos - prevPos;
                            if (movedAny && actualDelta.sqrMagnitude > 0.000001f)
                            {
                                g.Moving = true;
                                g.WalkTimer += dt * 7f;
                                g.Frame = Mathf.FloorToInt(g.WalkTimer) % 4;
                                g.Dir = Mathf.Abs(actualDelta.x) > Mathf.Abs(actualDelta.y)
                                    ? (actualDelta.x > 0f ? 3 : 2)
                                    : (actualDelta.y > 0f ? 1 : 0);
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

                grid?.Move(i, g.Pos);
                g.Go.transform.position = new Vector3(g.Pos.x, g.Pos.y, 0f);
                // La simulation garde sa cadence. Seules les poses hors champ peuvent attendre.
                if (cullSprites && !g.IsTeddyBearGirl && g.CharmProgress <= 0f && !visibleArea.Contains(g.Pos))
                    continue;
                if (g.CharmProgress > 0.01f)
                {
                    float bob = Mathf.Sin(Time.time * 12f + g.Seed) * 0.05f;
                    g.Go.transform.localScale = GirlSquash(1f - bob * 0.5f, 1f + bob);
                }
                else
                {
                    g.Go.transform.localScale = GirlSquash(1f, 1f);
                }
                Color tint = slowMoActive ? Color.Lerp(Color.white, new Color(1.0f, 0.88f, 0.54f, 1f), 0.32f) : Color.white;
                int order = ApplyCrowdClarity(g, Mathf.RoundToInt(-g.Pos.y * 100f), dt, ref tint);
                g.Sr.sortingOrder = order;
                RefreshGirlSprite(g, false, g.Moving);
                g.Sr.color = tint;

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

        private void MoveAttractedRoamingGirl(GirlEntity g, int selfIndex, float dist, float auraR, float attractSpeed, float dt, CrowdGrid grid)
        {
            Vector2 toPlayer = _playerPos - g.Pos;
            if (toPlayer.sqrMagnitude < 0.0001f)
            {
                g.Moving = false;
                g.Vel = Vector2.zero;
                g.SmoothMoveDir = Vector2.zero;
                return;
            }

            Vector2 dirToPlayer = toPlayer / Mathf.Max(0.0001f, dist);
            Vector2 navDir = ComputeGirlNavigationDirection(
                g,
                _playerPos,
                _playerPos,
                true,
                false,
                RoamingGirlNavPad,
                out bool isDetouring);
            if (navDir.sqrMagnitude < 0.0004f)
                navDir = dirToPlayer;

            // Legere ondulation naturelle de loin uniquement quand le chemin est degage
            Vector2 moveDir = navDir;
            if (!isDetouring && dist > auraR + 1.8f)
            {
                float swayDeg = Mathf.Sin(Time.time * 1.15f + g.Seed) * 14f;
                Vector2 swayed = RotateVec2(navDir, swayDeg);
                if (IsProbeSegmentClear(g.Pos, swayed, 1.0f, RoamingGirlNavPad))
                    moveDir = swayed;
            }

            // Douce separation entre etudiantes attirees (reduite en contournement pour passer les angles proprement)
            Vector2 sep = CrowdSeparation(_roamingGirls, selfIndex, false, grid);

            if (sep.sqrMagnitude > 0.0004f)
            {
                float sepWeight = isDetouring ? 0.25f : 1.0f;
                Vector2 desired = moveDir + sep * sepWeight;
                if (desired.sqrMagnitude > 0.001f)
                {
                    Vector2 candDir = desired.normalized;
                    if (!isDetouring || IsProbeSegmentClear(g.Pos, candDir, 0.85f, RoamingGirlNavPad))
                        moveDir = candDir;
                }
            }

            if (g.SmoothMoveDir.sqrMagnitude < 0.01f || Vector2.Dot(g.SmoothMoveDir, moveDir) < 0.15f)
                g.SmoothMoveDir = moveDir;
            else
                g.SmoothMoveDir = Vector2.Lerp(g.SmoothMoveDir, moveDir, Mathf.Min(1f, dt * 12f)).normalized;

            Vector2 prevPos = g.Pos;
            MoveGirlSafely(ref g.Pos, g.SmoothMoveDir, attractSpeed, dt, RoamingGirlNavPad, true, out bool movedAny);
            UpdateGirlStuckTracker(g, prevPos, attractSpeed, dt, dist > auraR * 0.9f);

            Vector2 actualDelta = g.Pos - prevPos;
            bool moved = movedAny && actualDelta.sqrMagnitude > 0.000001f;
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
                g.Dir = Mathf.Abs(navDir.x) > Mathf.Abs(navDir.y)
                    ? (navDir.x > 0f ? 3 : 2)
                    : (navDir.y > 0f ? 1 : 0);
            }
        }

    }
}
