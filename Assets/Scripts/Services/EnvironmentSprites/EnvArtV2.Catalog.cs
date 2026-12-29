using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Catalogue des images de la map v2 : case, nombre d'images, pivot, puis comportement en jeu.
    /// Ajouter un asset = ajouter une ligne ici et le PNG du meme nom dans GothicArt/World/V2.
    /// </summary>
    public static partial class EnvArtV2
    {
        // Vue decor : pied de l'objet au centre de la case, a 7 px du bas (marge de 6 px + le contour)
        internal const float FootPx = 7f;

        internal enum ArtView
        {
            Tile,   // raccord, pivot au centre
            Ground, // vue de dessus, pivot au centre
            Decor,  // vue de face, pivot au pied
            Soft    // image douce ou particule teintee par le jeu
        }

        internal sealed class Asset
        {
            public string Name;
            public int Cell;            // largeur d'une case en pixels
            public int Frames = 1;
            public ArtView View = ArtView.Decor;
            public Vector2? Pivot;      // null = pivot normal de la vue
            public float Fps;           // 0 = images fixes, ce sont des variantes
            public bool PingPong;       // aller puis retour
            public int Sort;            // decalage d'ordre d'affichage
            public float Block;         // rayon bloquant conseille, 0 = on passe a travers
            public float ShadowW;       // ombre au pied, en unites, 0 = aucune
            public float ShadowL;
            public bool Sways;
            public bool Fades;          // s'estompe quand quelqu'un passe derriere
            public float LightR;        // lumiere, en unites, 0 = aucune
            public float LightY = 1f;   // hauteur de la flamme si le calque _lumiere manque
            public float OldLightY = 1f; // hauteur de la flamme sur le dessin actuel
            public float Halo = 1f;     // halo visible dans l'air, centre sur la flamme
            public float LightPower = 1f;
            public float LightMerge = 0.9f; // flammes plus proches que cela : une seule lumiere
            public Color Light = new Color(1f, 0.62f, 0.30f);
        }

        private static readonly Color Fire = new Color(1f, 0.52f, 0.24f);
        private static readonly Color Moon = new Color(0.58f, 0.74f, 1f);
        private static readonly Color Crimson = new Color(1f, 0.16f, 0.26f);

        private static Asset Tile(string name, int cell, int frames = 1)
        {
            return new Asset { Name = name, Cell = cell, Frames = frames, View = ArtView.Tile };
        }

        private static Asset Ground(string name, int cell, int frames = 1)
        {
            return new Asset { Name = name, Cell = cell, Frames = frames, View = ArtView.Ground };
        }

        private static Asset Soft(string name, int cell, int frames = 1, Vector2? pivot = null)
        {
            return new Asset { Name = name, Cell = cell, Frames = frames, View = ArtView.Soft, Pivot = pivot };
        }

        private static Asset Decor(string name, int cell, int frames = 1, float block = 0f, float shadow = 0f, float length = 0f)
        {
            return new Asset { Name = name, Cell = cell, Frames = frames, Block = block, ShadowW = shadow, ShadowL = length };
        }

        private static Asset Tree(string name)
        {
            return new Asset { Name = name, Cell = 256, Block = 0.65f, ShadowW = 3.6f, ShadowL = 3.4f, Sways = true, Fades = true };
        }

        internal static readonly Asset[] Catalog =
        {
            // A. Sols et chemins
            Tile("tile_herbe", 300),
            Tile("tile_allee", 300),
            Tile("tile_parvis", 300),
            Tile("tile_terre", 300),
            Tile("tile_terrasse", 300),
            Tile("bord_terre", 150, 4),          // N, S, E, O du cimetiere
            Ground("coin_terre", 84, 4),         // NE, NO, SE, SO
            Tile("bord_terrasse", 84, 4),
            Ground("coin_terrasse", 84, 4),
            Tile("bord_allee", 150, 4),          // N, S, E, O : la limite du pave passe au milieu de la case
            Ground("coin_allee", 84, 8),         // sortants NE, NO, SE, SO puis rentrants NE, NO, SE, SO
            Ground("bout_parvis", 84, 8),        // fin de bordure au depart d'une allee : cotes N/S puis E/O, NE, NO, SE, SO
            Tile("seuil_parvis", 84, 4),         // N, S, E, O : ouverture d'une allee sur la place
            Ground("carreau_argent", 60, 2),     // projectiles : centres, pointe a droite
            Ground("jet_eau_benite", 60, 4),
            Ground("fleche_bois", 60),
            Ground("lance_bois", 60),
            Tile("bordure_parvis", 84, 8),       // cotes N, S, E, O puis coins NE, NO, SE, SO
            Ground("dalle_sentier", 60, 8),
            Ground("anneau_autel", 256, 4),      // quarts NE, NO, SE, SO : le centre de l'autel touche le coin interieur
            Ground("medaillon", 144, 4),         // livre, lune, rose, etoile

            // B. Details au sol
            Ground("decal_mousse", 112, 4),
            Ground("decal_terre_usee", 144, 4),
            Ground("decal_feuilles", 84, 4),
            Ground("decal_petales", 84, 4),
            Ground("decal_flaque", 112, 3),
            Ground("decal_fissure", 84, 4),
            Ground("decal_racines", 112, 3),
            Decor("touffe_herbe", 60, 6),
            Decor("fleurs_nuit", 60, 6),
            Decor("champignons", 60, 4),
            Decor("cailloux", 60, 6),

            // C. Batiments : une seule image, hauteur libre, fenetres allumees dans <nom>_lumiere
            Decor("bat_bibliotheque", 750, shadow: 20f, length: 3.2f),
            Decor("bat_cafe", 750, shadow: 20f, length: 3.2f),
            Decor("bat_sororite", 788, shadow: 21f, length: 3.2f),
            Decor("bat_observatoire", 732, shadow: 19.5f, length: 3.2f),
            new Asset { Name = "coupole_telescope", Cell = 256, Frames = 16, Fps = 4f, PingPong = true },
            new Asset { Name = "enseigne_cafe", Cell = 112, Frames = 10, Fps = 8f, PingPong = true },

            // D. Enceinte
            Decor("grille_face", 150),
            Tile("grille_cote", 150),
            new Asset { Name = "pilier_lune", Cell = 112, ShadowW = 1.1f, ShadowL = 1.6f, LightR = 1.8f, LightY = 2.1f, OldLightY = 1.6f, LightPower = 0.4f, Halo = 0.35f, Light = Crimson },
            new Asset { Name = "portail", Cell = 320, ShadowW = 6f, ShadowL = 2.4f, LightR = 4.6f, LightY = 2f, OldLightY = 2f, Halo = 0.7f },
            Decor("mur_ruine", 144, 3, 0f, 3.2f, 1.6f),
            Decor("foret_fond", 256, 3),

            // E. Lumieres
            new Asset { Name = "lampadaire", Cell = 144, ShadowW = 0.9f, ShadowL = 2.2f, LightR = 6.4f, LightY = 2.15f, OldLightY = 1.77f },
            new Asset { Name = "lampadaire_double", Cell = 144, Block = 0.35f, ShadowW = 1.1f, ShadowL = 2.2f, LightR = 6.8f, LightY = 2.15f },
            new Asset { Name = "lanterne_sol", Cell = 60, ShadowW = 0.6f, ShadowL = 0.6f, LightR = 2.8f, LightY = 0.4f, LightPower = 0.8f },
            new Asset { Name = "brasero", Cell = 112, Frames = 8, Fps = 10f, Block = 0.55f, ShadowW = 1.3f, ShadowL = 1.2f, LightR = 5.6f, LightY = 1.5f, OldLightY = 1.4f, Light = Fire },
            new Asset { Name = "candelabre", Cell = 84, Frames = 8, Fps = 10f, Block = 0.35f, ShadowW = 0.8f, ShadowL = 1.1f, LightR = 3.6f, LightY = 1.2f },
            new Asset { Name = "guirlande_cafe", Cell = 256, Frames = 4, Fps = 3f, Sort = 300, LightR = 1.8f, LightY = 1.9f, LightPower = 0.42f, Halo = 0.6f, LightMerge = 0.6f },
            new Asset { Name = "guirlande_lampions", Cell = 256, Frames = 4, Fps = 3f, Sort = 300, LightR = 1.8f, LightY = 1.9f, LightPower = 0.42f, Halo = 0.6f, LightMerge = 0.6f, Light = new Color(1f, 0.52f, 0.66f) },
            Decor("banniere", 112, 6, 0f, 0.6f, 1.6f),
            new Asset { Name = "bougies", Cell = 60, Frames = 4, LightR = 1.9f, LightY = 0.3f, LightPower = 0.75f, Light = Fire },

            // F. Vegetation
            Tree("sakura_grand"),
            Tree("sakura_pleureur"),
            Tree("cypres"),
            Tree("pin_nocturne"),
            Tree("erable_sang"),
            Tree("saule_lune"),
            Tree("arbre_mort"),
            Decor("souche", 84, 1, 0.5f, 1.2f, 0.7f),
            new Asset { Name = "buisson_sauvage", Cell = 84, ShadowW = 1.5f, ShadowL = 0.8f, Sways = true },
            new Asset { Name = "buisson_roses", Cell = 84, ShadowW = 1.5f, ShadowL = 0.8f, Sways = true },
            new Asset { Name = "topiaire", Cell = 84, Block = 0.42f, ShadowW = 1.2f, ShadowL = 1f, Sways = true },
            Decor("haie", 150, 3),               // milieu, bout gauche, bout droit
            Decor("parterre_fleurs", 112, 1, 0.55f, 2.2f, 0.6f),
            new Asset { Name = "arche_roses", Cell = 168, ShadowW = 3f, ShadowL = 1.8f, Fades = true },

            // G. Monuments et mobilier
            new Asset { Name = "fontaine", Cell = 144, Frames = 8, Fps = 8f, Block = 1.15f, ShadowW = 2.8f, ShadowL = 1.2f, LightR = 3.8f, LightY = 0.9f, OldLightY = 0.9f, LightPower = 0.6f, Halo = 0.4f, Light = Moon },
            Decor("statue_ange", 144, 1, 0.65f, 1.6f, 2.2f),
            Decor("gargouille", 112, 1, 0.55f, 1.4f, 1.3f),
            Decor("banc_face", 112, 1, 0.55f, 2.2f, 0.7f),
            Decor("banc_cote", 84, 1, 0.50f, 1.2f, 0.7f),
            Decor("panneau_affichage", 84, 1, 0.50f, 1.5f, 1.2f),
            Decor("colonne_brisee", 112, 2, 0.55f, 1.2f, 1.4f),
            Decor("urne", 84, 2, 0.40f, 0.9f, 0.9f),

            // H. Quartiers
            Decor("pile_livres", 60, 3, 0f, 0.8f, 0.5f),
            Decor("pupitre", 84, 1, 0.45f, 1f, 1f),
            Decor("globe_ancien", 84, 1, 0.45f, 1f, 1f),
            new Asset { Name = "table_cafe", Cell = 84, Block = 0.55f, ShadowW = 1.5f, ShadowL = 0.8f, LightR = 2.2f, LightY = 0.9f, OldLightY = 0.9f, LightPower = 0.6f, Halo = 0.6f },
            Decor("parasol_lune", 112, 1, 0.45f, 2.2f, 1.6f),
            Decor("ardoise_menu", 60, 1, 0.35f, 0.8f, 0.7f),
            Decor("tonneaux", 84, 1, 0.55f, 1.5f, 0.9f),
            new Asset { Name = "balancoire", Cell = 144, Frames = 14, Fps = 10f, PingPong = true, Block = 0.80f, ShadowW = 2.8f, ShadowL = 1.6f },
            Ground("nappe_piquenique", 112),
            Decor("boite_lettres", 60, 1, 0.35f, 0.7f, 0.9f),
            Decor("telescope", 112, 1, 0.55f, 1.3f, 1.5f),
            new Asset { Name = "astrolabe", Cell = 112, Frames = 18, Fps = 7.5f, Block = 0.70f, ShadowW = 1.6f, ShadowL = 1.4f, LightR = 2.8f, LightPower = 0.5f, Halo = 0.3f, Light = Moon },
            new Asset { Name = "cristaux", Cell = 84, Frames = 3, Block = 0.45f, ShadowW = 1.1f, ShadowL = 0.8f, LightR = 3f, LightY = 0.6f, LightPower = 0.8f, Halo = 0.5f, Light = Moon },
            Ground("terrain_sport", 512),
            Decor("gradin", 168, 1, 1.05f, 4f, 1.2f),
            Decor("but_sport", 144, 1, 0.30f, 1.6f, 1.6f),
            Decor("cartable", 60, 3, 0f, 0.8f, 0.4f),
            Decor("tombe", 84, 5, 0.45f, 1.1f, 0.9f),
            new Asset { Name = "crypte", Cell = 192, Block = 1.90f, ShadowW = 4.2f, ShadowL = 2.4f, Fades = true },
            Decor("cercueil_ouvert", 112, 1, 0.80f, 2f, 0.6f),

            // I. Vie et effets animes
            Decor("corbeau", 60, 16),            // 0-5 pose, 6-8 envol, 9-14 vol, 15 atterrissage
            new Asset { Name = "chat_noir", Cell = 60, Frames = 8, Fps = 5f, ShadowW = 0.8f, ShadowL = 0.4f },
            new Asset { Name = "papillon_nuit", Cell = 60, Frames = 4, Fps = 8f, View = ArtView.Ground },
            new Asset { Name = "feu_follet", Cell = 60, Frames = 8, Fps = 8f, View = ArtView.Ground },
            new Asset { Name = "livre_volant", Cell = 60, Frames = 8, Fps = 8f, View = ArtView.Ground },
            new Asset { Name = "fumee_cheminee", Cell = 112, Frames = 8, Fps = 6f },
            new Asset { Name = "vapeur_tasse", Cell = 60, Frames = 8, Fps = 7f, Sort = 140 },

            // J. Lumieres et ambiance : images douces (Bilinear) et particules (Point), teintees par le jeu
            Soft("halo_rond", 256),
            Soft("halo_sol", 256),
            Soft("lueur_fenetre", 256, 1, new Vector2(0.5f, 0.85f)), // bas de la fenetre, la lumiere descend
            Soft("rayon_lune", 256, 3, new Vector2(0.5f, 0.0625f)), // 3 dessins de stries, base du rayon a 16 px du bas
            Soft("flaque_lune", 256),
            Soft("brume", 256, 4),
            Soft("ombre_ronde", 128),
            Soft("ombre_longue", 256, 1, new Vector2(0.875f, 0.875f)), // pied a 32 px du haut et de la droite
            Soft("reflet_eau", 112, 4),
            Soft("lune_sang", 640),
            Soft("lune_sang_reflet", 112, 6),    // etangs
            Soft("lune_sang_flaque", 60, 6),     // flaques et fontaines
            Ground("chauve_souris", 60, 8),
            Soft("petale", 60, 6),
            Soft("feuille", 24, 36),             // 6 images par sorte : petale, feuille, erable, saule, pin, plume
            Soft("braise", 60, 4),
            Soft("luciole", 60, 4),
            Soft("poussiere", 60, 6),
            Soft("etincelle", 60, 6),
            Soft("goutte_pluie", 60, 3),
            Soft("goutte_pluie_sang", 60, 3),
            Soft("eclaboussure", 60, 6),
            Soft("eclaboussure_sang", 60, 6),
            Soft("tache_sang", 60, 4),
            Soft("onde_flaque", 112, 6),

            // K. Autel et sacrifice : affiches par Fit, a la taille et avec le pivot du sprite actuel
            Ground("autel_socle", 300, 2),       // froid, eveille
            Ground("autel_sceau", 300, 2),       // calme, rituel
            Decor("autel_bougie", 60, 4),
            Ground("autel_fissures", 300),
            Ground("autel_couronne", 320),
            Ground("autel_couronne_int", 300),
            Ground("autel_noeud", 112, 3),       // runique, majeur, eclipse
            Ground("autel_noeud_int", 112, 3),
            Tile("autel_ligne", 150),            // 150 x 25, s'etire de gauche (autel) a droite (noeud)
            Soft("autel_impulsion", 60),
            Soft("autel_petale_noir", 60, 3),
            Soft("autel_aura", 256),
            Soft("onde_sacrifice", 256),
            Soft("vortex_eclipse", 256),
            Soft("nappe_sang", 256),
            Soft("rayon_rituel", 256),           // vertical, base au bas de l'image
            Soft("rune_volante", 60, 4),
            Soft("goutte_sang", 60, 3),
            Soft("trainee_etincelle", 60)
        };

        private static Dictionary<string, Asset> _byName;

        internal static Asset Find(string asset)
        {
            if (asset == null) return null;
            if (_byName == null)
            {
                _byName = new Dictionary<string, Asset>(Catalog.Length);
                for (int i = 0; i < Catalog.Length; i++) _byName[Catalog[i].Name] = Catalog[i];
            }
            return _byName.TryGetValue(asset, out Asset def) ? def : null;
        }

        // =====================================================================
        // CORRESPONDANCE AVEC LES ELEMENTS ACTUELS
        // =====================================================================
        internal static readonly string[] TreeAssets =
        {
            "sakura_grand", "sakura_pleureur", "cypres", "pin_nocturne", "erable_sang", "saule_lune", "arbre_mort"
        };

        internal const int LegacyTreeStyles = 6;

        /// <summary>Asset v2 qui remplace un decor actuel ; un nom d'asset v2 se renvoie lui-meme.</summary>
        internal static string AssetForProp(string kind)
        {
            switch (kind)
            {
                case "brazier": return "brasero";
                case "candelabra": return "candelabre";
                case "fountain": return "fontaine";
                case "statue": return "statue_ange";
                case "bench_h": return "banc_face";
                case "bench_v": return "banc_cote";
                case "cafe_table": return "table_cafe";
                case "notice_board": return "panneau_affichage";
                case "flowerbed": return "parterre_fleurs";
                case "bush_0": return "buisson_sauvage";
                case "bush_1": return "buisson_roses";
                case "bush_2": return "topiaire";
                case "ground_petals": return "decal_petales";
                case "ground_puddle": return "decal_flaque";
                case "fence_pillar": return "pilier_lune";
                case "campus_gate": return "portail";
                default: return kind;
            }
        }

        internal static string AssetForBuilding(string id)
        {
            switch (id)
            {
                case "library": return "bat_bibliotheque";
                case "cafe": return "bat_cafe";
                case "dorms": return "bat_sororite";
                case "observatory": return "bat_observatoire";
                default: return null;
            }
        }

        internal static string AssetForGround(string kind)
        {
            switch (kind)
            {
                case "grass": return "tile_herbe";
                case "cobble": return "tile_allee";
                case "plaza": return "tile_parvis";
                default: return kind;
            }
        }
    }
}
