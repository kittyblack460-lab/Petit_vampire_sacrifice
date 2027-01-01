using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    // Sens horaire dans le plan de jeu. Zéro est le profil droit.
    internal static class DirectionalArt
    {
        private static readonly string[] Views =
            { "_droite", "_bas_droite", "_bas", "_bas_gauche", "_gauche", "_haut_gauche", "_haut", "_haut_droite" };
        private const string Root = "GothicArt/Characters/V2/Astra/";
        internal const float MorganaPpu = 21f;
        private const int Budget = 320;

        internal static int Facing(Vector2 delta, int previous = 0, bool stable = false)
        {
            if (delta.sqrMagnitude < 0.0000001f) return previous;
            float angle = Mathf.Atan2(-delta.y, delta.x) * Mathf.Rad2Deg;
            if (stable && Mathf.Abs(Mathf.DeltaAngle(previous * 45f, angle)) < 27f) return previous;
            return Mathf.RoundToInt(angle / 45f) & 7;
        }

        private sealed class Strip
        {
            internal Sprite[] Frames;
            internal float LastUse;
        }

        private static readonly Dictionary<(string, CharacterArtV2.Anim, int, bool, bool), Strip> Cache =
            new Dictionary<(string, CharacterArtV2.Anim, int, bool, bool), Strip>();
        private static int _frames;

        internal static Sprite Get(string actor, CharacterArtV2.Anim clip, int frame, int view, bool light = false, bool awakened = false)
        {
            if (!CharacterArtV2.Active) return null;
            var key = (actor, clip, view, light, awakened);
            if (!Cache.TryGetValue(key, out Strip strip))
            {
                string path = Root + actor + CharacterArtV2.ClipSuffix(clip) + (awakened ? "_eveil" : "")
                    + Views[view] + (light ? "_lumiere" : "");
                float ppu = actor == "boss_fenrir" ? CharacterArtV2.FenrirPpu : actor == "morgana" ? MorganaPpu : 37.5f;
                Cache[key] = strip = Read(path, ppu);
            }
            if (strip == null) return null;
            strip.LastUse = Time.time;
            int n = strip.Frames.Length;
            return strip.Frames[(frame % n + n) % n];
        }

        private static Strip Read(string path, float ppu)
        {
            Texture2D tex = Resources.Load<Texture2D>(path);
            if (tex == null) return null;
            try
            {
                int cell = tex.height;
                if (!tex.isReadable || tex.width % cell != 0) return null;
                Color32[] pixels = tex.GetPixels32();
                var strip = new Strip { Frames = new Sprite[tex.width / cell] };
                for (int i = 0; i < strip.Frames.Length; i++)
                    strip.Frames[i] = Cut(pixels, tex.width, i * cell, false, cell, ppu);
                _frames += strip.Frames.Length;
                return strip;
            }
            finally { Resources.UnloadAsset(tex); }
        }

        // Les contours peuvent peser bien plus que les couleurs natives. Garder les vues récentes,
        // relâcher progressivement les anciennes, même après un changement de carte.
        internal static void Tick()
        {
            if (_frames <= (CharacterArtV2.Active ? Budget : 0)) return;
            float oldest = Time.time - 6f;
            (string, CharacterArtV2.Anim, int, bool, bool) key = default;
            Strip stale = null;
            foreach (var pair in Cache)
            {
                if (pair.Value == null || pair.Value.LastUse >= oldest) continue;
                oldest = pair.Value.LastUse;
                key = pair.Key;
                stale = pair.Value;
            }
            if (stale == null) return;
            Cache.Remove(key);
            _frames -= stale.Frames.Length;
            foreach (Sprite frame in stale.Frames)
            {
                if (frame == null) continue;
                CharacterContour.Release(frame);
                Object.Destroy(frame.texture);
                Object.Destroy(frame);
            }
        }

        // Petite image sans vide autour : le contour, trois fois plus fin, pese deux a trois fois moins
        internal static Sprite Cut(Color32[] sheet, int width, int x0, bool left, int cell, float ppu)
        {
            int minX = cell, maxX = -1, minY = cell, maxY = -1;
            for (int y = 0; y < cell; y++)
                for (int x = 0; x < cell; x++)
                    if (sheet[y * width + x0 + x].a > 0)
                    {
                        if (x < minX) minX = x;
                        if (x > maxX) maxX = x;
                        if (y < minY) minY = y;
                        if (y > maxY) maxY = y;
                    }
            if (maxX < 0) return null;
            int w = maxX - minX + 1, h = maxY - minY + 1;
            Color32[] px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    px[y * w + x] = sheet[(minY + y) * width + x0 + (left ? maxX - x : minX + x)];
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            tex.SetPixels32(px);
            float pivotX = left ? maxX + 1 - cell * 0.5f : cell * 0.5f - minX;
            Sprite sp = PixelDraw.ToSprite(tex, ppu, new Vector2(pivotX / w, (6f - minY) / h));
            CharacterContour.Compact.Add(sp);
            return sp;
        }
    }
}
