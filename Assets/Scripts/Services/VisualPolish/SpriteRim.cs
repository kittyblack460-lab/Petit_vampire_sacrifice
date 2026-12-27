using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    internal enum SpriteRimStyle
    {
        /// <summary>Joueur : clair de lune en haut/gauche, reflet carmin a droite.</summary>
        Hero,
        /// <summary>Etudiantes : lisere lilas discret, plus marque sur les tenues sombres.</summary>
        Soft
    }

    /// <summary>Lisere lumineux de 1 px autour d'un sprite, pour le detacher du sol sombre.</summary>
    [DefaultExecutionOrder(500)]
    internal sealed class SpriteRim : MonoBehaviour
    {
        private static readonly Dictionary<Sprite, Sprite> HeroCache = new Dictionary<Sprite, Sprite>(128);
        private static readonly Dictionary<Sprite, Sprite> SoftCache = new Dictionary<Sprite, Sprite>(256);

        private static readonly Color HeroMoon = new Color(0.76f, 0.77f, 0.94f, 0.82f);
        private static readonly Color HeroCrimson = new Color(0.90f, 0.20f, 0.34f, 0.82f);
        private static readonly Color SoftLit = new Color(0.58f, 0.54f, 0.74f, 0.78f);
        private static readonly Color SoftShade = new Color(0.44f, 0.38f, 0.58f, 0.66f);

        private SpriteRenderer _source;
        private SpriteRenderer _rim;
        private SpriteRimStyle _style;

        /// <summary>Masque le lisere pendant les animations qui ont leur propre mise en lumiere.</summary>
        public bool Suppressed { get; set; }

        public bool Visible => _rim != null && _rim.enabled;

        public static SpriteRim Attach(SpriteRenderer source, SpriteRimStyle style)
        {
            GameObject go = new GameObject("SpriteRim");
            go.transform.SetParent(source.transform, false);
            SpriteRim rim = go.AddComponent<SpriteRim>();
            rim._source = source;
            rim._style = style;
            rim._rim = go.AddComponent<SpriteRenderer>();
            rim._rim.enabled = false;
            return rim;
        }

        private void LateUpdate()
        {
            Sync();
        }

        public void Sync()
        {
            if (_source == null || _rim == null) return;
            float a = _source.color.a;
            bool on = !Suppressed && _source.enabled && _source.sprite != null && a > 0.02f;
            if (_rim.enabled != on) _rim.enabled = on;
            if (!on) return;

            _rim.sprite = GetRimSprite(_source.sprite, _style);
            _rim.flipX = _source.flipX;
            _rim.sortingLayerID = _source.sortingLayerID;
            _rim.sortingOrder = _source.sortingOrder;
            // Au carre : le lisere ne trahit pas un personnage invisible ou en fondu
            _rim.color = new Color(1f, 1f, 1f, a * a);
        }

        private static Sprite GetRimSprite(Sprite src, SpriteRimStyle style)
        {
            Dictionary<Sprite, Sprite> cache = style == SpriteRimStyle.Hero ? HeroCache : SoftCache;
            if (cache.TryGetValue(src, out Sprite cached) && cached != null) return cached;
            Sprite built = Build(src, style);
            cache[src] = built;
            return built;
        }

        private static Sprite Build(Sprite src, SpriteRimStyle style)
        {
            Texture2D st = src.texture;
            Rect r = src.rect;
            int w = (int)r.width;
            int h = (int)r.height;
            Color[] px = st.GetPixels((int)r.x, (int)r.y, w, h);

            int lowest = h;
            float lum = 0f;
            int count = 0;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    Color c = px[y * w + x];
                    if (c.a < 0.75f) continue;
                    if (y < lowest) lowest = y;
                    lum += c.grayscale;
                    count++;
                }
            }

            Color lit = style == SpriteRimStyle.Hero ? HeroMoon : SoftLit;
            Color shade = style == SpriteRimStyle.Hero ? HeroCrimson : SoftShade;
            if (style == SpriteRimStyle.Soft)
            {
                // Une tenue claire se detache deja du sol : lisere presque absent
                float mean = count > 0 ? lum / count : 1f;
                float need = Mathf.Lerp(1f, 0.22f, Mathf.InverseLerp(0.16f, 0.36f, mean));
                lit.a *= need;
                shade.a *= need;
            }

            Texture2D tex = PixelDraw.CreateBlank(w + 2, h + 2);
            int minY = lowest + 2; // les pieds restent poses dans leur ombre
            for (int y = minY; y <= h; y++)
            {
                for (int x = -1; x <= w; x++)
                {
                    if (Opaque(px, w, h, x, y)) continue;
                    if (Opaque(px, w, h, x + 1, y) || Opaque(px, w, h, x, y - 1))
                        tex.SetPixel(x + 1, y + 1, lit);
                    else if (Opaque(px, w, h, x - 1, y))
                        tex.SetPixel(x + 1, y + 1, shade);
                }
            }

            Vector2 pivot = new Vector2((src.pivot.x + 1f) / (w + 2), (src.pivot.y + 1f) / (h + 2));
            return PixelDraw.ToSprite(tex, src.pixelsPerUnit, pivot);
        }

        private static bool Opaque(Color[] px, int w, int h, int x, int y)
        {
            return x >= 0 && x < w && y >= 0 && y < h && px[y * w + x].a >= 0.75f;
        }
    }
}
