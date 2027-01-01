using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    // La geometrie de collision est fixe pour toute la vie d'une variante de carte.
    // Chaque cellule inclut les voisins qui peuvent la toucher avec la marge maximale.
    internal sealed class CampusCollisionGrid
    {
        public const float MaxPad = 1.5f;
        private const float CellSize = 4f;
        private const float RoundPadScale = 0.45f;
        private static readonly int Columns = Mathf.CeilToInt(WorldConfig.WorldW / CellSize);
        private static readonly int Rows = Mathf.CeilToInt(WorldConfig.WorldH / CellSize);

        public readonly MapVariantDefinition Map;

        private readonly struct Box
        {
            public readonly Rect Bounds;
            public readonly float TopTrim, PadScale;

            public Box(Rect bounds, float topTrim, float padScale)
            {
                Bounds = bounds;
                TopTrim = topTrim;
                PadScale = padScale;
            }
        }

        private readonly struct Circle
        {
            public readonly Vector2 Center;
            public readonly float Radius;

            public Circle(Vector2 center, float radius)
            {
                Center = center;
                Radius = radius;
            }
        }

        private readonly List<Box>[] _boxes = new List<Box>[Columns * Rows];
        private readonly List<Circle>[] _circles = new List<Circle>[Columns * Rows];

        public CampusCollisionGrid(MapVariantDefinition map)
        {
            Map = map;
            if (map.Buildings != null)
                foreach (BuildingData b in map.Buildings)
                    if (b != null) AddBox(new Box(b.Bounds, 1.5f, 1f));

            if (map.RectObstacles != null)
                foreach (MapObstacleRect o in map.RectObstacles)
                    if (o != null && o.BlocksMovement)
                        AddBox(new Box(o.Bounds, o.VisualKind == "pond" ? 0.15f : 0.45f, 0.75f));

            if (map.EnableTrees && map.UseClassicCrossLayout)
            {
                foreach (TreeData t in GameCatalog.Trees) AddCircle(t.Position, 0.65f);
                foreach (var t in CampusSceneryData.BorderTrees) AddCircle(t.Pos, 0.65f);
            }
            else if (map.EnableTrees && map.Trees != null)
            {
                foreach (var t in map.Trees)
                    if (t != null) AddCircle(t.Pos, 0.65f);
            }

            if (map.LampRadius > 0f && map.Lamps != null)
                foreach (Vector2 lamp in map.Lamps) AddCircle(lamp, map.LampRadius);

            if (map.Props != null)
                foreach (var p in map.Props)
                    if (p != null && p.BlocksMovement)
                        AddCircle(p.Pos + p.CollisionOffset, p.CollisionRadius);
        }

        private void AddBox(Box box)
        {
            float m = MaxPad * box.PadScale;
            Rect b = box.Bounds;
            Add(_boxes, box, b.xMin - m, b.yMin - m, b.xMax + m, b.yMax + m);
        }

        private void AddCircle(Vector2 center, float radius)
        {
            float m = radius + MaxPad * RoundPadScale;
            Add(_circles, new Circle(center, radius), center.x - m, center.y - m, center.x + m, center.y + m);
        }

        private static void Add<T>(List<T>[] cells, T item, float left, float bottom, float right, float top)
        {
            int x0 = Mathf.Max(0, Mathf.FloorToInt(left / CellSize));
            int x1 = Mathf.Min(Columns - 1, Mathf.FloorToInt(right / CellSize));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(bottom / CellSize));
            int y1 = Mathf.Min(Rows - 1, Mathf.FloorToInt(top / CellSize));
            for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                int i = y * Columns + x;
                if (cells[i] == null) cells[i] = new List<T>(2);
                cells[i].Add(item);
            }
        }

        // Les bords de carte et la plage de pad sont controles par IsPointBlocked.
        // On garde les comparaisons strictes et la meme distance que le parcours integral.
        public bool IsBlocked(float x, float y, float pad)
        {
            int i = (int)(y / CellSize) * Columns + (int)(x / CellSize);
            List<Box> boxes = _boxes[i];
            if (boxes != null)
            {
                for (int n = 0; n < boxes.Count; n++)
                {
                    Box box = boxes[n];
                    // Ne pas stocker le sommet rogne dans un float intermediaire.
                    // Cet arrondi changerait le test strict sur les bords des balustrades.
                    Rect b = box.Bounds;
                    if (x > b.xMin - pad * box.PadScale && x < b.xMax + pad * box.PadScale &&
                        y > b.yMin - pad * box.PadScale && y < b.yMax - box.TopTrim + pad * box.PadScale)
                        return true;
                }
            }

            List<Circle> circles = _circles[i];
            if (circles == null) return false;
            Vector2 point = new Vector2(x, y);
            for (int n = 0; n < circles.Count; n++)
            {
                Circle circle = circles[n];
                if (Vector2.Distance(point, circle.Center) < circle.Radius + pad * RoundPadScale)
                    return true;
            }
            return false;
        }
    }
}
