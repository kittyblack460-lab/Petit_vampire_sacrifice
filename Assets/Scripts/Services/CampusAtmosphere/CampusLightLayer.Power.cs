using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Lumieres des pouvoirs : elles teintent sols, murs et personnages autour d'elles, sans halo.
    /// Une composante negative retire de cette couleur : c'est ce qui rend une herbe verte violette, bleue ou rouge
    /// au lieu de grise (le shader CampusLightComposite borne ce retrait).
    /// </summary>
    internal sealed partial class CampusLightLayer
    {
        public const int MaxPowerLights = 32;
        /// <summary>L'image du halo tombe a moitie a 36 % de son rayon : on l'agrandit pour que la lumiere couvre vraiment la zone.</summary>
        private const float PowerReach = 1.45f;
        /// <summary>Nappe de couleur posee sur le sol seul, sous dangers et personnages : multiplier ne suffit pas sur une herbe sombre.</summary>
        private const float PowerGroundAlpha = 0.36f;
        private const int PowerGroundOrder = -9971;

        private readonly FreeLight[] _powerLights = new FreeLight[MaxPowerLights];
        private int _powerLightCount;
        private readonly AtmosphereQuadBatch _powerGround = new AtmosphereQuadBatch();

        /// <summary>A appeler avant de redeclarer toutes les lumieres de pouvoirs de l'image.</summary>
        public void ClearPowerLights()
        {
            _powerLightCount = 0;
            _powerGround.Hide();
        }

        /// <summary>A appeler une fois toutes les lumieres de l'image declarees.</summary>
        public void DrawPowerGround(Transform host)
        {
            if (_powerLightCount == 0 || !Visible) return;
            if (!_powerGround.Ready && !_powerGround.Create(host, "PowerGround", "halo_rond", MaxPowerLights, PowerGroundOrder, true, true)) return;
            _powerGround.Begin();
            for (int i = 0; i < _powerLightCount; i++)
            {
                ref FreeLight l = ref _powerLights[i];
                _powerGround.Add(0, l.Pos.x, l.Pos.y, l.RadiusX * 2f, l.RadiusY * 2f,
                    AtmosphereQuadBatch.Tint(new Color(l.Rgb.x, l.Rgb.y, l.Rgb.z), PowerGroundAlpha * l.Intensity * _blend));
            }
            _powerGround.End();
        }

        /// <summary>relief : force sur les aretes du sol seulement (CampusLightLayer.Relief), sans eclaircir les faces plates.</summary>
        public void AddPowerLight(Vector2 pos, float radiusX, float radiusY, Color color, float intensity, float relief = 1f)
        {
            if (_powerLightCount >= MaxPowerLights || intensity <= 0.004f) return;
            _powerLights[_powerLightCount++] = new FreeLight
            {
                Pos = pos,
                RadiusX = radiusX * PowerReach,
                RadiusY = radiusY * PowerReach,
                Rgb = new Vector3(color.r, color.g, color.b),
                Intensity = intensity,
                Coverage = relief
            };
        }

        private int WritePowerLights(int quad, float cx, float cy, float invW, float invH)
        {
            for (int i = 0; i < _powerLightCount; i++)
            {
                ref FreeLight l = ref _powerLights[i];
                WriteQuad(quad++, (l.Pos.x - cx) * invW, (l.Pos.y - cy) * invH, l.RadiusX * invW, l.RadiusY * invH, l.Rgb, l.Intensity, 0f);
            }
            return quad;
        }
    }
}
