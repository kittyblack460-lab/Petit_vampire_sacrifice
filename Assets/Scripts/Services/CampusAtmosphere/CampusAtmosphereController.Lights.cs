using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>Lumieres des pouvoirs et fenetres allumees.</summary>
    public partial class CampusAtmosphereController
    {
        internal void ClearPowerLights() => _lightLayer.ClearPowerLights();

        /// <summary>Lumiere de pouvoir valable jusqu'au prochain ClearPowerLights. Une composante negative retire cette couleur.</summary>
        internal void AddPowerLight(Vector2 pos, float radiusX, float radiusY, Color color, float intensity, float relief = 1f)
        {
            _lightLayer.AddPowerLight(pos, radiusX, radiusY, color, intensity, relief);
        }

        /// <summary>Sol mouille, 0 a 1 : attenue les carreaux dores au sol. A rappeler quand la valeur change.</summary>
        internal void SetWindowPaneWetness(float wet01) => _lightLayer.SetWindowPaneWetness(wet01);

        /// <summary>Derniere etape des lumieres de l'image : les feux follets s'ajoutent aux pouvoirs, puis tout se pose au sol.</summary>
        internal void DrawPowerGround()
        {
            _wildlife.AddWispLights(_lightLayer);
            _lightLayer.DrawPowerGround(transform);
        }

        /// <summary>Position des ames de sang en vol ; faux a partir du premier indice libre.</summary>
        internal bool TryGetSoulWisp(int i, out Vector2 pos) => _transient.TryGetSoulWisp(i, out pos);

        /// <summary>Carreaux de lumiere au sol et passants des fenetres d'un batiment v2.</summary>
        internal void RegisterFacade(Vector2 foot, Sprite light, SpriteRenderer lit) => _lightLayer.RegisterFacade(transform, foot, light, lit);

        internal void SendWindowPasser(Vector2 near) => _lightLayer.SendWindowPasser(near);
    }
}
