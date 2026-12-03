using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>Icon + value stat with pop animation (top-left plaque).</summary>
    public static class HudCompactStat
    {
        public static void Draw(
            float x,
            float y,
            float w,
            string iconKey,
            string val,
            Color textCol,
            float popT,
            GUIStyle valStyle,
            Texture2D whiteTex = null,
            bool urgentPulse = false)
        {
            float pop = Mathf.Sin(Mathf.Clamp01(popT) * Mathf.PI);
            float liftY = pop * -2.5f;
            if (iconKey == "blood")
            {
                Rect iconR = new Rect(x - 1f, y, 24f, 24f);
                HudBloodDropPainter.DrawAnimatedBlood(iconR, whiteTex, 1f, popT, true, urgentPulse, 0f);
            }
            else
            {
                float iconGrow = pop * 5f;
                GUI.DrawTexture(new Rect(x - iconGrow * 0.5f, y + 1f - iconGrow * 0.5f + liftY, 22f + iconGrow, 22f + iconGrow), PixelSpriteFactory.GetUiIcon(iconKey));
            }
            Color prev = GUI.color;
            GUI.color = textCol;
            GUI.Label(new Rect(x + 26f, y - 1f + liftY * 0.7f, w - 26f, 26f), val, valStyle);
            GUI.color = prev;
        }
    }
}
