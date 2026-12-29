using System;
using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Quartiers du campus : le sol, les arbres et le nom les distinguent, pas les objets.
    /// Tout ce qui est debout est solide et rare (voir IsSolidProp) : la place est laissee a la fuite.
    /// </summary>
    internal static partial class ClassicMapVariantV2
    {
        private struct Extra
        {
            public string Asset;
            public Vector2 Pos;
            public int Frame; // image de la planche ; -1 = au hasard
        }

        private static Extra E(string asset, float x, float y, int frame = -1)
        {
            return new Extra { Asset = asset, Pos = new Vector2(x, y), Frame = frame };
        }

        private static readonly string[] RecomposedKinds = { "ground_petals", "ground_puddle" };

        // Collision, ombre et lumiere viennent du catalogue EnvArtV2. Debout = solide : jamais sur un axe ni a moins de 11 unites de l'autel.
        private static readonly Extra[] Extras =
        {
            // Ancien cimetiere : la crypte au bout de son allee
            E("crypte", 10.0f, 29.4f),
            // A plat : petales du verger, terrain de sport trace au sol, flaque
            E("decal_petales", 92.6f, 42.4f),
            E("terrain_sport", 94.6f, 28.0f),
            E("decal_flaque", 24.5f, 37.5f, 0)
        };

        // 0 sakura, 1 sakura pleureur, 2 cypres, 3 pin, 4 erable, 5 saule, 6 arbre mort
        private static readonly Vector3[] TreeSpots =
        {
            // Bibliotheque : deux cypres encadrent la facade, pins derriere
            T(7.4f, 56.4f, 2), T(31.9f, 56.4f, 2), T(4.4f, 66.0f, 3), T(35.4f, 66.0f, 3),
            // Cafe et verger : des sakuras contre la grille est
            T(98.4f, 62.4f, 0), T(97.0f, 51.0f, 1), T(100.6f, 43.9f, 0),
            // Cimetiere : l'arbre mort au fond, le saule a l'angle
            T(4.0f, 32.0f, 6), T(2.6f, 20.4f, 5),
            // Sororite : un sakura de chaque cote
            T(6.0f, 4.8f, 1), T(33.6f, 5.4f, 0),
            // Observatoire : pins de chaque cote
            T(70.0f, 5.0f, 3), T(98.4f, 9.4f, 3),
            // Portail nord
            T(43.0f, 70.4f, 0), T(61.0f, 70.4f, 0)
        };

        private static Vector3 T(float x, float y, int style) => new Vector3(x, y, style);

        private static CampusSceneryData.ExtraTree[] BuildTrees(Func<string, bool> hasArt)
        {
            List<CampusSceneryData.ExtraTree> list = new List<CampusSceneryData.ExtraTree>(TreeSpots.Length);
            foreach (Vector3 t in TreeSpots)
            {
                int style = (int)t.z;
                if (style >= EnvArtV2.LegacyTreeStyles && !hasArt(EnvArtV2.TreeAssets[style])) continue;
                list.Add(new CampusSceneryData.ExtraTree { Pos = new Vector2(t.x, t.y), Style = style });
            }
            return list.ToArray();
        }

        private static Vector2[][] QuarterTrails => new[]
        {
            // Fontaines, puis la place
            new[] { P(21.4f, 49.0f), P(24.6f, 46.8f), P(28.2f, 42.6f), P(34.4f, 42.6f), P(41.0f, 43.0f) },
            new[] { P(81.4f, 47.2f), P(78.6f, 46.0f), P(76.0f, 42.6f), P(69.4f, 42.6f), P(63.0f, 43.0f) },
            // Verger
            new[] { P(84.9f, 43.6f), P(87.6f, 42.6f), P(90.6f, 42.2f), P(93.4f, 42.6f) },
            // Cimetiere : des grands axes a la crypte
            new[] { P(18.6f, 25.6f), P(14.6f, 25.5f), P(11.4f, 25.9f), P(10.1f, 28.4f) },
            // De la sororite et de l'observatoire a la place
            new[] { P(22.0f, 28.3f), P(26.0f, 28.3f), P(33.0f, 28.3f), P(37.0f, 29.6f), P(41.0f, 31.6f) },
            new[] { P(81.7f, 27.4f), P(77.6f, 27.0f), P(73.6f, 27.2f), P(69.0f, 28.4f), P(63.0f, 31.6f) }
        };

        private static WorldV2Layout.SowZone[] QuarterLawns => new[]
        {
            // Terrain de sport : pelouse tondue, rien dessus
            Zone(new Rect(86.6f, 22.4f, 16f, 12f), 0f, "touffe_herbe"),
            // Terrasse du cafe : du carrelage
            Zone(new Rect(72.4f, 49.2f, 21.6f, 9f), 0f, "touffe_herbe"),
            Zone(new Rect(0f, 21f, 18f, 14f), 0.17f, "touffe_herbe", "decal_racines", "decal_feuilles", "decal_terre_usee"),
            Zone(new Rect(86f, 41f, 18f, 18f), 0.14f, "decal_petales", "decal_petales", "touffe_herbe", "fleurs_nuit"),
            Zone(new Rect(0f, 41f, 45f, 35f), 0.11f, "touffe_herbe", "touffe_herbe", "fleurs_nuit", "decal_feuilles", "decal_mousse"),
            Zone(new Rect(59f, 41f, 27f, 35f), 0.10f, "touffe_herbe", "fleurs_nuit", "decal_feuilles"),
            Zone(new Rect(0f, 0f, 45f, 35f), 0.14f, "fleurs_nuit", "fleurs_nuit", "touffe_herbe", "decal_petales"),
            Zone(new Rect(59f, 0f, 45f, 35f), 0.10f, "touffe_herbe", "decal_mousse"),
            Zone(new Rect(0f, 0f, WorldConfig.WorldW, WorldConfig.WorldH), 0.11f, "touffe_herbe", "touffe_herbe", "fleurs_nuit", "decal_feuilles")
        };

        // Les nouveaux quartiers d'abord : le premier rectangle qui contient le point donne le nom
        private static MapZoneLabel[] BuildZones(MapVariantDefinition v1)
        {
            List<MapZoneLabel> list = new List<MapZoneLabel>
            {
                NamedZone(new Rect(0f, 21f, 17.8f, 13.8f), "ANCIEN CIMETIERE", "OLD CEMETERY", "VIEJO CEMENTERIO", "ALTER FRIEDHOF", "VECCHIO CIMITERO", "ANTIGO CEMITERIO"),
                NamedZone(new Rect(86.6f, 21f, 17.4f, 13.8f), "TERRAIN DE SPORT", "SPORTS FIELD", "CAMPO DE DEPORTES", "SPORTPLATZ", "CAMPO SPORTIVO", "CAMPO DESPORTIVO"),
                NamedZone(new Rect(87f, 40.3f, 17f, 17f), "VERGER DES SAKURAS", "SAKURA ORCHARD", "HUERTO DE SAKURAS", "SAKURA-HAIN", "FRUTTETO DEI SAKURA", "POMAR DE SAKURAS")
            };
            list.AddRange(v1.Zones);
            return list.ToArray();
        }

        private static MapZoneLabel NamedZone(Rect r, string fr, string en, string es, string de, string it, string pt)
        {
            return new MapZoneLabel { Bounds = r, NameFr = fr, NameEn = en, NameEs = es, NameDe = de, NameIt = it, NamePt = pt };
        }
    }
}
