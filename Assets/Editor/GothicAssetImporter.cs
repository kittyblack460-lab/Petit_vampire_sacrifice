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
                || assetPath.Contains("/Characters/Designs/")
                || assetPath.Contains("/FX/Powers/aura_")
                || assetPath.Contains("landing_title_crest");

            imp.wrapMode = isTile ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            imp.filterMode = isSmoothFx ? FilterMode.Bilinear : FilterMode.Point;
            imp.isReadable = isVampLayer;
        }
    }
}
#endif
