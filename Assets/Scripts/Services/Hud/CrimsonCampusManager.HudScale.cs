using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        private Vector2 _uiScreenOrigin;

        // Echelle UI responsive : ~1.0 en 720p, ~1.23 en 1280x800 Steam Deck, ~1.5 en 1080p, ~2.3 sur MacBook Retina.
        private float GetUiScale()
        {
            float byH = Screen.height / 700f;
            float byW = Screen.width / 1120f;
            float s = Mathf.Min(byH, byW) * CrimsonSteamDeck.GetUiScaleMultiplier();
            // Garantit au moins 920x560 d'espace logique UI afin qu'aucun panneau ne deborde
            float maxSafe = Mathf.Min(Screen.width / 920f, Screen.height / 560f);
            if (maxSafe > 0.85f) s = Mathf.Min(s, maxSafe);
            return Mathf.Clamp(s, 0.85f, 3.2f);
        }

        private float UiW => Screen.width / GetUiScale();
        private float UiH => Screen.height / GetUiScale();

        private float GetDrawerWidth()
        {
            return Mathf.Min(368f, UiW * 0.33f);
        }

        private Vector2 WorldToUiPoint(Vector3 worldPos)
        {
            Vector3 sp = _cam.WorldToScreenPoint(worldPos);
            float s = GetUiScale();
            return new Vector2(sp.x / s, (Screen.height - sp.y) / s);
        }

        private Vector2 GuiLocalToUiPoint(Vector2 localPos)
        {
            Vector2 sp = GUIUtility.GUIToScreenPoint(localPos) - _uiScreenOrigin;
            float s = GetUiScale();
            return new Vector2(sp.x / s, sp.y / s);
        }
    }
}
