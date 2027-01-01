using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Etudiantes v3 : 10 personnages, 45 variantes (teint, corpulence, coiffure), 7 animations chacune.
    /// Planches GothicArt/Characters/V3/Filles/fille_ID_VARIANTE_animation.png : cases de 84 px, 37,5 px par unite, pieds a 6 px du bas.
    /// Memoire : une planche est lue a la demande, decoupee au plus pres du personnage, puis rendue ;
    /// les images qui ne servent plus sont liberees au-dela d'un budget, avec leur contour.
    /// </summary>
    internal static class GirlArtV3
    {
        internal enum Clip { Walk, Idle, CharmedWalk, CharmedIdle, Swoon, Fear, Levitate }

        private const string Folder = "GothicArt/Characters/V3/Filles/";
        private const int Cell = 84;
        private const float Ppu = 37.5f;
        // Les profils existent déjà. Les diagonales gauches sont retournées par case.
        private static readonly string[] ViewSuffix = { "", "_bas_droite", "_bas", "_bas_droite", "", "_haut_droite", "_haut", "_haut_droite" };
        private const int ViewCount = 8;
        private const int ClipCount = 7;
        private const int LetterCount = 5;
        private const int MaxStrips = 80;        // une bande = une animation d'une variante, d'un cote
        private const float KeepSeconds = 4f;    // jamais liberee si elle vient de servir
        private static readonly string[] Suffix = { "_marche", "_attente", "_charmee_marche", "_charmee_attente", "_coup_de_coeur", "_peur", "_levite" };

        // 6 origines x 3 corpulences de GirlDiversity -> la variante dessinee la plus proche ; toutes servent autant
        private static readonly Dictionary<string, string> Looks = new Dictionary<string, string>
        {
            { "study", "eaebbbcadccbeadcad" }, { "cheer", "adcbbbadcbbcadcada" }, { "cheer_junior", "bbdcccaabacdddbaab" },
            { "geek", "dccbbbeaaebcdecdaa" }, { "hipster", "bdbcccadbcaabdbada" }, { "barista", "addbbbaccacbaddacb" },
            { "goth", "dacbbbeaceebdacdac" }, { "goth_junior", "eaabbbeccddbeacadc" }, { "artist", "eeacccdbabbcedadba" },
            { "queen", "addbbbacdccbaadacb" }
        };

        // Durees des images (ms) ; l'attente garde une longue pose avant son geste
        private static readonly int[] IdleMs = { 2600, 150, 170, 420, 170, 110, 240, 640 };
        private static readonly int[] CharmedMs = { 110, 80, 110, 140, 240, 110, 150, 180 }; // les coeurs battent : boum-boum, pause
        private static readonly int[] SwoonMs = { 160, 90, 110, 90, 80, 130, 100, 190 };
        internal const float SwoonDuration = 0.95f;

        private sealed class Strip
        {
            public Sprite[] Frames;
            public float LastUsed;
        }

        private static Strip[] _strips;
        private static string[] _names;
        private static string[] _looks;
        private static int _live;
        private static readonly List<int> WarmQueue = new List<int>(); // bande * 8 + image
        private static bool _loggedMissing;
        private const int LoadsPerFrame = 2;
        private static int _loadFrame, _loads;

        /// <summary>Bandes en memoire et leur poids estime (images decoupees, contours et reductions compris), pour les controles.</summary>
        internal static string Describe()
        {
            float bytes = 0f;
            for (int i = 0; _strips != null && i < _strips.Length; i++)
                for (int k = 0; _strips[i] != null && k < _strips[i].Frames.Length; k++)
                {
                    Rect r = _strips[i].Frames[k].rect;
                    bytes += r.width * r.height * 8f + (r.width + 16f) * (r.height + 16f) * 9f * 4f * 1.33f;
                }
            return _live + " animations d'etudiantes en memoire, " + (bytes / 1048576f).ToString("0") + " Mo";
        }

        private static bool Prepare()
        {
            if (_strips != null) return true;
            int n = GameCatalog.GirlTypes.Length;
            _names = new string[n];
            _looks = new string[n];
            for (int i = 0; i < n; i++)
            {
                string id = GameCatalog.GirlTypes[i].Id;
                _names[i] = Folder + "fille_" + id + "_";
                _looks[i] = Looks.TryGetValue(id, out string look) ? look : null;
            }
            _strips = new Strip[n * LetterCount * ClipCount * ViewCount];
            return true;
        }

        private static int StripIndex(int type, int variant, Clip clip, bool left, int view = -1)
        {
            string look = _looks[type];
            int slot = GirlDiversity.Wrap(variant, GirlDiversity.TotalVariantCount) / GirlDiversity.StyleCount;
            int letter = look[slot % look.Length] - 'a';
            int direction = view >= 0 ? view : (left ? 4 : 0);
            return ((type * LetterCount + letter) * ClipCount + (int)clip) * ViewCount + direction;
        }

        /// <summary>Une image de l'animation, ou null si la planche manque (le dessin precedent reste alors en place).</summary>
        internal static Sprite Get(int type, int variant, Clip clip, int frame, bool left, Sprite shown = null, int view = -1)
        {
            if (!CharacterArtV2.Active || !Prepare() || type < 0 || type >= _names.Length || _looks[type] == null) return null;
            int index = StripIndex(type, variant, clip, left, view);
            Strip strip = _strips[index];
            if (strip == null)
            {
                // Foule qui se retourne d'un coup : les lectures s'etalent, l'image affichee attend une ou deux images
                if (_loadFrame != Time.frameCount) { _loadFrame = Time.frameCount; _loads = 0; }
                if (_loads >= LoadsPerFrame && shown != null) return shown;
                _loads++;
                strip = Load(index);
                // Le contour des autres images se dessine d'avance, sinon l'animation commence sans lui
                for (int i = 0; i < strip.Frames.Length; i++) WarmQueue.Add(index * 8 + i);
            }
            strip.LastUsed = Time.time;
            int count = strip.Frames.Length;
            return count == 0 ? null : strip.Frames[((frame % count) + count) % count];
        }

        /// <summary>Prepare une animation qui va bientot servir.</summary>
        internal static void Warm(int type, int variant, Clip clip, bool left) => Get(type, variant, clip, 0, left, Placeholder);
        private static Sprite Placeholder => _placeholder != null ? _placeholder : _placeholder = Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, 1f, 1f), Vector2.zero);
        private static Sprite _placeholder; // « pas maintenant » : preparer ne doit jamais couter une image de jeu

        internal static bool IsLoaded(int type, int variant, Clip clip, bool left)
            => _strips != null && type >= 0 && type < _names.Length && _looks[type] != null && _strips[StripIndex(type, variant, clip, left)] != null;

        internal static int IdleFrame(float time) => FrameAt(IdleMs, time);
        internal static int CharmedFrame(float time) => FrameAt(CharmedMs, time);
        internal static int SwoonFrame(float time) => time >= SwoonDuration - 0.01f ? SwoonMs.Length - 1 : FrameAt(SwoonMs, time);

        private static int FrameAt(int[] ms, float time)
        {
            int total = 0;
            for (int i = 0; i < ms.Length; i++) total += ms[i];
            float t = Mathf.Repeat(time * 1000f, total);
            for (int i = 0; i < ms.Length; i++)
            {
                if (t < ms[i]) return i;
                t -= ms[i];
            }
            return ms.Length - 1;
        }

        /// <summary>A chaque image de jeu : dessine quelques contours d'avance et rend la memoire en trop.</summary>
        internal static void Tick()
        {
            if (_strips == null) return;
            for (int budget = 3; budget > 0 && WarmQueue.Count > 0; budget--)
            {
                int last = WarmQueue.Count - 1;
                int item = WarmQueue[last];
                WarmQueue.RemoveAt(last);
                Strip strip = _strips[item / 8];
                if (strip != null && item % 8 < strip.Frames.Length) CharacterContour.Resolve(strip.Frames[item % 8], false);
            }

            int limit = CharacterArtV2.Active ? MaxStrips : 0;
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            // Eviter le pic de destruction simultanee des planches et contours
            // quatre secondes apres un demi-tour de la meute.
            int releaseBudget = 2;
#endif
            while (_live > limit)
            {
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
                if (releaseBudget-- <= 0) break;
#endif
                int oldest = -1;
                float time = Time.time - KeepSeconds;
                for (int i = 0; i < _strips.Length; i++)
                    if (_strips[i] != null && _strips[i].Frames.Length > 0 && _strips[i].LastUsed < time) { oldest = i; time = _strips[i].LastUsed; }
                if (oldest < 0) return;
                Free(oldest);
            }
        }

        private static void Free(int index)
        {
            foreach (Sprite sp in _strips[index].Frames)
            {
                if (sp == null) continue;
                CharacterContour.Release(sp);
                Object.Destroy(sp.texture);
                Object.Destroy(sp);
            }
            _strips[index] = null;
            _live--;
        }

        private static Strip Load(int index)
        {
            int clip = index / ViewCount % ClipCount, letter = index / ViewCount / ClipCount % LetterCount, type = index / ViewCount / ClipCount / LetterCount;
            int view = index % ViewCount;
            bool left = view >= 3 && view <= 5;
            string path = _names[type] + (char)('a' + letter) + Suffix[clip];
            Strip strip = _strips[index] = new Strip { Frames = System.Array.Empty<Sprite>() };
            Texture2D tex = Resources.Load<Texture2D>(path + ViewSuffix[view]);
            if (tex == null && ViewSuffix[view].Length != 0) tex = Resources.Load<Texture2D>(path);
            if (tex == null || !tex.isReadable || tex.height != Cell)
            {
                if (!_loggedMissing) Debug.LogError("[GirlArtV3] Planche absente ou illisible : " + path);
                _loggedMissing = true;
                return strip;
            }
            int width = tex.width;
            Color32[] sheet = tex.GetPixels32();
            strip.Frames = new Sprite[width / Cell];
            for (int i = 0; i < strip.Frames.Length; i++) strip.Frames[i] = DirectionalArt.Cut(sheet, width, i * Cell, left, Cell, Ppu);
            Resources.UnloadAsset(tex); // les images decoupees suffisent
            _live++;
            return strip;
        }
    }
}
