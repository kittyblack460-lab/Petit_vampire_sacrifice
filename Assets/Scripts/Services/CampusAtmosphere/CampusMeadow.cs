using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>Quelqu'un qui marche : place de ses pieds, et qui il est.</summary>
    internal struct DecorMover
    {
        public Vector2 Pos;
        public bool IsVampire; // toujours le premier de la liste
        public bool IsEnemy;
    }

    /// <summary>
    /// Herbe et fleurs de la map v2 : elles se couchent sous les pas puis se redressent en se balancant.
    /// La pose de chaque touffe passe par la couleur de son SpriteRenderer (blanc = droite), lue par CampusWind.shader :
    /// les touffes restent donc dans le meme lot de dessin. Retient aussi les arbres, pour les feuilles du dash.
    /// </summary>
    internal static class CampusMeadow
    {
        private const float ReachX = 0.78f, ReachY = 0.46f; // empreinte d'un marcheur, vue legerement plongeante
        private const float PressStiff = 260f, PressDamp = 26f;
        private const float RiseStiff = 46f, RiseDamp = 4.4f; // deux ou trois balancements avant de se calmer
        private const float FlatStiff = 30f, FlatDamp = 9f;
        private const float HoldTime = 0.45f;

        private struct Tuft
        {
            public SpriteRenderer Sr;
            public Vector2 Pos;
            public float Bend, BendVel; // -1 couchee a gauche, 1 a droite
            public float Flat, FlatVel; // 0 droite, 1 au sol
            public float Hold;
            public float Side;
            public bool Moving;
        }

        internal struct TreeSpot
        {
            public Vector2 Pos;
            public int Leaf; // groupe d'images de la planche feuille
        }

        private static readonly List<Tuft> Tufts = new List<Tuft>(192);
        internal static readonly List<TreeSpot> Trees = new List<TreeSpot>(32);

        internal static bool Bends(string asset) => asset == "touffe_herbe" || asset == "fleurs_nuit";

        /// <summary>Appele par CampusWind.Apply : tout ce qui a le vent est connu ici.</summary>
        internal static void Register(SpriteRenderer sr, string asset)
        {
            Vector3 p = sr.transform.position;
            if (Bends(asset))
            {
                Tufts.Add(new Tuft { Sr = sr, Pos = p });
                return;
            }
            int leaf = LeafOf(asset);
            if (leaf >= 0) Trees.Add(new TreeSpot { Pos = p, Leaf = leaf });
        }

        private static int LeafOf(string asset)
        {
            switch (asset)
            {
                case "sakura_grand":
                case "sakura_pleureur": return 0;
                case "cypres": return 1;
                case "erable_sang": return 2;
                case "saule_lune": return 3;
                case "pin_nocturne": return 4;
                default: return -1;
            }
        }

        internal static void Clear()
        {
            Tufts.Clear();
            Trees.Clear();
        }

        /// <summary>Nouvelle run : toutes les touffes droites.</summary>
        internal static void Rest()
        {
            for (int i = 0; i < Tufts.Count; i++)
            {
                Tuft t = Tufts[i];
                if (!t.Moving) continue;
                if (t.Sr != null) t.Sr.color = Color.white;
                Tufts[i] = new Tuft { Sr = t.Sr, Pos = t.Pos };
            }
        }

        internal static void Tick(float dt, Vector2 camera, Vector2 half, DecorMover[] movers, int moverCount)
        {
            if (Tufts.Count == 0) return;
            if (CrimsonVfxSettings.VfxLevel <= CrimsonVfxSettings.LevelOff)
            {
                Rest();
                return;
            }
            dt = Mathf.Min(dt, 0.05f);
            for (int i = 0; i < Tufts.Count; i++)
            {
                Tuft t = Tufts[i];
                bool near = Mathf.Abs(t.Pos.x - camera.x) < half.x + 1.5f && Mathf.Abs(t.Pos.y - camera.y) < half.y + 1.5f;
                float press = near ? FindPress(ref t, movers, moverCount) : 0f;
                if (press <= 0f && !t.Moving) continue;
                if (t.Sr == null) continue;

                if (press > 0f) t.Hold = HoldTime;
                else t.Hold -= dt;
                bool held = t.Hold > 0f;
                float level = press > 0f ? press : Mathf.Max(0f, t.Flat);
                // Deux petits pas : le ressort reste stable a 30 images par seconde
                for (int s = 0; s < 2; s++)
                {
                    float h = dt * 0.5f;
                    float bendGoal = held ? t.Side * level : 0f;
                    t.BendVel += ((bendGoal - t.Bend) * (held ? PressStiff : RiseStiff) - t.BendVel * (held ? PressDamp : RiseDamp)) * h;
                    t.Bend = Mathf.Clamp(t.Bend + t.BendVel * h, -1f, 1f);
                    float flatGoal = held ? level : 0f;
                    t.FlatVel += ((flatGoal - t.Flat) * (held ? PressStiff : FlatStiff) - t.FlatVel * (held ? PressDamp : FlatDamp)) * h;
                    t.Flat = Mathf.Clamp01(t.Flat + t.FlatVel * h);
                }
                t.Moving = held || Mathf.Abs(t.Bend) > 0.015f || Mathf.Abs(t.BendVel) > 0.05f || t.Flat > 0.015f;
                if (!t.Moving) t = new Tuft { Sr = t.Sr, Pos = t.Pos };
                t.Sr.color = Pose(t.Bend, t.Flat);
                Tufts[i] = t;
            }
        }

        private static float FindPress(ref Tuft t, DecorMover[] movers, int count)
        {
            float best = 0f;
            float side = 0f;
            for (int m = 0; m < count; m++)
            {
                float dx = (t.Pos.x - movers[m].Pos.x) / ReachX;
                float dy = (t.Pos.y - movers[m].Pos.y) / ReachY;
                float d = dx * dx + dy * dy;
                if (d >= 1f) continue;
                float press = Mathf.Clamp01((1f - d) * 2.2f);
                if (press <= best) continue;
                best = press;
                side = dx >= 0f ? 1f : -1f;
            }
            // Couchee du cote oppose au marcheur ; une touffe deja couchee ne change pas de cote sous le pied
            if (best > 0f && (t.Hold <= 0f || t.Side == 0f)) t.Side = side;
            return best;
        }

        // Rouge = penchee a droite, vert = a gauche, bleu = ecrasee ; Unity convertit la couleur en lineaire, on l'anticipe
        private static Color Pose(float bend, float flat)
        {
            Color c = new Color(1f - Mathf.Max(0f, bend), 1f - Mathf.Max(0f, -bend), 1f - flat, 1f);
            return QualitySettings.activeColorSpace == ColorSpace.Linear ? c.gamma : c;
        }
    }
}
