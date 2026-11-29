using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Renders the exact extracted gothic title crest ("Petit Vampires") in 1024x550
    /// reference space with subtle breathing float and repeating animated crimson blood drips
    /// anchored to the exact 8 letter-bottom coordinates from landing_metrics.json.
    /// </summary>
    public sealed class LandingGothicTitle
    {
        public readonly struct DripParams
        {
            public readonly float CycleDuration;
            public readonly float PhaseOffset;
            public readonly float MaxStrandLen;
            public readonly float FallDistance;
            public readonly float Scale;

            public DripParams(float cycleDuration, float phaseOffset, float maxStrandLen, float fallDistance, float scale)
            {
                CycleDuration = cycleDuration;
                PhaseOffset = phaseOffset;
                MaxStrandLen = maxStrandLen;
                FallDistance = fallDistance;
                Scale = scale;
            }
        }

        public struct DripFrameState
        {
            public bool ShowStrand;
            public float StrandLen;
            public float StrandAlpha;
            public bool ShowDrop;
            public float DropOffsetY;
            public float DropScaleX;
            public float DropScaleY;
            public float DropAlpha;
        }

        private static readonly Color CrimsonBorder = CatalogColors.Hex("#42050c");
        private static readonly Color CrimsonCore = CatalogColors.Hex("#a81020");
        private static readonly Color CrimsonHighlight = CatalogColors.Hex("#d41c2c");

        // 8 drips matching LandingArtCatalog.DripAnchors: P, t1, t2, V, m, p, r, s
        public static readonly DripParams[] Drips =
        {
            new DripParams(3.4f, 0.25f, 18f, 48f, 0.88f), // P  (105, 148)
            new DripParams(4.1f, 1.75f, 15f, 42f, 0.74f), // t1 (188, 129)
            new DripParams(3.7f, 2.95f, 16f, 45f, 0.78f), // t2 (236, 129)
            new DripParams(3.1f, 1.05f, 22f, 54f, 0.94f), // V  (288, 129)
            new DripParams(4.3f, 2.30f, 14f, 40f, 0.72f), // m  (382, 129)
            new DripParams(3.5f, 0.55f, 20f, 50f, 0.86f), // p  (425, 143)
            new DripParams(3.9f, 3.15f, 15f, 44f, 0.76f), // r  (481, 129)
            new DripParams(3.3f, 2.05f, 19f, 52f, 0.88f)  // s  (549, 129)
        };

        private float _time;

        public void Reset()
        {
            _time = 0f;
        }

        public void Update(float dt)
        {
            _time += Mathf.Min(0.06f, Mathf.Max(0f, dt));
        }

        public static float ComputeFloatOffsetY(float time)
        {
            return Mathf.Sin(time * 1.6f) * 1.8f;
        }

        public static DripFrameState EvaluateDrip(int index, float time)
        {
            DripParams d = Drips[index];
            float phase = Mathf.Repeat((time + d.PhaseOffset) / d.CycleDuration, 1f);
            DripFrameState state = default;

            // Phase 1 (0.00 -> 0.24): blood bead pools & swells at bottom of letter
            // Phase 2 (0.24 -> 0.62): viscous crimson strand stretches downward with teardrop head
            // Phase 3 (0.62 -> 0.94): teardrop detaches & accelerates downward while strand retracts
            // Phase 4 (0.94 -> 1.00): brief pause before next bead swells
            if (phase < 0.24f)
            {
                float u = phase / 0.24f;
                float ease = 1f - (1f - u) * (1f - u);
                state.ShowDrop = true;
                state.DropScaleX = d.Scale * (0.48f + 0.44f * ease);
                state.DropScaleY = d.Scale * (0.42f + 0.50f * ease);
                state.DropOffsetY = 2f * ease;
                state.DropAlpha = 0.25f + 0.72f * ease;
            }
            else if (phase < 0.62f)
            {
                float u = (phase - 0.24f) / 0.38f;
                float stretch = u * u * (3f - 2f * u);
                float len = d.MaxStrandLen * stretch;

                state.ShowStrand = len > 0.5f;
                state.StrandLen = len + 2f;
                state.StrandAlpha = 0.95f;

                state.ShowDrop = true;
                state.DropScaleX = d.Scale * (0.92f + 0.12f * stretch);
                state.DropScaleY = d.Scale * (0.92f + 0.18f * stretch);
                state.DropOffsetY = len;
                state.DropAlpha = 0.98f;
            }
            else if (phase < 0.94f)
            {
                float u = (phase - 0.62f) / 0.32f;
                float retract = Mathf.Clamp01(1f - u * 2.3f);
                if (retract > 0.03f)
                {
                    state.ShowStrand = true;
                    state.StrandLen = d.MaxStrandLen * 0.52f * retract;
                    state.StrandAlpha = 0.82f * retract;
                }

                state.ShowDrop = true;
                state.DropOffsetY = d.MaxStrandLen + d.FallDistance * (u * u);
                state.DropScaleX = d.Scale * (0.96f - 0.16f * u);
                state.DropScaleY = d.Scale * (1.06f + 0.22f * u);
                state.DropAlpha = u < 0.72f ? 0.98f : Mathf.Clamp01((1f - u) / 0.28f) * 0.98f;
            }

            return state;
        }

        public void Draw(Rect stage, Texture2D whiteTex)
        {
            Color prev = GUI.color;
            float dy = ComputeFloatOffsetY(_time);

            // 1. Animated repeating crimson blood drips behind/under the letter bottoms
            DrawAnimatedLetterDrips(stage, dy, whiteTex);

            // 2. Exact extracted gothic title crest at (56, 22, 547, 176) + subtle float dy
            Texture2D crestTex = LandingArtCatalog.TitleCrest;
            if (crestTex != null)
            {
                Rect tr = LandingArtCatalog.TitleRect;
                Rect guiRect = LandingArtCatalog.RefToGui(stage, tr.x, tr.y + dy, tr.width, tr.height);
                GUI.color = Color.white;
                GUI.DrawTexture(guiRect, crestTex, ScaleMode.StretchToFill);
            }

            GUI.color = prev;
        }

        private void DrawAnimatedLetterDrips(Rect stage, float titleDy, Texture2D whiteTex)
        {
            Texture2D dropTex = LandingArtCatalog.BloodDrop;
            LandingArtCatalog.DripAnchor[] anchors = LandingArtCatalog.DripAnchors;
            int count = Mathf.Min(anchors.Length, Drips.Length);

            for (int i = 0; i < count; i++)
            {
                LandingArtCatalog.DripAnchor a = anchors[i];
                DripFrameState st = EvaluateDrip(i, _time);

                float ax = a.X;
                float ay = a.Y + titleDy;

                if (st.ShowStrand && whiteTex != null && st.StrandLen > 0.5f)
                {
                    // Crisp 2px crimson core with 1px dark #42050c border on each side
                    GUI.color = new Color(CrimsonBorder.r, CrimsonBorder.g, CrimsonBorder.b, st.StrandAlpha * 0.92f);
                    GUI.DrawTexture(LandingArtCatalog.RefToGui(stage, ax - 2f, ay, 4f, st.StrandLen), whiteTex);

                    GUI.color = new Color(CrimsonCore.r, CrimsonCore.g, CrimsonCore.b, st.StrandAlpha);
                    GUI.DrawTexture(LandingArtCatalog.RefToGui(stage, ax - 1f, ay, 2f, st.StrandLen), whiteTex);

                    if (st.StrandLen > 3f)
                    {
                        GUI.color = new Color(CrimsonHighlight.r, CrimsonHighlight.g, CrimsonHighlight.b, st.StrandAlpha * 0.85f);
                        GUI.DrawTexture(LandingArtCatalog.RefToGui(stage, ax - 1f, ay + 1f, 1f, st.StrandLen - 2f), whiteTex);
                    }
                }

                if (st.ShowDrop && st.DropAlpha > 0.01f)
                {
                    float dw = LandingArtCatalog.BloodDropW * st.DropScaleX;
                    float dh = LandingArtCatalog.BloodDropH * st.DropScaleY;
                    Rect dr = LandingArtCatalog.RefToGui(stage, ax - dw * 0.5f, ay + st.DropOffsetY - dh * 0.22f, dw, dh);
                    if (dropTex != null)
                    {
                        GUI.color = new Color(1f, 1f, 1f, st.DropAlpha);
                        GUI.DrawTexture(dr, dropTex, ScaleMode.StretchToFill);
                    }
                    else if (whiteTex != null)
                    {
                        GUI.color = new Color(CrimsonCore.r, CrimsonCore.g, CrimsonCore.b, st.DropAlpha);
                        GUI.DrawTexture(dr, whiteTex);
                    }
                }
            }
        }
    }
}
