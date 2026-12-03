using System;
using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        private void SetupCamera()
        {
            _cam = Camera.main;
            if (_cam == null)
            {
                GameObject camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                _cam = camGo.AddComponent<Camera>();
            }
            _cam.orthographic = true;
            _cam.orthographicSize = 9.8f;
            _cam.backgroundColor = GameCatalog.Hex("#08040c");
            _cam.transform.position = new Vector3(WorldConfig.PlayerStartPos.x, WorldConfig.PlayerStartPos.y, -10f);
        }

        private void BuildCampusWorld()
        {
            GameObject worldRoot = new GameObject("CampusWorld");
            _fx.Initialize(worldRoot.transform);

            GameObject grass = new GameObject("Grass");
            grass.transform.SetParent(worldRoot.transform);
            grass.transform.position = new Vector3(WorldConfig.WorldW * 0.5f, WorldConfig.WorldH * 0.5f, 0f);
            SpriteRenderer gsr = grass.AddComponent<SpriteRenderer>();
            gsr.sprite = EnvironmentSpriteAtlas.GetGrassTileSprite();
            gsr.drawMode = SpriteDrawMode.Tiled;
            gsr.size = new Vector2(WorldConfig.WorldW, WorldConfig.WorldH);
            gsr.sortingOrder = -10000;

            CreateTiledCobble(worldRoot.transform, "PathV", new Vector2(49.5f, 35.75f), new Vector2(6.2f, 66.0f), -9990, false);
            CreateTiledCobble(worldRoot.transform, "PathH", new Vector2(49.5f, 35.75f), new Vector2(93.5f, 5.5f), -9990, false);
            CreateTiledCobble(worldRoot.transform, "PathTL", new Vector2(18.7f, 45.6f), new Vector2(3.5f, 16.5f), -9990, false);
            CreateTiledCobble(worldRoot.transform, "PathTR", new Vector2(79.2f, 45.6f), new Vector2(3.5f, 16.5f), -9990, false);
            CreateTiledCobble(worldRoot.transform, "PathBL", new Vector2(19.25f, 26.4f), new Vector2(3.5f, 16.5f), -9990, false);
            CreateTiledCobble(worldRoot.transform, "PathBR", new Vector2(79.5f, 26.4f), new Vector2(3.5f, 16.5f), -9990, false);
            CreateTiledCobble(worldRoot.transform, "Plaza", new Vector2(49.5f, 35.75f), new Vector2(20.7f, 17.8f), -9989, true);

            // Stone kerb borders framing the central plaza edges (clean gaps for walkways)
            CreateTiledKerb(worldRoot.transform, "KerbN_L", new Vector2(42.78f, 44.65f), new Vector2(7.26f, 0.5f), true, -9988);
            CreateTiledKerb(worldRoot.transform, "KerbN_R", new Vector2(56.22f, 44.65f), new Vector2(7.26f, 0.5f), true, -9988);
            CreateTiledKerb(worldRoot.transform, "KerbS_L", new Vector2(42.78f, 26.85f), new Vector2(7.26f, 0.5f), true, -9988);
            CreateTiledKerb(worldRoot.transform, "KerbS_R", new Vector2(56.22f, 26.85f), new Vector2(7.26f, 0.5f), true, -9988);
            CreateTiledKerb(worldRoot.transform, "KerbW_T", new Vector2(39.15f, 41.58f), new Vector2(0.5f, 6.16f), false, -9988);
            CreateTiledKerb(worldRoot.transform, "KerbW_B", new Vector2(39.15f, 29.92f), new Vector2(0.5f, 6.16f), false, -9988);
            CreateTiledKerb(worldRoot.transform, "KerbE_T", new Vector2(59.85f, 41.58f), new Vector2(0.5f, 6.16f), false, -9988);
            CreateTiledKerb(worldRoot.transform, "KerbE_B", new Vector2(59.85f, 29.92f), new Vector2(0.5f, 6.16f), false, -9988);

            // Taches de sang gothiques autour de l'Autel et sur la cour
            Vector2[] bloodSpots = new Vector2[]
            {
                new Vector2(45.65f, 39.38f), new Vector2(53.46f, 38.72f),
                new Vector2(46.42f, 31.68f), new Vector2(53.24f, 32.34f),
                new Vector2(49.50f, 42.35f), new Vector2(49.72f, 28.82f),
                new Vector2(39.60f, 35.64f), new Vector2(59.62f, 35.97f),
                new Vector2(19.25f, 51.15f), new Vector2(79.20f, 50.82f),
                new Vector2(19.25f, 20.02f), new Vector2(79.20f, 20.02f)
            };
            for (int i = 0; i < bloodSpots.Length; i++)
            {
                Sprite splat = PixelSpriteFactory.GetBloodSplatterSprite(i);
                if (splat == null) continue;
                GameObject sGo = new GameObject("BloodSplat_" + i);
                sGo.transform.SetParent(worldRoot.transform);
                sGo.transform.position = new Vector3(bloodSpots[i].x, bloodSpots[i].y, 0f);
                sGo.transform.rotation = Quaternion.Euler(0f, 0f, (i * 73f) % 360f);
                sGo.transform.localScale = Vector3.one * (0.95f + (i % 3) * 0.25f);
                SpriteRenderer ssr = sGo.AddComponent<SpriteRenderer>();
                ssr.sprite = splat;
                ssr.color = new Color(1f, 1f, 1f, 0.72f);
                ssr.sortingOrder = -9982;
            }

            // Clotures gothiques en fer forge autour du campus (ouvertes devant les portails Nord/Sud)
            CreateTiledFence(worldRoot.transform, "FenceN_L", new Vector2(23.2f, WorldConfig.WorldH - 0.85f), new Vector2(46.4f, 1.5f), true, -9985);
            CreateTiledFence(worldRoot.transform, "FenceN_R", new Vector2(75.8f, WorldConfig.WorldH - 0.85f), new Vector2(46.4f, 1.5f), true, -9985);
            CreateTiledFence(worldRoot.transform, "FenceS_L", new Vector2(23.2f, 0.85f), new Vector2(46.4f, 1.5f), true, -9985);
            CreateTiledFence(worldRoot.transform, "FenceS_R", new Vector2(75.8f, 0.85f), new Vector2(46.4f, 1.5f), true, -9985);
            CreateTiledFence(worldRoot.transform, "FenceW", new Vector2(0.75f, WorldConfig.WorldH * 0.5f), new Vector2(1.0f, WorldConfig.WorldH), false, -9985);
            CreateTiledFence(worldRoot.transform, "FenceE", new Vector2(WorldConfig.WorldW - 0.75f, WorldConfig.WorldH * 0.5f), new Vector2(1.0f, WorldConfig.WorldH), false, -9985);

            // Autel Cramoisi : halo ambiant + socle octogonal + sceau rotatif + cercle de charge
            float altarScale = WorldConfig.AltarRadius / 4f; // 144px / 18ppu = 8u diametre (rayon 4u)
            GameObject altarGo = new GameObject("CrimsonAltar");
            altarGo.transform.SetParent(worldRoot.transform);
            altarGo.transform.position = new Vector3(WorldConfig.AltarPos.x, WorldConfig.AltarPos.y, 0f);

            GameObject altarGlowGo = new GameObject("AltarGlow");
            altarGlowGo.transform.SetParent(altarGo.transform);
            altarGlowGo.transform.localPosition = Vector3.zero;
            altarGlowGo.transform.localScale = Vector3.one * (5.2f * altarScale);
            SpriteRenderer altarGlowSr = altarGlowGo.AddComponent<SpriteRenderer>();
            altarGlowSr.sprite = VfxSpriteAtlas.GetSoftGlowSprite("altar_glow", new Color(0.95f, 0.14f, 0.32f, 0.42f), 64);
            altarGlowSr.sortingOrder = -9979;
            _fx.RegisterFlickerLight(altarGlowSr, 0.90f, 5.2f * altarScale, 2.2f, 0.14f);

            GameObject altarBaseGo = new GameObject("AltarBase");
            altarBaseGo.transform.SetParent(altarGo.transform);
            altarBaseGo.transform.localPosition = Vector3.zero;
            altarBaseGo.transform.localScale = Vector3.one * altarScale;
            SpriteRenderer altarBaseSr = altarBaseGo.AddComponent<SpriteRenderer>();
            altarBaseSr.sprite = EnvironmentSpriteAtlas.GetAltarBaseSprite();
            altarBaseSr.sortingOrder = -9978;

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

            // Batiments gothiques + halos lumineux des fenetres sur la facade sud
            float[] spillFracs = { 0.22f, 0.50f, 0.78f };
            foreach (BuildingData b in GameCatalog.Buildings)
            {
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

            // Arbres principaux (6 styles botaniques + balancement au vent + petales sakura + grimpables)
            ClearClimbableTrees();
            if (WorldConfig.TreesEnabled)
            {
                for (int i = 0; i < GameCatalog.Trees.Length; i++)
                {
                    TreeData t = GameCatalog.Trees[i];
                    int style = i < CampusSceneryData.BaseTreeStyles.Length
                        ? CampusSceneryData.BaseTreeStyles[i]
                        : (t.IsCrimsonCherry ? 0 : 2);
                    GameObject tGo = new GameObject("Tree_" + i);
                    tGo.transform.SetParent(worldRoot.transform);
                    tGo.transform.position = new Vector3(t.Position.x, t.Position.y, 0f);
                    SpriteRenderer tsr = tGo.AddComponent<SpriteRenderer>();
                    tsr.sprite = EnvironmentSpriteAtlas.GetTreeSprite(style);
                    tsr.sortingOrder = Mathf.RoundToInt(-t.Position.y * 100f);
                    _fx.RegisterSwayObject(tGo.transform, 2.2f, 1.4f);
                    if (style == 0 || style == 1) _fx.RegisterCherryTreePoint(t.Position);
                    RegisterClimbableTree(i, t.Position, tGo.transform, tsr);
                }

                // Arbres de bordure supplementaires
                for (int i = 0; i < CampusSceneryData.BorderTrees.Length; i++)
                {
                    CampusSceneryData.ExtraTree et = CampusSceneryData.BorderTrees[i];
                    GameObject tGo = new GameObject("BorderTree_" + i);
                    tGo.transform.SetParent(worldRoot.transform);
                    tGo.transform.position = new Vector3(et.Pos.x, et.Pos.y, 0f);
                    SpriteRenderer tsr = tGo.AddComponent<SpriteRenderer>();
                    tsr.sprite = EnvironmentSpriteAtlas.GetTreeSprite(et.Style);
                    tsr.sortingOrder = Mathf.RoundToInt(-et.Pos.y * 100f);
                    _fx.RegisterSwayObject(tGo.transform, 2.2f, 1.4f);
                    if (et.Style == 0 || et.Style == 1) _fx.RegisterCherryTreePoint(et.Pos);
                }
            }

            // Lampadaires victoriens + halos chaleureux + lucioles
            Sprite lampGlowSprite = VfxSpriteAtlas.GetSoftGlowSprite("lamp_glow", new Color(1f, 0.76f, 0.42f, 0.34f), 64);
            foreach (Vector2 lp in GameCatalog.Lamps)
            {
                GameObject lGo = new GameObject("Lamp");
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
            }

            // 76 accessoires, braseros animes, fontaines, statues, bancs, jardins, piliers & portails
            for (int i = 0; i < CampusSceneryData.Props.Length; i++)
            {
                CampusSceneryData.PropPlacement p = CampusSceneryData.Props[i];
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
                    _fx.RegisterAnimatedSprite(psr, frames, p.Kind == "brazier" ? 7f : 4.5f);
                }

                if (p.Kind == "brazier")
                {
                    _fx.RegisterBrazierPoint(p.Pos + Vector2.up * 0.8f);
                }

                if (p.HasWarmGlow)
                {
                    GameObject pgGo = new GameObject("PropGlow");
                    pgGo.transform.SetParent(pGo.transform);
                    float glowY = p.Kind == "campus_gate" ? 1.2f : (p.Kind == "fountain" ? 0.6f : 0.75f);
                    pgGo.transform.localPosition = new Vector3(0f, glowY, 0f);
                    pgGo.transform.localScale = Vector3.one * p.GlowScale;
                    SpriteRenderer pgSr = pgGo.AddComponent<SpriteRenderer>();
                    pgSr.sprite = VfxSpriteAtlas.GetSoftGlowSprite("prop_glow_" + p.Kind, p.GlowColor, 64);
                    pgSr.sortingOrder = -9980;
                    bool isBrazier = p.Kind == "brazier";
                    _fx.RegisterFlickerLight(pgSr, 0.92f, p.GlowScale, isBrazier ? 6.5f : 3.2f, isBrazier ? 0.16f : 0.10f);
                }

                if (p.SwaysInWind)
                {
                    _fx.RegisterSwayObject(pGo.transform, 2.6f, 1.8f);
                }
            }
        }

        private void CreateTiledCobble(Transform parent, string name, Vector2 pos, Vector2 size, int sortingOrder, bool isPlaza)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.position = new Vector3(pos.x, pos.y, 0f);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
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

        private void CreateTiledFence(Transform parent, string name, Vector2 pos, Vector2 size, bool horizontal, int sortingOrder)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.position = new Vector3(pos.x, pos.y, 0f);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = EnvironmentSpriteAtlas.GetFenceSegmentSprite(horizontal);
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = size;
            sr.sortingOrder = sortingOrder;
        }

        private void BuildPlayer()
        {
            _playerPos = WorldConfig.PlayerStartPos;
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

            RefreshPlayerSprite();
        }
    }
}
