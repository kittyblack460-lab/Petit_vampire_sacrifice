using System;
using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        private GameObject _campusWorldRoot;
        private MapVariantDefinition _activeMap;

        private MapVariantDefinition GetActiveMap()
        {
            if (_activeMap == null)
            {
                string id = _state != null ? _state.selectedMapId : "classic";
                _activeMap = MapVariantCatalog.GetById(id);
            }
            return _activeMap;
        }

        private void SetupCamera()
        {
            _cam = Camera.main;
            if (_cam == null)
            {
                GameObject camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                _cam = camGo.AddComponent<Camera>();
            }
            MapVariantDefinition map = GetActiveMap();
            _cam.orthographic = true;
            _cam.orthographicSize = 9.8f;
            _cam.allowHDR = false;
            _cam.allowMSAA = false;
            _cam.backgroundColor = CrimsonDisplayProfile.GetBackdropColor(map.CameraBgColor);
            _cam.transform.position = new Vector3(map.PlayerStartPos.x, map.PlayerStartPos.y, -10f);

            if (QualitySettings.activeColorSpace == ColorSpace.Linear)
            {
                CrimsonHdrPostProcess post = _cam.GetComponent<CrimsonHdrPostProcess>();
                if (post == null) post = _cam.gameObject.AddComponent<CrimsonHdrPostProcess>();
                post.enabled = true;
                post.ConfigureCameraHdr();
            }
            else
            {
                CrimsonHdrPostProcess existingPost = _cam.GetComponent<CrimsonHdrPostProcess>();
                if (existingPost != null) existingPost.enabled = false;
            }
        }

        private void SwitchMapVariant(string mapId, bool showToast = true)
        {
            MapVariantDefinition next = MapVariantCatalog.GetById(mapId);
            if (next == null) return;
            if (!IsMapSwitcherAvailable() && !string.Equals(next.Id, "classic", StringComparison.OrdinalIgnoreCase))
                return;

            MapVariantDefinition prevMap = _activeMap;
            _activeMap = next;
            if (_state != null)
            {
                _state.selectedMapId = next.Id;
                _state.ngPlusActive = next.IsNgPlus;
            }

            // Si le joueur bascule sur une autre carte apres avoir deja gagne une carte,
            // demarre un nouveau defi propre a zero (Sang, Ameliorations, Roses et Reliques a 0)
            // tout en conservant tous les prix permanents (Roi Vampire, compagnons, Armoire).
            bool switchingToNewPostGameChallenge = _state != null
                && _state.eternalNightAchieved
                && (prevMap == null || !string.Equals(prevMap.Id, next.Id, StringComparison.OrdinalIgnoreCase));

            ResetTreeClimbState();
            _pointerTarget = null;
            _dashTimer = 0f;

            // Tear down old world cleanly without losing ambient mist or transient pools
            _fx?.PrepareWorldRebuild();
            if (_campusWorldRoot != null)
            {
                Destroy(_campusWorldRoot);
                _campusWorldRoot = null;
            }

            BuildCampusWorld();
            ClearProjectiles();
            ClearHolyWaterZones();
            if (switchingToNewPostGameChallenge)
            {
                ResetMapChallengeKeepRewards();
            }
            else
            {
                InitNgPlusForActiveMap();
                ResetMorganaAntagonistState();
            }
            UpdateAltarAscensionVisual(true);

            if (_cam != null)
                _cam.backgroundColor = CrimsonDisplayProfile.GetBackdropColor(next.CameraBgColor);

            // Relocate player cleanly to the new map's start point
            _playerPos = FindSafeWalkablePos(next.PlayerStartPos, 0.72f);
            _prevPlayerPosForVel = _playerPos;
            _playerVelocity = Vector2.zero;
            if (_playerGo != null)
                _playerGo.transform.position = new Vector3(_playerPos.x, _playerPos.y, 0f);
            SyncCompanionVisuals(snapToPlayer: true);

            if (_cam != null)
                _cam.transform.position = new Vector3(_playerPos.x, _playerPos.y, -10f);

            // Ensure no follower, roaming girl, or enemy is stuck inside a new obstacle
            RelocateEntitiesOutOfBlockedTiles();
            UpdateEnemyNavFlowField(true);

            SaveGame(false);
            _audio?.Play("mystery_chime");

            if (showToast)
            {
                ShowToast(CrimsonLoc.Pick6(
                    "Carte chargee : " + next.DisplayNameFr,
                    "Map loaded: " + next.DisplayNameEn,
                    "Mapa cargado: " + next.DisplayNameEs,
                    "Karte geladen: " + next.GetLocalizedName(),
                    "Mappa caricata: " + next.GetLocalizedName(),
                    "Mapa carregado: " + next.GetLocalizedName()));
            }
        }

        private Vector2 FindSafeWalkablePos(Vector2 desired, float pad)
        {
            if (!IsPointBlocked(desired.x, desired.y, pad))
                return desired;

            for (float r = 1.2f; r <= 18f; r += 1.2f)
            {
                for (int step = 0; step < 16; step++)
                {
                    float ang = step * (Mathf.PI * 2f / 16f);
                    float tx = desired.x + Mathf.Cos(ang) * r;
                    float ty = desired.y + Mathf.Sin(ang) * r;
                    if (!IsPointBlocked(tx, ty, pad))
                        return new Vector2(tx, ty);
                }
            }
            return WorldConfig.AltarPos + new Vector2(0f, -6f);
        }

        private void RelocateEntitiesOutOfBlockedTiles()
        {
            for (int i = 0; i < _followers.Count; i++)
            {
                GirlEntity f = _followers[i];
                if (f == null) continue;
                float ang = (i * 0.85f) % (Mathf.PI * 2f);
                float dist = 1.6f + (i % 5) * 0.45f;
                Vector2 target = FindSafeWalkablePos(_playerPos + new Vector2(Mathf.Cos(ang) * dist, Mathf.Sin(ang) * dist), 0.55f);
                f.Pos = target;
                if (f.Go != null) f.Go.transform.position = new Vector3(target.x, target.y, 0f);
            }

            for (int i = 0; i < _roamingGirls.Count; i++)
            {
                GirlEntity g = _roamingGirls[i];
                if (g == null) continue;
                if (IsPointBlocked(g.Pos.x, g.Pos.y, 0.55f))
                {
                    Vector2 safe = FindSafeWalkablePos(g.Pos, 0.60f);
                    g.Pos = safe;
                    if (g.Go != null) g.Go.transform.position = new Vector3(safe.x, safe.y, 0f);
                }
            }

            for (int i = 0; i < _enemies.Count; i++)
            {
                EnemyEntity e = _enemies[i];
                if (e == null) continue;
                if (IsPointBlocked(e.Pos.x, e.Pos.y, 0.65f))
                {
                    Vector2 safe = FindSafeWalkablePos(e.Pos, 0.70f);
                    e.Pos = safe;
                    if (e.Go != null) e.Go.transform.position = new Vector3(safe.x, safe.y, 0f);
                }
            }
        }

        private void BuildCampusWorld()
        {
            MapVariantDefinition map = GetActiveMap();
            GameObject worldRoot = new GameObject("CampusWorld_" + map.Id);
            _campusWorldRoot = worldRoot;
            _fx.Initialize(worldRoot.transform);
            _pavedRects.Clear();

            // Pourtour nocturne etendu (empeche toute bordure abrupte lors d'un zoom arriere en 21:9 / 32:9)
            GameObject outerBackdrop = new GameObject("OuterVoidBackdrop");
            outerBackdrop.transform.SetParent(worldRoot.transform);
            outerBackdrop.transform.position = new Vector3(WorldConfig.WorldW * 0.5f, WorldConfig.WorldH * 0.5f, 0f);
            SpriteRenderer bgsr = outerBackdrop.AddComponent<SpriteRenderer>();
            bgsr.sprite = EnvironmentSpriteAtlas.GetGroundTileSprite(map.BaseGroundKind);
            bgsr.drawMode = SpriteDrawMode.Tiled;
            bgsr.size = new Vector2(WorldConfig.WorldW + 64f, WorldConfig.WorldH + 44f);
            Color outerTint = CrimsonDisplayProfile.IsOledProfileActive
                ? new Color(map.BaseGroundTint.r * 0.22f, map.BaseGroundTint.g * 0.22f, map.BaseGroundTint.b * 0.26f, 1f)
                : new Color(map.BaseGroundTint.r * 0.36f, map.BaseGroundTint.g * 0.36f, map.BaseGroundTint.b * 0.42f, 1f);
            bgsr.color = outerTint;
            bgsr.sortingOrder = -10010;

            // Base tiled ground (grass, wet_cobble, dark_soil, etc.)
            GameObject baseGround = new GameObject("BaseGround");
            baseGround.transform.SetParent(worldRoot.transform);
            baseGround.transform.position = new Vector3(WorldConfig.WorldW * 0.5f, WorldConfig.WorldH * 0.5f, 0f);
            SpriteRenderer gsr = baseGround.AddComponent<SpriteRenderer>();
            gsr.sprite = EnvironmentSpriteAtlas.GetGroundTileSprite(map.BaseGroundKind);
            gsr.drawMode = SpriteDrawMode.Tiled;
            gsr.size = new Vector2(WorldConfig.WorldW, WorldConfig.WorldH);
            gsr.color = map.BaseGroundTint;
            gsr.sortingOrder = -10000;

            float cx = map.AltarPos.x;
            float cy = map.AltarPos.y;
            float gateGap = map.NorthSouthGateGap > 0.5f ? map.NorthSouthGateGap : 6.2f;

            if (map.UseClassicCrossLayout)
            {
                BuildClassicCrossSurfaces(worldRoot.transform, cx, cy, map);
            }
            else if (map.Surfaces != null)
            {
                for (int i = 0; i < map.Surfaces.Length; i++)
                {
                    MapSurfaceRect s = map.Surfaces[i];
                    if (s == null) continue;
                    CreateTiledSurface(worldRoot.transform, string.IsNullOrEmpty(s.Name) ? ("Surface_" + i) : s.Name,
                        s.Center, s.Size, s.SurfaceKind, s.Tint, s.SortingOrder);
                    if (s.SurfaceKind == "water_pond")
                        _fx.RegisterPuddleAnchor(new PuddleAnchor(s.Center, s.Size.x * 0.40f, s.Size.y * 0.40f, true));
                }
            }

            // Gothic blood splatters on the ground
            if (map.BloodSpots != null)
            {
                for (int i = 0; i < map.BloodSpots.Length; i++)
                {
                    Sprite splat = PixelSpriteFactory.GetBloodSplatterSprite(i);
                    if (splat == null) continue;
                    GameObject sGo = new GameObject("BloodSplat_" + i);
                    sGo.transform.SetParent(worldRoot.transform);
                    sGo.transform.position = new Vector3(map.BloodSpots[i].x, map.BloodSpots[i].y, 0f);
                    sGo.transform.rotation = Quaternion.Euler(0f, 0f, (i * 73f) % 360f);
                    sGo.transform.localScale = Vector3.one * (0.95f + (i % 3) * 0.25f);
                    SpriteRenderer ssr = sGo.AddComponent<SpriteRenderer>();
                    ssr.sprite = splat;
                    ssr.color = new Color(1f, 1f, 1f, 0.72f);
                    ssr.sortingOrder = -9982;
                }
            }

            // Perimeter gothic wrought-iron fences
            if (map.ShowPerimeterFence)
            {
                float fenceHalfW = (WorldConfig.WorldW - gateGap) * 0.5f;
                CreateTiledFence(worldRoot.transform, "FenceN_L", new Vector2(fenceHalfW * 0.5f, WorldConfig.WorldH - 0.85f), new Vector2(fenceHalfW, 1.5f), true, -9985, map.FenceTint);
                CreateTiledFence(worldRoot.transform, "FenceN_R", new Vector2(WorldConfig.WorldW - fenceHalfW * 0.5f, WorldConfig.WorldH - 0.85f), new Vector2(fenceHalfW, 1.5f), true, -9985, map.FenceTint);
                CreateTiledFence(worldRoot.transform, "FenceS_L", new Vector2(fenceHalfW * 0.5f, 0.85f), new Vector2(fenceHalfW, 1.5f), true, -9985, map.FenceTint);
                CreateTiledFence(worldRoot.transform, "FenceS_R", new Vector2(WorldConfig.WorldW - fenceHalfW * 0.5f, 0.85f), new Vector2(fenceHalfW, 1.5f), true, -9985, map.FenceTint);
                CreateTiledFence(worldRoot.transform, "FenceW", new Vector2(0.75f, WorldConfig.WorldH * 0.5f), new Vector2(1.0f, WorldConfig.WorldH), false, -9985, map.FenceTint);
                CreateTiledFence(worldRoot.transform, "FenceE", new Vector2(WorldConfig.WorldW - 0.75f, WorldConfig.WorldH * 0.5f), new Vector2(1.0f, WorldConfig.WorldH), false, -9985, map.FenceTint);
            }

            // Crimson Altar
            BuildAltarVisuals(worldRoot.transform, map);

            // Rectangular architectural/nature obstacles (hedges, cloister walls, balustrades, ponds, mausoleums, patio walls)
            if (map.RectObstacles != null)
            {
                for (int i = 0; i < map.RectObstacles.Length; i++)
                {
                    MapObstacleRect obs = map.RectObstacles[i];
                    if (obs == null) continue;
                    GameObject oGo = new GameObject("Obs_" + (string.IsNullOrEmpty(obs.Id) ? i.ToString() : obs.Id));
                    oGo.transform.SetParent(worldRoot.transform);
                    oGo.transform.position = new Vector3(obs.Bounds.x, obs.Bounds.y, 0f);
                    SpriteRenderer osr = oGo.AddComponent<SpriteRenderer>();
                    osr.sprite = EnvironmentSpriteAtlas.GetRectObstacleSprite(obs);
                    bool isFlatWater = obs.VisualKind == "pond";
                    osr.sortingOrder = isFlatWater ? -9984 : (Mathf.RoundToInt(-obs.Bounds.y * 100f) + obs.SortingOrderOffset);
                    if (isFlatWater)
                        _fx.RegisterPuddleAnchor(new PuddleAnchor(obs.Bounds.center, obs.Bounds.width * 0.40f, obs.Bounds.height * 0.40f, true));
                }
            }

            // Buildings + warm south facade window spills
            float[] spillFracs = { 0.22f, 0.50f, 0.78f };
            if (map.Buildings != null)
            {
                for (int bi = 0; bi < map.Buildings.Length; bi++)
                {
                    BuildingData b = map.Buildings[bi];
                    if (b == null) continue;
                    GameObject bGo = new GameObject("Bldg_" + b.Id);
                    bGo.transform.SetParent(worldRoot.transform);
                    bGo.transform.position = new Vector3(b.Bounds.x, b.Bounds.y, 0f);
                    SpriteRenderer bsr = bGo.AddComponent<SpriteRenderer>();
                    bsr.sprite = EnvironmentSpriteAtlas.GetBuildingSprite(b);
                    bsr.sortingOrder = Mathf.RoundToInt(-b.Bounds.y * 100f);

                    Color spillCol = new Color(b.WindowColor.r, b.WindowColor.g, b.WindowColor.b, 0.34f);
                    Sprite spillSprite = VfxSpriteAtlas.GetWindowSpillSprite(spillCol);
                    for (int s = 0; s < spillFracs.Length; s++)
                    {
                        GameObject spGo = new GameObject("WinSpill_" + b.Id + "_" + s);
                        spGo.transform.SetParent(worldRoot.transform);
                        float sx = b.Bounds.xMin + b.Bounds.width * spillFracs[s];
                        float sy = b.Bounds.yMin + 0.1f;
                        spGo.transform.position = new Vector3(sx, sy, 0f);
                        float scale = s == 1 ? 1.35f : 1.15f;
                        spGo.transform.localScale = new Vector3(scale, scale, 1f);
                        SpriteRenderer spSr = spGo.AddComponent<SpriteRenderer>();
                        spSr.sprite = spillSprite;
                        spSr.sortingOrder = -9981;
                        _fx.RegisterFlickerLight(spSr, 0.92f, scale, 1.8f, 0.06f);
                    }
                }
            }

            // Trees (either classic base+border trees when enabled, or variant's curated Trees)
            ClearClimbableTrees();
            if (map.EnableTrees)
            {
                if (map.UseClassicCrossLayout)
                {
                    for (int i = 0; i < GameCatalog.Trees.Length; i++)
                    {
                        TreeData t = GameCatalog.Trees[i];
                        int style = i < CampusSceneryData.BaseTreeStyles.Length
                            ? CampusSceneryData.BaseTreeStyles[i]
                            : (t.IsCrimsonCherry ? 0 : 2);
                        SpawnWorldTree(worldRoot.transform, "Tree_" + i, i, t.Position, style, true);
                    }
                    for (int i = 0; i < CampusSceneryData.BorderTrees.Length; i++)
                    {
                        CampusSceneryData.ExtraTree et = CampusSceneryData.BorderTrees[i];
                        SpawnWorldTree(worldRoot.transform, "BorderTree_" + i, -1, et.Pos, et.Style, false);
                    }
                }
                else if (map.Trees != null)
                {
                    for (int i = 0; i < map.Trees.Length; i++)
                    {
                        CampusSceneryData.ExtraTree et = map.Trees[i];
                        if (et == null) continue;
                        SpawnWorldTree(worldRoot.transform, "VarTree_" + i, i, et.Pos, et.Style, false);
                    }
                }
            }

            // Street lamps + warm halos + fireflies
            if (map.Lamps != null && map.Lamps.Length > 0)
            {
                string lampGlowKey = "lamp_glow_" + map.Id;
                Sprite lampGlowSprite = VfxSpriteAtlas.GetSoftGlowSprite(lampGlowKey, map.LampGlowColor, 64);
                for (int i = 0; i < map.Lamps.Length; i++)
                {
                    Vector2 lp = map.Lamps[i];
                    GameObject lGo = new GameObject("Lamp_" + i);
                    lGo.transform.SetParent(worldRoot.transform);
                    lGo.transform.position = new Vector3(lp.x, lp.y, 0f);
                    SpriteRenderer lsr = lGo.AddComponent<SpriteRenderer>();
                    lsr.sprite = EnvironmentSpriteAtlas.GetLampSprite();
                    lsr.sortingOrder = Mathf.RoundToInt(-lp.y * 100f);

                    GameObject glowGo = new GameObject("LampGlow");
                    glowGo.transform.SetParent(lGo.transform);
                    glowGo.transform.localPosition = new Vector3(0f, 0.9f, 0f);
                    glowGo.transform.localScale = Vector3.one * 2.8f;
                    SpriteRenderer glowSr = glowGo.AddComponent<SpriteRenderer>();
                    glowSr.sprite = lampGlowSprite;
                    glowSr.sortingOrder = -9980;
                    _fx.RegisterFlickerLight(glowSr, 0.92f, 2.8f, 3.8f, 0.10f);
                    _fx.RegisterLampPoint(lp);
                    AddLightPool(lGo.transform, new Vector3(0f, 0.15f, 0f), "lamp_" + map.Id,
                        new Color(map.LampGlowColor.r, map.LampGlowColor.g, map.LampGlowColor.b, 0.26f), 3.0f);
                }
            }

            // Curated props, animated braziers/candelabras/fountains, statues, ground decals, gates
            if (map.Props != null)
            {
                for (int i = 0; i < map.Props.Length; i++)
                {
                    CampusSceneryData.PropPlacement p = map.Props[i];
                    if (p == null) continue;
                    GameObject pGo = new GameObject("Prop_" + p.Kind + "_" + i);
                    pGo.transform.SetParent(worldRoot.transform);
                    pGo.transform.position = new Vector3(p.Pos.x, p.Pos.y, 0f);
                    SpriteRenderer psr = pGo.AddComponent<SpriteRenderer>();
                    psr.sprite = EnvironmentSpriteAtlas.GetPropSprite(p.Kind, 0);
                    psr.sortingOrder = p.IsGroundDecal ? -9983 : Mathf.RoundToInt(-p.Pos.y * 100f);

                    if (p.IsAnimated && p.AnimFrameCount > 1)
                    {
                        Sprite[] frames = new Sprite[p.AnimFrameCount];
                        for (int f = 0; f < p.AnimFrameCount; f++)
                            frames[f] = EnvironmentSpriteAtlas.GetPropSprite(p.Kind, f);
                        float fps = (p.Kind == "brazier" || p.Kind == "candelabra") ? 7f : 4.5f;
                        _fx.RegisterAnimatedSprite(psr, frames, fps);
                    }

                    if (p.Kind == "brazier" || p.Kind == "candelabra")
                    {
                        _fx.RegisterBrazierPoint(p.Pos + Vector2.up * 0.8f);
                        AddLightPool(pGo.transform, new Vector3(0f, 0.1f, 0f), "brazier", new Color(1f, 0.44f, 0.18f, 0.24f), 3.2f);
                    }
                    else if (p.Kind == "ground_puddle")
                    {
                        _fx.RegisterPuddleAnchor(new PuddleAnchor(p.Pos, 0.95f, 0.55f, false));
                    }
                    else if (p.Kind == "fountain")
                    {
                        _fx.RegisterPuddleAnchor(new PuddleAnchor(p.Pos, 1.15f, 0.75f, true));
                    }

                    if (p.HasWarmGlow)
                    {
                        GameObject pgGo = new GameObject("PropGlow");
                        pgGo.transform.SetParent(pGo.transform);
                        float glowY = p.Kind == "campus_gate" ? 1.2f
                            : (p.Kind == "fountain" ? 0.6f
                            : (p.Kind == "candelabra" ? 1.15f : 0.75f));
                        pgGo.transform.localPosition = new Vector3(0f, glowY, 0f);
                        pgGo.transform.localScale = Vector3.one * p.GlowScale;
                        SpriteRenderer pgSr = pgGo.AddComponent<SpriteRenderer>();
                        string glowKey = "prop_glow_" + p.Kind + "_" + ColorUtility.ToHtmlStringRGB(p.GlowColor);
                        pgSr.sprite = VfxSpriteAtlas.GetSoftGlowSprite(glowKey, p.GlowColor, 64);
                        pgSr.sortingOrder = -9980;
                        bool isFire = p.Kind == "brazier" || p.Kind == "candelabra";
                        _fx.RegisterFlickerLight(pgSr, 0.92f, p.GlowScale, isFire ? 6.5f : 3.2f, isFire ? 0.16f : 0.10f);
                    }

                    if (p.SwaysInWind)
                    {
                        _fx.RegisterSwayObject(pGo.transform, 2.6f, 1.8f);
                    }
                }
            }

            BuildGothicGarden(worldRoot.transform, map);
            RebuildNavGrid();
        }

        private void BuildClassicCrossSurfaces(Transform parent, float cx, float cy, MapVariantDefinition map)
        {
            const float pathVW = 6.2f;
            const float pathHH = 5.5f;
            float plazaW = 21.74f;
            float plazaH = 18.70f;

            CreateTiledCobble(parent, "PathV", new Vector2(cx, cy), new Vector2(pathVW, WorldConfig.WorldH - 5.5f), -9990, false);
            CreateTiledCobble(parent, "PathH", new Vector2(cx, cy), new Vector2(WorldConfig.WorldW - 5.5f, pathHH), -9990, false);

            BuildingData bLib = map.Buildings[0];
            BuildingData bCafe = map.Buildings[1];
            BuildingData bDorms = map.Buildings[2];
            BuildingData bObs = map.Buildings[3];
            float topWalkBottom = cy + pathHH * 0.5f - 1.15f;
            float topWalkH = bLib.Bounds.yMin - topWalkBottom;
            float topWalkY = topWalkBottom + topWalkH * 0.5f;
            float botWalkTop = cy - pathHH * 0.5f + 1.15f;
            float botWalkH = botWalkTop - bDorms.Bounds.yMax;
            float botWalkY = bDorms.Bounds.yMax + botWalkH * 0.5f;

            CreateTiledCobble(parent, "PathTL", new Vector2(bLib.Bounds.center.x, topWalkY), new Vector2(3.5f, topWalkH), -9990, false);
            CreateTiledCobble(parent, "PathTR", new Vector2(bCafe.Bounds.center.x, topWalkY), new Vector2(3.5f, topWalkH), -9990, false);
            CreateTiledCobble(parent, "PathBL", new Vector2(bDorms.Bounds.center.x, botWalkY), new Vector2(3.5f, botWalkH), -9990, false);
            CreateTiledCobble(parent, "PathBR", new Vector2(bObs.Bounds.center.x, botWalkY), new Vector2(3.5f, botWalkH), -9990, false);
            CreateTiledCobble(parent, "Plaza", new Vector2(cx, cy), new Vector2(plazaW, plazaH), -9989, true);

            float kerbSegW = (plazaW - pathVW) * 0.5f;
            float kerbSegH = (plazaH - pathHH) * 0.5f;
            float plazaLeft = cx - plazaW * 0.5f;
            float plazaRight = cx + plazaW * 0.5f;
            float plazaTop = cy + plazaH * 0.5f;
            float plazaBot = cy - plazaH * 0.5f;
            CreateTiledKerb(parent, "KerbN_L", new Vector2(plazaLeft + kerbSegW * 0.5f, plazaTop), new Vector2(kerbSegW, 0.5f), true, -9988);
            CreateTiledKerb(parent, "KerbN_R", new Vector2(plazaRight - kerbSegW * 0.5f, plazaTop), new Vector2(kerbSegW, 0.5f), true, -9988);
            CreateTiledKerb(parent, "KerbS_L", new Vector2(plazaLeft + kerbSegW * 0.5f, plazaBot), new Vector2(kerbSegW, 0.5f), true, -9988);
            CreateTiledKerb(parent, "KerbS_R", new Vector2(plazaRight - kerbSegW * 0.5f, plazaBot), new Vector2(kerbSegW, 0.5f), true, -9988);
            CreateTiledKerb(parent, "KerbW_T", new Vector2(plazaLeft, plazaTop - kerbSegH * 0.5f), new Vector2(0.5f, kerbSegH), false, -9988);
            CreateTiledKerb(parent, "KerbW_B", new Vector2(plazaLeft, plazaBot + kerbSegH * 0.5f), new Vector2(0.5f, kerbSegH), false, -9988);
            CreateTiledKerb(parent, "KerbE_T", new Vector2(plazaRight, plazaTop - kerbSegH * 0.5f), new Vector2(0.5f, kerbSegH), false, -9988);
            CreateTiledKerb(parent, "KerbE_B", new Vector2(plazaRight, plazaBot + kerbSegH * 0.5f), new Vector2(0.5f, kerbSegH), false, -9988);
        }

        private void BuildAltarVisuals(Transform parent, MapVariantDefinition map)
        {
            float altarScale = WorldConfig.AltarRadius / 4f;
            GameObject altarGo = new GameObject("CrimsonAltar");
            altarGo.transform.SetParent(parent);
            altarGo.transform.position = new Vector3(map.AltarPos.x, map.AltarPos.y, 0f);

            GameObject altarGlowGo = new GameObject("AltarGlow");
            altarGlowGo.transform.SetParent(altarGo.transform);
            altarGlowGo.transform.localPosition = Vector3.zero;
            altarGlowGo.transform.localScale = Vector3.one * (5.2f * altarScale);
            SpriteRenderer altarGlowSr = altarGlowGo.AddComponent<SpriteRenderer>();
            altarGlowSr.sprite = VfxSpriteAtlas.GetSoftGlowSprite("altar_glow_" + map.Id, map.AltarGlowColor, 64);
            altarGlowSr.sortingOrder = -9979;
            _fx.RegisterFlickerLight(altarGlowSr, 0.90f, 5.2f * altarScale, 2.2f, 0.14f);

            GameObject altarBaseGo = new GameObject("AltarBase");
            altarBaseGo.transform.SetParent(altarGo.transform);
            altarBaseGo.transform.localPosition = Vector3.zero;
            altarBaseGo.transform.localScale = Vector3.one * altarScale;
            SpriteRenderer altarBaseSr = altarBaseGo.AddComponent<SpriteRenderer>();
            altarBaseSr.sprite = EnvironmentSpriteAtlas.GetAltarBaseSprite();
            altarBaseSr.sortingOrder = -9978;
            _altarBaseVisualSr = altarBaseSr;

            GameObject altarSanctuaryGo = new GameObject("AltarSanctuaryAura");
            altarSanctuaryGo.transform.SetParent(altarGo.transform);
            altarSanctuaryGo.transform.localPosition = Vector3.zero;
            altarSanctuaryGo.transform.localScale = Vector3.one * WorldConfig.AltarSanctuaryRadius;
            _altarSanctuarySr = altarSanctuaryGo.AddComponent<SpriteRenderer>();
            _altarSanctuarySr.sprite = VfxSpriteAtlas.GetAltarSanctuaryAuraSprite();
            _altarSanctuarySr.sortingOrder = -9976;
            _altarSanctuarySr.enabled = WorldConfig.AltarSanctuaryEnabled;

            GameObject altarSigilGo = new GameObject("AltarSigil");
            altarSigilGo.transform.SetParent(altarGo.transform);
            altarSigilGo.transform.localPosition = Vector3.zero;
            altarSigilGo.transform.localScale = Vector3.one * altarScale;
            _altarRingSr = altarSigilGo.AddComponent<SpriteRenderer>();
            _altarRingSr.sprite = EnvironmentSpriteAtlas.GetAltarSigilSprite(false);
            _altarRingSr.sortingOrder = -9975;

            GameObject altarChargeGo = new GameObject("AltarCharge");
            altarChargeGo.transform.SetParent(altarGo.transform);
            altarChargeGo.transform.localPosition = Vector3.zero;
            _altarChargeSr = altarChargeGo.AddComponent<SpriteRenderer>();
            _altarChargeSr.sprite = PixelSpriteFactory.GetRingSprite("altar_charge", 64, new Color(0.95f, 0.15f, 0.25f, 0.18f), GameCatalog.Hex("#f2cc72"), 3f);
            _altarChargeSr.sortingOrder = -9974;
            _altarChargeSr.enabled = false;

            float initBloodProg = _state != null ? CrimsonBalance.CalcBloodGoalProgress01(_state.runBlood) : 0f;
            bool initMorganaDuel = IsMorganaDuelActive();
            _altarEvolution = new AltarEvolutionService();
            _altarEvolution.Bind(altarGo.transform, altarBaseSr, altarGlowSr, altarScale, initBloodProg, initMorganaDuel);

            _altarGroundMemory = new AltarGroundMemoryService();
            _altarGroundMemory.Initialize(parent);
            if (_state != null && (_state.runAltarMemoryMinor > 0 || _state.runAltarMemoryMajor > 0 || _state.runAltarMemoryEclipse > 0))
            {
                _altarGroundMemory.RebuildFromSave(map.AltarPos, _state.runAltarMemoryMinor, _state.runAltarMemoryMajor, _state.runAltarMemoryEclipse);
            }
        }

        private void SpawnWorldTree(Transform parent, string name, int climbIndex, Vector2 pos, int style, bool registerClimbable)
        {
            GameObject tGo = new GameObject(name);
            tGo.transform.SetParent(parent);
            tGo.transform.position = new Vector3(pos.x, pos.y, 0f);
            SpriteRenderer tsr = tGo.AddComponent<SpriteRenderer>();
            tsr.sprite = EnvironmentSpriteAtlas.GetTreeSprite(style);
            tsr.sortingOrder = Mathf.RoundToInt(-pos.y * 100f);
            _fx.RegisterSwayObject(tGo.transform, 2.2f, 1.4f);
            if (style == 0 || style == 1) _fx.RegisterCherryTreePoint(pos);
            if (registerClimbable && climbIndex >= 0) RegisterClimbableTree(climbIndex, pos, tGo.transform, tsr);
        }

        private void CreateTiledSurface(Transform parent, string name, Vector2 pos, Vector2 size, string surfaceKind, Color tint, int sortingOrder)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.position = new Vector3(pos.x, pos.y, 0f);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            if (surfaceKind != "grass") RegisterPavedRect(pos, size);
            sr.sprite = EnvironmentSpriteAtlas.GetGroundTileSprite(surfaceKind);
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = size;
            sr.color = tint;
            sr.sortingOrder = sortingOrder;
        }

        private void CreateTiledCobble(Transform parent, string name, Vector2 pos, Vector2 size, int sortingOrder, bool isPlaza)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.position = new Vector3(pos.x, pos.y, 0f);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            RegisterPavedRect(pos, size);
            sr.sprite = EnvironmentSpriteAtlas.GetCobbleTileSprite(isPlaza);
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = size;
            sr.sortingOrder = sortingOrder;
        }

        private void CreateTiledKerb(Transform parent, string name, Vector2 pos, Vector2 size, bool horizontal, int sortingOrder)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.position = new Vector3(pos.x, pos.y, 0f);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = EnvironmentSpriteAtlas.GetPathBorderSprite(horizontal);
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = size;
            sr.sortingOrder = sortingOrder;
        }

        private void CreateTiledFence(Transform parent, string name, Vector2 pos, Vector2 size, bool horizontal, int sortingOrder, Color tint)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.position = new Vector3(pos.x, pos.y, 0f);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = EnvironmentSpriteAtlas.GetFenceSegmentSprite(horizontal);
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = size;
            sr.color = tint;
            sr.sortingOrder = sortingOrder;
        }

        private void BuildPlayer()
        {
            Vector2 startPos = GetActiveMap().PlayerStartPos;
            if (_state != null && _state.runInProgressAlive && _state.hasSavedPlayerPos)
            {
                startPos = new Vector2(_state.savedPlayerPosX, _state.savedPlayerPosY);
                _playerDir = Mathf.Clamp(_state.savedPlayerDir, 0, 3);
            }
            _playerPos = FindSafeWalkablePos(startPos, 0.72f);
            if (_cam != null)
                _cam.transform.position = new Vector3(_playerPos.x, _playerPos.y, -10f);
            _playerGo = new GameObject("VampirePlayer");
            _playerGo.transform.position = new Vector3(_playerPos.x, _playerPos.y, 0f);
            _playerSr = _playerGo.AddComponent<SpriteRenderer>();

            GameObject auraGo = new GameObject("CharmAura");
            auraGo.transform.SetParent(_playerGo.transform);
            auraGo.transform.localPosition = Vector3.zero;
            _auraSr = auraGo.AddComponent<SpriteRenderer>();
            _auraSr.sprite = PixelSpriteFactory.GetCharmAuraSprite();
            _auraSr.sortingOrder = -9965;

            GameObject shieldGo = new GameObject("BloodShield");
            shieldGo.transform.SetParent(_playerGo.transform);
            shieldGo.transform.localPosition = new Vector3(0f, 0.45f, 0f);
            _bloodShieldSr = shieldGo.AddComponent<SpriteRenderer>();
            _bloodShieldSr.sprite = PixelSpriteFactory.GetBloodShieldSprite();
            _bloodShieldSr.sortingOrder = -9962;
            _bloodShieldSr.enabled = false;

            GameObject pulseGo = new GameObject("PulseWave");
            pulseGo.transform.SetParent(_playerGo.transform);
            pulseGo.transform.localPosition = Vector3.zero;
            _pulseWaveSr = pulseGo.AddComponent<SpriteRenderer>();
            _pulseWaveSr.sprite = PixelSpriteFactory.GetRingSprite("pulse_wave", 64, Color.clear, GameCatalog.Hex("#ef1d42"), 3f);
            _pulseWaveSr.sortingOrder = -9960;
            _pulseWaveSr.enabled = false;

            BuildPlayerPolish();
            RefreshPlayerSprite();
        }
    }
}
