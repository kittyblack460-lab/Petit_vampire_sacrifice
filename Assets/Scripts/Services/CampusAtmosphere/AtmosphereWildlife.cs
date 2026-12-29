using System.Collections.Generic;
using UnityEngine;
using URandom = UnityEngine.Random;

namespace CrimsonCampus
{
    /// <summary>
    /// Petite vie du campus v2, images Blender : corbeaux qui s'envolent quand le joueur approche, papillons de nuit
    /// autour des lampes, feux follets craintifs, reflets de lune sur les flaques.
    /// Purement decoratif : aucune collision, tout passe derriere ou devant les personnages selon sa position.
    /// </summary>
    internal sealed class AtmosphereWildlife
    {
        // ---- Reglages ---------------------------------------------------------------------------------
        private const float CrowAlarmRadius = 3.6f;
        private const float CrowPanicRadius = 5f;   // un envol entraine les voisins
        private const float CrowReturnRadius = 9f;  // pas de retour tant que le joueur est la
        private const float CrowScale = 0.92f;
        private const int CrowFlightOrder = 4230;   // sous la couche de lumiere
        private const float MothScale = 0.62f;
        private const float WispScale = 0.80f;
        private const float WispShyNear = 1.6f, WispShyFar = 4.2f;
        private const float GlintAlpha = 0.60f;
        private const int GlintOrder = -9982;       // juste au-dessus des flaques (-9983)
        private const float LampFlame = 2.15f;

        private struct Perch
        {
            public Vector2 Pos;  // pied au sol, donne l'ordre d'affichage
            public float Lift;   // hauteur du perchoir
            public Perch(float x, float y, float lift = 0f)
            {
                Pos = new Vector2(x, y);
                Lift = lift;
            }
        }

        // Peu nombreux et toujours poses sur quelque chose : la moitie au cimetiere, les autres un par un sur le campus
        private static readonly Perch[] Perches =
        {
            // Cimetiere : faitage de la crypte, arbre mort, grille ouest, terre
            new Perch(9.05f, 29.3f, 3.80f), new Perch(11.0f, 29.3f, 3.80f), new Perch(6.10f, 32.0f, 2.72f),
            new Perch(0.80f, 26.9f, 0.20f), new Perch(12.9f, 24.3f), new Perch(8.0f, 26.4f),
            // Portail sud, lampadaires
            new Perch(48.96f, 1.6f, 3.95f), new Perch(54.98f, 1.6f, 3.95f), new Perch(47.59f, 17.32f, 3.12f), new Perch(27.49f, 40.77f, 3.12f)
        };
        private const int FlapFirst = 9, FlapCount = 6, BrakeFrame = 15, CrouchFrame = 6;
        internal AtmosphereLeafWake Leaves; // recoit la plume perdue a l'envol

        private static readonly Vector2[] WispSites =
        {
            new Vector2(8.4f, 27.8f), new Vector2(13.6f, 31.2f), new Vector2(5.8f, 33.0f), new Vector2(17.4f, 27.2f),
            new Vector2(93.6f, 43.6f), new Vector2(88.2f, 47.4f)
        };
        // Lumiere emissive des feux follets : elle teinte le sol et accroche son relief (CampusLightLayer.Relief).
        // Composante negative : couleur retiree au decor, voir CampusLightLayer.Power
        private static readonly Color WispLight = new Color(-0.30f, 0.46f, 1.05f, 1f);
        private static readonly Color WispBloodLight = new Color(0.62f, -0.30f, 0.72f, 1f);
        private const float WispLightX = 3.7f, WispLightY = 2.8f, WispLightPower = 1.50f;
        private const float WispCoreGlow = 0.55f; // eclat ajoute a la flamme elle-meme
        private static readonly Color WispBloodTint = new Color(1.00f, 0.52f, 0.72f, 1f);
        private static readonly Color GlintMoon = new Color(0.72f, 0.86f, 1.00f, 1f);
        private static readonly Color GlintBlood = new Color(1.00f, 0.34f, 0.42f, 1f);

        private enum CrowState { Perched, Fleeing, Away, Returning }

        private sealed class Crow
        {
            public Perch Home;
            public SpriteRenderer Sr;
            public Transform Tr;
            public SpriteRenderer Shadow;
            public CrowState State;
            public float Timer, Alarm, FlapPhase;
            public Vector2 Pos, Vel, From, Cruise;
            public int Frame;
            public bool Peck;
        }

        private sealed class Moth
        {
            public SpriteRenderer Sr;
            public Transform Tr;
            public Vector2 Flame;
            public float Phase, Speed, Rx, Ry, Flap;
        }

        private sealed class Wisp
        {
            public SpriteRenderer Sr;
            public SpriteRenderer Core; // meme image en additif, null sans le shader emissif
            public Transform Tr;
            public Vector2 Home, Ground;
            public float Phase, Alpha, Glow;
        }

        private readonly List<Crow> _crows = new List<Crow>(16);
        private readonly List<Moth> _moths = new List<Moth>(AtmosphereLimits.MaxMoths);
        private readonly List<Wisp> _wisps = new List<Wisp>(8);
        private readonly List<PuddleAnchor> _puddles = new List<PuddleAnchor>(32);
        private readonly AtmosphereQuadBatch _glints = new AtmosphereQuadBatch();
        private Sprite[] _crowFrames, _mothFrames, _wispFrames;
        private Transform _root;
        private Vector2 _player = new Vector2(-1000f, -1000f);
        private int _mothCount;
        private bool _enabled;
        private bool _shown;
        private float _time, _wispBlood;

        public void SetEnabled(bool enabled, Transform host)
        {
            _enabled = enabled;
            if (!enabled)
            {
                Show(false);
                return;
            }
            if (_root == null)
            {
                GameObject go = new GameObject("AtmosphereWildlife");
                go.transform.SetParent(host, false);
                _root = go.transform;
                SpawnCrows();
                SpawnWisps();
                _mothFrames = EnvArtV2.GetFrames("papillon_nuit");
                _glints.Create(host, "WaterGlints", "reflet_eau", AtmosphereLimits.MaxWaterGlints * 2, GlintOrder, true, true);
            }
            for (int i = 0; i < _crows.Count; i++) Settle(_crows[i]);
            Show(true);
        }

        /// <summary>Nouvelle run : tous les corbeaux a leur perchoir.</summary>
        public void Rest()
        {
            if (!_enabled) return;
            for (int i = 0; i < _crows.Count; i++) Settle(_crows[i]);
        }

        /// <summary>La map se reconstruit : lampes et flaques vont etre declarees a nouveau.</summary>
        public void PrepareWorldRebuild()
        {
            _puddles.Clear();
            _mothCount = 0;
            for (int i = 0; i < _moths.Count; i++)
                if (_moths[i].Sr != null) _moths[i].Sr.enabled = false;
        }

        public void SetPlayer(Vector2 feet)
        {
            _player = feet;
        }

        public void RegisterPuddle(in PuddleAnchor anchor)
        {
            if (_enabled && !anchor.IsLargeWater && _puddles.Count < AtmosphereLimits.MaxWaterGlints) _puddles.Add(anchor);
        }

        public void RegisterLamp(Vector2 foot)
        {
            if (!_enabled || _mothFrames == null) return;
            // Deux papillons sur une lampe, un sur la suivante
            int count = (_mothCount & 1) == 0 ? 2 : 1;
            for (int i = 0; i < count && _mothCount < AtmosphereLimits.MaxMoths; i++)
            {
                if (_mothCount == _moths.Count)
                {
                    SpriteRenderer sr = CreateRenderer("Moth", _mothFrames[0], 0);
                    _moths.Add(new Moth { Sr = sr, Tr = sr.transform });
                }
                Moth m = _moths[_mothCount++];
                m.Flame = foot + new Vector2(0f, LampFlame);
                m.Phase = URandom.Range(0f, 6.28f);
                m.Speed = URandom.Range(1.3f, 2.2f) * (URandom.value < 0.5f ? -1f : 1f);
                m.Rx = URandom.Range(0.50f, 0.95f);
                m.Ry = URandom.Range(0.32f, 0.62f);
                m.Flap = URandom.Range(11f, 15f);
                m.Sr.sortingOrder = Order(foot.y) + 90;
                m.Sr.enabled = true;
            }
        }

        public void Tick(float dt, Vector2 camera, Vector2 viewHalf, float bloodBlend, float rain)
        {
            if (!_enabled || _root == null) return;
            bool show = CrimsonVfxSettings.VfxLevel > CrimsonVfxSettings.LevelOff;
            if (show != _shown) Show(show);
            if (!show) return;

            dt = Mathf.Clamp(dt, 0f, 0.1f);
            _time += dt;
            for (int i = 0; i < _crows.Count; i++) UpdateCrow(_crows[i], dt);
            UpdateMoths(camera, viewHalf, rain);
            UpdateWisps(dt, camera, viewHalf, bloodBlend);
            DrawGlints(camera, viewHalf, bloodBlend, rain);
        }

        // =====================================================================
        // CORBEAUX : images 0-5 pose (repos, picore, croasse, s'ebroue, regarde derriere, nous regarde), 6-8 envol, 9-14 vol, 15 freine
        // =====================================================================
        private void SpawnCrows()
        {
            _crowFrames = EnvArtV2.GetFrames("corbeau");
            if (_crowFrames == null || _crowFrames.Length < 16) return;
            for (int i = 0; i < Perches.Length; i++)
            {
                SpriteRenderer sr = CreateRenderer("Crow", _crowFrames[0], 0);
                sr.transform.localScale = new Vector3(CrowScale, CrowScale, 1f);
                Crow c = new Crow { Home = Perches[i], Sr = sr, Tr = sr.transform };
                if (c.Home.Lift <= 0f)
                {
                    c.Tr.position = new Vector3(c.Home.Pos.x, c.Home.Pos.y, 0f);
                    c.Shadow = CampusGroundShadows.Attach(c.Tr, 0.55f, 0.45f, 0.8f);
                }
                _crows.Add(c);
            }
        }

        private void Settle(Crow c)
        {
            c.State = CrowState.Perched;
            c.Alarm = 0f;
            c.Timer = URandom.Range(0.3f, 2.4f);
            c.Pos = c.Home.Pos + new Vector2(0f, c.Home.Lift);
            c.Tr.position = new Vector3(c.Pos.x, c.Pos.y, 0f);
            c.Tr.rotation = Quaternion.identity;
            c.Sr.sortingOrder = Order(c.Home.Pos.y) + 4;
            c.Sr.enabled = true;
            c.Sr.color = Color.white;
            c.Sr.flipX = URandom.value < 0.5f;
            if (c.Shadow != null) c.Shadow.enabled = true;
            SetFrame(c, 0);
        }

        private void UpdateCrow(Crow c, float dt)
        {
            switch (c.State)
            {
                case CrowState.Perched:
                    if (c.Alarm > 0f)
                    {
                        c.Alarm -= dt;
                        if (c.Alarm <= 0f) TakeOff(c);
                        return;
                    }
                    if ((c.Home.Pos - _player).sqrMagnitude < CrowAlarmRadius * CrowAlarmRadius)
                    {
                        TakeOff(c);
                        AlarmNeighbours(c);
                        return;
                    }
                    c.Timer -= dt;
                    if (c.Timer <= 0f) NextIdle(c);
                    return;

                case CrowState.Fleeing:
                    c.Timer += dt;
                    // Grand coup d'ailes vers le haut, puis il file en s'inclinant vers le large
                    c.Vel = Vector2.MoveTowards(c.Vel, c.Cruise, dt * 9f);
                    c.Pos += c.Vel * dt;
                    c.Tr.position = new Vector3(c.Pos.x, c.Pos.y, 0f);
                    SetFrame(c, c.Timer < 0.27f ? CrouchFrame + (int)(c.Timer / 0.09f) : FlightFrame(c));
                    c.Sr.color = new Color(1f, 1f, 1f, Mathf.Clamp01((3.4f - c.Timer) / 0.8f));
                    if (c.Timer < 3.4f) return;
                    c.State = CrowState.Away;
                    c.Timer = URandom.Range(12f, 22f);
                    c.Sr.enabled = false;
                    return;

                case CrowState.Away:
                    c.Timer -= dt;
                    if (c.Timer > 0f || (c.Home.Pos - _player).sqrMagnitude < CrowReturnRadius * CrowReturnRadius) return;
                    c.State = CrowState.Returning;
                    c.Timer = 0f;
                    float side = URandom.value < 0.5f ? -1f : 1f;
                    c.From = c.Home.Pos + new Vector2(side * 14f, c.Home.Lift + 9f);
                    c.Sr.flipX = side > 0f;
                    c.Sr.enabled = true;
                    return;

                default:
                    c.Timer += dt;
                    float t = Mathf.Clamp01(c.Timer / 2.6f);
                    float ease = 1f - (1f - t) * (1f - t);
                    Vector2 to = c.Home.Pos + new Vector2(0f, c.Home.Lift);
                    c.Pos = Vector2.Lerp(c.From, to, ease) + new Vector2(0f, Mathf.Sin(t * Mathf.PI) * -0.8f);
                    c.Tr.position = new Vector3(c.Pos.x, c.Pos.y, 0f);
                    c.Sr.color = new Color(1f, 1f, 1f, Mathf.Clamp01(t * 4f));
                    SetFrame(c, t > 0.97f ? CrouchFrame : t > 0.86f ? BrakeFrame : FlightFrame(c));
                    if (t >= 1f) Settle(c);
                    return;
            }
        }

        private void NextIdle(Crow c)
        {
            if (c.Peck && c.Frame == 0)
            {
                SetFrame(c, 1);
                c.Timer = 0.14f;
                c.Peck = URandom.value < 0.6f;
                return;
            }
            if (c.Frame != 0)
            {
                SetFrame(c, 0);
                c.Timer = c.Peck ? 0.16f : URandom.Range(0.9f, 3.4f);
                return;
            }
            float roll = URandom.value;
            if (roll < 0.40f && c.Home.Lift <= 0f)
            {
                c.Peck = true; // picore deux ou trois fois
                c.Timer = 0.02f;
            }
            else if (roll < 0.70f)
            {
                SetFrame(c, roll < 0.50f ? 2 : roll < 0.62f ? 4 : 5);
                c.Timer = URandom.Range(0.45f, 1.1f);
            }
            else if (roll < 0.84f)
            {
                SetFrame(c, 3);
                c.Timer = URandom.Range(0.18f, 0.32f);
            }
            else
            {
                c.Sr.flipX = !c.Sr.flipX;
                c.Timer = URandom.Range(0.8f, 2.2f);
            }
        }

        private void TakeOff(Crow c)
        {
            Vector2 away = c.Home.Pos - _player;
            float side = Mathf.Abs(away.x) > 0.1f ? Mathf.Sign(away.x) : (URandom.value < 0.5f ? -1f : 1f);
            c.State = CrowState.Fleeing;
            c.Timer = 0f;
            c.Peck = false;
            c.FlapPhase = URandom.value * 4f;
            c.Vel = new Vector2(side * URandom.Range(0.5f, 0.9f), URandom.Range(1.3f, 1.8f)) * 1.9f;
            c.Cruise = new Vector2(side * URandom.Range(0.75f, 1.2f), URandom.Range(0.45f, 0.95f)).normalized * URandom.Range(6.8f, 8.6f);
            if (Leaves != null && URandom.value < 0.7f)
                Leaves.DropFeather(c.Home.Pos + new Vector2(-side * 0.15f, 0f), c.Home.Lift + 0.35f, new Vector2(-side * 0.6f, 0f));
            c.Sr.flipX = side < 0f; // l'image regarde a droite
            c.Sr.sortingOrder = CrowFlightOrder;
            if (c.Shadow != null) c.Shadow.enabled = false;
        }

        private void AlarmNeighbours(Crow source)
        {
            for (int i = 0; i < _crows.Count; i++)
            {
                Crow c = _crows[i];
                if (c == source || c.State != CrowState.Perched || c.Alarm > 0f) continue;
                if ((c.Home.Pos - source.Home.Pos).sqrMagnitude < CrowPanicRadius * CrowPanicRadius) c.Alarm = URandom.Range(0.10f, 0.30f) + 0.09f * (c.Home.Pos - source.Home.Pos).magnitude;
            }
        }

        private int FlightFrame(Crow c) => FlapFirst + (int)Mathf.Repeat(_time * 14f + c.FlapPhase, FlapCount) % FlapCount;

        private void SetFrame(Crow c, int frame)
        {
            if (c.Frame == frame) return;
            c.Frame = frame;
            c.Sr.sprite = _crowFrames[Mathf.Clamp(frame, 0, _crowFrames.Length - 1)];
        }

        // =====================================================================
        // PAPILLONS DE NUIT
        // =====================================================================
        private void UpdateMoths(Vector2 camera, Vector2 viewHalf, float rain)
        {
            // Sous une vraie averse ils se cachent
            float alpha = 0.95f * (1f - Mathf.InverseLerp(0.40f, 0.62f, rain));
            for (int i = 0; i < _mothCount; i++)
            {
                Moth m = _moths[i];
                bool visible = alpha > 0.02f && InView(m.Flame, camera, viewHalf, 1.5f);
                if (m.Sr.enabled != visible) m.Sr.enabled = visible;
                if (!visible) continue;
                float t = _time * m.Speed + m.Phase;
                // Boucles irregulieres avec de brusques approches de la flamme
                float reach = 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(t * 0.37f + m.Phase));
                float x = m.Flame.x + (Mathf.Cos(t) * m.Rx + Mathf.Sin(t * 2.7f) * 0.16f) * reach;
                float y = m.Flame.y + (Mathf.Sin(t * 1.31f) * m.Ry + Mathf.Cos(t * 3.1f) * 0.12f) * reach;
                m.Tr.position = new Vector3(x, y, 0f);
                m.Tr.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 1.7f) * 40f);
                m.Tr.localScale = new Vector3(MothScale, MothScale, 1f);
                m.Sr.sprite = _mothFrames[(int)Mathf.Repeat(_time * m.Flap + m.Phase, _mothFrames.Length) % _mothFrames.Length];
                m.Sr.color = new Color(1f, 1f, 1f, alpha);
            }
        }

        // =====================================================================
        // FEUX FOLLETS
        // =====================================================================
        private void SpawnWisps()
        {
            _wispFrames = EnvArtV2.GetFrames("feu_follet");
            if (_wispFrames == null) return;
            for (int i = 0; i < WispSites.Length; i++)
            {
                SpriteRenderer sr = CreateRenderer("WillOWisp", _wispFrames[0], 0);
                sr.transform.localScale = new Vector3(WispScale, WispScale, 1f);
                Wisp w = new Wisp { Sr = sr, Tr = sr.transform, Home = WispSites[i], Phase = i * 2.4f };
                Material emissive = CrimsonHdrMaterials.AdditiveGlow;
                if (emissive != null)
                {
                    w.Core = CreateRenderer("WillOWispCore", _wispFrames[0], 0);
                    w.Core.transform.SetParent(sr.transform, false);
                    w.Core.sharedMaterial = emissive;
                }
                _wisps.Add(w);
            }
        }

        private void UpdateWisps(float dt, Vector2 camera, Vector2 viewHalf, float bloodBlend)
        {
            _wispBlood = bloodBlend;
            for (int i = 0; i < _wisps.Count; i++)
            {
                Wisp w = _wisps[i];
                bool visible = InView(w.Home, camera, viewHalf, 4f);
                if (w.Sr.enabled != visible)
                {
                    w.Sr.enabled = visible;
                    if (w.Core != null) w.Core.enabled = visible;
                }
                w.Glow = 0f;
                if (!visible) continue;
                float t = _time * 0.42f + w.Phase;
                Vector2 ground = w.Home + new Vector2(Mathf.Sin(t) * 1.7f + Mathf.Sin(t * 2.3f) * 0.4f, Mathf.Sin(t * 1.4f + 0.8f) * 0.9f);
                float lift = 0.85f + 0.16f * Mathf.Sin(_time * 1.9f + w.Phase);
                // Craintif : il s'efface quand on s'approche, et reparait plus tard
                float shy = Mathf.InverseLerp(WispShyNear, WispShyFar, (ground - _player).magnitude);
                w.Alpha = Mathf.MoveTowards(w.Alpha, shy, dt * (shy < w.Alpha ? 2.4f : 0.5f));
                float glow = w.Alpha * (0.84f + 0.16f * Mathf.Sin(_time * 2.7f + w.Phase * 3f));
                w.Tr.position = new Vector3(ground.x, ground.y + lift, 0f);
                w.Sr.sortingOrder = Order(ground.y) + 6;
                int frame = (int)Mathf.Repeat(_time * 8f + w.Phase, _wispFrames.Length) % _wispFrames.Length;
                w.Sr.sprite = _wispFrames[frame];
                Color c = Color.Lerp(Color.white, WispBloodTint, bloodBlend);
                w.Sr.color = new Color(c.r, c.g, c.b, glow);
                w.Ground = ground;
                w.Glow = glow;
                if (w.Core == null) continue;
                w.Core.sprite = w.Sr.sprite;
                w.Core.sortingOrder = w.Sr.sortingOrder + 1;
                w.Core.color = new Color(c.r, c.g, c.b, glow * WispCoreGlow);
            }
        }

        /// <summary>Declare les feux follets visibles parmi les lumieres emissives. Apres ClearPowerLights, a chaque image.</summary>
        public void AddWispLights(CampusLightLayer light)
        {
            if (!_shown) return;
            Color c = Color.Lerp(WispLight, WispBloodLight, _wispBlood);
            for (int i = 0; i < _wisps.Count; i++)
            {
                Wisp w = _wisps[i];
                if (w.Glow > 0f) light.AddPowerLight(w.Ground + new Vector2(0f, 0.35f), WispLightX, WispLightY, c, WispLightPower * w.Glow);
            }
        }

        // =====================================================================
        // REFLETS SUR LES FLAQUES
        // =====================================================================
        private void DrawGlints(Vector2 camera, Vector2 viewHalf, float bloodBlend, float rain)
        {
            if (!_glints.Ready) return;
            _glints.Begin();
            Color tint = Color.Lerp(GlintMoon, GlintBlood, bloodBlend);
            float strength = GlintAlpha * Mathf.Lerp(1f, 0.45f, rain);
            for (int i = 0; i < _puddles.Count; i++)
            {
                PuddleAnchor p = _puddles[i];
                if (!InView(p.Pos, camera, viewHalf, 1.5f)) continue;
                // 4 images en fondu croise : l'eau glisse, elle ne saute pas
                float t = _time * 1.5f + i * 1.7f;
                int frame = (int)Mathf.Repeat(t, 4f) % 4;
                float mix = t - Mathf.Floor(t);
                float cloud = 0.55f + 0.45f * Mathf.PerlinNoise(p.Pos.x * 0.035f + _time * 0.030f, p.Pos.y * 0.035f + 7.3f);
                float w = p.RadiusX * 2.45f; // la case fait 112 px, le reflet 78
                float h = p.RadiusY * 3.60f;
                _glints.Add(frame, p.Pos.x, p.Pos.y, w, h, AtmosphereQuadBatch.Tint(tint, strength * cloud * (1f - mix)));
                _glints.Add((frame + 1) % 4, p.Pos.x, p.Pos.y, w, h, AtmosphereQuadBatch.Tint(tint, strength * cloud * mix));
            }
            _glints.End();
        }

        // =====================================================================
        // OUTILS
        // =====================================================================
        private SpriteRenderer CreateRenderer(string name, Sprite sprite, int order)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(_root, false);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = order;
            return sr;
        }

        private static int Order(float y) => Mathf.RoundToInt(-y * 100f);

        private static bool InView(Vector2 p, Vector2 camera, Vector2 half, float margin)
        {
            return Mathf.Abs(p.x - camera.x) < half.x + margin && Mathf.Abs(p.y - camera.y) < half.y + margin;
        }

        private void Show(bool show)
        {
            _shown = show;
            if (_root != null) _root.gameObject.SetActive(show);
            if (!show) _glints.Hide();
        }

        public void Dispose()
        {
            _enabled = false;
            _glints.Dispose();
        }
    }
}
