using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    // Uniquement pour la porteuse de la rose. Tout suit sa pose et disparait avec elle.
    internal sealed class WhiteRoseFx
    {
        private const float Tau = 2f * Mathf.PI;
        private readonly GameObject _root;
        private readonly SpriteRenderer _rim, _body, _crown, _feet, _bloom, _glint;
        private readonly SpriteRenderer[] _petals = new SpriteRenderer[12];
        private readonly SpriteRenderer[] _sparks = new SpriteRenderer[5];
        internal readonly List<SpriteRenderer> Parts = new List<SpriteRenderer>(23);

        internal WhiteRoseFx(Transform parent)
        {
            _root = new GameObject("WhiteRoseFx");
            _root.transform.SetParent(parent, false);
            _rim = Part("RoseRim", null);
            if (!CrimsonHdrMaterials.ApplyEnemyRim(_rim)) _rim = null;
            _body = Part("RoseAura", WhiteRoseArt.Halo);
            _crown = Part("RoseCrown", WhiteRoseArt.Halo);
            _feet = Part("RosePool", WhiteRoseArt.Halo);
            _bloom = Part("RoseBloom", WhiteRoseArt.Halo);
            _glint = Part("RoseGlint", VfxSpriteAtlas.GetSparkleSprite(1));
            for (int i = 0; i < _petals.Length; i++) _petals[i] = Part("Petal", WhiteRoseArt.Petal);
            for (int i = 0; i < _sparks.Length; i++) _sparks[i] = Part("Spark", VfxSpriteAtlas.GetSparkleSprite(1));
        }

        private SpriteRenderer Part(string name, Sprite sprite)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_root.transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            if (sprite != null && sprite == WhiteRoseArt.Halo) CrimsonHdrMaterials.ApplyGlow(sr);
            Parts.Add(sr);
            return sr;
        }

        // La derniere pose peut changer en LateUpdate avec le contour choisi dans les options.
        internal void SyncRim(SpriteRenderer girl)
        {
            if (_rim == null || !_root.activeSelf) return;
            _rim.sprite = girl.sprite;
            _rim.flipX = girl.flipX;
            _rim.flipY = girl.flipY;
            _rim.sortingOrder = girl.sortingOrder - 1;
        }

        private static void Place(SpriteRenderer sr, int order, float x, float y, float w, float h, Color tint)
        {
            sr.sortingOrder = order;
            sr.transform.localPosition = new Vector3(x, y, 0f);
            sr.transform.localScale = new Vector3(w, h, 1f);
            sr.color = tint;
        }

        internal void Update(SpriteRenderer girl, SpriteRenderer marker, float progress, float time)
        {
            int level = CrimsonVfxSettings.VfxLevel;
            float alpha = girl.color.a * (1f - Mathf.InverseLerp(0.05f, 0.60f, progress));
            bool visible = girl.enabled && alpha > 0f && level != CrimsonVfxSettings.LevelOff;
            if (_root.activeSelf != visible) _root.SetActive(visible);
            if (!visible) return;

            int order = girl.sortingOrder;
            bool low = level == CrimsonVfxSettings.LevelLow;
            float beat = 0.5f + 0.5f * Mathf.Cos(time * Mathf.PI);
            float light = alpha * (low ? 0.7f : 1f);
            Vector3 flower = marker.transform.localPosition;
            flower.y += 0.50f * marker.transform.localScale.y;
            SyncRim(girl);
            if (_rim != null) _rim.color = new Color(0.94f, 1f, 1f, alpha);

            Place(_body, order - 3, 0f, 0.73f, 3.05f + 0.5f * beat, 4.15f + 0.55f * beat,
                new Color(0.76f, 0.94f, 1f, light * (0.82f + 0.18f * beat)));
            Place(_crown, order - 2, 0f, 1.18f, 3.25f, 2.1f,
                new Color(0.83f, 0.96f, 1f, light * (0.58f + 0.32f * beat)));
            Place(_feet, order - 2, 0f, 0.04f, 3.8f, 0.92f, new Color(0.65f, 0.91f, 1f, light * (0.48f + 0.3f * beat)));
            Place(_bloom, order + 2, flower.x, flower.y, 2.8f, 2.8f, new Color(0.68f, 0.91f, 1f, light * (0.58f + 0.32f * beat)));
            Place(_glint, marker.sortingOrder + 1, flower.x + 0.31f, flower.y + 0.18f, 0.38f, 0.38f,
                new Color(0.9f, 1f, 1f, light * beat));

            // Un tour de quatre secondes, avec des departs alternes a gauche et a droite.
            for (int i = 0; i < _petals.Length; i++)
            {
                SpriteRenderer sr = _petals[i];
                sr.enabled = !low || i % 4 < 2;
                if (!sr.enabled) continue;
                float p = Mathf.Repeat(time * 0.25f + (float)i / _petals.Length, 1f);
                float a = Tau * (p * 1.32f + i * 0.5f);
                float depth = Mathf.Sin(a);
                float radius = 0.37f + 0.76f * Mathf.Sin(Mathf.PI * p) + 0.09f * Mathf.Sin(3f * a);
                float x = radius * Mathf.Cos(a);
                float y = flower.y * (1f - p) - 0.18f * p - 0.26f * depth - 0.1f * Mathf.Sin(4f * a);
                float fade = Mathf.Clamp01(Mathf.Min(p, 1f - p) * 9f);
                float tilt = 0.72f + 0.24f * Mathf.Cos(Tau * (4f * p + i * 0.27f));
                Place(sr, depth < 0f ? order - 4 : order + 1, x, y, 0.94f, tilt,
                    new Color(1f, 1f, 1f, alpha * fade * (0.88f + 0.12f * depth)));
                sr.transform.localRotation = Quaternion.Euler(0f, 0f, -(a * 1.5f + i) * Mathf.Rad2Deg);
            }

            for (int i = 0; i < _sparks.Length; i++)
            {
                SpriteRenderer sr = _sparks[i];
                sr.enabled = !low;
                if (low) continue;
                float p = Mathf.Repeat(time * 0.5f + i * 0.618f, 1f);
                float x = (i % 2 == 0 ? 1f : -1f) * (0.49f + 0.14f * Mathf.Sin(Tau * p + i));
                float size = 0.28f * Mathf.Sin(Mathf.PI * p);
                Place(sr, order + 1, x, p * (0.7f + 0.17f * i), size, size, new Color(0.8f, 0.98f, 1f, light));
            }
        }
    }
}
