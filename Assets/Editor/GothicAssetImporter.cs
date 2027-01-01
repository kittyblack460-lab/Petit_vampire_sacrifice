#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace CrimsonCampus.Editor
{
    /// <summary>
    /// Ensures all generated Gothic/Bloody PNG assets in Assets/Resources/GothicArt/
    /// import cleanly with crisp alpha, exact tiling, and zero compression artifacts
    /// even on fresh batchmode builds without pre-existing .meta files.
    /// </summary>
    public class GothicAssetImporter : AssetPostprocessor
    {
        private static readonly string[] V2Repeat = { "tile_", "bord_", "grille_", "haie" };
        private static readonly string[] V2Soft = { "halo_", "lueur_fenetre", "rayon_lune", "brume", "ombre_", "reflet_eau",
            "autel_aura", "onde_sacrifice", "vortex_eclipse", "nappe_sang", "rayon_rituel", "fumee_",
            "flaque_lune", "onde_flaque" };
        // Affichees environ trois fois plus petites que leur case : lissees, avec versions reduites
        private static readonly string[] V2Tiny = { "goutte_sang", "rune_volante", "trainee_etincelle", "braise", "etincelle" };

        private static bool StartsWithAny(string file, string[] prefixes)
        {
            for (int i = 0; i < prefixes.Length; i++)
                if (file.StartsWith(prefixes[i], System.StringComparison.Ordinal)) return true;
            return false;
        }

        private void OnPreprocessAsset()
        {
            if (string.IsNullOrEmpty(assetPath) || !assetPath.Contains("Resources/GothicArt/Fonts/"))
                return;

            if (assetImporter is TrueTypeFontImporter fontImp)
            {
                fontImp.fontTextureCase = FontTextureCase.Dynamic;
                fontImp.fontRenderingMode = FontRenderingMode.HintedSmooth;
                fontImp.includeFontData = true;
            }
        }

        private void OnPreprocessTexture()
        {
            if (string.IsNullOrEmpty(assetPath))
                return;

            if (assetPath.EndsWith("Assets/Editor/AppIcon/AppIcon.png"))
            {
                TextureImporter iconImp = (TextureImporter)assetImporter;
                iconImp.textureType = TextureImporterType.Default;
                iconImp.alphaIsTransparency = true;
                iconImp.alphaSource = TextureImporterAlphaSource.FromInput;
                iconImp.mipmapEnabled = false;
                iconImp.npotScale = TextureImporterNPOTScale.None;
                iconImp.maxTextureSize = 1024;
                iconImp.textureCompression = TextureImporterCompression.Uncompressed;
                iconImp.filterMode = FilterMode.Point;
                iconImp.wrapMode = TextureWrapMode.Clamp;
                iconImp.isReadable = true;
                return;
            }

            if (!assetPath.Contains("Resources/GothicArt/"))
                return;

            TextureImporter imp = (TextureImporter)assetImporter;
            imp.textureType = TextureImporterType.Default;
            imp.alphaIsTransparency = true;
            imp.alphaSource = TextureImporterAlphaSource.FromInput;
            imp.mipmapEnabled = false;
            imp.npotScale = TextureImporterNPOTScale.None;
            imp.maxTextureSize = 2048;

            bool isStoryPage = assetPath.Contains("Resources/GothicArt/Story/");
            if (isStoryPage)
            {
                imp.filterMode = FilterMode.Bilinear;
                imp.wrapMode = TextureWrapMode.Clamp;
                imp.textureCompression = TextureImporterCompression.CompressedHQ;
                imp.isReadable = false;
                return;
            }

            imp.textureCompression = TextureImporterCompression.Uncompressed;

            // Side-view menu strips are rendered at 3x and often reduced on small screens.
            if (assetPath.Contains("Resources/GothicArt/Landing/Chase/"))
            {
                imp.filterMode = FilterMode.Trilinear;
                imp.mipmapEnabled = true;
                imp.mipMapBias = -0.5f;
                imp.wrapMode = TextureWrapMode.Clamp;
                imp.isReadable = false;
                return;
            }

            bool isTile = assetPath.Contains("/tile_ground")
                || assetPath.Contains("/tile_cobble")
                || assetPath.Contains("sarc_velvet_tile");
            bool isSmoothFx = assetPath.Contains("blood_vignette")
                || assetPath.Contains("charm_aura")
                || assetPath.Contains("blood_shield")
                || assetPath.Contains("perfect_dodge_ring")
                || assetPath.Contains("ascension_beam")
                || assetPath.Contains("lunge_telegraph")
                || assetPath.Contains("threat_skull_aura")
                || assetPath.Contains("Resources/GothicArt/Splash/");
            bool isVampLayer = assetPath.Contains("/Characters/vamp_")
                || assetPath.Contains("/World/Wardrobe/")
                || assetPath.Contains("/Characters/Designs/")
                || assetPath.Contains("/FX/Powers/aura_")
                || assetPath.Contains("/Characters/V2/")
                || assetPath.Contains("/Characters/V3/")
                || assetPath.Contains("landing_title_crest");

            imp.wrapMode = isTile ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            imp.filterMode = isSmoothFx ? FilterMode.Bilinear : FilterMode.Point;
            imp.isReadable = isVampLayer;

            // Map v2 : Repeat pour ce qui se repete, lisse pour les images douces, pixels nets pour le reste
            if (assetPath.Contains("Resources/GothicArt/World/V2/"))
            {
                string file = System.IO.Path.GetFileNameWithoutExtension(assetPath);
                imp.wrapMode = StartsWithAny(file, V2Repeat) ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                bool tiny = StartsWithAny(file, V2Tiny);
                imp.filterMode = tiny || StartsWithAny(file, V2Soft) ? FilterMode.Bilinear : FilterMode.Point;
                imp.mipmapEnabled = tiny;
                if (file.EndsWith("_vent", System.StringComparison.Ordinal)) imp.sRGBTexture = false; // des forces, pas des couleurs
                if (file.EndsWith("_relief", System.StringComparison.Ordinal)) imp.sRGBTexture = false; // des pentes, pas des couleurs
                imp.isReadable = file.EndsWith("_lumiere", System.StringComparison.Ordinal); // EnvArtV2 y lit la place des flammes
            }
        }
    }
}
#endif
