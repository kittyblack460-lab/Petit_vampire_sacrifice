using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        private static float EaseOutCubic(float t)
        {
            float inv = 1f - Mathf.Clamp01(t);
            return 1f - inv * inv * inv;
        }

        private float TrackHudHover(string id, Rect localRect, bool interactive = true, bool emitBlood = true)
        {
            if (interactive && Event.current != null && Event.current.type == EventType.Repaint)
            {
                if (localRect.Contains(Event.current.mousePosition))
                {
                    _hudHoveredNow.Add(id);
                    if (emitBlood)
                        _hudBloodyHoverNow.Add(id);
                    Vector2 uiPos = GuiLocalToUiPoint(new Vector2(localRect.x, localRect.y));
                    _hudHoverRects[id] = new Rect(uiPos.x, uiPos.y, localRect.width, localRect.height);
                }
            }
            return _hudHoverT.TryGetValue(id, out float t) ? t : 0f;
        }

        private void SpawnHudBloodBurst(Rect screenRect, int count)
        {
            int scaled = CrimsonVfxSettings.ScaleCount(count, 1);
            if (scaled <= 0 || _hudBloodDrops.Count > 90) return;
            for (int i = 0; i < scaled; i++)
            {
                bool onEdgeX = UnityEngine.Random.value < 0.65f;
                float px = onEdgeX
                    ? UnityEngine.Random.Range(screenRect.xMin + 3f, screenRect.xMax - 3f)
                    : (UnityEngine.Random.value < 0.5f ? screenRect.xMin : screenRect.xMax);
                float py = onEdgeX
                    ? (UnityEngine.Random.value < 0.55f ? screenRect.yMax - 2f : screenRect.yMin + 2f)
                    : UnityEngine.Random.Range(screenRect.yMin + 3f, screenRect.yMax - 3f);

                _hudBloodDrops.Add(new HudBloodDrop
                {
                    X = px,
                    Y = py,
                    Vx = UnityEngine.Random.Range(-42f, 42f),
                    Vy = UnityEngine.Random.Range(-55f, 18f),
                    Size = UnityEngine.Random.Range(2.5f, 5.2f),
                    Life = UnityEngine.Random.Range(0.38f, 0.72f),
                    MaxLife = 0.72f,
                    IsDrip = false
                });
            }
        }

        private void SpawnHudBloodDrip(Rect screenRect)
        {
            if (!CrimsonVfxSettings.DecorativeFxEnabled || _hudBloodDrops.Count > 90) return;
            if (CrimsonVfxSettings.VfxLevel == CrimsonVfxSettings.LevelLow && UnityEngine.Random.value < 0.5f) return;
            float px = UnityEngine.Random.Range(screenRect.xMin + 5f, screenRect.xMax - 5f);
            float py = screenRect.yMax - 2f;
            float life = UnityEngine.Random.Range(0.55f, 1.05f);
            _hudBloodDrops.Add(new HudBloodDrop
            {
                X = px,
                Y = py,
                Vx = UnityEngine.Random.Range(-4f, 4f),
                Vy = UnityEngine.Random.Range(8f, 22f),
                Size = UnityEngine.Random.Range(2.8f, 4.6f),
                Life = life,
                MaxLife = life,
                IsDrip = true
            });
        }

        private Rect ApplyHoverTransform(Rect r, float hoverT, float liftPx = 2f, float expandPx = 2f)
        {
            if (hoverT <= 0.001f) return r;
            float e = EaseOutCubic(hoverT);
            float ex = expandPx * e;
            return new Rect(r.x - ex, r.y - ex - liftPx * e, r.width + ex * 2f, r.height + ex * 2f);
        }
        private void DrawHudBloodParticles()
        {
            if (_hudBloodDrops.Count == 0) return;

            Color prev = GUI.color;
            for (int i = 0; i < _hudBloodDrops.Count; i++)
            {
                HudBloodDrop d = _hudBloodDrops[i];
                float a = Mathf.Clamp01(d.Life / Mathf.Max(0.01f, d.MaxLife));
                float stretch = d.IsDrip ? 1.85f : 1.2f;
                float w = d.Size;
                float h = d.Size * stretch;

                // Trainee sombre de goutte
                GUI.color = new Color(0.45f, 0.02f, 0.08f, a * 0.72f);
                GUI.DrawTexture(new Rect(d.X - w * 0.35f, d.Y - h * 0.8f, w * 0.7f, h * 0.8f), _whiteTex);

                // Corps arteriel de la goutte
                GUI.color = new Color(0.92f, 0.08f, 0.22f, a * 0.95f);
                GUI.DrawTexture(new Rect(d.X - w * 0.5f, d.Y - h * 0.4f, w, h), _whiteTex);

                // Reflet brillant
                GUI.color = new Color(1f, 0.65f, 0.72f, a * 0.8f);
                GUI.DrawTexture(new Rect(d.X - w * 0.25f, d.Y - h * 0.2f, Mathf.Max(1f, w * 0.35f), Mathf.Max(1f, w * 0.35f)), _whiteTex);
            }
            GUI.color = prev;
        }
    }
}
