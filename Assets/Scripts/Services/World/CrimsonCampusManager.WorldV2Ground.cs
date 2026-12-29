using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Sols de la map v2 : bords et coins d'allees, sentiers, medaillons, anneau de l'autel,
    /// details semes de facon deterministe, mur et foret hors de la grille.
    /// </summary>
    public partial class CrimsonCampusManager
    {
        // Ordres d'affichage : herbe -10000, details plats -9993, sentiers -9992, allees -9990, place -9989, flaques -9983
        private const int OrderQuarterEdge = -9994;
        private const int OrderLawnDetail = -9993;
        private const int OrderTrail = -9992;
        private const int OrderPathEdge = -9988;
        private const int OrderPathCorner = -9987;
        private const int OrderPavedDetail = -9986;
        private const float SowCell = 2.9f;
        private const float PavedSowCell = 4.6f;
        private const float TrailStep = 1.32f;

        private readonly List<Rect> _pavedRects = new List<Rect>(16);
        private readonly List<Vector2> _trailStones = new List<Vector2>(256);

        private void BuildWorldV2Ground(Transform parent, MapVariantDefinition map)
        {
            if (!_worldV2Active) return;
            Rect plaza = Rect.zero;
            for (int i = 0; i < map.Surfaces.Length; i++)
            {
                MapSurfaceRect s = map.Surfaces[i];
                bool isPlaza = s.SurfaceKind == "plaza";
                if (!isPlaza && s.SurfaceKind != "cobble") continue;
                Rect r = new Rect(s.Center - s.Size * 0.5f, s.Size);
                _pavedRects.Add(r);
                if (isPlaza) plaza = r;
            }

            BuildPavedOutline(parent, plaza);
            for (int i = 0; i < map.Surfaces.Length; i++) BuildQuarterEdge(parent, map.Surfaces[i]);
            BuildTrails(parent, map.V2.Trails);
            for (int i = 0; i < map.V2.GroundSpots.Length; i++)
            {
                WorldV2Layout.Spot spot = map.V2.GroundSpots[i];
                Sprite sp = EnvArtV2.Get(spot.Asset, spot.Frame);
                if (sp != null) CreateWorldSprite(parent, "Sol_" + spot.Asset + "_" + i, sp, spot.Pos, OrderPavedDetail);
            }
            for (int q = 0; q < 4; q++)
            {
                // Quarts NE, NO, SE, SO, colles au centre de l'autel
                Sprite ring = EnvArtV2.Get("anneau_autel", q);
                if (ring == null) break;
                Vector2 half = ring.bounds.extents;
                Vector2 pos = map.AltarPos + new Vector2(q % 2 == 0 ? half.x : -half.x, q < 2 ? half.y : -half.y);
                CreateWorldSprite(parent, "AnneauAutel_" + q, ring, pos, OrderPavedDetail);
            }
        }

        // Une fois les obstacles poses
        private void BuildWorldV2Scenery(Transform parent, MapVariantDefinition map)
        {
            if (!_worldV2Active) return;
            SowLawns(parent, map.V2.LawnZones);
            SowTallGrass(parent, map);
            SowPaved(parent, map);
            for (int i = 0; i < map.V2.WallSpots.Length; i++)
            {
                WorldV2Layout.Spot spot = map.V2.WallSpots[i];
                Sprite sp = EnvArtV2.Get(spot.Asset, spot.Frame);
                if (sp != null) CreateWorldSprite(parent, "Mur_" + i, sp, spot.Pos, WorldOrder(spot.Pos.y));
            }
            PlantForest(parent);
        }

        // =====================================================================
        // CONTOUR DES ALLEES : calcule sur la reunion des rectangles paves
        // =====================================================================
        private static void AddDistinct(List<float> values, float v)
        {
            for (int i = 0; i < values.Count; i++)
                if (Mathf.Abs(values[i] - v) < 0.02f) return;
            values.Add(v);
        }

        private void BuildPavedOutline(Transform parent, Rect plaza)
        {
            List<float> xs = new List<float>();
            List<float> ys = new List<float>();
            for (int i = 0; i < _pavedRects.Count; i++)
            {
                Rect r = _pavedRects[i];
                AddDistinct(xs, r.xMin);
                AddDistinct(xs, r.xMax);
                AddDistinct(ys, r.yMin);
                AddDistinct(ys, r.yMax);
            }
            xs.Sort();
            ys.Sort();

            // paved[i, j] : case entre xs[i-1] et xs[i], ys[j-1] et ys[j] ; le tour du tableau reste hors du pave
            bool[,] paved = new bool[xs.Count + 1, ys.Count + 1];
            for (int i = 1; i < xs.Count; i++)
                for (int j = 1; j < ys.Count; j++)
                    paved[i, j] = IsPaved(new Vector2((xs[i - 1] + xs[i]) * 0.5f, (ys[j - 1] + ys[j]) * 0.5f), 0f);

            for (int j = 0; j < ys.Count; j++)
            {
                AddEdges(parent, plaza, paved, xs, ys[j], j, 0);
                AddEdges(parent, plaza, paved, xs, ys[j], j, 1);
            }
            for (int i = 0; i < xs.Count; i++)
            {
                AddEdges(parent, plaza, paved, ys, xs[i], i, 2);
                AddEdges(parent, plaza, paved, ys, xs[i], i, 3);
            }

            AddThresholds(parent, paved, xs, ys, plaza.yMax, plaza.xMin, plaza.xMax, 0);
            AddThresholds(parent, paved, xs, ys, plaza.yMin, plaza.xMin, plaza.xMax, 1);
            AddThresholds(parent, paved, ys, xs, plaza.xMax, plaza.yMin, plaza.yMax, 2);
            AddThresholds(parent, paved, ys, xs, plaza.xMin, plaza.yMin, plaza.yMax, 3);

            for (int i = 0; i < xs.Count; i++)
            {
                for (int j = 0; j < ys.Count; j++)
                {
                    bool ne = paved[i + 1, j + 1], nw = paved[i, j + 1], se = paved[i + 1, j], sw = paved[i, j];
                    int count = (ne ? 1 : 0) + (nw ? 1 : 0) + (se ? 1 : 0) + (sw ? 1 : 0);
                    if (count != 1 && count != 3) continue;
                    // Coin sortant NE = seul le quart SO est pave ; coin rentrant NE = seul le quart NE manque
                    int dir = count == 1
                        ? (sw ? 0 : (se ? 1 : (nw ? 2 : 3)))
                        : (!ne ? 0 : (!nw ? 1 : (!se ? 2 : 3)));
                    Vector2 pos = new Vector2(xs[i], ys[j]);
                    bool plazaCorner = count == 1 && IsOnRectEdge(plaza, pos);
                    Sprite sp = plazaCorner ? EnvArtV2.Get("bordure_parvis", 4 + dir) : EnvArtV2.Get("coin_allee", dir + (count == 3 ? 4 : 0));
                    if (count == 3 && IsOnRectEdge(plaza, pos))
                    {
                        // Une allee quitte la place : la bordure de pierre se termine proprement
                        bool northSouth = Mathf.Abs(pos.y - plaza.yMin) < 0.03f || Mathf.Abs(pos.y - plaza.yMax) < 0.03f;
                        Sprite end = EnvArtV2.Get("bout_parvis", dir + (northSouth ? 0 : 4));
                        if (end != null) sp = end;
                    }
                    if (sp != null) CreateWorldSprite(parent, "Coin_" + i + "_" + j, sp, pos, OrderPathCorner);
                }
            }
        }

        // Seuil de pierre a chaque ouverture : bord de la place pave des deux cotes. Les bouts de bordure couvrent ses extremites
        private void AddThresholds(Transform parent, bool[,] paved, List<float> along, List<float> rows, float at, float min, float max, int side)
        {
            Sprite art = EnvArtV2.Get("seuil_parvis", side);
            int row = rows.FindIndex(v => Mathf.Abs(v - at) < 0.03f);
            if (art == null || row < 0) return;
            bool horizontal = side < 2;
            float across = art.bounds.size.x;
            int start = -1;
            for (int k = 1; k <= along.Count; k++)
            {
                bool open = k < along.Count && along[k - 1] > min - 0.03f && along[k] < max + 0.03f
                    && (horizontal ? paved[k, row] && paved[k, row + 1] : paved[row, k] && paved[row + 1, k]);
                if (open && start < 0) start = k;
                if (open || start < 0) continue;
                float from = along[start - 1], to = along[k - 1], length = to - from - across;
                start = -1;
                if (length <= 0f) continue;
                float mid = (from + to) * 0.5f;
                CreateWorldTiled(parent, "Seuil_" + side, art, horizontal ? new Vector2(mid, at) : new Vector2(at, mid),
                    horizontal ? new Vector2(length, across) : new Vector2(across, length), OrderPathEdge);
            }
        }

        // side : 0 = N, 1 = S, 2 = E, 3 = O (cote ou se trouve l'herbe). Les segments bout a bout sont reunis
        private void AddEdges(Transform parent, Rect plaza, bool[,] paved, List<float> along, float at, int row, int side)
        {
            bool horizontal = side < 2;
            int start = -1;
            for (int k = 1; k <= along.Count; k++)
            {
                bool before = k < along.Count && (horizontal ? paved[k, row] : paved[row, k]);
                bool after = k < along.Count && (horizontal ? paved[k, row + 1] : paved[row + 1, k]);
                bool edge = side == 0 || side == 2 ? before && !after : !before && after;
                if (edge && start < 0) start = k;
                if (edge || start < 0) continue;
                PlaceEdge(parent, plaza, along[start - 1], along[k - 1], at, side);
                start = -1;
            }
        }

        private void PlaceEdge(Transform parent, Rect plaza, float from, float to, float at, int side)
        {
            bool horizontal = side < 2;
            float mid = (from + to) * 0.5f;
            Vector2 center = horizontal ? new Vector2(mid, at) : new Vector2(at, mid);
            float length = to - from;
            bool isPlaza = IsOnRectEdge(plaza, center);
            Sprite art = EnvArtV2.Get(isPlaza ? "bordure_parvis" : "bord_allee", side);
            string name = (isPlaza ? "BordPlace_" : "BordAllee_") + side;
            if (art == null)
            {
                // Bordure actuelle, seulement autour de la place
                if (isPlaza) CreateTiledKerb(parent, name, center, horizontal ? new Vector2(length, 0.5f) : new Vector2(0.5f, length), horizontal, OrderPathEdge);
                return;
            }
            // Laisse la place aux coins quand ils ont leur image
            Sprite corner = EnvArtV2.Get("coin_allee");
            if (corner != null && length > corner.bounds.size.x * 1.5f) length -= corner.bounds.size.x;
            float across = art.bounds.size.x;
            CreateWorldTiled(parent, name, art, center, horizontal ? new Vector2(length, across) : new Vector2(across, length), OrderPathEdge);
        }

        private static bool IsOnRectEdge(Rect r, Vector2 p)
        {
            const float e = 0.03f;
            if (p.x < r.xMin - e || p.x > r.xMax + e || p.y < r.yMin - e || p.y > r.yMax + e) return false;
            return Mathf.Abs(p.x - r.xMin) < e || Mathf.Abs(p.x - r.xMax) < e || Mathf.Abs(p.y - r.yMin) < e || Mathf.Abs(p.y - r.yMax) < e;
        }

        private bool IsPaved(Vector2 p, float pad)
        {
            for (int i = 0; i < _pavedRects.Count; i++)
            {
                Rect r = _pavedRects[i];
                if (p.x > r.xMin - pad && p.x < r.xMax + pad && p.y > r.yMin - pad && p.y < r.yMax + pad) return true;
            }
            return false;
        }

        // Sol de quartier : 4 cotes et 4 coins, sous les allees qui le traversent
        private static void BuildQuarterEdge(Transform parent, MapSurfaceRect s)
        {
            string kind = s.SurfaceKind == "tile_terre" ? "terre" : s.SurfaceKind == "tile_terrasse" ? "terrasse" : null;
            if (kind == null) return;
            Sprite corner = EnvArtV2.Get("coin_" + kind);
            float cut = corner != null ? corner.bounds.size.x : 0f;
            Vector2 half = s.Size * 0.5f;
            for (int side = 0; side < 4; side++)
            {
                Sprite art = EnvArtV2.Get("bord_" + kind, side);
                if (art == null) return;
                bool horizontal = side < 2;
                Vector2 pos = s.Center + (horizontal ? new Vector2(0f, side == 0 ? half.y : -half.y) : new Vector2(side == 2 ? half.x : -half.x, 0f));
                float across = art.bounds.size.x;
                float length = (horizontal ? s.Size.x : s.Size.y) - cut;
                CreateWorldTiled(parent, "BordQuartier_" + kind, art, pos, horizontal ? new Vector2(length, across) : new Vector2(across, length), OrderQuarterEdge);
            }
            for (int q = 0; q < 4 && corner != null; q++)
                CreateWorldSprite(parent, "CoinQuartier_" + kind, EnvArtV2.Get("coin_" + kind, q),
                    s.Center + new Vector2(q % 2 == 0 ? half.x : -half.x, q < 2 ? half.y : -half.y), OrderQuarterEdge);
        }

        // =====================================================================
        // SENTIERS : dalles a pas regulier sur une courbe qui passe par tous les points
        // =====================================================================
        private void BuildTrails(Transform parent, Vector2[][] trails)
        {
            Sprite[] stones = EnvArtV2.GetFrames("dalle_sentier");
            if (stones == null) return;
            for (int t = 0; t < trails.Length; t++)
            {
                Vector2[] pts = trails[t];
                Vector2 last = pts[0];
                float walked = TrailStep;
                for (int s = 0; s < pts.Length - 1; s++)
                {
                    for (int k = 1; k <= 48; k++)
                    {
                        Vector2 p = TrailPoint(pts, s, k / 48f);
                        walked += Vector2.Distance(last, p);
                        last = p;
                        if (walked < TrailStep) continue;
                        walked = 0f;
                        if (IsPaved(p, 0.35f)) continue;
                        int n = _trailStones.Count;
                        Vector2 pos = p + new Vector2(PixelDraw.Hash01(n, t, 41) - 0.5f, PixelDraw.Hash01(n, t, 42) - 0.5f) * 0.34f;
                        _trailStones.Add(pos);
                        CreateWorldSprite(parent, "Dalle_" + n, stones[(int)(PixelDraw.Hash01(n, t, 43) * stones.Length) % stones.Length], pos, OrderTrail);
                    }
                }
            }
        }

        // Courbe de Catmull-Rom
        internal static Vector2 TrailPoint(Vector2[] pts, int s, float t)
        {
            Vector2 b = pts[s];
            Vector2 c = pts[s + 1];
            Vector2 a = s > 0 ? pts[s - 1] : b * 2f - c;
            Vector2 d = s + 2 < pts.Length ? pts[s + 2] : c * 2f - b;
            return 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * (t * t) + (3f * b - a - 3f * c + d) * (t * t * t));
        }

        private bool IsOnTrail(Vector2 p, float dist)
        {
            for (int i = 0; i < _trailStones.Count; i++)
                if ((_trailStones[i] - p).sqrMagnitude < dist * dist) return true;
            return false;
        }

        // =====================================================================
        // SEMIS : toujours le meme d'une partie a l'autre
        // =====================================================================
        private void SowLawns(Transform parent, WorldV2Layout.SowZone[] zones)
        {
            int cols = Mathf.FloorToInt(WorldConfig.WorldW / SowCell);
            int rows = Mathf.FloorToInt(WorldConfig.WorldH / SowCell);
            for (int gy = 0; gy < rows; gy++)
            {
                for (int gx = 0; gx < cols; gx++)
                {
                    Vector2 pos = SowPoint(gx, gy, SowCell, 71);
                    int z = 0;
                    while (z < zones.Length && !zones[z].Area.Contains(pos)) z++;
                    if (z >= zones.Length || PixelDraw.Hash01(gx, gy, 73) > zones[z].Density) continue;
                    if (IsPaved(pos, 0.9f) || IsOnTrail(pos, 1.1f) || IsPointBlocked(pos.x, pos.y, 0.6f)) continue;
                    PlaceSown(parent, zones[z].Assets, pos, gx, gy, OrderLawnDetail);
                }
            }
        }

        private void SowPaved(Transform parent, MapVariantDefinition map)
        {
            WorldV2Layout.SowZone zone = map.V2.Paved;
            if (zone.Assets == null || zone.Assets.Length == 0) return;
            int cols = Mathf.FloorToInt(WorldConfig.WorldW / PavedSowCell);
            int rows = Mathf.FloorToInt(WorldConfig.WorldH / PavedSowCell);
            for (int gy = 0; gy < rows; gy++)
            {
                for (int gx = 0; gx < cols; gx++)
                {
                    if (PixelDraw.Hash01(gx, gy, 83) > zone.Density) continue;
                    Vector2 pos = SowPoint(gx, gy, PavedSowCell, 81);
                    if (!IsPaved(pos, -1.1f) || (pos - map.AltarPos).sqrMagnitude < 7.4f * 7.4f) continue;
                    PlaceSown(parent, zone.Assets, pos, gx, gy, OrderPavedDetail);
                }
            }
        }

        private static Vector2 SowPoint(int gx, int gy, float cell, int seed)
        {
            return new Vector2(
                (gx + 0.12f + 0.76f * PixelDraw.Hash01(gx, gy, seed)) * cell,
                (gy + 0.12f + 0.76f * PixelDraw.Hash01(gx, gy, seed + 1)) * cell);
        }

        private static void PlaceSown(Transform parent, string[] assets, Vector2 pos, int gx, int gy, int flatOrder)
        {
            string asset = assets[(int)(PixelDraw.Hash01(gx, gy, 91) * assets.Length) % assets.Length];
            Sprite sp = EnvArtV2.Pick(asset, PixelDraw.Hash01(gx, gy, 92));
            if (sp == null) return;
            bool flat = EnvArtV2.Find(asset).View == EnvArtV2.ArtView.Ground;
            CampusWind.Apply(CreateWorldSprite(parent, "Semis_" + asset, sp, pos, flat ? flatOrder : WorldOrder(pos.y)), asset);
        }

        // =====================================================================
        // HORS DE LA GRILLE
        // =====================================================================
        private void PlantForest(Transform parent)
        {
            Sprite[] trees = EnvArtV2.GetFrames("foret_fond");
            if (trees == null) return;
            float step = trees[0].bounds.size.x * 0.62f;
            int n = 0;
            for (int row = 0; row < 3; row++)
            {
                for (float x = -14f + row * step * 0.5f; x < WorldConfig.WorldW + 14f; x += step)
                {
                    PlantForestTree(parent, trees, new Vector2(x, WorldConfig.WorldH + 0.8f + row * 3.4f), n++);
                    PlantForestTree(parent, trees, new Vector2(x, -7.4f - row * 3.4f), n++);
                }
                for (float y = -3f + row * 1.4f; y < WorldConfig.WorldH; y += 4.2f)
                {
                    PlantForestTree(parent, trees, new Vector2(-3.6f - row * step * 0.8f, y), n++);
                    PlantForestTree(parent, trees, new Vector2(WorldConfig.WorldW + 3.6f + row * step * 0.8f, y), n++);
                }
            }
        }

        private static void PlantForestTree(Transform parent, Sprite[] trees, Vector2 pos, int n)
        {
            pos += new Vector2(PixelDraw.Hash01(n, 0, 51) - 0.5f, PixelDraw.Hash01(n, 0, 52) - 0.5f) * 1.6f;
            Sprite sp = trees[(int)(PixelDraw.Hash01(n, 0, 53) * trees.Length) % trees.Length];
            float shade = 0.62f + 0.16f * PixelDraw.Hash01(n, 0, 54);
            SpriteRenderer sr = CreateWorldSprite(parent, "Foret_" + n, sp, pos, WorldOrder(pos.y));
            sr.color = new Color(shade, shade, shade * 1.12f, 1f);
            CampusWind.Apply(sr, "foret_fond");
        }
    }
}
