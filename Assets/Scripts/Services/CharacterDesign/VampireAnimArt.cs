using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Animations du vampire "Ameliore 3" rendues depuis son modele 3D : marches de cote, de face, de dos et en biais, mort, resurrection, ascension.
    /// Planches design_v3_NOM en cases carrees, lues de gauche a droite puis de haut en bas, vues de droite, pieds a 6 px du bas.
    /// Les images sont recadrees autour du dessin : le contour se calcule plus vite et pese moins en memoire.
    /// </summary>
    internal static class VampireAnimArt
    {
        internal sealed class Clip
        {
            internal readonly string Name;
            internal readonly int Cell;
            internal readonly float[] Starts; // debut de chaque image, puis duree totale (secondes)

            internal Clip(string name, int cell, params int[] ms)
            {
                Name = name;
                Cell = cell;
                Starts = new float[ms.Length + 1];
                for (int i = 0; i < ms.Length; i++) Starts[i + 1] = Starts[i] + ms[i] / 1000f;
            }

            internal int Count => Starts.Length - 1;
            internal float Duration => Starts[Count];

            /// <summary>Image a cet instant ; la derniere reste affichee.</summary>
            internal int FrameAt(float time)
            {
                int i = 0;
                while (i < Count - 1 && time >= Starts[i + 1]) i++;
                return i;
            }
        }

        internal const int Look = 3;
        internal const int RunFrames = 8;
        private const float Ppu = 37.5f;
        private const float Feet = 6f;
        private const string Root = "Characters/Designs/design_v3_";

        // Directions en biais, a la suite de celles du joueur (0 = bas, 1 = haut, 2 = gauche, 3 = droite)
        internal const int DownLeft = 4;
        internal const int DownRight = 5;
        internal const int UpLeft = 6;
        internal const int UpRight = 7;

        // Biais : trois quarts face, trois quarts dos. Les vues de cote et en biais regardent a droite et se retournent
        private static readonly string[] Views = { "bas", "haut", "cote", "biais_bas", "biais_haut" };
        private static readonly int[] DirViews = { 0, 1, 2, 2, 3, 3, 4, 4 };
        private static readonly float[] DirAngles = { -90f, 90f, 180f, 0f, -135f, -45f, 135f, 45f };
        private static readonly Clip[] Idle = Loop("arret_", 180);
        private static readonly Clip[] Walk = Loop("marche_", 100);
        private static readonly Clip[] Run = Loop("course_", 70);

        // Cape entre deux boucles (VampireCapeMotion) : dernieres images raccordees a la course (foulee 0) ou a l'arret (image 0)
        internal static readonly Clip[] CapeStart = Transition("depart_", 50, 55, 60, 60);
        internal static readonly Clip[] CapeStop = Transition("freinage_", 50, 60, 70, 80, 90, 110);
        internal static readonly Clip[] CapeDash = Transition("dash_", 50, 50, 50, 50, 55, 60, 60, 65); // sortie en courant, foulee 0 a 7
        internal static readonly Clip[] CapeDashStop = Transition("dash_arret_", 50, 50, 55, 85, 80, 90, 110);
        internal static readonly Clip[] CapeLaunch = Transition("elan_", 50); // premier instant du Dash, avant la chauve-souris

        internal static readonly Clip Death = new Clip("mort", 144,
            110, 50, 60, 70, 90, 110, 130, 130, 80, 90, 300, 110, 110, 130, 110, 340, 170, 90, 60, 110, 80, 120, 360, 120, 120, 120, 90, 420, 80, 60, 120, 190, 190, 190, 1500);
        internal const int DeathStagger = 5;    // fin de la projection en arriere
        internal const int DeathImpact = 19;    // le dos touche le sol

        internal static readonly Clip Ascension = new Clip("ascension", 144,
            150, 110, 260, 90, 90, 90, 90, 90, 90, 220, 50, 70, 90, 100, 100, 100, 100, 100, 100, 100, 100, 100, 100, 100, 100, 90, 90, 90, 90, 130, 110, 80, 80, 80, 80, 80, 90, 90, 90, 90, 90, 350);
        internal const int AscensionSpread = 11;   // bras et ailes de sang s'ouvrent
        internal const int AscensionDissolve = 31; // le corps et les ailes se changent en chauves-souris
        internal const int AscensionGone = 36;

        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();
        private static readonly HashSet<string> MissingSheets = new HashSet<string>();

        /// <summary>Vrai si ce vampire est choisi et que ses planches sont presentes ; sinon le jeu garde ses anciennes scenes.</summary>
        internal static bool Available => VampireLookArt.Look == Look && Get(Death, 0) != null && Get(VampireRebirthArt.Default.Clip, 0) != null && Get(Ascension, 0) != null;

        internal static int ViewOf(int dir) => DirViews[Mathf.Clamp(dir, 0, DirViews.Length - 1)];
        internal static bool IsLeft(int dir) => dir == 2 || dir == DownLeft || dir == UpLeft;

        /// <summary>Vrai si les deux directions sont a un huitieme de tour au plus.</summary>
        internal static bool AreNeighbours(int a, int b) => a >= 0 && b >= 0 && Mathf.Abs(Mathf.DeltaAngle(DirAngles[a], DirAngles[b])) < 50f;

        internal static Clip GetMoveClip(int dir, bool idle, bool slow) => (idle ? Idle : (slow ? Walk : Run))[ViewOf(dir)];

        /// <param name="walkTimer">Compteur de pas du joueur (9,5 par seconde).</param>
        internal static Sprite GetMove(int dir, bool idle, bool slow, float walkTimer, float time)
        {
            Clip clip = GetMoveClip(dir, idle, slow);
            int frame = idle ? Mathf.FloorToInt(time / 0.18f) : Mathf.FloorToInt(walkTimer * (slow ? 1.05f : 1.5f));
            return Get(clip, frame % clip.Count, IsLeft(dir));
        }

        /// <summary>Le vampire dans la tenue portee.</summary>
        internal static Sprite Get(Clip clip, int frame, bool left = false)
        {
            Sprite dressed = VampireDressArt.GetWorn(clip, frame, left);
            return dressed != null ? dressed : GetSheet(clip, frame, left);
        }

        /// <summary>Planche d'origine, sans la garde-robe.</summary>
        internal static Sprite GetSheet(Clip clip, int frame, bool left)
        {
            string key = clip.Name + "_" + frame + (left ? "_L" : "_R");
            if (Cache.TryGetValue(key, out Sprite cached) && cached != null) return cached;

            Texture2D sheet = PixelArtCache.LoadArtTex(Root + clip.Name);
            if (sheet == null || !sheet.isReadable)
            {
                if (MissingSheets.Add(clip.Name)) Debug.LogError("[VampireAnim] Planche introuvable ou illisible : " + clip.Name);
                return null;
            }

            int cell = clip.Cell;
            int cols = sheet.width / cell;
            int x0 = frame % cols * cell, y0 = sheet.height - (frame / cols + 1) * cell;
            Color[] src = sheet.GetPixels(x0, y0, cell, cell);
            FindBody(src, cell, out int minX, out int minY, out int maxX, out int maxY);
            int w = maxX - minX + 1, h = maxY - minY + 1;
            Color[] px = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                System.Array.Copy(src, (minY + y) * cell + minX, px, y * w, w);
                if (left) System.Array.Reverse(px, y * w, w);
            }

            Texture2D tex = PixelDraw.CreateBlank(w, h, FilterMode.Point);
            tex.SetPixels(px);
            float axis = cell * 0.5f - minX; // milieu de la case : le corps ne bouge pas d'une image a l'autre
            Sprite sp = PixelDraw.ToSprite(tex, Ppu, new Vector2((left ? w - axis : axis) / w, (Feet - minY) / h));
            Cache[key] = sp;
            return sp;
        }

        /// <summary>Toutes les images, dans l'ordre ou le jeu risque de les montrer ; null quand c'est fini.</summary>
        internal static Sprite GetForWarmup(int index, Clip rebirth)
        {
            Clip[][] moves = { Run, Idle, CapeStart, CapeStop, CapeLaunch, CapeDash, CapeDashStop };
            foreach (Clip[] set in moves)
            {
                for (int view = 0; view < set.Length; view++)
                {
                    int sides = view >= 2 ? 2 : 1;
                    if (index < set[view].Count * sides) return Get(set[view], index % set[view].Count, index >= set[view].Count);
                    index -= set[view].Count * sides;
                }
            }
            foreach (Clip clip in new[] { Death, Ascension, rebirth })
            {
                if (index < clip.Count) return Get(clip, index);
                index -= clip.Count;
            }
            return null;
        }

        private static Clip[] Loop(string name, int ms)
        {
            Clip[] set = new Clip[Views.Length];
            for (int i = 0; i < set.Length; i++) set[i] = new Clip(name + Views[i], 84, ms, ms, ms, ms, ms, ms, ms, ms);
            return set;
        }

        private static Clip[] Transition(string name, params int[] ms)
        {
            Clip[] set = new Clip[Views.Length];
            for (int i = 0; i < set.Length; i++) set[i] = new Clip(name + Views[i], 84, ms);
            return set;
        }

        private static void FindBody(Color[] px, int cell, out int minX, out int minY, out int maxX, out int maxY)
        {
            minX = minY = cell;
            maxX = maxY = -1;
            for (int i = 0; i < px.Length; i++)
            {
                if (px[i].a < 0.01f) continue;
                int x = i % cell, y = i / cell;
                if (x < minX) minX = x;
                if (x > maxX) maxX = x;
                if (y < minY) minY = y;
                if (y > maxY) maxY = y;
            }
            if (maxX < 0) minX = minY = maxX = maxY = 0; // image vide
        }
    }
}
