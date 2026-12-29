using UnityEngine;
using URandom = UnityEngine.Random;

namespace CrimsonCampus
{
    /// <summary>
    /// Feuilles et petales souleves par le dash au pied des arbres, et plume perdue par un corbeau. Chaque arbre donne
    /// ses propres feuilles ; loin des arbres, rien. Elles montent, tournoient, retombent, restent un instant au sol
    /// et s'effacent. Deux lots de dessin, tableau fixe.
    /// </summary>
    internal sealed class AtmosphereLeafWake
    {
        internal const int Feather = 5;
        private const int Max = 96;
        private const int FramesPerLeaf = 6;
        private const float TreeReach = 5.6f;
        private const float Step = 0.32f;
        private const float Size = 24f / EnvArtV2.Ppu;
        private const int AirOrder = 4224;   // sous la couche de lumiere, comme les petales
        private const int GroundOrder = -9980;
        private const float Gravity = 7.5f;
        private const float FallSpeed = 1.05f;

        private struct Leaf
        {
            public Vector2 Ground;  // place au sol
            public Vector2 Vel;
            public float Z, Vz;     // hauteur au-dessus du sol
            public float Angle, Spin, Tumble, Phase, Scale;
            public float Rest;      // temps au sol restant ; negatif = pas encore posee
            public int Kind;
        }

        private readonly Leaf[] _leaves = new Leaf[Max];
        private readonly AtmosphereQuadBatch _air = new AtmosphereQuadBatch();
        private readonly AtmosphereQuadBatch _ground = new AtmosphereQuadBatch();
        private int _count;
        private float _time;
        private bool _dashing;
        private Vector2 _lastPos;
        private float _walked;
        private int _shaken = -1; // arbre deja secoue pendant ce dash

        /// <summary>A chaque image d'un dash ; EndDash quand il est fini.</summary>
        public void StirDash(Vector2 pos, Vector2 dir)
        {
            if (!_dashing)
            {
                _dashing = true;
                _lastPos = pos;
                _walked = Step;
                _shaken = -1;
            }
            _walked += (pos - _lastPos).magnitude;
            while (_walked >= Step)
            {
                _walked -= Step;
                Emit(pos - dir * _walked, dir);
            }
            _lastPos = pos;
        }

        public void EndDash() => _dashing = false;

        private void Emit(Vector2 pos, Vector2 dir)
        {
            int tree = -1;
            float best = TreeReach;
            for (int i = 0; i < CampusMeadow.Trees.Count; i++)
            {
                float d = Vector2.Distance(CampusMeadow.Trees[i].Pos, pos);
                if (d >= best) continue;
                best = d;
                tree = i;
            }
            if (tree < 0) return;
            CampusMeadow.TreeSpot spot = CampusMeadow.Trees[tree];
            float near = 1f - best / TreeReach;
            Vector2 side = new Vector2(-dir.y, dir.x);
            int n = CrimsonVfxSettings.ScaleCount(Mathf.RoundToInt(1.4f + 3.2f * near));
            for (int i = 0; i < n; i++)
            {
                float across = URandom.Range(-1f, 1f);
                Leaf l = NewLeaf(spot.Leaf);
                l.Ground = pos + side * (across * 0.75f) - dir * URandom.Range(0f, 0.5f);
                l.Vel = dir * URandom.Range(2.2f, 5.6f) + side * (across * URandom.Range(1.2f, 2.8f));
                l.Z = URandom.Range(0.05f, 0.35f);
                l.Vz = URandom.Range(2.4f, 5.0f);
                Add(l);
            }
            if (tree == _shaken || best > 3.6f) return;
            _shaken = tree;
            int fall = CrimsonVfxSettings.ScaleCount(12);
            for (int i = 0; i < fall; i++)
            {
                Leaf l = NewLeaf(spot.Leaf);
                l.Ground = spot.Pos + new Vector2(URandom.Range(-1.9f, 1.9f), URandom.Range(-0.7f, 0.5f));
                l.Vel = dir * URandom.Range(0.3f, 1.4f);
                l.Z = URandom.Range(2.4f, 4.4f);
                l.Vz = URandom.Range(-0.4f, 0.8f);
                Add(l);
            }
        }

        public void DropFeather(Vector2 ground, float height, Vector2 vel)
        {
            Leaf l = NewLeaf(Feather);
            l.Ground = ground;
            l.Z = height;
            l.Vel = vel;
            l.Vz = 0.6f;
            l.Spin *= 0.4f;
            Add(l);
        }

        private static Leaf NewLeaf(int kind)
        {
            return new Leaf
            {
                Kind = kind,
                Angle = URandom.Range(0f, 6.28f),
                Spin = URandom.Range(-5f, 5f),
                Tumble = URandom.Range(8f, 15f),
                Phase = URandom.Range(0f, 6.28f),
                Scale = URandom.Range(0.85f, 1.15f),
                Rest = -1f
            };
        }

        private void Add(in Leaf l)
        {
            if (_count < Max) _leaves[_count++] = l;
        }

        public void Tick(float dt, Transform host, Vector2 camera, Vector2 half, Vector2 vampire, float bloodMoon)
        {
            if (_count == 0 && !_air.Ready) return;
            if (!_air.Ready && !(_air.Create(host, "LeafWakeAir", "feuille", Max, AirOrder, false, false)
                && _ground.Create(host, "LeafWakeGround", "feuille", Max, GroundOrder, false, false)))
            {
                _count = 0;
                return;
            }
            dt = Mathf.Min(dt, 0.05f);
            _time += dt;
            _air.Begin();
            _ground.Begin();
            Color tint = Color.Lerp(Color.white, new Color(1f, 0.74f, 0.80f), bloodMoon);
            for (int i = _count - 1; i >= 0; i--)
            {
                Leaf l = _leaves[i];
                if (l.Rest < 0f) Fly(ref l, dt);
                else l.Rest = Mathf.Max(0f, l.Rest - dt);
                bool gone = (l.Rest >= 0f && l.Rest < 0.02f)
                    || Mathf.Abs(l.Ground.x - camera.x) > half.x + 6f || Mathf.Abs(l.Ground.y - camera.y) > half.y + 6f;
                if (gone)
                {
                    _leaves[i] = _leaves[--_count];
                    continue;
                }
                _leaves[i] = l;
                bool landed = l.Rest >= 0f;
                int frame = landed ? (int)(l.Phase * 7f) & 1 : (int)Mathf.Repeat(_time * l.Tumble + l.Phase, FramesPerLeaf) % FramesPerLeaf;
                float alpha = landed ? Mathf.Clamp01(l.Rest / 0.7f) * 0.9f : 1f;
                if (!landed)
                {
                    // Jamais une feuille sur son visage
                    Vector2 body = new Vector2(l.Ground.x - vampire.x, (l.Ground.y + l.Z - vampire.y - 0.85f) * 0.75f);
                    alpha = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.65f, 1.15f, body.magnitude));
                    if (alpha < 0.02f) continue;
                }
                (landed ? _ground : _air).Add(l.Kind * FramesPerLeaf + frame, l.Ground.x, l.Ground.y + l.Z, Size * l.Scale, Size * l.Scale,
                    Mathf.Cos(l.Angle), Mathf.Sin(l.Angle), 0.5f, 0.5f, AtmosphereQuadBatch.Tint(tint, alpha), false);
            }
            _air.End();
            _ground.End();
        }

        private void Fly(ref Leaf l, float dt)
        {
            l.Vz = Mathf.Max(l.Vz - Gravity * dt, -FallSpeed);
            l.Vel *= Mathf.Exp(-2.1f * dt);
            float sway = l.Vz < 0f ? 1f : 0.3f; // elle se balance surtout en retombant
            l.Ground.x += (l.Vel.x + Mathf.Sin(_time * 3.4f + l.Phase) * 0.9f * sway + CampusWind.Direction * CampusWind.GustAt(l.Ground) * 0.5f) * dt;
            l.Ground.y += l.Vel.y * dt;
            l.Z += l.Vz * dt;
            l.Angle += l.Spin * dt;
            if (l.Z > 0f) return;
            l.Z = 0f;
            l.Rest = URandom.Range(1.6f, 3.2f);
        }

        public void Clear()
        {
            _count = 0;
            _dashing = false;
            _air.Hide();
            _ground.Hide();
        }

        public void Dispose()
        {
            _air.Dispose();
            _ground.Dispose();
        }
    }
}
