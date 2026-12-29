using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>Sol mouille : points d'accroche ouverts aux autres systemes.</summary>
    public partial class CampusAtmosphereController
    {
        private readonly CampusWetGround _wetGround = new CampusWetGround();

        private readonly CampusGroundRelief _groundRelief = new CampusGroundRelief();

        internal CampusWetGround WetGround => _wetGround;
        internal CampusGroundRelief GroundRelief => _groundRelief;
        internal AtmosphereWeatherService Weather => _weather;

        /// <summary>0 = sol sec, 1 = trempe.</summary>
        public float GroundWetness => _wetGround.Wetness;

        /// <summary>
        /// Ajoute sous une lumiere une trainee verticale, visible quand la pierre est mouillee.
        /// foot = pied de la source ; elle descend de length unites. Renvoie un indice pour SetWetReflection,
        /// valable jusqu'a la reconstruction de la carte : a rappeler depuis la construction du monde.
        /// </summary>
        public int AddWetReflection(Vector2 foot, float halfWidth, float length, Color color, float strength)
        {
            return _wetGround.AddReflection(foot, halfWidth, length, color, strength);
        }

        public void SetWetReflection(int id, Color color, float strength) => _wetGround.SetReflection(id, color, strength);

        /// <summary>
        /// Reflete une grande image, comme la lune, dans toute la pierre mouillee et les flaques. Une seule a la fois.
        /// center et size en unites du monde (l'endroit du sol ou le reflet apparait) ; image null = plus rien.
        /// </summary>
        public void SetWetReflectedImage(Sprite image, Vector2 center, Vector2 size, Color color, float strength)
        {
            _wetGround.SetReflectedImage(image, center, size, color, strength);
        }

        /// <summary>Nouvelle partie : le sol est sec tout de suite.</summary>
        public void DryGround() => _wetGround.SetWetness(0f);
    }
}
