using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CrimsonCampus
{
    /// <summary>
    /// Fenetres allumees de la map v2 : un carreau de lumiere couche au sol, juste en face de chaque fenetre du bas,
    /// et de temps en temps quelqu'un qui passe derriere les vitres, visible aussi dans les carreaux.
    /// Les fenetres sont lues dans le calque _lumiere de la facade : une fenetre eteinte n'y est pas, donc n'eclaire pas.
    /// Les maillages sont fixes ; seuls le passant et la force changent, et seulement pres du joueur.
    /// </summary>
    internal sealed partial class CampusLightLayer
    {
        /// <summary>Au-dessus des sols et de l'ombre des batiments (-9971, un peu plus loin), sous dangers, haies, murs et personnages.</summary>
        private const int WindowGroundOrder = -9971;
        private const float WindowGroundStrength = 1f;
        /// <summary>Part de couleur ajoutee en plus de la matiere du sol eclaircie.</summary>
        private const float WindowWarmth = 0.34f;
        /// <summary>Une fenetre dont l'appui est plus haut (pixels depuis le pied) n'atteint pas le sol devant la facade.</summary>
        private const float WindowMaxSill = 112f;
        private const int WindowBlock = 4;       // pixels regroupes : recolle les vitres separees par un croisillon
        private const int WindowJoin = 7;        // ecart maximal entre deux morceaux d'une meme fenetre
        private const int WindowMinWidth = 16, WindowMinHeight = 14, WindowMinPixels = 250; // ecarte lanternes et guirlandes
        /// <summary>Longueur d'un carreau, en pixels, selon la hauteur de sa fenetre.</summary>
        private const float WindowWetStrength = 0.28f; // ce qui reste des carreaux sur un sol mouille, qui a deja ses reflets
        private const float WindowBaseLength = 70f, WindowLengthPerHeight = 1.45f;
        private const float WindowSpread = 11f;  // evasement de chaque cote, au bout
        private const float WindowFan = 0.34f;   // les carreaux s'ecartent du centre de la facade, comme la lumiere d'une piece
        private const float WindowViewDistance = 30f;

        private const string PasserSheet = "World/V2/silhouettes_fenetre";
        private const int PasserKinds = 3, PasserFrames = 4;
        private const float PasserW = 40f, PasserH = 76f;
        private const float PasserFeetBelowSill = 22f;
        private const float PasserSpeed = 54f;   // pixels par seconde : un pas tranquille
        private const float PasserFps = 6f;
        private const float PasserMinWait = 5f, PasserMaxWait = 13f;

        private static class WindowProps
        {
            public static readonly int WalkTex = Shader.PropertyToID("_WalkTex");
            public static readonly int WalkFrame = Shader.PropertyToID("_WalkFrame");
            public static readonly int WalkSize = Shader.PropertyToID("_WalkSize");
            public static readonly int Walker = Shader.PropertyToID("_Walker");
            public static readonly int Strength = Shader.PropertyToID("_Strength");
        }

        private struct WindowPane
        {
            public RectInt Rect;
            public Color Color; // couleur moyenne des vitres
        }

        private sealed class Facade
        {
            public Vector2 Foot;
            public SpriteRenderer Lit; // s'estompe avec le batiment quand quelqu'un passe derriere
            public GameObject GroundGo, WallGo;
            public Mesh GroundMesh, WallMesh;
            public Material GroundMat, WallMat;
            public float FromX, ToX, DoorX, FloorY;
            public float PasserX, PasserEnd, PasserClock, Wait;
            public int PasserKind;
            public bool Passing, Shown;
        }

        private readonly List<Facade> _facades = new List<Facade>(4);
        private static readonly Dictionary<string, WindowPane[]> WindowPanes = new Dictionary<string, WindowPane[]>();
        private readonly System.Random _windowRng = new System.Random(77);
        private float _windowDuel;
        private float _windowWet;

        /// <summary>foot = pied de la facade ; light = son calque _lumiere, deja affiche par lit.</summary>
        public void RegisterFacade(Transform host, Vector2 foot, Sprite light, SpriteRenderer lit)
        {
            if (host == null || light == null || lit == null || !light.texture.isReadable) return;
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return;
            Shader ground = Resources.Load<Shader>("GothicArt/Shaders/CampusWindowLight");
            Shader wall = Resources.Load<Shader>("GothicArt/Shaders/CampusWindowPasser");
            if (ground == null || wall == null || !ground.isSupported || !wall.isSupported) return;
            WindowPane[] windows = FindWindows(light);
            if (windows.Length == 0) return;

            Facade f = new Facade { Foot = foot, Lit = lit, FromX = float.MaxValue, ToX = float.MinValue, FloorY = float.MaxValue };
            for (int i = 0; i < windows.Length; i++)
            {
                f.FromX = Mathf.Min(f.FromX, windows[i].Rect.xMin);
                f.ToX = Mathf.Max(f.ToX, windows[i].Rect.xMax);
                f.FloorY = Mathf.Min(f.FloorY, windows[i].Rect.yMin);
            }
            f.FromX -= PasserW * 0.5f;
            f.ToX += PasserW * 0.5f;
            f.FloorY = PasserFloor(windows, f.FloorY);
            f.DoorX = light.rect.width * 0.5f;
            f.Wait = NextPasserWait() * 0.5f;

            Texture2D passers = PixelArtCache.LoadArtTex(PasserSheet);
            f.GroundMat = CreateWindowMaterial(ground, null, passers);
            f.GroundMesh = BuildGroundPanes(windows, foot, light);
            f.GroundGo = CreateRenderObject(host, "WindowPanes", f.GroundMesh, f.GroundMat, WindowGroundOrder);
            if (passers != null)
            {
                f.WallMat = CreateWindowMaterial(wall, light.texture, passers);
                f.WallMesh = BuildWallPanes(windows, foot, light);
                f.WallGo = CreateRenderObject(host, "WindowPassers", f.WallMesh, f.WallMat, lit.sortingOrder);
                f.WallGo.transform.position = new Vector3(0f, 0f, -0.02f); // meme ordre que les vitres, juste devant
            }
            _facades.Add(f);
        }

        /// <summary>Sol mouille, de 0 (sec, par defaut) a 1 : les carreaux au sol s'effacent devant les reflets de la pluie.</summary>
        public void SetWindowPaneWetness(float wet01) => _windowWet = Mathf.Clamp01(wet01);

        /// <summary>Fait passer quelqu'un tout de suite derriere la facade la plus proche.</summary>
        public void SendWindowPasser(Vector2 near)
        {
            Facade best = null;
            for (int i = 0; i < _facades.Count; i++)
                if (best == null || (_facades[i].Foot - near).sqrMagnitude < (best.Foot - near).sqrMagnitude) best = _facades[i];
            if (best != null) StartPasser(best);
        }

        /// <summary>Sol des passants : regle sur l'appui courant, sans montrer les pieds dans une fenetre plus basse.</summary>
        private static float PasserFloor(WindowPane[] windows, float lowest)
        {
            float[] sills = new float[windows.Length];
            for (int i = 0; i < sills.Length; i++) sills[i] = windows[i].Rect.yMin;
            System.Array.Sort(sills);
            return Mathf.Min(sills[sills.Length / 2] - PasserFeetBelowSill, lowest - 1f);
        }

        private float NextPasserWait() => Mathf.Lerp(PasserMinWait, PasserMaxWait, (float)_windowRng.NextDouble());

        private void StartPasser(Facade f)
        {
            // D'un bout a l'autre, ou seulement une aile : la porte cache l'entree et la sortie
            int path = _windowRng.Next(6);
            float a = path < 4 && path >= 2 ? f.DoorX : f.FromX;
            float b = path < 2 ? f.DoorX : f.ToX;
            bool back = (path & 1) == 1;
            f.PasserX = back ? b : a;
            f.PasserEnd = back ? a : b;
            f.PasserKind = _windowRng.Next(PasserKinds);
            f.PasserClock = 0f;
            f.Passing = true;
        }

        private void UpdateWindows(float dt, in AtmosphereFrameState frame)
        {
            if (_facades.Count == 0) return;
            // Le duel de Morgana garde sa propre lumiere
            _windowDuel = Mathf.MoveTowards(_windowDuel, frame.MorganaDuelActive ? 1f : 0f, dt * 1.2f);
            float strength = _resourcesReady ? _blend * (1f - _windowDuel) : 0f;
            for (int i = 0; i < _facades.Count; i++)
            {
                Facade f = _facades[i];
                Vector2 d = f.Foot - _playerPos;
                bool shown = strength > 0.001f && f.Lit != null && Mathf.Abs(d.x) < WindowViewDistance && Mathf.Abs(d.y) < WindowViewDistance;
                if (shown != f.Shown)
                {
                    f.Shown = shown;
                    f.GroundGo.SetActive(shown);
                    if (!shown && f.WallGo != null) f.WallGo.SetActive(false);
                }
                if (!shown) continue;

                f.GroundMat.SetFloat(WindowProps.Strength, WindowGroundStrength * strength * Mathf.Lerp(1f, WindowWetStrength, _windowWet));
                if (f.WallGo != null) UpdatePasser(f, dt);
            }
        }

        private void UpdatePasser(Facade f, float dt)
        {
            if (!f.Passing)
            {
                f.Wait -= dt;
                if (f.Wait > 0f) return;
                StartPasser(f);
            }

            float side = f.PasserEnd > f.PasserX ? 1f : -1f;
            f.PasserX = Mathf.MoveTowards(f.PasserX, f.PasserEnd, PasserSpeed * dt);
            f.PasserClock += dt;
            if (Mathf.Approximately(f.PasserX, f.PasserEnd))
            {
                f.Passing = false;
                f.Wait = NextPasserWait();
                f.GroundMat.SetVector(WindowProps.Walker, Vector4.zero);
                f.WallGo.SetActive(false);
                return;
            }

            int step = Mathf.FloorToInt(f.PasserClock * PasserFps) % PasserFrames;
            Vector4 walker = new Vector4(Mathf.Floor(f.PasserX), f.FloorY, side, 1f);
            Vector4 cell = new Vector4(step / (float)PasserFrames, 1f - (f.PasserKind + 1f) / PasserKinds, 1f / PasserFrames, 1f / PasserKinds);
            f.GroundMat.SetVector(WindowProps.Walker, walker);
            f.GroundMat.SetVector(WindowProps.WalkFrame, cell);
            f.WallMat.SetVector(WindowProps.Walker, walker);
            f.WallMat.SetVector(WindowProps.WalkFrame, cell);
            f.WallMat.SetFloat(WindowProps.Strength, f.Lit.color.a);
            if (!f.WallGo.activeSelf) f.WallGo.SetActive(true);
        }

        private void HideWindows()
        {
            for (int i = 0; i < _facades.Count; i++)
            {
                _facades[i].Shown = false;
                if (_facades[i].GroundGo != null) _facades[i].GroundGo.SetActive(false);
                if (_facades[i].WallGo != null) _facades[i].WallGo.SetActive(false);
            }
        }

        private void ClearWindows()
        {
            for (int i = 0; i < _facades.Count; i++)
            {
                Facade f = _facades[i];
                DestroyObject(f.GroundGo);
                DestroyObject(f.WallGo);
                DestroyObject(f.GroundMesh);
                DestroyObject(f.WallMesh);
                DestroyObject(f.GroundMat);
                DestroyObject(f.WallMat);
            }
            _facades.Clear();
        }

        // =====================================================================
        // CONSTRUCTION
        // =====================================================================

        private static Material CreateWindowMaterial(Shader shader, Texture2D light, Texture2D passers)
        {
            Material mat = new Material(shader) { name = "CampusWindowLightMat", hideFlags = HideFlags.HideAndDontSave };
            if (light != null) mat.mainTexture = light;
            if (passers != null) mat.SetTexture(WindowProps.WalkTex, passers);
            mat.SetVector(WindowProps.WalkSize, new Vector4(PasserW, PasserH, 0f, 0f));
            mat.SetVector(WindowProps.Walker, Vector4.zero);
            return mat;
        }

        private static Mesh BuildGroundPanes(WindowPane[] windows, Vector2 foot, Sprite light)
        {
            int n = windows.Length;
            Vector3[] pos = new Vector3[n * 4];
            Vector4[] local = new Vector4[n * 4];
            Vector4[] window = new Vector4[n * 4];
            Vector4[] shape = new Vector4[n * 4];
            Color[] color = new Color[n * 4];
            float px = 1f / light.pixelsPerUnit;
            for (int i = 0; i < n; i++)
            {
                RectInt w = windows[i].Rect;
                int arches = Mathf.Max(1, Mathf.RoundToInt(w.width / (w.height * 1.05f)));
                if (w.height < 30) arches = 1; // imposte au-dessus d'une porte
                float near = w.width * 0.5f + 1f;
                float far = near + WindowSpread;
                float length = Mathf.Round(WindowBaseLength + w.height * WindowLengthPerHeight);
                float slant = (w.center.x - light.rect.width * 0.5f) / light.rect.width * WindowFan;
                float reach = far + 6f + Mathf.Abs(slant) * length; // marge pour le flou et le penchant
                float arch = w.height < 30 ? 0.25f : w.height > w.width * 2 ? 0.62f : 0.72f;
                // Un appui plus haut projette son carreau un peu plus loin du mur
                float top = foot.y + (2f - Mathf.Round((w.yMin - light.pivot.y) * 0.10f)) * px;
                float cx = foot.x + (w.center.x - light.pivot.x) * px;
                Color c = windows[i].Color;
                if (c.r > c.b) c = new Color(1f, c.g * 0.80f, c.b * 0.42f); // or chaud : au sol, le jaune pale tirerait au vert
                c.a = WindowWarmth;
                for (int k = 0; k < 4; k++)
                {
                    float x = k == 0 || k == 3 ? -reach : reach;
                    float d = k < 2 ? length : 0f;
                    int v = i * 4 + k;
                    pos[v] = new Vector3(cx + x * px, top - d * px, 0f);
                    local[v] = new Vector4(x, d, slant, arches);
                    window[v] = new Vector4(w.xMin, w.yMin, w.width, w.height);
                    shape[v] = new Vector4(near, far, length, arch);
                    color[v] = c;
                }
            }
            Mesh mesh = new Mesh { name = "CampusWindowPanes", hideFlags = HideFlags.HideAndDontSave };
            mesh.SetVertices(pos);
            mesh.SetUVs(0, local);
            mesh.SetUVs(1, window);
            mesh.SetUVs(2, shape);
            mesh.SetColors(color);
            mesh.SetTriangles(QuadTriangles(n), 0, true);
            return mesh;
        }

        private static Mesh BuildWallPanes(WindowPane[] windows, Vector2 foot, Sprite light)
        {
            int n = windows.Length;
            Vector3[] pos = new Vector3[n * 4];
            Vector2[] local = new Vector2[n * 4];
            float px = 1f / light.pixelsPerUnit;
            for (int i = 0; i < n; i++)
            {
                RectInt w = windows[i].Rect;
                for (int k = 0; k < 4; k++)
                {
                    Vector2 at = new Vector2(k == 0 || k == 3 ? w.xMin : w.xMax, k < 2 ? w.yMin : w.yMax);
                    pos[i * 4 + k] = foot + (at - light.pivot) * px;
                    local[i * 4 + k] = at;
                }
            }
            Mesh mesh = new Mesh { name = "CampusWindowPassers", hideFlags = HideFlags.HideAndDontSave };
            mesh.SetVertices(pos);
            mesh.SetUVs(0, local);
            mesh.SetTriangles(QuadTriangles(n), 0, true);
            return mesh;
        }

        /// <summary>Fenetres du rez-de-chaussee, en pixels du calque. Calcule une seule fois par facade.</summary>
        private static WindowPane[] FindWindows(Sprite light)
        {
            string key = light.texture.name;
            if (WindowPanes.TryGetValue(key, out WindowPane[] known)) return known;

            Color32[] pixels = light.texture.GetPixels32();
            int w = light.texture.width, h = light.texture.height;
            int cols = (w + WindowBlock - 1) / WindowBlock, rows = (h + WindowBlock - 1) / WindowBlock;
            int[] count = new int[cols * rows];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    if (pixels[y * w + x].a > 16) count[y / WindowBlock * cols + x / WindowBlock]++;

            List<RectInt> parts = new List<RectInt>();
            List<int> amounts = new List<int>();
            Stack<int> open = new Stack<int>();
            for (int start = 0; start < count.Length; start++)
            {
                if (count[start] <= 0) continue;
                int lit = 0, x0 = cols, x1 = 0, y0 = rows, y1 = 0;
                open.Push(start);
                lit += count[start];
                count[start] = 0;
                while (open.Count > 0)
                {
                    int c = open.Pop();
                    int bx = c % cols, by = c / cols;
                    x0 = Mathf.Min(x0, bx); x1 = Mathf.Max(x1, bx);
                    y0 = Mathf.Min(y0, by); y1 = Mathf.Max(y1, by);
                    for (int ny = Mathf.Max(0, by - 1); ny <= Mathf.Min(rows - 1, by + 1); ny++)
                        for (int nx = Mathf.Max(0, bx - 1); nx <= Mathf.Min(cols - 1, bx + 1); nx++)
                        {
                            int k = ny * cols + nx;
                            if (count[k] <= 0) continue;
                            lit += count[k];
                            count[k] = 0;
                            open.Push(k);
                        }
                }
                parts.Add(TightRect(pixels, w, h, x0 * WindowBlock, y0 * WindowBlock, (x1 + 1) * WindowBlock, (y1 + 1) * WindowBlock));
                amounts.Add(lit);
            }

            MergeWindowParts(parts, amounts);
            List<WindowPane> found = new List<WindowPane>();
            for (int i = 0; i < parts.Count; i++)
            {
                RectInt r = parts[i];
                if (amounts[i] >= WindowMinPixels && r.width >= WindowMinWidth && r.height >= WindowMinHeight && r.yMin - light.pivot.y <= WindowMaxSill)
                    found.Add(new WindowPane { Rect = r, Color = AverageColor(pixels, w, r) });
            }
            WindowPane[] windows = found.ToArray();
            WindowPanes[key] = windows;
            return windows;
        }

        /// <summary>Une traverse epaisse separe les vitres d'une meme fenetre : sans cette reunion, deux carreaux se superposent.</summary>
        private static void MergeWindowParts(List<RectInt> parts, List<int> amounts)
        {
            for (int i = 0; i < parts.Count; i++)
            {
                for (int j = i + 1; j < parts.Count; j++)
                {
                    RectInt a = parts[i], b = parts[j];
                    if (a.xMin > b.xMax + WindowJoin || b.xMin > a.xMax + WindowJoin || a.yMin > b.yMax + WindowJoin || b.yMin > a.yMax + WindowJoin) continue;
                    int x = Mathf.Min(a.xMin, b.xMin), y = Mathf.Min(a.yMin, b.yMin);
                    parts[i] = new RectInt(x, y, Mathf.Max(a.xMax, b.xMax) - x, Mathf.Max(a.yMax, b.yMax) - y);
                    amounts[i] += amounts[j];
                    parts.RemoveAt(j);
                    amounts.RemoveAt(j);
                    i = -1; // la fenetre a grandi : on recommence
                    break;
                }
            }
        }

        private static Color AverageColor(Color32[] pixels, int stride, RectInt r)
        {
            float cr = 0f, cg = 0f, cb = 0f;
            for (int y = r.yMin; y < r.yMax; y++)
                for (int x = r.xMin; x < r.xMax; x++)
                {
                    Color32 c = pixels[y * stride + x];
                    if (c.a <= 16) continue;
                    cr += c.r; cg += c.g; cb += c.b;
                }
            float top = Mathf.Max(1f, Mathf.Max(cr, Mathf.Max(cg, cb)));
            return new Color(cr / top, cg / top, cb / top, 1f);
        }

        private static RectInt TightRect(Color32[] pixels, int w, int h, int x0, int y0, int x1, int y1)
        {
            int minX = x1, minY = y1, maxX = x0, maxY = y0;
            for (int y = y0; y < Mathf.Min(h, y1); y++)
                for (int x = x0; x < Mathf.Min(w, x1); x++)
                {
                    if (pixels[y * w + x].a <= 16) continue;
                    minX = Mathf.Min(minX, x); maxX = Mathf.Max(maxX, x + 1);
                    minY = Mathf.Min(minY, y); maxY = Mathf.Max(maxY, y + 1);
                }
            return new RectInt(minX, minY, maxX - minX, maxY - minY);
        }
    }
}
