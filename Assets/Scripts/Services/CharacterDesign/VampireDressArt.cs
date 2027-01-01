using System.Collections.Generic;
using System.Text;
using UnityEngine;
using Clip = CrimsonCampus.VampireAnimArt.Clip;

namespace CrimsonCampus
{
    /// <summary>
    /// Garde-robe du vampire "Ameliore 3" : tenues, coiffures, chapeaux et bijoux modelises sur le meme modele 3D que ses animations.
    /// Chaque image se compose a la demande : corps, tenue, cou, cheveux, visage, tete, puis les couleurs choisies.
    /// Fichiers GothicArt/VampireDress/*.bytes crees par Builds/sprites/vampire_tenues/exporte.py. L'apparence d'origine garde ses planches.
    /// </summary>
    internal static class VampireDressArt
    {
        private const string Root = "GothicArt/VampireDress/";
        private const float Ppu = 37.5f;
        private const float Feet = 6f;
        private const byte Keep = 255; // calque : le pixel du dessous reste
        private const int MaxDresses = 4;
        private const float ReleaseDelay = 8f; // un effet peut encore montrer une ancienne image

        internal static readonly Clip Kiss = new Clip("baiser", 84, 100, 100, 100, 100);

        // Images d'une piece, compressees : (repetitions, numero de couleur)
        private sealed class Layer
        {
            private struct Sheet { public int Cell; public int[] Starts; }

            private readonly byte[] _data;
            private readonly int _body;
            private readonly Dictionary<string, Sheet> _sheets = new Dictionary<string, Sheet>();

            internal Layer(byte[] data)
            {
                _data = data;
                int p = 6, count = data[4] | data[5] << 8;
                for (int i = 0; i < count; i++)
                {
                    int length = data[p++];
                    string name = Encoding.ASCII.GetString(data, p, length);
                    p += length;
                    Sheet s = new Sheet { Cell = data[p++], Starts = new int[data[p++]] };
                    for (int f = 0; f < s.Starts.Length; f++, p += 4)
                        s.Starts[f] = data[p] | data[p + 1] << 8 | data[p + 2] << 16 | data[p + 3] << 24;
                    _sheets[name] = s;
                }
                _body = p;
            }

            internal bool Has(string clip, int frame) => _sheets.TryGetValue(clip, out Sheet s) && frame >= 0 && frame < s.Starts.Length;

            internal void Draw(string clip, int frame, byte[] canvas, int cell)
            {
                if (!Has(clip, frame) || _sheets[clip].Cell != cell) return;
                int p = _body + _sheets[clip].Starts[frame];
                int x = _data[p++], y = _data[p++], w = _data[p++], h = _data[p++];
                for (int i = 0, end = w * h; i < end;)
                {
                    int run = _data[p++];
                    byte value = _data[p++];
                    if (value == Keep) i += run;
                    else for (; run > 0; run--, i++) canvas[(y + i / w) * cell + x + i % w] = value;
                }
            }
        }

        private sealed class Tint
        {
            internal string Layer;  // piece modelisee de la tenue, vide pour une simple couleur
            internal byte[] Slots;
            internal Color32[] Colors;
        }

        /// <summary>Le vampire dans une apparence precise, avec les images deja composees.</summary>
        private sealed class Dress
        {
            internal string Key;
            internal string[] Layers;       // dans l'ordre du dessin
            internal string[] KingLayers;   // sacre : la couronne remplace la coiffe
            internal string[] GoldLayers;   // version doree : l'or remplace la tenue
            internal string[] GoldKingLayers;
            internal Color32[] Colors;
            internal Color32[] GoldColors;
            internal float LastUse;
            internal readonly Dictionary<string, Sprite> Sprites = new Dictionary<string, Sprite>();
        }

        private static readonly Dictionary<string, Layer> Layers = new Dictionary<string, Layer>();
        private static readonly List<Dress> Dresses = new List<Dress>();
        private static readonly List<KeyValuePair<float, Sprite>> Trash = new List<KeyValuePair<float, Sprite>>();
        private static readonly Dictionary<string, Tint> Outfits = new Dictionary<string, Tint>();
        private static readonly Dictionary<string, Tint> HairColors = new Dictionary<string, Tint>();
        private static readonly Dictionary<string, Tint> EyeColors = new Dictionary<string, Tint>();
        private static Color32[] _palette;
        private static bool _loaded;
        private static VampireAppearance _wornLook;
        private static Dress _worn;
        private const int LandingCell = 252;
        private static readonly byte[] Canvas = new byte[LandingCell * LandingCell];
        private static readonly Dress LandingDefault = new Dress { Layers = new[] { "base" } };

        /// <summary>Change a chaque nouvelle apparence portee : les images preparees d'avance sont a refaire.</summary>
        internal static int WornVersion { get; private set; }

        /// <summary>Habille le vampire du jeu. A appeler tant qu'il est jouable : pendant sa mort et l'Ascension il garde sa derniere tenue.</summary>
        internal static void Wear(in VampireAppearance look)
        {
            if (_worn != null) _worn.LastUse = Time.unscaledTime;
            if (Same(look, _wornLook)) return;
            _wornLook = look;
            _worn = Find(look);
            WornVersion++;
        }

        /// <summary>Image du vampire du jeu ; null si son apparence est celle d'origine ou si l'image n'existe qu'en planche.</summary>
        internal static Sprite GetWorn(Clip clip, int frame, bool left) => Get(_worn, clip, frame, left);

        /// <summary>Image du vampire dans n'importe quelle apparence (Armoire, vignettes).</summary>
        internal static Sprite Get(in VampireAppearance look, Clip clip, int frame, bool left)
        {
            Sprite sp = Get(Find(look), clip, frame, left);
            return sp != null ? sp : VampireAnimArt.GetSheet(clip, frame, left);
        }

        /// <summary>Portrait en pied : arret ou course, a cet instant ; null si ce vampire n'est pas celui choisi dans les options.</summary>
        internal static Sprite GetPose(in VampireAppearance look, int dir, bool idle, bool slow, float time)
        {
            if (VampireLookArt.Look != VampireAnimArt.Look) return null;
            Clip clip = VampireAnimArt.GetMoveClip(dir, idle, slow);
            return Get(look, clip, clip.FrameAt(Mathf.Repeat(time, clip.Duration)), VampireAnimArt.IsLeft(dir));
        }

        // Only the title uses these 3x side views. The gameplay wardrobe supplies
        // the equipped pieces, layer order, dyes and cache lifetime.
        internal static Sprite GetLandingRun(in VampireAppearance look, float time)
        {
            if (VampireLookArt.Look != VampireAnimArt.Look || !Load()) return null;
            Clip clip = VampireAnimArt.GetMoveClip(3, false, false);
            int frame = clip.FrameAt(Mathf.Repeat(time, clip.Duration));
            Dress dress = Find(look) ?? LandingDefault;
            string key = "Landing/" + frame;
            if (dress.Sprites.TryGetValue(key, out Sprite sprite) && sprite != null) return sprite;

            System.Array.Clear(Canvas, 0, Canvas.Length);
            foreach (string piece in dress.Layers)
            {
                if (piece.Length == 0) continue;
                Layer layer = GetLayer("Landing/" + piece);
                if (layer == null || !layer.Has(clip.Name, frame)) return null;
                layer.Draw(clip.Name, frame, Canvas, LandingCell);
            }
            sprite = ToSprite(dress.Colors ?? _palette, LandingCell, false, 3f);
            dress.Sprites[key] = sprite;
            return sprite;
        }

        private static bool Same(in VampireAppearance a, in VampireAppearance b)
        {
            return a.OutfitId == b.OutfitId && a.HairStyleId == b.HairStyleId && a.HairColorId == b.HairColorId && a.EyeColorId == b.EyeColorId
                && a.HeadAccessoryId == b.HeadAccessoryId && a.FaceAccessoryId == b.FaceAccessoryId && a.NeckAccessoryId == b.NeckAccessoryId;
        }

        private static string Normal(string id, string normal) => string.IsNullOrEmpty(id) || id == normal ? "" : id;

        private static Dress Find(in VampireAppearance look)
        {
            string outfit = Normal(look.OutfitId, WardrobeCatalog.DefaultOutfitId), hair = Normal(look.HairStyleId, WardrobeCatalog.DefaultHairStyleId);
            string hairColor = Normal(look.HairColorId, WardrobeCatalog.DefaultHairColorId), eyes = Normal(look.EyeColorId, WardrobeCatalog.DefaultEyeColorId);
            string head = Normal(look.HeadAccessoryId, WardrobeCatalog.DefaultAccessoryId), face = Normal(look.FaceAccessoryId, WardrobeCatalog.DefaultAccessoryId);
            string neck = Normal(look.NeckAccessoryId, WardrobeCatalog.DefaultAccessoryId);
            if (outfit.Length + hair.Length + hairColor.Length + eyes.Length + head.Length + face.Length + neck.Length == 0 || !Load()) return null;

            for (int i = 0; i < Dresses.Count; i++)
            {
                Dress d = Dresses[i];
                if (!KeyMatches(d.Key, outfit, hair, hairColor, eyes, head, face, neck)) continue;
                d.LastUse = Time.unscaledTime;
                return d;
            }

            Outfits.TryGetValue(outfit, out Tint suit);
            string piece = suit != null ? suit.Layer : "";
            const string crown = "royal_crown";
            Dress dress = new Dress
            {
                Key = string.Join("|", outfit, hair, hairColor, eyes, head, face, neck),
                Layers = new[] { "base", piece, neck, UnderHat(hair, head), face, head },
                KingLayers = new[] { "base", piece, neck, UnderHat(hair, crown), face, crown },
                GoldLayers = new[] { "base", "", neck, UnderHat(hair, head), face, head },
                GoldKingLayers = new[] { "base", "", neck, UnderHat(hair, crown), face, crown },
                Colors = (Color32[])_palette.Clone(),
                GoldColors = (Color32[])_palette.Clone(),
                LastUse = Time.unscaledTime
            };
            Paint(dress.Colors, suit);
            foreach (Color32[] colors in new[] { dress.Colors, dress.GoldColors })
            {
                if (HairColors.TryGetValue(hairColor, out Tint h)) Paint(colors, h);
                if (EyeColors.TryGetValue(eyes, out Tint e)) Paint(colors, e);
            }
            Dresses.Add(dress);
            if (Dresses.Count > MaxDresses) ReleaseOldest(dress);
            return dress;
        }

        private static bool KeyMatches(string key, params string[] parts)
        {
            int p = 0;
            for (int i = 0; i < parts.Length; i++)
            {
                if (string.CompareOrdinal(key, p, parts[i], 0, parts[i].Length) != 0) return false;
                p += parts[i].Length;
                if (i < parts.Length - 1 && (p >= key.Length || key[p++] != '|')) return false;
            }
            return p == key.Length;
        }

        // Cheveux en bataille : les meches du dessus disparaissent sous un chapeau
        private static string UnderHat(string hair, string head) => hair == "messy" && head.Length > 0 ? "messy_chapeau" : hair;

        private static void Paint(Color32[] colors, Tint tint)
        {
            if (tint == null) return;
            for (int i = 0; i < tint.Slots.Length; i++) colors[tint.Slots[i]] = tint.Colors[i];
        }

        private static void ReleaseOldest(Dress keep)
        {
            Dress oldest = null;
            foreach (Dress d in Dresses)
                if (d != keep && d != _worn && (oldest == null || d.LastUse < oldest.LastUse)) oldest = d;
            if (oldest == null) return;
            Dresses.Remove(oldest);
            foreach (Sprite sp in oldest.Sprites.Values) Trash.Add(new KeyValuePair<float, Sprite>(Time.unscaledTime + ReleaseDelay, sp));
        }

        /// <summary>Libere les images des tenues retirees depuis un moment.</summary>
        internal static void Purge()
        {
            for (int i = Trash.Count - 1; i >= 0; i--)
            {
                if (Trash[i].Key > Time.unscaledTime) continue;
                Sprite sp = Trash[i].Value;
                Trash.RemoveAt(i);
                if (sp == null) continue;
                CharacterContour.Release(sp, true);
                Object.Destroy(sp.texture);
                Object.Destroy(sp);
            }
        }

        private static Sprite Get(Dress dress, Clip clip, int frame, bool left)
        {
            if (dress == null) return null;
            string key = clip.Name + "_" + frame + (left ? "_L" : "_R");
            if (dress.Sprites.TryGetValue(key, out Sprite cached) && cached != null) return cached;

            bool king = clip.Name.EndsWith("_roi", System.StringComparison.Ordinal);
            string name = king ? clip.Name.Substring(0, clip.Name.Length - 4) : clip.Name;
            bool gold = name.EndsWith("_or", System.StringComparison.Ordinal);
            Layer body = GetLayer("base");
            int cell = clip.Cell;
            if (body == null || !body.Has(name, frame) || cell * cell > Canvas.Length) return null;

            System.Array.Clear(Canvas, 0, cell * cell);
            foreach (string piece in gold ? (king ? dress.GoldKingLayers : dress.GoldLayers) : (king ? dress.KingLayers : dress.Layers))
                if (piece.Length > 0) GetLayer(piece)?.Draw(name, frame, Canvas, cell);

            Sprite sp = ToSprite(gold ? dress.GoldColors : dress.Colors, cell, left);
            dress.Sprites[key] = sp;
            return sp;
        }

        private static Sprite ToSprite(Color32[] colors, int cell, bool left, float density = 1f)
        {
            int minX = cell, minY = cell, maxX = -1, maxY = -1; // lignes comptees depuis le haut
            for (int i = 0, end = cell * cell; i < end; i++)
            {
                if (Canvas[i] == 0) continue;
                int x = i % cell, y = i / cell;
                if (x < minX) minX = x;
                if (x > maxX) maxX = x;
                if (y < minY) minY = y;
                maxY = y;
            }
            if (maxX < 0) minX = minY = maxX = maxY = 0; // image vide

            int w = maxX - minX + 1, h = maxY - minY + 1;
            Color32[] px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                int row = (maxY - y) * cell + minX;
                for (int x = 0; x < w; x++)
                {
                    byte slot = Canvas[row + (left ? w - 1 - x : x)];
                    if (slot != 0) px[y * w + x] = colors[slot];
                }
            }
            Texture2D tex = density == 1f ? PixelDraw.CreateBlank(w, h, FilterMode.Point)
                : new Texture2D(w, h, TextureFormat.RGBA32, true)
                    { filterMode = FilterMode.Trilinear, mipMapBias = -0.5f, wrapMode = TextureWrapMode.Clamp };
            tex.SetPixels32(px);
            float axis = cell * 0.5f - minX; // milieu de la case : le corps ne bouge pas d'une image a l'autre
            float bottom = cell - 1 - maxY;
            Vector2 pivot = new Vector2((left ? w - axis : axis) / w, (Feet * density - bottom) / h);
            if (density == 1f) return PixelDraw.ToSprite(tex, Ppu, pivot);
            tex.Apply(true, true);
            return Sprite.Create(tex, new Rect(0f, 0f, w, h), pivot, Ppu * density, 0, SpriteMeshType.FullRect);
        }

        private static Layer GetLayer(string name)
        {
            if (Layers.TryGetValue(name, out Layer layer)) return layer;
            TextAsset file = Resources.Load<TextAsset>(Root + name);
            if (file == null) Debug.LogError("[VampireDress] Piece introuvable : " + name);
            layer = file != null ? new Layer(file.bytes) : null;
            Layers[name] = layer;
            if (file != null) Resources.UnloadAsset(file);
            return layer;
        }

        private static bool Load()
        {
            if (_loaded) return _palette != null;
            _loaded = true;
            TextAsset file = Resources.Load<TextAsset>(Root + "palette");
            if (file == null)
            {
                Debug.LogError("[VampireDress] Palette introuvable : le vampire garde sa tenue d'origine");
                return false;
            }
            byte[] d = file.bytes;
            int count = d[4], p = 5;
            Color32[] palette = new Color32[256];
            for (int i = 0; i < count; i++, p += 3) palette[i] = new Color32(d[p], d[p + 1], d[p + 2], 255);
            foreach (Dictionary<string, Tint> set in new[] { Outfits, HairColors, EyeColors })
            {
                for (int n = d[p++]; n > 0; n--)
                {
                    string name = ReadText(d, ref p);
                    Tint tint = new Tint { Layer = ReadText(d, ref p) };
                    int size = d[p++];
                    tint.Slots = new byte[size];
                    tint.Colors = new Color32[size];
                    for (int i = 0; i < size; i++, p += 4)
                    {
                        tint.Slots[i] = d[p];
                        tint.Colors[i] = new Color32(d[p + 1], d[p + 2], d[p + 3], 255);
                    }
                    set[name] = tint;
                }
            }
            _palette = palette;
            return true;
        }

        private static string ReadText(byte[] d, ref int p)
        {
            int length = d[p++];
            string text = Encoding.ASCII.GetString(d, p, length);
            p += length;
            return text;
        }
    }
}
