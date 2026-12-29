using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Sources de lumiere de la map v2 : chacune est posee sur sa flamme (lue dans le calque _lumiere de l'image),
    /// jamais au pied. L'autel et ses bougies suivent les 4 paliers.
    /// </summary>
    public partial class CrimsonCampusManager
    {
        private const int AltarCandleLights = 8; // comme AltarEvolutionService
        private const float AltarCandleRing = 2.95f;
        private const float AltarCandleFlame = 0.95f;

        private static readonly Color AltarLightColor = new Color(1f, 0.16f, 0.26f);
        private static readonly Color CandleLightColor = new Color(1f, 0.60f, 0.28f);
        private static readonly Color StainedGlassColor = new Color(1f, 0.22f, 0.30f);
        private static readonly float[] AltarLightByTier = { 0.55f, 0.70f, 0.85f, 1.00f };
        private static readonly float[] CandleLightByTier = { 0f, 0.42f, 0.50f, 0.60f };
        // Meme ordre que CampusLayoutCatalog.Lamps : 4 coins de la place, puis allees nord, sud, ouest, est
        private static readonly float[] WorldLampPower = { 1.00f, 0.55f, 0.85f, 1.00f, 0.60f, 0.90f, 0.70f, 1.00f, 0.50f, 0.80f };

        private readonly int[] _altarCandleLightIds = new int[AltarCandleLights];
        private int _altarLightId = -1;
        private int _altarLightTier = -1;
        private readonly List<SpriteRenderer> _worldGroundGlows = new List<SpriteRenderer>(32);
        private bool _worldGroundGlowsHidden;

        private void RegisterArtLights(EnvArtV2.Asset def, Vector2 pos, bool hasArt, float power, float flicker)
        {
            if (def == null || def.LightR <= 0f) return;
            float intensity = def.LightPower * power;
            EnvArtV2.LightSpot[] spots = hasArt ? EnvArtV2.GetLightSpots(def.Name, def.LightMerge) : null;
            if (spots == null)
            {
                Vector2 flame = pos + Vector2.up * (hasArt ? def.LightY : def.OldLightY);
                _fx.RegisterWorldLight(flame, def.LightR, def.Light, intensity, flicker, halo: def.Halo);
                return;
            }
            for (int i = 0; i < spots.Length; i++)
                _fx.RegisterWorldLight(pos + spots[i].Offset, def.LightR, def.Light, intensity, flicker, halo: def.Halo);
        }

        // Fenetres : pas de halo dans l'air, qui flotterait sur le mur
        private void RegisterBuildingLights(BuildingData b, string asset, bool hasArt)
        {
            Vector2 foot = new Vector2(b.Bounds.center.x, b.Bounds.yMin);
            EnvArtV2.LightSpot[] spots = hasArt ? EnvArtV2.GetLightSpots(asset, 2.6f) : null;
            if (spots != null)
            {
                for (int i = 0; i < spots.Length; i++)
                {
                    Vector2 at = spots[i].Offset;
                    _fx.RegisterWorldLight(foot + at, 3.4f, spots[i].Color, 0.7f, 0.03f, halo: 0.22f);
                    // Les fenetres du bas eclairent l'herbe devant la facade
                    if (at.y < 3.2f) _fx.RegisterWorldLight(foot + new Vector2(at.x, -0.8f), 3.2f, spots[i].Color, 0.75f, 0.03f, halo: 0f);
                }
                return;
            }
            Color window = new Color(b.WindowColor.r, b.WindowColor.g, b.WindowColor.b, 1f);
            for (int i = -1; i <= 1; i++)
            {
                Color c = i == 0 && b.Id == "library" ? StainedGlassColor : window;
                _fx.RegisterWorldLight(foot + new Vector2(i * b.Bounds.width * 0.28f, 1.9f), 3.4f, c, 0.6f, 0.03f, halo: 0f);
            }
        }

        // ----- Autel -----
        private void RegisterWorldV2AltarLights(Vector2 altar, float altarScale, SpriteRenderer altarGlow)
        {
            if (!_worldV2Active) return;
            _altarLightTier = -1; // SyncWorldV2AltarLights donne les intensites
            _altarLightId = _fx.RegisterWorldLight(altar, 9f, AltarLightColor, 0f, 0.05f, halo: 0.85f);
            for (int i = 0; i < AltarCandleLights; i++)
            {
                float angle = i * (Mathf.PI * 0.25f) + Mathf.PI * 0.125f;
                Vector2 flame = altar + new Vector2(Mathf.Cos(angle) * AltarCandleRing, Mathf.Sin(angle) * AltarCandleRing + AltarCandleFlame) * altarScale;
                _altarCandleLightIds[i] = _fx.RegisterWorldLight(flame, 1.9f, CandleLightColor, 0f, 0.18f, halo: 0.7f);
            }
            _worldGroundGlows.Add(altarGlow);
            _worldGroundGlows.AddRange(_altarEvolution.CandleGlows);
        }

        private void SyncWorldV2AltarLights()
        {
            if (_altarEvolution == null || _altarEvolution.CurrentTier == _altarLightTier) return;
            _altarLightTier = _altarEvolution.CurrentTier;
            _fx.SetWorldLight(_altarLightId, AltarLightColor, AltarLightByTier[_altarLightTier]);
            for (int i = 0; i < AltarCandleLights; i++)
                _fx.SetWorldLight(_altarCandleLightIds[i], CandleLightColor, CandleLightByTier[_altarLightTier]);
        }

        // Les halos au sol doublent la couche de lumiere : ils ne servent que si elle ne s'affiche pas
        private void SyncWorldV2GroundGlows()
        {
            bool hidden = _fx != null && _fx.LightLayerVisible;
            if (hidden == _worldGroundGlowsHidden) return;
            _worldGroundGlowsHidden = hidden;
            for (int i = 0; i < _worldGroundGlows.Count; i++)
                if (_worldGroundGlows[i] != null) _worldGroundGlows[i].forceRenderingOff = hidden;
        }
    }
}
