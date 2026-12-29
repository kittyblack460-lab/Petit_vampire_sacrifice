using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Vent de la map v2 : une seule brise pour les feuillages, les herbes, les bannieres, les guirlandes et les petales.
    /// Les pixels souples sont decrits par les images asset_vent (tools/decor_v2/vent.py) et deplaces par CampusWind.shader.
    /// </summary>
    internal static class CampusWind
    {
        // Le vent pousse vers la gauche, comme la pluie
        internal const float Direction = -1f;

        private struct Style
        {
            public Vector2 Amp;   // en pixels du dessin
            public Vector2 Clump; // taille d'une touffe qui bouge ensemble
            public float Speed;
            public float Lag;     // retard du bout de la branche sur sa base
        }

        private static readonly int PropWind = Shader.PropertyToID("_CampusWind");
        private static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();
        private static Shader _shader;
        private static float _time;
        private static float _power = 1f;

        private static Style Make(float x, float y, float clumpX, float clumpY, float speed, float lag = 0f)
        {
            return new Style { Amp = new Vector2(x, y), Clump = new Vector2(clumpX, clumpY), Speed = speed, Lag = lag };
        }

        private static bool TryGetStyle(string asset, out Style style)
        {
            switch (asset)
            {
                case "sakura_grand":
                case "erable_sang": style = Make(6.0f, 2.6f, 34f, 26f, 1.6f); return true;
                case "sakura_pleureur":
                case "saule_lune": style = Make(11f, 1.8f, 44f, 120f, 1.35f, 1.7f); return true;
                case "cypres": style = Make(7.0f, 0.8f, 60f, 50f, 1.3f, 0.8f); return true;
                case "pin_nocturne": style = Make(7.0f, 1.8f, 44f, 30f, 1.4f, 0.8f); return true;
                case "foret_fond": style = Make(5.0f, 1.2f, 50f, 40f, 1.2f, 0.8f); return true;
                case "buisson_sauvage":
                case "buisson_roses":
                case "parterre_fleurs": style = Make(3.6f, 1.3f, 18f, 18f, 1.9f); return true;
                case "topiaire": style = Make(2.2f, 0.4f, 40f, 24f, 1.6f, 0.6f); return true;
                case "arche_roses": style = Make(4.4f, 2.6f, 20f, 20f, 1.7f); return true;
                case "touffe_herbe":
                case "fleurs_nuit": style = Make(5.0f, 0.8f, 24f, 60f, 2.1f, 0.5f); return true;
                case "banniere": style = Make(6.0f, 1.8f, 90f, 90f, 2.2f, 3.2f); return true;
                case "guirlande_cafe":
                case "guirlande_lampions": style = Make(5.0f, 1.8f, 70f, 200f, 1.7f, 0.6f); return true;
                default: style = default; return false;
            }
        }

        /// <summary>Donne le vent a une image. Faux si l'asset est rigide ou si sa carte de vent manque.</summary>
        internal static bool Apply(SpriteRenderer sr, string asset)
        {
            if (sr == null) return false;
            Material mat = GetMaterial(asset);
            if (mat == null) return false;
            sr.sharedMaterial = mat;
            CampusMeadow.Register(sr, asset);
            return true;
        }

        private static Material GetMaterial(string asset)
        {
            if (string.IsNullOrEmpty(asset)) return null;
            if (Materials.TryGetValue(asset, out Material known) && (known != null || ReferenceEquals(known, null))) return known;

            Material mat = null;
            if (TryGetStyle(asset, out Style style))
            {
                if (_shader == null) _shader = Resources.Load<Shader>("GothicArt/Shaders/CampusWind");
                Texture2D map = EnvArtV2.GetWindMap(asset);
                if (_shader != null && _shader.isSupported && map != null)
                {
                    mat = new Material(_shader) { name = "CampusWind_" + asset, hideFlags = HideFlags.HideAndDontSave };
                    mat.SetTexture("_WindTex", map);
                    mat.SetVector("_Amp", style.Amp);
                    mat.SetVector("_Clump", style.Clump);
                    mat.SetFloat("_Speed", style.Speed);
                    mat.SetFloat("_Lag", style.Lag);
                    mat.SetFloat("_Ppu", EnvArtV2.Ppu);
                    if (CampusMeadow.Bends(asset)) mat.SetFloat("_Cell", EnvArtV2.Find(asset).Cell);
                }
                else Debug.LogWarning("[CampusWind] " + asset + " reste immobile : carte de vent ou shader absent");
            }
            Materials[asset] = mat;
            return mat;
        }

        /// <summary>Une fois par image. La pluie et la Lune de Sang renforcent le vent ; effets coupes = air immobile.</summary>
        internal static void Tick(float dt, float rain, float bloodMoon)
        {
            float target = CrimsonVfxSettings.VfxLevel <= CrimsonVfxSettings.LevelOff
                ? 0f
                : 1f + 0.35f * Mathf.Clamp01(rain) + 0.20f * bloodMoon;
            _power = Mathf.MoveTowards(_power, target, dt * 0.5f);
            _time += dt * (0.7f + 0.3f * _power);
            Shader.SetGlobalVector(PropWind, new Vector4(_time, _power, Direction, 0f));
        }

        /// <summary>Force de la rafale a un endroit, 0 a 1. Meme formule que gustAt dans CampusWind.shader.</summary>
        internal static float GustAt(Vector2 w)
        {
            float a = Mathf.Sin(Direction * w.x * 0.13f + w.y * 0.05f - _time * 0.85f);
            float b = Mathf.Sin(Direction * w.x * 0.05f - w.y * 0.03f - _time * 0.37f + 1.3f);
            return Mathf.Clamp01(0.42f + 0.36f * a + 0.30f * b) * _power;
        }
    }
}
