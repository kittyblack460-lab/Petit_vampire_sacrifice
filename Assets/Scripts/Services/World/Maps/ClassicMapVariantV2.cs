using System;
using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Carte principale v2 : meme disposition que l'originale (autel, batiments, axes, lampadaires, decors),
    /// enrichie par des donnees. Meme Id "classic" : sauvegardes, meteo et NG+ ne changent pas.
    /// Composition des quartiers (arbres, decors, haies, semis, noms) : ClassicMapVariantV2.Quarters.cs.
    /// </summary>
    internal static partial class ClassicMapVariantV2
    {
        private static MapVariantDefinition _cached;

        public static MapVariantDefinition Get()
        {
            if (_cached == null) _cached = Build(EnvArtV2.Has);
            return _cached;
        }

        /// <summary>hasArt : un decor sans equivalent actuel n'est garde, avec sa collision, que si son PNG existe.</summary>
        internal static MapVariantDefinition Build(Func<string, bool> hasArt)
        {
            MapVariantDefinition v1 = ClassicMapVariant.Get();
            return new MapVariantDefinition
            {
                Id = v1.Id,
                NgPlusScenario = v1.NgPlusScenario,
                NgPlusBadgeFr = v1.NgPlusBadgeFr,
                NgPlusBadgeEn = v1.NgPlusBadgeEn,
                NgPlusBadgeEs = v1.NgPlusBadgeEs,
                NgPlusFeatureFr = v1.NgPlusFeatureFr,
                NgPlusFeatureEn = v1.NgPlusFeatureEn,
                NgPlusFeatureEs = v1.NgPlusFeatureEs,
                DisplayNameFr = v1.DisplayNameFr,
                DisplayNameEn = v1.DisplayNameEn,
                DisplayNameEs = v1.DisplayNameEs,
                TaglineFr = v1.TaglineFr,
                TaglineEn = v1.TaglineEn,
                TaglineEs = v1.TaglineEs,
                VibeTagsFr = v1.VibeTagsFr,
                VibeTagsEn = v1.VibeTagsEn,
                VibeTagsEs = v1.VibeTagsEs,
                AccentColor = v1.AccentColor,
                CameraBgColor = v1.CameraBgColor,
                BaseGroundKind = v1.BaseGroundKind,
                BaseGroundTint = v1.BaseGroundTint,
                FenceTint = v1.FenceTint,
                LampGlowColor = v1.LampGlowColor,
                AltarGlowColor = v1.AltarGlowColor,
                UseClassicCrossLayout = false,
                ShowPerimeterFence = true,
                EnableTrees = true,
                NorthSouthGateGap = v1.NorthSouthGateGap,
                AltarPos = v1.AltarPos,
                PlayerStartPos = v1.PlayerStartPos,
                DefaultZoneFr = v1.DefaultZoneFr,
                DefaultZoneEn = v1.DefaultZoneEn,
                DefaultZoneEs = v1.DefaultZoneEs,
                Buildings = v1.Buildings,
                Lamps = v1.Lamps,
                LampRadius = 0.35f,
                BloodSpots = v1.BloodSpots,
                Zones = BuildZones(v1),
                Surfaces = BuildSurfaces(v1, hasArt),
                Trees = BuildTrees(hasArt),
                Props = BuildProps(v1, hasArt),
                V2 = BuildLayout()
            };
        }

        // =====================================================================
        // SOLS : memes rectangles que BuildClassicCrossSurfaces, allees des batiments prolongees sous leur facade
        // =====================================================================
        private const float PathW = 6.2f;
        private const float PathH = 5.5f;
        private const float SideW = 3.5f;
        private const float UnderBuilding = 3f;
        private const float PlazaW = 21.74f;
        private const float PlazaH = 18.70f;

        private static MapSurfaceRect[] BuildSurfaces(MapVariantDefinition v1, Func<string, bool> hasArt)
        {
            float cx = v1.AltarPos.x;
            float cy = v1.AltarPos.y;
            float top = cy + PathH * 0.5f - 1.15f;
            float bottom = cy - PathH * 0.5f + 1.15f;
            List<MapSurfaceRect> list = new List<MapSurfaceRect>
            {
                Surface("PathV", "cobble", new Vector2(cx, cy), new Vector2(PathW, WorldConfig.WorldH - 5.5f), -9990),
                Surface("PathH", "cobble", new Vector2(cx, cy), new Vector2(WorldConfig.WorldW - 5.5f, PathH), -9990)
            };
            for (int i = 0; i < v1.Buildings.Length; i++)
            {
                Rect b = v1.Buildings[i].Bounds;
                bool north = b.yMin > cy;
                // L'allee continue sous le batiment : ni bord ni coin d'herbe devant la porte
                float y0 = north ? top : b.yMax - UnderBuilding;
                float y1 = north ? b.yMin + UnderBuilding : bottom;
                list.Add(Surface("Path_" + v1.Buildings[i].Id, "cobble",
                    new Vector2(b.center.x, (y0 + y1) * 0.5f), new Vector2(SideW, y1 - y0), -9990));
            }
            list.Add(Surface("Plaza", "plaza", new Vector2(cx, cy), new Vector2(PlazaW, PlazaH), -9989));

            // Sols de quartier, sous les allees : poses seulement quand leur PNG existe
            AddQuarter(list, hasArt, "Terrasse", "tile_terrasse", new Rect(73.0f, 49.8f, 20.4f, 8.0f));
            AddQuarter(list, hasArt, "Cimetiere", "tile_terre", new Rect(3.2f, 22.8f, 13.6f, 10.6f));
            return list.ToArray();
        }

        private static MapSurfaceRect Surface(string name, string kind, Vector2 center, Vector2 size, int order)
        {
            return new MapSurfaceRect { Name = name, SurfaceKind = kind, Center = center, Size = size, SortingOrder = order };
        }

        private static void AddQuarter(List<MapSurfaceRect> list, Func<string, bool> hasArt, string name, string kind, Rect r)
        {
            if (hasArt(kind)) list.Add(Surface(name, kind, r.center, r.size, -9995));
        }

        // =====================================================================
        // DECORS : le peu qui reste de l'originale, puis les nouveaux
        // =====================================================================
        /// <summary>
        /// Regle de lecture de la carte : ce qui est debout arrete le vampire, ce qui est a plat se traverse.
        /// Le campus reste donc presque vide pour pouvoir fuir la meute : fontaines, crypte, arbres et lampadaires.
        /// </summary>
        internal static bool IsSolidProp(string kind) => kind == "fountain" || kind == "crypte";

        // Piliers et portails font partie de l'enceinte, au-dela de la limite du joueur
        internal static bool IsBorderProp(string kind) => kind == "fence_pillar" || kind == "campus_gate";

        private static CampusSceneryData.PropPlacement[] BuildProps(MapVariantDefinition v1, Func<string, bool> hasArt)
        {
            List<CampusSceneryData.PropPlacement> list = new List<CampusSceneryData.PropPlacement>(v1.Props.Length + Extras.Length);
            for (int i = 0; i < v1.Props.Length; i++)
            {
                CampusSceneryData.PropPlacement p = v1.Props[i];
                if (!p.IsGroundDecal && !IsSolidProp(p.Kind) && !IsBorderProp(p.Kind)) continue;
                // Ces decors sont replaces quartier par quartier des que leur nouvelle image existe
                if (System.Array.IndexOf(RecomposedKinds, p.Kind) >= 0 && hasArt(EnvArtV2.AssetForProp(p.Kind))) continue;
                if (p.Kind == "fountain")
                {
                    p = p.Clone(); // partagee avec la carte d'origine : ne jamais la modifier
                    p.CollisionOffset = new Vector2(0f, 0.7f);
                }
                list.Add(p);
            }
            for (int i = 0; i < Extras.Length; i++)
            {
                EnvArtV2.Asset def = EnvArtV2.Find(Extras[i].Asset);
                if (def == null || !hasArt(def.Name)) continue;
                list.Add(new CampusSceneryData.PropPlacement
                {
                    Kind = def.Name,
                    Pos = Extras[i].Pos,
                    ArtFrame = Extras[i].Frame + 1,
                    BlocksMovement = def.Block > 0f,
                    CollisionRadius = def.Block,
                    CollisionOffset = def.Name == "crypte" ? new Vector2(0f, 1.6f) : Vector2.zero,
                    IsGroundDecal = def.View == EnvArtV2.ArtView.Ground,
                    SwaysInWind = def.Sways
                });
            }
            return list.ToArray();
        }

        // =====================================================================
        // COMPOSITION PROPRE A LA V2
        // =====================================================================
        private static WorldV2Layout.Spot S(string asset, float x, float y, int frame = 0)
        {
            return new WorldV2Layout.Spot { Asset = asset, Pos = new Vector2(x, y), Frame = frame };
        }

        private static Vector2 P(float x, float y) => new Vector2(x, y);

        private static WorldV2Layout BuildLayout()
        {
            return new WorldV2Layout
            {
                Trails = QuarterTrails,
                GroundSpots = new[]
                {
                    // Un medaillon devant chaque batiment : livre, lune, rose, etoile
                    S("medaillon", 19.64f, 54.35f, 0),
                    S("medaillon", 83.16f, 54.35f, 1),
                    S("medaillon", 20.21f, 21.25f, 2),
                    S("medaillon", 83.48f, 21.25f, 3)
                },
                WallSpots = new[]
                {
                    S("mur_ruine", 9.0f, 75.2f, 0), S("mur_ruine", 25.5f, 75.2f, 1), S("mur_ruine", 40.0f, 75.2f, 2),
                    S("mur_ruine", 64.0f, 75.2f, 0), S("mur_ruine", 78.5f, 75.2f, 1), S("mur_ruine", 95.0f, 75.2f, 2),
                    S("mur_ruine", -0.8f, 14.0f, 1), S("mur_ruine", -0.8f, 33.0f, 0), S("mur_ruine", -0.8f, 60.0f, 2),
                    S("mur_ruine", 104.7f, 14.0f, 2), S("mur_ruine", 104.7f, 42.0f, 1), S("mur_ruine", 104.7f, 63.0f, 0)
                },
                Attachments = new[]
                {
                    new WorldV2Layout.Attachment { BuildingId = "observatory", Asset = "coupole_telescope", Offset = P(0f, 6.088f) },
                    new WorldV2Layout.Attachment { BuildingId = "cafe", Asset = "enseigne_cafe", Offset = P(5.147f, 4.501f) },
                    new WorldV2Layout.Attachment { BuildingId = "library", Asset = "fumee_cheminee", Offset = P(-6.987f, 10.397f) },
                    new WorldV2Layout.Attachment { BuildingId = "cafe", Asset = "fumee_cheminee", Offset = P(6.56f, 11.013f) },
                    new WorldV2Layout.Attachment { BuildingId = "dorms", Asset = "fumee_cheminee", Offset = P(-3.093f, 9.565f) },
                    new WorldV2Layout.Attachment { BuildingId = "dorms", Asset = "fumee_cheminee", Offset = P(3.093f, 9.565f) }
                },
                LawnZones = QuarterLawns,
                Paved = Zone(new Rect(0f, 0f, WorldConfig.WorldW, WorldConfig.WorldH), 0.09f, "decal_fissure", "decal_fissure", "decal_feuilles")
            };
        }

        private static WorldV2Layout.SowZone Zone(Rect area, float density, params string[] assets)
        {
            return new WorldV2Layout.SowZone { Area = area, Density = density, Assets = assets };
        }
    }
}
