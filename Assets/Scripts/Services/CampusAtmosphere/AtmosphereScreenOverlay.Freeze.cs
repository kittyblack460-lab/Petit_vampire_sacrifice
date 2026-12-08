using UnityEngine;

namespace CrimsonCampus
{
    internal sealed partial class AtmosphereScreenOverlay
    {
        private void DrawFreezeOverlay(Rect fullScreen, Rect edgeScreen, float ovScale, float freezeTimeLeft)
        {
            if (ovScale <= 0.005f) return;

            float freezeElapsed = Mathf.Max(0f, 5.0f - freezeTimeLeft);
            float formIn = Mathf.Clamp01(freezeElapsed / 0.25f);
            formIn = formIn * formIn * (3f - 2f * formIn);
            if (formIn <= 0.001f) return;

            // Whisper-light abyss glacier wash over full screen
            if (_flatWhiteTex != null)
            {
                GUI.color = new Color(0.05f, 0.22f, 0.42f, 0.042f * formIn * ovScale);
                GUI.DrawTexture(fullScreen, _flatWhiteTex, ScaleMode.StretchToFill);
            }

            // Single crisp corner frost frame, with gentle highlight on the 3 crack thresholds (no frantic pulsing)
            if (_frostEdgeTex != null)
            {
                float crackBoost = 0f;
                if (freezeTimeLeft > 0f && freezeTimeLeft <= 1.0f)
                {
                    float crackProg = Mathf.Clamp01(1f - freezeTimeLeft);
                    crackBoost = 0.05f * crackProg;

                    float blip = 0f;
                    if (freezeTimeLeft <= 0.95f)
                        blip = Mathf.Max(blip, Mathf.Clamp01(1f - (0.95f - freezeTimeLeft) / 0.16f));
                    if (freezeTimeLeft <= 0.55f)
                        blip = Mathf.Max(blip, Mathf.Clamp01(1f - (0.55f - freezeTimeLeft) / 0.16f));
                    if (freezeTimeLeft <= 0.22f)
                        blip = Mathf.Max(blip, Mathf.Clamp01(1f - (0.22f - freezeTimeLeft) / 0.16f));
                    crackBoost += 0.10f * blip * blip;
                }

                Color frostCol = Color.Lerp(
                    new Color(0.76f, 0.94f, 1.00f, 1f),
                    new Color(0.95f, 0.99f, 1.00f, 1f),
                    Mathf.Clamp01(crackBoost * 4.5f));
                float frostAlpha = Mathf.Clamp01((0.34f + crackBoost) * formIn * ovScale);
                GUI.color = new Color(frostCol.r, frostCol.g, frostCol.b, frostAlpha);
                GUI.DrawTexture(edgeScreen, _frostEdgeTex, ScaleMode.StretchToFill);
            }
        }
    }
}
