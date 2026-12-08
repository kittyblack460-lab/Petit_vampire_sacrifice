using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Point d'ancrage d'une flaque ou d'un plan d'eau pour les micro-clapotis de pluie.
    /// </summary>
    public readonly struct PuddleAnchor
    {
        public readonly Vector2 Pos;
        public readonly float RadiusX;
        public readonly float RadiusY;
        public readonly bool IsLargeWater;

        public PuddleAnchor(Vector2 pos, float radiusX, float radiusY, bool isLargeWater = false)
        {
            Pos = pos;
            RadiusX = Mathf.Max(0.25f, radiusX);
            RadiusY = Mathf.Max(0.18f, radiusY);
            IsLargeWater = isLargeWater;
        }
    }
}
