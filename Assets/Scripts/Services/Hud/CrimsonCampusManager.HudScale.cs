using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        private Vector2 _uiScreenOrigin;

        // Echelle UI responsive : ~1.0 en 720p, ~1.5 en 1080p, ~2.3 sur MacBook Air/Pro Retina.
        private float GetUiScale()
        {
            float byH = Screen.height / 700f;
            float byW = Screen.width / 1120f;
            float s = Mathf.Min(byH, byW);
            return Mathf.Clamp(s, 0.85f, 3.2f);
        }

        private float UiW => Screen.width / GetUiScale();
        private float UiH => Screen.height / GetUiScale();

        private float GetDrawerWidth()
        {
            return Mathf.Min(380f, UiW * 0.34f);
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
