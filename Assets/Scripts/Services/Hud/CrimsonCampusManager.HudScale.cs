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

        /// <summary>
        /// Zone sure horizontale du HUD pour ecrans Ultrawide (21:9, 32:9, 32:10).
        /// Sur ecrans standards (16:9 / 16:10 / 4:3), renvoie l'integralite (0..UiW).
        /// Les fonds, voiles sombres et effets atmospheriques continuent de couvrir 0..UiW bord a bord.
        /// </summary>
        private Rect GetHudSafeRect()
        {
            float uiW = UiW;
            float uiH = Mathf.Max(1f, UiH);
            float aspect = uiW / uiH;

            float maxAspect;
            switch (CrimsonDisplayProfile.UltrawideHud)
            {
                case UltrawideHudMode.Safe16x9:
                    maxAspect = 16f / 9f;
                    break;
                case UltrawideHudMode.Wide21x9:
                    maxAspect = 21f / 9f;
                    break;
                case UltrawideHudMode.FullWidth:
                    return new Rect(0f, 0f, uiW, uiH);
                default:
                    // Auto : plein bord jusqu'au 21:9, recentre confortablement (19.5:9) sur super-ultrawide (32:9)
                    maxAspect = aspect >= 2.85f ? (19.5f / 9f) : (21f / 9f);
                    break;
            }

            if (aspect <= maxAspect + 0.02f)
                return new Rect(0f, 0f, uiW, uiH);

            float safeW = Mathf.Clamp(uiH * maxAspect, 920f, uiW);
            float padX = (uiW - safeW) * 0.5f;
            return new Rect(padX, 0f, safeW, uiH);
        }

        private float HudLeft => GetHudSafeRect().xMin;
        private float HudRight => GetHudSafeRect().xMax;
        private float HudSafeW => GetHudSafeRect().width;
        private float HudCenterX => GetHudSafeRect().center.x;

        private float GetDrawerWidth()
        {
            return Mathf.Min(388f, HudSafeW * 0.33f);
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
