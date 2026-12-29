using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Reglages de test "Contour" (0 = d'origine, 1 a 10) et "Papier" (0 = aucun, 1 a 7), appliques a l'image affichee, quel que soit le design.
    /// Resolve() accepte une image deja traitee : elle repart toujours de l'original.
    /// </summary>
    internal static class CharacterContour
    {
        private const string StyleKey = "cc_character_contour";
        private const string PaperKey = "cc_character_paper";
        private const int MaxSourceSize = 200;    // au-dela (grands decors), image laissee telle quelle
        private const float TrashDelay = 8f;
        private const float ReferencePpu = 25f;   // finesse du design d'origine, pour une epaisseur de trait commune

        private static readonly Dictionary<long, Sprite> Cache = new Dictionary<long, Sprite>();
        private static readonly Dictionary<Sprite, Sprite> SourceOf = new Dictionary<Sprite, Sprite>();
        private static readonly List<KeyValuePair<float, Sprite>> Trash = new List<KeyValuePair<float, Sprite>>();
        private static readonly Dictionary<long, Task<Drawing>> Jobs = new Dictionary<long, Task<Drawing>>();
        internal static readonly HashSet<Sprite> Compact = new HashSet<Sprite>(); // images dont le dessin ne garde pas de copie en memoire centrale
        private static int _style = -1;
        private static int _paper;

        internal static int Style { get { Load(); return _style; } }
        internal static int Paper { get { Load(); return _paper; } }
        internal static bool Active => Style > 0 || _paper > 0;

        private static void Load()
        {
            if (_style >= 0) return;
            _style = Mathf.Clamp(PlayerPrefs.GetInt(StyleKey, ContourPainter.Moonlight), 0, ContourPainter.StyleCount - 1);
            _paper = Mathf.Clamp(PlayerPrefs.GetInt(PaperKey, 0), 0, PaperPainter.StyleCount - 1);
        }

        internal static void Set(int style, int paper, bool persist = true)
        {
            Load();
            int next = ((style % ContourPainter.StyleCount) + ContourPainter.StyleCount) % ContourPainter.StyleCount;
            paper = ((paper % PaperPainter.StyleCount) + PaperPainter.StyleCount) % PaperPainter.StyleCount;
            if (next != _style || paper != _paper)
            {
                // Anciennes images liberees un peu plus tard : un effet peut encore les afficher
                foreach (Sprite sp in Cache.Values) Trash.Add(new KeyValuePair<float, Sprite>(Time.unscaledTime + TrashDelay, sp));
                Cache.Clear();
                Jobs.Clear(); // un calcul deja lance finit seul, son resultat est ignore
            }
            _style = next;
            _paper = paper;
            if (!persist) return;
            PlayerPrefs.SetInt(StyleKey, _style);
            PlayerPrefs.SetInt(PaperKey, _paper);
            PlayerPrefs.Save();
        }

        internal static string GetLabel(int style)
        {
            switch (style)
            {
                case 1: return CrimsonLoc.Pick6("1. FIN", "1. THIN", "1. FINO", "1. FEIN", "1. SOTTILE", "1. FINO");
                case 2: return CrimsonLoc.Pick6("2. SANS TRAIT", "2. NO LINE", "2. SIN TRAZO", "2. OHNE STRICH", "2. SENZA TRATTO", "2. SEM TRACO");
                case 3: return CrimsonLoc.Pick6("3. REACTIF", "3. REACTIVE", "3. REACTIVO", "3. REAKTIV", "3. REATTIVO", "3. REATIVO");
                case 4: return CrimsonLoc.Pick6("4. PLUME", "4. INK PEN", "4. PLUMA", "4. FEDER", "4. PENNA", "4. PENA");
                case 5: return CrimsonLoc.Pick6("5. BANDE DESSINEE", "5. COMIC", "5. COMIC", "5. COMIC", "5. FUMETTO", "5. QUADRINHOS");
                case 6: return CrimsonLoc.Pick6("6. OR", "6. GOLD", "6. ORO", "6. GOLD", "6. ORO", "6. OURO");
                case 7: return CrimsonLoc.Pick6("7. LUNE", "7. MOONLIGHT", "7. LUNA", "7. MONDLICHT", "7. LUNA", "7. LUA");
                case 8: return CrimsonLoc.Pick6("8. AURA", "8. AURA", "8. AURA", "8. AURA", "8. AURA", "8. AURA");
                case 9: return CrimsonLoc.Pick6("9. AUTOCOLLANT", "9. STICKER", "9. PEGATINA", "9. STICKER", "9. ADESIVO", "9. ADESIVO");
                case 10: return CrimsonLoc.Pick6("10. SANG", "10. BLOOD", "10. SANGRE", "10. BLUT", "10. SANGUE", "10. SANGUE");
                default: return CrimsonLoc.Pick6("D'ORIGINE", "ORIGINAL", "ORIGINAL", "ORIGINAL", "ORIGINALE", "ORIGINAL");
            }
        }

        internal static string GetPaperLabel(int paper)
        {
            switch (paper)
            {
                case 1: return CrimsonLoc.Pick6("1. CRAYON", "1. PENCIL", "1. LAPIZ", "1. BUNTSTIFT", "1. MATITA", "1. LAPIS");
                case 2: return CrimsonLoc.Pick6("2. AQUARELLE", "2. WATERCOLOR", "2. ACUARELA", "2. AQUARELL", "2. ACQUERELLO", "2. AQUARELA");
                case 3: return CrimsonLoc.Pick6("3. CAHIER", "3. NOTEBOOK", "3. CUADERNO", "3. SCHULHEFT", "3. QUADERNO", "3. CADERNO");
                case 4: return CrimsonLoc.Pick6("4. FUSAIN", "4. CHARCOAL", "4. CARBONCILLO", "4. KOHLE", "4. CARBONCINO", "4. CARVAO");
                case 5: return CrimsonLoc.Pick6("5. PARCHEMIN", "5. PARCHMENT", "5. PERGAMINO", "5. PERGAMENT", "5. PERGAMENA", "5. PERGAMINHO");
                case 6: return CrimsonLoc.Pick6("6. DECOUPAGE", "6. PAPER CUT", "6. RECORTE", "6. SCHERENSCHNITT", "6. RITAGLIO", "6. RECORTE");
                case 7: return CrimsonLoc.Pick6("7. SANS FEUILLE", "7. NO SHEET", "7. SIN HOJA", "7. OHNE BLATT", "7. SENZA FOGLIO", "7. SEM FOLHA");
                default: return CrimsonLoc.Pick6("AUCUN", "NONE", "NINGUNO", "KEINES", "NESSUNO", "NENHUM");
            }
        }

        /// <param name="mood">0 = calme, 1 = seduction, 2 = super-pouvoir (contour reactif du vampire).</param>
        internal static Sprite Resolve(Sprite sprite, bool isVampire, int mood = 0) => Resolve(sprite, isVampire, mood, out bool _);

        /// <param name="pending">Vrai si le dessin est encore en cours de calcul : l'image renvoyee est celle d'origine.</param>
        internal static Sprite Resolve(Sprite sprite, bool isVampire, int mood, out bool pending)
        {
            pending = false;
            if (sprite == null) return null;
            if (SourceOf.TryGetValue(sprite, out Sprite original)) sprite = original;
            if (!Active || sprite == null) return sprite;

            int style = _style;
            if (!isVampire)
            {
                mood = 0;
                // Or et sang restent reserves au vampire : les autres prennent le trait fin
                if (style == ContourPainter.Blood || style == ContourPainter.Gold) style = ContourPainter.Fine;
            }
            if (style != ContourPainter.Reactive) mood = 0;
            if (style == 0 && _paper == 0) return sprite;

            long key = ((long)sprite.GetInstanceID() << 8) | (uint)(style * 4 + mood);
            if (Cache.TryGetValue(key, out Sprite cached) && cached != null) return cached;

            if (!Jobs.TryGetValue(key, out Task<Drawing> job))
            {
                job = StartJob(sprite, style, mood);
                if (job != null) Jobs[key] = job;
                else Cache[key] = sprite; // image non modifiable : laissee telle quelle
            }
            // Pas encore pret : l'image d'origine reste affichee quelques instants
            pending = job != null && !job.IsCompleted;
            if (job == null || pending) return sprite;

            Jobs.Remove(key);
            if (job.IsFaulted)
            {
                Debug.LogError("[CharacterContour] " + job.Exception);
                Cache[key] = sprite;
                return sprite;
            }
            Sprite result = ToSprite(sprite, job.Result);
            Cache[key] = result;
            SourceOf[result] = sprite;
            return result;
        }

        /// <summary>Dessin d'origine d'une image deja traitee (ou l'image elle-meme).</summary>
        internal static Sprite GetSource(Sprite sprite)
        {
            return sprite != null && SourceOf.TryGetValue(sprite, out Sprite original) && original != null ? original : sprite;
        }

        /// <summary>Libere le dessin tire d'une image que son proprietaire va detruire (etudiantes, voir GirlArtV3 ; tenues du vampire, voir VampireDressArt).</summary>
        internal static void Release(Sprite source, bool isVampire = false)
        {
            int style = !isVampire && (Style == ContourPainter.Blood || Style == ContourPainter.Gold) ? ContourPainter.Fine : Style;
            Compact.Remove(source);
            for (int mood = isVampire && style == ContourPainter.Reactive ? 2 : 0; mood >= 0; mood--) Release(source, style, mood);
        }

        private static void Release(Sprite source, int style, int mood)
        {
            long key = ((long)source.GetInstanceID() << 8) | (uint)(style * 4 + mood);
            Jobs.Remove(key);
            if (!Cache.TryGetValue(key, out Sprite drawn)) return;
            Cache.Remove(key);
            if (drawn == null || drawn == source) return;
            SourceOf.Remove(drawn);
            Object.Destroy(drawn.texture);
            Object.Destroy(drawn);
        }

        internal static void Purge()
        {
            for (int i = Trash.Count - 1; i >= 0; i--)
            {
                if (Trash[i].Key > Time.unscaledTime) continue;
                Sprite sp = Trash[i].Value;
                Trash.RemoveAt(i);
                // Une image d'origine laissee telle quelle ne nous appartient pas
                if (sp == null || !SourceOf.Remove(sp)) continue;
                Object.Destroy(sp.texture);
                Object.Destroy(sp);
            }
        }

        private struct Drawing
        {
            public Color32[] Pixels;
            public int W;
            public int H;
            public int Scale;
            public int Pad;
        }

        private static Task<Drawing> StartJob(Sprite src, int style, int mood)
        {
            Rect r = src.rect;
            int w = (int)r.width, h = (int)r.height;
            Texture2D tex = src.texture;
            if (tex == null || !tex.isReadable || w > MaxSourceSize || h > MaxSourceSize) return null;

            Color32[] px = new Color32[w * h];
            Color32[] all = tex.GetPixels32();
            for (int y = 0; y < h; y++)
                System.Array.Copy(all, ((int)r.y + y) * tex.width + (int)r.x, px, y * w, w);

            int paper = _paper;
            float unit = Mathf.Clamp(src.pixelsPerUnit / ReferencePpu, 0.6f, 3f);
#if UNITY_WEBGL && !UNITY_EDITOR
            return Task.FromResult(Draw(px, w, h, style, mood, paper, unit)); // pas de calcul en parallele sur le web
#else
            return Task.Run(() => Draw(px, w, h, style, mood, paper, unit));
#endif
        }

        // Peut tourner hors du fil principal : aucun appel a Unity ici
        private static Drawing Draw(Color32[] px, int w, int h, int style, int mood, int paper, float unit)
        {
            Drawing d = new Drawing();
            d.Pixels = ContourPainter.Contour(px, w, h, style, mood, unit, out d.W, out d.H, out d.Scale, out d.Pad);
            if (paper > 0) d.Pixels = PaperPainter.Draw(d.Pixels, d.W, d.H, paper, unit * d.Scale);
            return d;
        }

        private static Sprite ToSprite(Sprite src, Drawing d)
        {
            Texture2D tex = new Texture2D(d.W, d.H, TextureFormat.RGBA32, true) { filterMode = FilterMode.Trilinear, mipMapBias = -0.6f, wrapMode = TextureWrapMode.Clamp };
            tex.SetPixels32(d.Pixels);
            tex.Apply(true); // versions reduites, pour rester net sur les petits ecrans
            Vector2 pivot = new Vector2((src.pivot.x + d.Pad) * d.Scale / d.W, (src.pivot.y + d.Pad) * d.Scale / d.H);
            Sprite drawn = PixelDraw.ToSprite(tex, src.pixelsPerUnit * d.Scale, pivot);
            if (Compact.Contains(src)) tex.Apply(false, true);
            return drawn;
        }
    }
}
