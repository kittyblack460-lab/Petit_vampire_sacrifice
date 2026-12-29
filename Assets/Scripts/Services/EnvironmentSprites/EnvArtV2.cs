using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Images Blender de la map v2 : une planche PNG par asset dans GothicArt/World/V2, decoupee en cases.
    /// Ne dessine rien : si le PNG manque, renvoie null et l'appelant garde (provisoirement) le dessin actuel.
    /// La liste des assets, leurs cases et leurs pivots sont dans EnvArtV2.Catalog.cs.
    /// </summary>
    public static partial class EnvArtV2
    {
        public const float Ppu = 37.5f;
        private const string Folder = "World/V2/";
        private const string LightSuffix = "_lumiere";
        private const string WindSuffix = "_vent";
        private const string ReliefSuffix = "_relief";

        // Une entree a null = PNG cherche et absent
        private static readonly Dictionary<string, Sprite[]> Frames = new Dictionary<string, Sprite[]>();
        private static readonly List<string> RequestedMissing = new List<string>();

        /// <summary>Image d'un asset, ou null si le PNG manque.</summary>
        public static Sprite Get(string asset, int frame = 0)
        {
            Sprite[] frames = GetFrames(asset);
            if (frames == null) return null;
            int i = frame % frames.Length;
            return frames[i < 0 ? i + frames.Length : i];
        }

        /// <summary>Variante choisie par un tirage entre 0 et 1, ou null si le PNG manque.</summary>
        internal static Sprite Pick(string asset, float roll01)
        {
            Sprite[] frames = GetFrames(asset);
            return frames == null ? null : frames[Mathf.Clamp((int)(roll01 * frames.Length), 0, frames.Length - 1)];
        }

        internal static bool Has(string asset) => GetFrames(asset) != null;

        /// <summary>Toutes les images d'un asset (tableau partage, a ne pas modifier), ou null.</summary>
        internal static Sprite[] GetFrames(string asset)
        {
            if (string.IsNullOrEmpty(asset)) return null;
            if (Frames.TryGetValue(asset, out Sprite[] known)) return known;

            Asset def = Find(asset);
            Sprite[] loaded = def != null ? Load(asset, def) : null;
            Frames[asset] = loaded;
            if (def == null) Debug.LogWarning("[EnvArtV2] Asset absent du catalogue : " + asset);
            else if (loaded == null) RequestedMissing.Add(asset);
            return loaded;
        }

        /// <summary>Calque facultatif des parties lumineuses (fenetres allumees...), ou null.</summary>
        internal static Sprite GetLight(string asset, int frame = 0)
        {
            string key = asset + LightSuffix;
            if (!Frames.TryGetValue(key, out Sprite[] frames))
            {
                Asset def = Find(asset);
                frames = def != null ? Load(key, def) : null;
                Frames[key] = frames;
            }
            return frames == null ? null : frames[Mathf.Clamp(frame, 0, frames.Length - 1)];
        }

        /// <summary>Toutes les images du calque lumineux, ou null.</summary>
        internal static Sprite[] GetLightFrames(string asset)
        {
            return GetLight(asset) != null ? Frames[asset + LightSuffix] : null;
        }

        /// <summary>Carte des pixels souples (asset_vent), ou null si l'asset ne bouge pas au vent.</summary>
        internal static Texture2D GetWindMap(string asset) => PixelArtCache.LoadArtTex(Folder + asset + WindSuffix);

        /// <summary>Normal map du sol (asset_relief, faite par tools/decor_v2/relief.py), decoupee comme l'image, ou null.</summary>
        internal static Texture2D GetReliefMap(Sprite sprite)
        {
            if (sprite == null) return null;
            int cut = sprite.name.LastIndexOf('_'); // les images s'appellent asset_numero
            string asset = cut > 0 ? sprite.name.Substring(0, cut) : null;
            Sprite[] frames = null;
            if (asset == null || !Frames.TryGetValue(asset, out frames) || frames == null || frames[0].texture != sprite.texture) return null;
            return PixelArtCache.LoadArtTex(Folder + asset + ReliefSuffix);
        }

        /// <summary>Images dans l'ordre de lecture : un asset PingPong revient en arriere au lieu de sauter au debut.</summary>
        internal static Sprite[] GetPlayFrames(string asset)
        {
            Sprite[] frames = GetFrames(asset);
            Asset def = Find(asset);
            if (frames == null || !def.PingPong || frames.Length < 3) return frames;
            string key = asset + "_allerretour";
            if (Frames.TryGetValue(key, out Sprite[] known)) return known;
            Sprite[] play = new Sprite[frames.Length * 2 - 2];
            for (int i = 0; i < play.Length; i++) play[i] = frames[i < frames.Length ? i : play.Length - i];
            Frames[key] = play;
            return play;
        }

        private static Sprite[] Load(string file, Asset def)
        {
            Texture2D tex = PixelArtCache.LoadArtTex(Folder + file);
            if (tex == null) return null;

            int cellW = tex.width;
            int cellH = tex.height;
            int cols = 1;
            int count = 1;
            if (def.Frames > 1)
            {
                cellW = def.Cell;
                cols = tex.width / cellW;
                if (cols < 1 || tex.width % cellW != 0)
                {
                    Debug.LogWarning($"[EnvArtV2] {file} : largeur {tex.width}, multiple de {def.Cell} attendu");
                    cols = def.Frames;
                    cellW = Mathf.Max(1, tex.width / cols);
                }
                int rows = tex.height % def.Cell == 0 ? tex.height / def.Cell : 1;
                cellH = tex.height / rows;
                count = Mathf.Min(def.Frames, cols * rows);
                if (count < def.Frames) Debug.LogWarning($"[EnvArtV2] {file} : {count} images au lieu de {def.Frames}");
            }
            else if (tex.width != def.Cell)
            {
                Debug.LogWarning($"[EnvArtV2] {file} : largeur {tex.width} au lieu de {def.Cell}");
            }

            Vector2 pivot = def.Pivot ?? (def.View == ArtView.Decor ? new Vector2(0.5f, FootPx / cellH) : new Vector2(0.5f, 0.5f));
            Sprite[] frames = new Sprite[count];
            for (int i = 0; i < count; i++)
            {
                Rect cell = new Rect(i % cols * cellW, tex.height - (i / cols + 1) * cellH, cellW, cellH);
                frames[i] = Sprite.Create(tex, cell, pivot, Ppu, 0, SpriteMeshType.FullRect);
                frames[i].name = file + "_" + i;
            }
            return frames;
        }

        /// <summary>Ligne de journal : images du catalogue sans PNG (la v2 n'est pas finie tant qu'il en reste).</summary>
        internal static string DescribeMissing()
        {
            StringBuilder all = new StringBuilder();
            int missing = 0;
            for (int i = 0; i < Catalog.Length; i++)
            {
                if (Has(Catalog[i].Name)) continue;
                if (missing++ > 0) all.Append(", ");
                all.Append(Catalog[i].Name);
            }
            return missing == 0
                ? $"IMAGES V2 MANQUANTES : aucune ({Catalog.Length} presentes)"
                : $"IMAGES V2 MANQUANTES : {missing} sur {Catalog.Length} : {all}";
        }

        /// <summary>Images que le jeu a deja demandees sans les trouver : a appeler avant DescribeMissing.</summary>
        internal static string DescribeRequestedMissing()
        {
            return RequestedMissing.Count == 0
                ? "IMAGES V2 DEMANDEES SANS PNG : aucune"
                : $"IMAGES V2 DEMANDEES SANS PNG : {RequestedMissing.Count} : {string.Join(", ", RequestedMissing)}";
        }
    }
}
