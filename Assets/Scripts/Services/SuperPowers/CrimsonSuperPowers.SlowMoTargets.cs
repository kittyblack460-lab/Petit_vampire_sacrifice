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
        private const float SlowMoBadgeHalfW = 0.32f;
        private const float SlowMoBadgeHalfH = 0.40f;
        private const float SlowMoBadgeGap = 0.10f;

        private sealed class SlowMoBadge
        {
            public SpriteRenderer Glow;
            public SpriteRenderer Gold;
            public bool GoldReady;
            public SpriteRenderer Watch;
            public SpriteRenderer Target; // ennemi suivi : un changement de cible ne fait pas glisser la montre
            public Vector2 Offset;
            public int Spot;
            public Color Tone;
        }

        private float _slowMoBadgeFade;
        private float _slowMoBadgeAngle; // sens horaire, 0 = midi
        private readonly List<SlowMoBadge> _slowMoBadges = new List<SlowMoBadge>();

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
            if (b.Watch != null) b.Watch.enabled = on;
            if (!on) b.Target = null;
        }

        // Apres le deplacement des ennemis et du boss : la dorure colle a l'image affichee
        private void LateUpdateSlowMoTargets()
        {
            LateUpdateSlowMoFx(Time.deltaTime);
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
                    Watch = CreateSlowMoBadgePart("SlowMoTargetClock", null)
                };
                created.GoldReady = CrimsonHdrMaterials.ApplyTimeGold(created.Gold);
                _slowMoBadges.Add(created);
            }

            SlowMoBadge b = _slowMoBadges[index];
            SetSlowMoBadgeVisible(b, fade > 0.01f);

            SlowMoSpriteInfo info = GetSlowMoSpriteInfo(target.sprite);
            Rect body = GetSlowMoBodyRect(target, info);
            bool fresh = b.Target != target;
            b.Target = target;

            b.Glow.transform.position = new Vector3(body.center.x, body.center.y, 0f);
            float glowUnits = Mathf.Max(0.1f, b.Glow.sprite.bounds.size.x);
            b.Glow.transform.localScale = Vector3.one * (Mathf.Max(body.width, body.height) * 1.55f / glowUnits);
            b.Glow.sortingOrder = target.sortingOrder - 2;
            b.Glow.color = new Color(1f, 0.74f, 0.20f, 0.20f * fade);

            // La couleur porte les reglages de la rampe doree propres a ce personnage (voir CrimsonTimeGold)
            float ease = fresh ? 1f : 1f - Mathf.Exp(-12f * Time.deltaTime);
            b.Tone = Color.Lerp(b.Tone, info.Tone, ease);
            Transform src = target.transform;
            b.Gold.sprite = target.sprite;
            b.Gold.flipX = target.flipX;
            b.Gold.transform.position = src.position;
            b.Gold.transform.rotation = src.rotation;
            b.Gold.transform.localScale = src.lossyScale;
            b.Gold.sortingOrder = target.sortingOrder + 1;
            b.Gold.color = new Color(b.Tone.r, b.Tone.g, b.Tone.b, 0.94f * fade * target.color.a);

            Vector2 anchor = src.position;
            Vector2 wanted = ChooseSlowMoBadgeSpot(b, body, fresh) - anchor;
            b.Offset = Vector2.Lerp(b.Offset, wanted, ease);
            Vector2 pos = anchor + b.Offset + Vector2.down * (0.22f * (1f - fade));
            b.Watch.sprite = SlowMoArt.GetWatch(handAngle);
            b.Watch.transform.position = new Vector3(pos.x, pos.y, 0f);
            b.Watch.sortingOrder = SlowMoBadgeOrder;
            b.Watch.color = new Color(1f, 1f, 1f, fade);
        }

        // Au-dessus de l'ennemi, sauf si la montre toucherait le vampire ou sortirait de l'ecran
        private Vector2 ChooseSlowMoBadgeSpot(SlowMoBadge b, Rect body, bool fresh)
        {
            Rect vamp = _playerSr != null && _playerSr.sprite != null
                ? GetSlowMoBodyRect(_playerSr, GetSlowMoSpriteInfo(_playerSr.sprite))
                : new Rect(_playerPos.x - 0.5f, _playerPos.y, 1f, 1.45f);
            float away = body.center.x >= vamp.center.x ? 1f : -1f;
            if (!IsSlowMoBodyOnScreen(body))
            {
                // Ennemi hors de l'ecran : sa montre reste avec lui, jamais seule au milieu du decor
                b.Spot = 0;
                return GetSlowMoSpot(0, body, vamp, away);
            }

            // La place actuelle est gardee avec une marge plus petite : pas d'aller-retour
            if (!fresh && b.Spot != 0 && IsSlowMoSpotFree(GetSlowMoSpot(0, body, vamp, away), vamp, 0.24f)) b.Spot = 0;
            Vector2 current = GetSlowMoSpot(b.Spot, body, vamp, away);
            if (!fresh && current.y - body.yMax < 1.3f && IsSlowMoSpotFree(current, vamp, 0.06f)) return current;
            for (int i = 0; i < 4; i++)
            {
                Vector2 spot = GetSlowMoSpot(i, body, vamp, away);
                if (!IsSlowMoSpotFree(spot, vamp, 0.12f)) continue;
                if (spot.y - body.yMax > 1.2f) continue; // trop loin de l'ennemi pour etre comprise
                b.Spot = i;
                return spot;
            }
            b.Spot = 0;
            Vector2 above = GetSlowMoSpot(0, body, vamp, away);
            return IsSlowMoSpotFree(above, vamp, 0f, false) ? above : GetSlowMoSpot(1, body, vamp, away);
        }

        private bool IsSlowMoBodyOnScreen(Rect body)
        {
            if (_cam == null) return false;
            const float seen = 0.35f; // un simple bout d'oreille ne compte pas
            Vector3 c = _cam.transform.position;
            float halfH = _cam.orthographicSize;
            float halfW = halfH * _cam.aspect;
            return body.xMax > c.x - halfW + seen && body.xMin < c.x + halfW - seen
                && body.yMax > c.y - halfH + seen && body.yMin < c.y + halfH - seen;
        }

        private Vector2 GetSlowMoSpot(int spot, Rect body, Rect vamp, float away)
        {
            float sideX = body.width * 0.5f + SlowMoBadgeHalfW + SlowMoBadgeGap;
            // Tete coupee par le haut de l'ecran : la montre descend a cote pour rester visible
            float screenTop = _cam != null ? _cam.transform.position.y + _cam.orthographicSize : float.MaxValue;
            float sideY = Mathf.Min(body.yMax, screenTop - SlowMoBadgeGap) - SlowMoBadgeHalfH;
            switch (spot)
            {
                case 1: return new Vector2(body.center.x + away * sideX, sideY);
                case 2: return new Vector2(body.center.x - away * sideX, sideY);
                case 3: return new Vector2(body.center.x, Mathf.Max(body.yMax, vamp.yMax) + SlowMoBadgeGap * 1.5f + SlowMoBadgeHalfH);
                default: return new Vector2(body.center.x, body.yMax + SlowMoBadgeGap + SlowMoBadgeHalfH);
            }
        }

        private bool IsSlowMoSpotFree(Vector2 spot, Rect vamp, float margin, bool checkScreen = true)
        {
            bool touches = spot.x + SlowMoBadgeHalfW + margin > vamp.xMin && spot.x - SlowMoBadgeHalfW - margin < vamp.xMax
                && spot.y + SlowMoBadgeHalfH + margin > vamp.yMin && spot.y - SlowMoBadgeHalfH - margin < vamp.yMax;
            if (touches) return false;
            if (!checkScreen || _cam == null) return true;
            Vector3 c = _cam.transform.position;
            float halfH = _cam.orthographicSize;
            float halfW = halfH * _cam.aspect;
            return Mathf.Abs(spot.x - c.x) + SlowMoBadgeHalfW < halfW && Mathf.Abs(spot.y - c.y) + SlowMoBadgeHalfH < halfH;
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

        // =====================================================================
        // Lecture d'une image de personnage : corps visible (sans les marges vides) et etendue de ses tons
        // =====================================================================
        private struct SlowMoSpriteInfo
        {
            public Rect Body;  // en unites, depuis le pivot
            public Color Tone; // r = ton le plus sombre, g = ton le plus clair, b = courbe
        }

        private static readonly Dictionary<Sprite, SlowMoSpriteInfo> SlowMoSpriteInfos = new Dictionary<Sprite, SlowMoSpriteInfo>();
        private static readonly int[] SlowMoToneBins = new int[64];

        private static Rect GetSlowMoBodyRect(SpriteRenderer sr, SlowMoSpriteInfo info)
        {
            Rect r = info.Body;
            Vector3 scale = sr.transform.lossyScale;
            float x0 = (sr.flipX ? -r.xMax : r.xMin) * scale.x;
            float x1 = (sr.flipX ? -r.xMin : r.xMax) * scale.x;
            Vector3 p = sr.transform.position;
            return Rect.MinMaxRect(p.x + Mathf.Min(x0, x1), p.y + r.yMin * scale.y, p.x + Mathf.Max(x0, x1), p.y + r.yMax * scale.y);
        }

        private static SlowMoSpriteInfo GetSlowMoSpriteInfo(Sprite sprite)
        {
            SlowMoSpriteInfo info = new SlowMoSpriteInfo { Body = new Rect(-0.5f, 0f, 1f, 1.4f), Tone = new Color(0.03f, 0.80f, 0.60f, 1f) };
            if (sprite == null) return info;
            if (SlowMoSpriteInfos.TryGetValue(sprite, out SlowMoSpriteInfo cached)) return cached;
            if (SlowMoSpriteInfos.Count > 400) SlowMoSpriteInfos.Clear();

            Bounds sb = sprite.bounds;
            info.Body = new Rect(sb.min.x, sb.min.y, sb.size.x, sb.size.y);
            Texture2D tex = sprite.texture;
            if (tex != null && tex.isReadable) MeasureSlowMoSprite(sprite, tex, ref info);
            SlowMoSpriteInfos[sprite] = info;
            return info;
        }

        private static void MeasureSlowMoSprite(Sprite sprite, Texture2D tex, ref SlowMoSpriteInfo info)
        {
            Rect r = sprite.rect;
            int w = (int)r.width, h = (int)r.height, ox = (int)r.x, oy = (int)r.y, tw = tex.width;
            Color32[] px = tex.GetPixels32();
            System.Array.Clear(SlowMoToneBins, 0, SlowMoToneBins.Length);
            int step = Mathf.Max(1, h / 90);
            int minX = w, maxX = -1, minY = h, maxY = -1, count = 0;
            for (int y = 0; y < h; y += step)
            {
                for (int x = 0; x < w; x += step)
                {
                    Color32 c = px[(oy + y) * tw + ox + x];
                    if (c.a < 184) continue; // ombre au sol et halo du contour exclus
                    if (x < minX) minX = x;
                    if (x > maxX) maxX = x;
                    if (y < minY) minY = y;
                    if (y > maxY) maxY = y;
                    float lum = (c.r * 0.35f + c.g * 0.45f + c.b * 0.20f) / 255f;
                    SlowMoToneBins[Mathf.Clamp((int)(lum * 64f), 0, 63)]++;
                    count++;
                }
            }
            if (count < 12) return;

            float ppu = sprite.pixelsPerUnit;
            info.Body = Rect.MinMaxRect(
                (minX - sprite.pivot.x) / ppu, (minY - sprite.pivot.y) / ppu,
                (maxX + step - sprite.pivot.x) / ppu, (maxY + step - sprite.pivot.y) / ppu);

            float lo = GetSlowMoTonePercentile(count, 0.06f);
            float hi = Mathf.Max(lo + 0.25f, GetSlowMoTonePercentile(count, 0.93f));
            float mid = Mathf.Clamp((GetSlowMoTonePercentile(count, 0.55f) - lo) / (hi - lo), 0.04f, 0.96f);
            // Le ton moyen du personnage tombe sur un vrai or : un loup noir dore autant qu'une robe blanche
            float curve = Mathf.Clamp(Mathf.Log(0.46f) / Mathf.Log(mid), 0.45f, 1f);
            info.Tone = new Color(lo, Mathf.Min(1f, hi), curve, 1f);
        }

        private static float GetSlowMoTonePercentile(int count, float share)
        {
            int left = Mathf.RoundToInt(count * share);
            for (int i = 0; i < SlowMoToneBins.Length; i++)
            {
                left -= SlowMoToneBins[i];
                if (left <= 0) return (i + 0.5f) / SlowMoToneBins.Length;
            }
            return 1f;
        }
    }
}
