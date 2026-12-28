using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // Temps Ralenti cote ennemis : teinte doree, lueur douce et petite horloge au-dessus de chaque cible ralentie
        private static readonly Color SlowMoTargetTint = new Color(1.00f, 0.78f, 0.30f, 1f);
        private const float SlowMoTargetTintStrength = 0.40f;
        private const int SlowMoBadgeOrder = 5590;

        private sealed class SlowMoBadge
        {
            public SpriteRenderer Glow;
            public SpriteRenderer Gold;
            public bool GoldReady;
            public SpriteRenderer Face;
            public SpriteRenderer Hand;
        }

        private float _slowMoBadgeFade;
        private float _slowMoBadgeAngle;
        private readonly List<SlowMoBadge> _slowMoBadges = new List<SlowMoBadge>();
        private static Sprite _slowMoBadgeFaceSprite;
        private static Sprite _slowMoBadgeHandSprite;

        private Color ApplySlowMoTargetTint(Color baseCol)
        {
            if (!IsSlowMoSuperActive()) return baseCol;
            Color tinted = Color.Lerp(baseCol, SlowMoTargetTint, SlowMoTargetTintStrength);
            tinted.a = baseCol.a;
            return tinted;
        }

        private void HideSlowMoTargetBadges(int from = 0)
        {
            for (int i = from; i < _slowMoBadges.Count; i++)
                SetSlowMoBadgeVisible(_slowMoBadges[i], false);
        }

        private static void SetSlowMoBadgeVisible(SlowMoBadge b, bool on)
        {
            if (b.Glow != null) b.Glow.enabled = on;
            if (b.Gold != null) b.Gold.enabled = on && b.GoldReady;
            if (b.Face != null) b.Face.enabled = on;
            if (b.Hand != null) b.Hand.enabled = on;
        }

        // Apres le deplacement des ennemis et du boss : la dorure colle a l'image affichee
        private void LateUpdateSlowMoTargets()
        {
            if (_slowMoBadgeFade <= 0f) return;
            if (!IsSlowMoSuperActive())
            {
                _slowMoBadgeFade = 0f;
                HideSlowMoTargetBadges();
                return;
            }
            UpdateSlowMoTargetBadges(_slowMoBadgeFade, _slowMoBadgeAngle);
        }

        private void UpdateSlowMoTargetBadges(float fade, float handAngle)
        {
            int used = 0;
            for (int i = 0; i < _enemies.Count; i++)
            {
                EnemyEntity e = _enemies[i];
                // Varehim est immunise : pas d'horloge
                if (e == null || e.Kind == EnemyKind.Varehim || e.IsVictoryFleeing || e.Sr == null || !e.Sr.enabled || e.Sr.color.a < 0.1f) continue;
                PlaceSlowMoBadge(used++, e.Sr, fade, handAngle);
            }
            if (_bossActive && _bossSr != null && _bossSr.enabled)
                PlaceSlowMoBadge(used++, _bossSr, fade, handAngle);
            HideSlowMoTargetBadges(used);
        }

        private void PlaceSlowMoBadge(int index, SpriteRenderer target, float fade, float handAngle)
        {
            while (_slowMoBadges.Count <= index)
            {
                SlowMoBadge created = new SlowMoBadge
                {
                    Glow = CreateSlowMoBadgePart("SlowMoTargetGlow", VfxSpriteAtlas.GetSoftGlowSprite("slowmo_target_glow", Color.white, 64)),
                    Gold = CreateSlowMoBadgePart("SlowMoTargetGold", null),
                    Face = CreateSlowMoBadgePart("SlowMoTargetClock", GetSlowMoBadgeFaceSprite()),
                    Hand = CreateSlowMoBadgePart("SlowMoTargetHand", GetSlowMoBadgeHandSprite())
                };
                created.GoldReady = CrimsonHdrMaterials.ApplyTimeGold(created.Gold);
                _slowMoBadges.Add(created);
            }

            SlowMoBadge b = _slowMoBadges[index];
            SetSlowMoBadgeVisible(b, fade > 0.01f);

            Bounds bounds = target.bounds;
            b.Glow.transform.position = new Vector3(bounds.center.x, bounds.center.y, 0f);
            float glowUnits = Mathf.Max(0.1f, b.Glow.sprite.bounds.size.x);
            b.Glow.transform.localScale = Vector3.one * (Mathf.Max(bounds.size.x, bounds.size.y) * 1.25f / glowUnits);
            b.Glow.sortingOrder = target.sortingOrder - 2;
            b.Glow.color = new Color(1f, 0.74f, 0.20f, 0.24f * fade);

            Transform src = target.transform;
            b.Gold.sprite = target.sprite;
            b.Gold.flipX = target.flipX;
            b.Gold.transform.position = src.position;
            b.Gold.transform.rotation = src.rotation;
            b.Gold.transform.localScale = src.lossyScale;
            b.Gold.sortingOrder = target.sortingOrder + 1;
            b.Gold.color = new Color(1f, 1f, 1f, 0.86f * fade * target.color.a);

            Vector3 pos = new Vector3(bounds.center.x, bounds.max.y + 0.30f, 0f);
            Color col = new Color(1f, 1f, 1f, fade);
            b.Face.transform.position = pos;
            b.Face.transform.localScale = Vector3.one * Mathf.Lerp(0.5f, 1f, fade);
            b.Face.sortingOrder = SlowMoBadgeOrder;
            b.Face.color = col;
            b.Hand.transform.position = pos;
            b.Hand.transform.localScale = b.Face.transform.localScale;
            b.Hand.transform.localRotation = Quaternion.Euler(0f, 0f, handAngle);
            b.Hand.sortingOrder = SlowMoBadgeOrder + 1;
            b.Hand.color = col;
        }

        private SpriteRenderer CreateSlowMoBadgePart(string name, Sprite sprite)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(transform, false);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.enabled = false;
            return sr;
        }

        private static Sprite GetSlowMoBadgeFaceSprite()
        {
            if (_slowMoBadgeFaceSprite != null) return _slowMoBadgeFaceSprite;
            const int s = 21;
            const int c = s / 2;
            Texture2D tex = PixelDraw.CreateBlank(s, s, FilterMode.Point);
            Color outline = new Color(0.16f, 0.07f, 0.04f, 1f);
            Color gold = new Color(0.984f, 0.749f, 0.141f, 1f);
            Color light = new Color(1.00f, 0.93f, 0.62f, 1f);
            Color dial = new Color(0.20f, 0.11f, 0.13f, 1f);
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float r = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                    if (r > 10.4f) continue;
                    Color col = r > 9.3f ? outline : (r > 7.3f ? (x - c < y - c ? light : gold) : dial);
                    tex.SetPixel(x, y, col);
                }
            }
            tex.SetPixel(c, c + 6, light);
            tex.SetPixel(c, c - 6, light);
            tex.SetPixel(c + 6, c, light);
            tex.SetPixel(c - 6, c, light);
            tex.Apply(false, false);
            _slowMoBadgeFaceSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 32f, 0, SpriteMeshType.FullRect);
            return _slowMoBadgeFaceSprite;
        }

        private static Sprite GetSlowMoBadgeHandSprite()
        {
            if (_slowMoBadgeHandSprite != null) return _slowMoBadgeHandSprite;
            const int s = 21;
            const int c = s / 2;
            Texture2D tex = PixelDraw.CreateBlank(s, s, FilterMode.Point);
            Color hand = new Color(1.00f, 0.97f, 0.80f, 1f);
            for (int y = c - 1; y <= c + 5; y++)
                for (int x = c - (y <= c + 1 ? 1 : 0); x <= c + (y <= c + 1 ? 1 : 0); x++)
                    tex.SetPixel(x, y, hand);
            tex.Apply(false, false);
            _slowMoBadgeHandSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 32f, 0, SpriteMeshType.FullRect);
            return _slowMoBadgeHandSprite;
        }
    }
}
