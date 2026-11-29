using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>Animation fluide de l'onde du pulse de charme (ease-out + rotation + gradient).</summary>
    public static class PulseWaveService
    {
        private static readonly Color BlushCore = new Color(1f, 0.88f, 0.92f, 1f);
        private static readonly Color CrimsonEdge = new Color(0.957f, 0.247f, 0.369f, 1f);

        public static void Tick(SpriteRenderer sr, ref float scale, ref float alpha, float dt)
        {
            if (alpha <= 0f || sr == null) return;

            float norm = Mathf.Clamp01(alpha / 0.95f);
            float speed = Mathf.Lerp(6.5f, 17.5f, norm);
            scale += dt * speed;
            alpha = Mathf.Max(0f, alpha - dt * 2.05f);

            sr.enabled = alpha > 0.01f;
            sr.transform.localScale = Vector3.one * scale;
            sr.transform.Rotate(0f, 0f, 48f * dt);

            Color c = Color.Lerp(CrimsonEdge, BlushCore, norm * 0.65f);
            c.a = Mathf.Clamp01(alpha * alpha * 1.15f);
            sr.color = c;
        }
    }
}
