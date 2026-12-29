using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Remplacement d'un sprite actuel par son image v2 a la meme taille dans le monde,
    /// et reperage des parties allumees d'une image grace a son calque <asset>_lumiere.
    /// </summary>
    public static partial class EnvArtV2
    {
        /// <summary>Vrai quand la map v2 est affichee : sinon Fit renvoie toujours le sprite actuel.</summary>
        internal static bool WorldActive { get; set; }

        private static readonly Dictionary<(string, int, int), Sprite> Fitted = new Dictionary<(string, int, int), Sprite>();

        /// <summary>
        /// Image v2 dont la case a la taille (plus grand cote) et le pivot du sprite actuel : les echelles codees
        /// en jeu restent justes. Renvoie le sprite actuel hors de la map v2 ou si le PNG manque.
        /// </summary>
        internal static Sprite Fit(string asset, int frame, Sprite current)
        {
            if (!WorldActive || current == null) return current;
            Sprite art = Get(asset, frame);
            if (art == null) return current;

            var key = (asset, frame, current.GetInstanceID());
            if (Fitted.TryGetValue(key, out Sprite known) && known != null) return known;

            Rect cell = art.rect;
            Vector2 size = current.bounds.size;
            float ppu = Mathf.Max(cell.width, cell.height) / Mathf.Max(0.01f, Mathf.Max(size.x, size.y));
            Sprite source = Find(asset).View == ArtView.Decor ? art : current;
            Vector2 pivot = new Vector2(source.pivot.x / source.rect.width, source.pivot.y / source.rect.height);
            Sprite fitted = Sprite.Create(art.texture, cell, pivot, ppu, 0, SpriteMeshType.FullRect);
            fitted.name = art.name + "_ajuste";
            Fitted[key] = fitted;
            return fitted;
        }

        // =====================================================================
        // FLAMMES ET FENETRES : positions lues dans le calque lumineux
        // =====================================================================
        internal struct LightSpot
        {
            public Vector2 Offset; // depuis le pivot de l'image
            public Color Color;    // couleur moyenne, la composante la plus forte ramenee a 1
            public float Weight;
        }

        private const int LightBlock = 8; // pixels regroupes avant de chercher les foyers
        private const int MaxLightSpots = 8;
        private static readonly Dictionary<string, LightSpot[]> LightSpots = new Dictionary<string, LightSpot[]>();

        /// <summary>Foyers lumineux d'un asset, les plus grands d'abord, ou null sans calque lisible. Calcule une seule fois.</summary>
        internal static LightSpot[] GetLightSpots(string asset, float mergeDistance)
        {
            if (LightSpots.TryGetValue(asset, out LightSpot[] known)) return known;
            Sprite light = GetLight(asset);
            LightSpot[] spots = light != null && light.texture.isReadable ? FindLightSpots(light, mergeDistance) : null;
            LightSpots[asset] = spots;
            return spots;
        }

        private static LightSpot[] FindLightSpots(Sprite light, float mergeDistance)
        {
            Color32[] pixels = light.texture.GetPixels32();
            Rect cell = light.rect;
            int stride = light.texture.width;
            List<Vector4> rgb = new List<Vector4>(); // somme couleur, w = poids
            List<Vector2> sum = new List<Vector2>(); // somme des positions
            for (int by = 0; by < cell.height; by += LightBlock)
            {
                for (int bx = 0; bx < cell.width; bx += LightBlock)
                {
                    Vector4 c = Vector4.zero;
                    Vector2 p = Vector2.zero;
                    for (int y = by; y < Mathf.Min(by + LightBlock, (int)cell.height); y++)
                    {
                        for (int x = bx; x < Mathf.Min(bx + LightBlock, (int)cell.width); x++)
                        {
                            Color32 px = pixels[((int)cell.y + y) * stride + (int)cell.x + x];
                            if (px.a < 16) continue;
                            c += new Vector4(px.r, px.g, px.b, 255f) * (px.a / 65025f);
                            p += new Vector2(x + 0.5f, y + 0.5f) * (px.a / 255f);
                        }
                    }
                    if (c.w <= 0f) continue;

                    int near = -1;
                    float best = mergeDistance * light.pixelsPerUnit;
                    for (int i = 0; i < sum.Count; i++)
                    {
                        float d = Vector2.Distance(sum[i] / rgb[i].w, p / c.w);
                        if (d >= best) continue;
                        best = d;
                        near = i;
                    }
                    if (near < 0)
                    {
                        rgb.Add(c);
                        sum.Add(p);
                    }
                    else
                    {
                        rgb[near] += c;
                        sum[near] += p;
                    }
                }
            }

            List<LightSpot> spots = new List<LightSpot>();
            for (int i = 0; i < sum.Count; i++)
            {
                Vector4 c = rgb[i];
                float top = Mathf.Max(0.01f, Mathf.Max(c.x, Mathf.Max(c.y, c.z)));
                spots.Add(new LightSpot
                {
                    Offset = (sum[i] / c.w - light.pivot) / light.pixelsPerUnit,
                    Color = new Color(c.x / top, c.y / top, c.z / top, 1f),
                    Weight = c.w
                });
            }
            if (spots.Count == 0) return null;
            spots.Sort((a, b) => b.Weight.CompareTo(a.Weight));
            float least = spots[0].Weight * 0.08f;
            int kept = 1;
            while (kept < spots.Count && kept < MaxLightSpots && spots[kept].Weight >= least) kept++;
            spots.RemoveRange(kept, spots.Count - kept);
            return spots.ToArray();
        }
    }
}
