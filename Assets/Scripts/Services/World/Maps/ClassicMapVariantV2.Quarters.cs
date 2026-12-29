using System;
using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Quartiers du campus. Chacun a son sol, ses arbres, sa banniere, sa lumiere et UN objet fort :
    /// jardin des lecteurs, terrasse du cafe, verger des sakuras, ancien cimetiere, roseraie, cour des sciences, terrain de sport.
    /// Peu d'objets, groupes autour de l'objet fort : les grands axes et le tour de l'autel restent vides.
    /// </summary>
    internal static partial class ClassicMapVariantV2
    {
        private struct Extra
        {
            public string Asset;
            public Vector2 Pos;
            public bool Flip;
            public int Frame; // image de la planche ; -1 = au hasard
        }

        private static Extra E(string asset, float x, float y, int frame = -1)
        {
            return new Extra { Asset = asset, Pos = new Vector2(x, y), Frame = frame };
        }

        private static Extra Flipped(string asset, float x, float y)
        {
            return new Extra { Asset = asset, Pos = new Vector2(x, y), Frame = -1, Flip = true };
        }

        private static readonly string[] RecomposedKinds = { "cafe_table", "flowerbed", "bush_0", "bush_1", "ground_petals", "ground_puddle", "bush_2" };

        // Images de la planche des bannieres
        private const int FlagBook = 0, FlagCup = 1, FlagRose = 2, FlagStar = 3, FlagCross = 4 /* reserve */, FlagBat = 5;

        // Collision, ombre et lumiere viennent du catalogue EnvArtV2. Bloquant : jamais sur un axe ni a moins de 11 unites de l'autel.
        private static readonly Extra[] Extras =
        {
            // Regle : une scene par quartier. Chaque objet a une raison d'etre a cote de son voisin ; autour, du vide pour esquiver.

            // ----- Bibliotheque : lecture du soir. Deux bancs adosses a la haie, un lampadaire pour lire, le pupitre du conteur en face
            E("banniere", 16.9f, 41.5f, FlagBook), E("banniere", 22.4f, 41.5f, FlagBook),
            E("lampadaire_double", 12.4f, 51.3f), E("banc_face", 10.3f, 51.1f), E("banc_face", 14.5f, 51.1f), E("pile_livres", 8.6f, 50.8f, 0),
            E("pupitre", 12.4f, 47.6f), E("livre_volant", 12.7f, 49.6f),
            // La fontaine et ses deux bancs
            E("banc_cote", 27.6f, 44.4f), Flipped("banc_cote", 33.6f, 44.4f),

            // ----- Cafe Lunaire : menu a l'entree de la terrasse, une table sous parasol, une table servie et le chat qui attend
            E("banniere", 80.4f, 41.5f, FlagCup), E("banniere", 85.9f, 41.5f, FlagCup),
            E("ardoise_menu", 80.3f, 54.6f),
            E("table_cafe", 77.0f, 53.0f), E("parasol_lune", 77.0f, 53.4f),
            E("table_cafe", 89.2f, 53.0f), E("vapeur_tasse", 89.4f, 53.9f), E("chat_noir", 86.8f, 53.7f),
            E("guirlande_cafe", 77.0f, 50.0f), E("guirlande_cafe", 89.2f, 50.0f),
            E("banc_cote", 70.4f, 44.4f), Flipped("banc_cote", 76.4f, 44.4f),

            // ----- Verger : pique-nique sous les lampions tendus entre deux sakuras
            E("guirlande_lampions", 95.9f, 44.4f), E("nappe_piquenique", 95.9f, 42.3f), E("cartable", 97.9f, 42.2f, 0),
            E("decal_petales", 92.6f, 42.4f),

            // ----- Ancien cimetiere : une allee mene a la crypte, les tombes s'alignent de chaque cote, des bougies sur le seuil
            E("lanterne_sol", 16.6f, 24.4f),
            E("crypte", 10.0f, 29.4f), E("bougies", 7.9f, 28.7f, 0),
            E("tombe", 6.0f, 28.8f, 0), E("tombe", 6.0f, 25.8f, 2), E("tombe", 14.4f, 30.6f, 1), E("tombe", 14.4f, 27.8f, 4),

            // ----- Sororite : roseraie. On entre par une arche, on s'assoit sous la lampe, on ressort par l'autre
            E("banniere", 17.4f, 33.7f, FlagRose), E("banniere", 23.0f, 33.7f, FlagRose),
            E("arche_roses", 24.8f, 28.3f), E("arche_roses", 32.8f, 28.3f),
            E("banc_face", 28.2f, 30.4f), E("lampadaire_double", 30.2f, 30.6f),
            E("parterre_fleurs", 27.2f, 26.2f), E("parterre_fleurs", 30.4f, 26.2f),
            // Devant la porte : lampions d'accueil, boite aux lettres pres des marches, balancoire a l'ombre du sakura
            E("guirlande_lampions", 20.2f, 4.4f), E("boite_lettres", 23.7f, 6.7f), E("balancoire", 10.2f, 3.9f),

            // ----- Observatoire : l'astrolabe entre ses deux cristaux ; devant la facade, une lunette, une lanterne et les cahiers de notes
            E("banniere", 80.7f, 33.7f, FlagStar), E("banniere", 86.3f, 33.7f, FlagStar),
            E("astrolabe", 73.6f, 28.8f), E("cristaux", 71.3f, 28.6f, 0), E("cristaux", 75.9f, 28.6f, 1),
            E("telescope", 77.4f, 4.4f), E("lanterne_sol", 75.8f, 4.2f), E("cartable", 79.0f, 4.0f, 1),

            // ----- Terrain de sport : le ballon devant le but, le public sous la lampe
            E("terrain_sport", 94.6f, 28.0f), E("but_sport", 88.6f, 27.8f), E("but_sport", 100.6f, 27.8f), E("cartable", 91.2f, 27.2f, 2),
            E("gradin", 94.6f, 33.4f), E("lampadaire_double", 91.4f, 33.3f), E("banniere", 97.7f, 33.5f, FlagBat),

            // ----- Grandes allees : la guirlande relie les deux lampadaires, les gargouilles gardent le portail nord
            E("guirlande_cafe", 51.975f, 57.9f), E("guirlande_lampions", 51.975f, 17.4f),
            E("gargouille", 47.2f, 71.0f), E("gargouille", 56.75f, 71.0f),
            E("decal_flaque", 24.5f, 37.5f, 0)
        };

        // 0 sakura, 1 sakura pleureur, 2 cypres, 3 pin, 4 erable, 5 saule, 6 arbre mort
        private static readonly Vector3[] TreeSpots =
        {
            // Bibliotheque : deux cypres encadrent la facade, pins derriere
            T(7.4f, 56.4f, 2), T(31.9f, 56.4f, 2), T(4.4f, 66.0f, 3), T(35.4f, 66.0f, 3),
            // Cafe : un erable pres de la fontaine, un sakura derriere
            T(69.0f, 50.6f, 4), T(98.4f, 62.4f, 0),
            // Verger : les deux sakuras qui portent les lampions, un pleureur au fond
            T(91.2f, 43.9f, 0), T(100.6f, 43.9f, 0), T(97.0f, 51.0f, 1),
            // Cimetiere : l'arbre mort au fond, le saule a l'angle
            T(4.0f, 32.0f, 6), T(2.6f, 20.4f, 5),
            // Sororite : sakuras autour de la balancoire et de la roseraie
            T(6.0f, 4.8f, 1), T(33.6f, 5.4f, 0), T(36.4f, 22.8f, 1),
            // Observatoire : pins, comme sur une colline
            T(67.0f, 14.4f, 3), T(70.0f, 5.0f, 3), T(98.4f, 9.4f, 3), T(68.2f, 22.4f, 3),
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

        // Copie : les decors de l'originale sont partages, il ne faut jamais les modifier
        private static CampusSceneryData.PropPlacement MovedCopy(CampusSceneryData.PropPlacement p, Vector2 pos)
        {
            return new CampusSceneryData.PropPlacement
            {
                Kind = p.Kind, Pos = pos, BlocksMovement = p.BlocksMovement, CollisionRadius = p.CollisionRadius,
                IsGroundDecal = p.IsGroundDecal, IsAnimated = p.IsAnimated, AnimFrameCount = p.AnimFrameCount,
                HasWarmGlow = p.HasWarmGlow, GlowColor = p.GlowColor, GlowScale = p.GlowScale, SwaysInWind = p.SwaysInWind,
                ArtFlip = p.Kind == "bench_v" && pos.x > WorldConfig.AltarPos.x // les bancs de l'allee se font face
            };
        }

        // Haies bloquantes : x, y du bas gauche, longueur, profondeur au sol (la haie est plus haute que son rectangle)
        private static readonly Rect[] Hedges =
        {
            // Bibliotheque : la haie abrite les bancs de lecture. Longueur minimale : 7,5
            new Rect(8.5f, 52.4f, 7.8f, 0.9f)
        };

        private static Vector2[][] QuarterTrails => new[]
        {
            // Jardin des lecteurs, fontaines, puis la place
            new[] { P(18.0f, 49.4f), P(15.4f, 49.4f), P(12.4f, 49.4f), P(9.8f, 49.4f) },
            new[] { P(21.4f, 49.0f), P(24.6f, 46.8f), P(28.2f, 42.6f), P(34.4f, 42.6f), P(41.0f, 43.0f) },
            new[] { P(81.4f, 47.2f), P(78.6f, 46.0f), P(76.0f, 42.6f), P(69.4f, 42.6f), P(63.0f, 43.0f) },
            // Verger
            new[] { P(84.9f, 43.6f), P(87.6f, 42.6f), P(90.6f, 42.2f), P(93.4f, 42.6f) },
            // Cimetiere : des grands axes a la crypte
            new[] { P(18.6f, 25.6f), P(14.6f, 25.5f), P(11.4f, 25.9f), P(10.1f, 28.4f) },
            // Roseraie et cour des sciences : tout droit sous les arches
            new[] { P(22.0f, 28.3f), P(26.0f, 28.3f), P(33.0f, 28.3f), P(37.0f, 29.6f), P(41.0f, 31.6f) },
            new[] { P(81.7f, 27.4f), P(77.6f, 27.0f), P(73.6f, 27.2f), P(69.0f, 28.4f), P(63.0f, 31.6f) }
        };

        private static WorldV2Layout.SowZone[] QuarterLawns => new[]
        {
            // Terrain de sport : pelouse tondue, rien dessus
            Zone(new Rect(86.6f, 22.4f, 16f, 12f), 0f, "touffe_herbe"),
            // Terrasse du cafe : du carrelage
            Zone(new Rect(72.4f, 49.2f, 21.6f, 9f), 0f, "touffe_herbe"),
            Zone(new Rect(0f, 21f, 18f, 14f), 0.17f, "touffe_herbe", "champignons", "cailloux", "decal_racines", "decal_feuilles", "decal_terre_usee"),
            Zone(new Rect(86f, 41f, 18f, 18f), 0.14f, "decal_petales", "decal_petales", "touffe_herbe", "fleurs_nuit"),
            Zone(new Rect(0f, 41f, 45f, 35f), 0.11f, "touffe_herbe", "touffe_herbe", "fleurs_nuit", "decal_feuilles", "decal_mousse"),
            Zone(new Rect(59f, 41f, 27f, 35f), 0.10f, "touffe_herbe", "fleurs_nuit", "decal_feuilles"),
            Zone(new Rect(0f, 0f, 45f, 35f), 0.14f, "fleurs_nuit", "fleurs_nuit", "touffe_herbe", "decal_petales"),
            Zone(new Rect(59f, 0f, 45f, 35f), 0.10f, "touffe_herbe", "cailloux", "champignons", "decal_mousse"),
            Zone(new Rect(0f, 0f, WorldConfig.WorldW, WorldConfig.WorldH), 0.11f, "touffe_herbe", "touffe_herbe", "fleurs_nuit", "decal_feuilles")
        };

        // Les nouveaux quartiers d'abord : le premier rectangle qui contient le point donne le nom
        private static MapZoneLabel[] BuildZones(MapVariantDefinition v1)
        {
            List<MapZoneLabel> list = new List<MapZoneLabel>
            {
                NamedZone(new Rect(0f, 21f, 17.8f, 13.8f), "ANCIEN CIMETIERE", "OLD CEMETERY", "VIEJO CEMENTERIO", "ALTER FRIEDHOF", "VECCHIO CIMITERO", "ANTIGO CEMITERIO"),
                NamedZone(new Rect(22.4f, 21f, 14f, 13.8f), "ROSERAIE", "ROSE GARDEN", "ROSALEDA", "ROSENGARTEN", "ROSETO", "ROSEIRAL"),
                NamedZone(new Rect(86.6f, 21f, 17.4f, 13.8f), "TERRAIN DE SPORT", "SPORTS FIELD", "CAMPO DE DEPORTES", "SPORTPLATZ", "CAMPO SPORTIVO", "CAMPO DESPORTIVO"),
                NamedZone(new Rect(67f, 21f, 14.6f, 13.8f), "COUR DES SCIENCES", "SCIENCE COURT", "PATIO DE CIENCIAS", "HOF DER WISSENSCHAFTEN", "CORTE DELLE SCIENZE", "PATIO DAS CIENCIAS"),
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
