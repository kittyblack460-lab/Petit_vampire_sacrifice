using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Complements de la couche de lumiere v2 : lumieres libres redeclarees a chaque image (rayons de lune, feux follets)
    /// et voile cramoisi pose sur le sol en Lune de Sang.
    /// </summary>
    internal sealed partial class CampusLightLayer
    {
        // ---- Lune de Sang au sol ----------------------------------------------------------------------
        // Multiplier ne peut pas rougir une herbe verte : elle devenait grise. Ce voile lui donne la teinte,
        // sous l'autel, les ombres, les zones de danger et tous les personnages : ils gardent leurs couleurs.
        private static readonly Color BloodGroundColor = new Color(0.500f, 0.022f, 0.170f, 1f);
        private const float BloodGroundAlpha = 0.24f;
        /// <summary>En Linear, le meme melange parait plus clair.</summary>
        private const float BloodGroundLinearScale = 0.72f;
        private const int BloodGroundOrder = -9981;

        private struct FreeLight
        {
            public Vector2 Pos;
            public float RadiusX;
            public float RadiusY;
            public Vector3 Rgb;
            public float Intensity;
            public float Coverage;
        }

        private readonly FreeLight[] _freeLights = new FreeLight[MaxFreeLights];
        private int _freeLightCount;
        private readonly AtmosphereQuadBatch _bloodGround = new AtmosphereQuadBatch();
        private float _bloodGroundShown = -1f;

        public void ClearFreeLights()
        {
            _freeLightCount = 0;
        }

        /// <summary>
        /// Lumiere valable jusqu'au prochain ClearFreeLights, sans halo ni vacillement.
        /// coverage = part de la nuit bleue effacee ; 0 pour la lune, qui garde la nuit bleue.
        /// </summary>
        public void AddFreeLight(Vector2 pos, float radiusX, float radiusY, Color color, float intensity, float coverage)
        {
            if (_freeLightCount >= MaxFreeLights || intensity <= 0.001f) return;
            _freeLights[_freeLightCount++] = new FreeLight
            {
                Pos = pos,
                RadiusX = radiusX,
                RadiusY = radiusY,
                Rgb = new Vector3(color.r, color.g, color.b),
                Intensity = intensity,
                Coverage = coverage
            };
        }

        private int WriteFreeLights(int quad, float cx, float cy, float invW, float invH)
        {
            for (int i = 0; i < _freeLightCount; i++)
            {
                ref FreeLight l = ref _freeLights[i];
                WriteQuad(quad++, (l.Pos.x - cx) * invW, (l.Pos.y - cy) * invH, l.RadiusX * invW, l.RadiusY * invH, l.Rgb, l.Intensity, l.Coverage);
            }
            return quad;
        }

        private void UpdateBloodGround(Transform host)
        {
            float alpha = _resourcesReady ? BloodGroundAlpha * _bloodBlend * _blend : 0f;
            if (QualitySettings.activeColorSpace == ColorSpace.Linear) alpha *= BloodGroundLinearScale;
            if (alpha < 0.004f)
            {
                _bloodGround.Hide();
                _bloodGroundShown = -1f;
                return;
            }
            if (Mathf.Abs(alpha - _bloodGroundShown) < 0.003f) return;
            if (!_bloodGround.Ready && !_bloodGround.Create(host, "BloodMoonGround", null, 1, BloodGroundOrder, false, false)) return;

            _bloodGroundShown = alpha;
            _bloodGround.Begin();
            // Toute la carte et sa bordure : le quad ne suit pas la camera
            _bloodGround.Add(0, WorldConfig.WorldW * 0.5f, WorldConfig.WorldH * 0.5f, WorldConfig.WorldW + 80f, WorldConfig.WorldH + 60f,
                AtmosphereQuadBatch.Tint(BloodGroundColor, alpha));
            _bloodGround.End();
        }

        private void HideBloodGround()
        {
            _bloodGround.Hide();
            _bloodGroundShown = -1f;
        }
    }
}
