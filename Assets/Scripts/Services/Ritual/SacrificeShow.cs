using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Impact du sacrifice : court noir (autel et corps en silhouette rouge), couronne de sang dessinee,
    /// une seule onde fine au sol, puis pluie de petales de rose qui se posent et s'effacent.
    /// Image seulement, aucune regle de jeu. Objets crees une fois, zero allocation par image.
    /// </summary>
    internal sealed class SacrificeShow
    {
        private const int MaxBursts = 10;
        private const int MaxPetals = 230;
        private const int PrewarmPerTick = 8;
        private const int VeilOrder = 6100; // au-dessus des particules (6000)
        private const int WaveOrder = -9970;
        private const int StainOrder = -9971;
        private const int RestOrder = -9969;
        private const float WaveSeconds = 0.55f;
        private const float StainHold = 3.2f;
        private const float StainFade = 1.6f;
        private const float RestFade = 0.9f;

        private struct Burst
        {
            public SpriteRenderer Sr;
            public Vector2 Pos;
            public int Size;
            public float Age; // negative : attend son tour
            public bool Live;
        }

        private struct Petal
        {
            public SpriteRenderer Sr;
            public Vector2 Pos;   // au sol
            public Vector2 Vel;
            public float Height;
            public float Rise;
            public float Fall;    // vitesse de chute une fois ouvert
            public float SwayAmp;
            public float SwaySpeed;
            public float Phase;
            public float Fps;
            public float Delay;
            public float Rest;    // secondes restantes une fois pose
            public int Shape;
            public bool Front;    // pluie : au-dessus de la couche de lumiere, donc jamais assombrie
            public byte State;    // 0 libre, 1 attend, 2 en l'air, 3 pose
        }

        private readonly Burst[] _bursts = new Burst[MaxBursts];
        private readonly Petal[] _petals = new Petal[MaxPetals];
        private readonly List<SpriteRenderer> _shapes = new List<SpriteRenderer>(48);
        private int _petalPool;
        private int _nextPetal;
        private int _livePetals;
        private int _shapesUsed;
        private int _shapesShown;

        private const int RainOrder = 4300; // couche de lumiere : 4250
        private const float BodiesClearSeconds = 1.0f;
        private const float CalmSeconds = 4.5f;

        private Transform _root;
        private SpriteRenderer _veil;
        private SpriteRenderer _wave;
        private SpriteRenderer _stain;
        private float _veilAlpha;
        private float _waveAge = -1f;
        private float _waveRadius;
        private float _stainAge = -1f;
        private float _calmAge = CalmSeconds;
        private Vector2 _calmCenter;

        /// <summary>Flash retenu pendant le noir, rendu a l'ecran avec le sang.</summary>
        internal float HeldFlash;

        // =====================================================================
        // DECLENCHEMENT
        // =====================================================================

        /// <summary>count etudiantes offertes : chaque palier ajoute des jets et des petales.</summary>
        internal void Play(Transform host, Vector2 center, int count, float waveRadius)
        {
            EnsureRoot(host);
            _calmAge = 0f;
            _calmCenter = center;
            StartWave(center, waveRadius);
            if (!CrimsonVfxSettings.DecorativeFxEnabled) return; // effets desactives : l'onde seule

            int size = count >= 15 ? 2 : count >= 5 ? 1 : 0;
            StartStain(center, size);
            Vector2 heart = center + Vector2.up * 0.1f;
            AddBurst(heart, size, 0f);
            if (CrimsonVfxSettings.VfxLevel > CrimsonVfxSettings.LevelLow)
            {
                if (count >= 30) // deux gerbes de plus, de part et d'autre
                {
                    AddBurst(heart + new Vector2(-4.4f, -0.5f), 1, 0.07f);
                    AddBurst(heart + new Vector2(4.4f, -0.5f), 1, 0.11f);
                }
            }

            float spread = size == 2 ? 10.5f : size == 1 ? 7.4f : 4.4f;
            int petals = count >= 30 ? 225 : count >= 15 ? 150 + (count - 15) * 4 : count >= 5 ? 90 + (count - 5) * 6 : 30 + count * 8;
            petals = CrimsonVfxSettings.ScaleCount(petals, 8);
            int thrown = petals * 2 / 5;
            for (int i = 0; i < petals; i++)
                AddPetal(center, spread, i < thrown, size);
        }

        private void AddBurst(Vector2 pos, int size, float delay)
        {
            for (int i = 0; i < MaxBursts; i++)
            {
                ref Burst b = ref _bursts[i];
                if (b.Live) continue;
                if (b.Sr == null) b.Sr = NewRenderer("Gerbe", 0);
                b.Pos = pos;
                b.Size = size;
                b.Age = -delay;
                b.Live = true;
                b.Sr.transform.position = pos;
                b.Sr.flipX = Random.value < 0.5f;
                b.Sr.enabled = false;
                return;
            }
        }

        private void StartWave(Vector2 center, float radius)
        {
            Material mat = SacrificeShowArt.GetWave();
            if (mat == null) return;
            if (_wave == null)
            {
                _wave = NewRenderer("Onde", WaveOrder);
                _wave.sprite = SacrificeShowArt.GetQuad();
                _wave.sharedMaterial = mat;
            }
            _wave.transform.position = center;
            _wave.transform.localScale = Vector3.one * SacrificeShowArt.WaveQuad;
            _waveRadius = Mathf.Min(radius, SacrificeShowArt.WaveQuad * 0.5f - 0.2f);
            _waveAge = 0f;
        }

        private void StartStain(Vector2 center, int size)
        {
            if (_stain == null) _stain = NewRenderer("Tache", StainOrder);
            _stain.sprite = SacrificeShowArt.GetStain(size);
            _stain.flipX = Random.value < 0.5f;
            _stain.transform.position = center;
            _stainAge = 0f;
        }

        private void AddPetal(Vector2 center, float spread, bool thrown, int size)
        {
            int i = _nextPetal;
            _nextPetal = (_nextPetal + 1) % MaxPetals; // plein : le plus ancien laisse sa place
            ref Petal p = ref _petals[i];
            if (p.Sr == null) p.Sr = NewRenderer("Petale", 0);
            if (p.State == 0) _livePetals++;
            float a = Random.Range(0f, Mathf.PI * 2f);
            Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a) * 0.72f);
            if (thrown)
            {
                // Arraches par la gerbe : montent avec elle, puis s'ouvrent et redescendent
                p.Pos = center + dir * Random.Range(0.2f, 0.9f);
                p.Vel = dir * (spread * Random.Range(0.35f, 1.15f));
                p.Height = 0.4f;
                p.Rise = Random.Range(7f, 11.5f) * (1f + size * 0.22f);
                p.Delay = Random.Range(0f, 0.06f);
            }
            else
            {
                // Pluie : tombent du haut de l'image, de plus en plus clairsemes
                p.Pos = center + dir * (spread * Mathf.Sqrt(Random.Range(0.02f, 1f)));
                p.Vel = Vector2.zero;
                p.Height = Random.Range(5f, 10f);
                p.Rise = 0f;
                float r = Random.value;
                p.Delay = 0.10f + r * (0.9f + size * 0.6f);
            }
            p.Fall = Random.Range(2.7f, 4.1f);
            p.SwayAmp = Random.Range(0.18f, 0.50f);
            p.SwaySpeed = Random.Range(2.4f, 4.2f);
            p.Phase = Random.Range(0f, Mathf.PI * 2f);
            p.Fps = Random.Range(8f, 14f);
            p.Shape = Random.Range(0, SacrificeShowArt.TumbleShapes);
            p.Rest = Random.Range(2.2f, 4.6f);
            p.Front = !thrown;
            p.State = 1;
            p.Sr.enabled = false;
            p.Sr.color = Color.white;
            p.Sr.flipX = Random.value < 0.5f;
            p.Sr.transform.localRotation = Quaternion.Euler(0f, 0f, 90f * Random.Range(0, 4));
        }

        // =====================================================================
        // CHAQUE IMAGE
        // =====================================================================

        /// <summary>playerOrder : la gerbe passe toujours derriere le vampire.</summary>
        internal void Tick(float dt, int playerOrder)
        {
            if (_root == null) return;
            _calmAge += dt;
            TickBursts(dt, playerOrder);
            TickWave(dt);
            TickStain(dt);
            TickPetals(dt);
        }

        private void TickBursts(float dt, int playerOrder)
        {
            for (int i = 0; i < MaxBursts; i++)
            {
                ref Burst b = ref _bursts[i];
                if (!b.Live) continue;
                b.Age += dt;
                if (b.Age < 0f) continue;
                Sprite s = SacrificeShowArt.GetBurst(b.Size, b.Age);
                b.Live = s != null;
                b.Sr.enabled = b.Live;
                b.Sr.sprite = s;
                // Pendant la fin du noir, le sang passe devant : premier eclat rouge sur fond eteint
                b.Sr.sortingOrder = _veilAlpha > 0.02f ? VeilOrder + 1 : Mathf.Min(Mathf.RoundToInt(-b.Pos.y * 100f), playerOrder - 2);
            }
        }

        private void TickWave(float dt)
        {
            if (_waveAge < 0f || _wave == null) return;
            _waveAge += dt;
            float t = _waveAge / WaveSeconds;
            _wave.enabled = t < 1f;
            if (t >= 1f)
            {
                _waveAge = -1f;
                return;
            }
            float ease = 1f - (1f - t) * (1f - t) * (1f - t);
            Material m = _wave.sharedMaterial;
            m.SetFloat("_Radius", Mathf.Lerp(0.8f, _waveRadius, ease) * SacrificeShowArt.Ppu);
            m.SetFloat("_TrailLen", Mathf.Lerp(16f, 5f, t));
            m.SetFloat("_Dissolve", Mathf.Clamp01((t - 0.45f) / 0.55f));
        }

        private void TickStain(float dt)
        {
            if (_stainAge < 0f || _stain == null) return;
            _stainAge += dt;
            float left = StainHold + StainFade - _stainAge;
            _stain.enabled = left > 0f;
            if (left <= 0f)
            {
                _stainAge = -1f;
                return;
            }
            float grow = Mathf.Clamp01(_stainAge / 0.13f);
            _stain.transform.localScale = Vector3.one * Mathf.Lerp(0.35f, 1f, grow * (2f - grow));
            _stain.color = new Color(1f, 1f, 1f, 0.92f * Mathf.Clamp01(left / StainFade));
        }

        private void TickPetals(float dt)
        {
            if (_livePetals == 0) return;
            Sprite[] art = SacrificeShowArt.GetPetals();
            if (art.Length == 0)
            {
                ClearPetals();
                return;
            }
            float drag = Mathf.Exp(-1.9f * dt);
            for (int i = 0; i < MaxPetals; i++)
            {
                ref Petal p = ref _petals[i];
                if (p.State == 0) continue;
                if (p.State == 1)
                {
                    p.Delay -= dt;
                    if (p.Delay > 0f) continue;
                    p.State = 2;
                    p.Sr.enabled = true;
                }
                if (p.State == 3)
                {
                    p.Rest -= dt;
                    if (p.Rest <= 0f)
                    {
                        p.State = 0;
                        p.Sr.enabled = false;
                        _livePetals--;
                    }
                    else if (p.Rest < RestFade) p.Sr.color = new Color(1f, 1f, 1f, p.Rest / RestFade);
                    continue;
                }

                p.Rise = Mathf.Max(-p.Fall, p.Rise - (p.Rise > 0f ? 13f : 7f) * dt);
                p.Height += p.Rise * dt;
                p.Vel *= drag;
                p.Pos += p.Vel * dt;
                p.Phase += p.SwaySpeed * dt;
                float sway = Mathf.Sin(p.Phase) * p.SwayAmp;
                if (p.Height <= 0f)
                {
                    p.State = 3;
                    p.Pos.x += sway;
                    p.Sr.sprite = art[SacrificeShowArt.TumbleShapes * SacrificeShowArt.TumbleFrames + i % SacrificeShowArt.RestFrames];
                    p.Sr.sortingOrder = RestOrder;
                    p.Sr.transform.position = p.Pos;
                    continue;
                }
                int frame = (int)(p.Phase / p.SwaySpeed * p.Fps) % SacrificeShowArt.TumbleFrames;
                p.Sr.sprite = art[p.Shape * SacrificeShowArt.TumbleFrames + frame];
                p.Sr.sortingOrder = p.Front ? RainOrder : Mathf.RoundToInt(-p.Pos.y * 100f);
                p.Sr.transform.position = new Vector3(p.Pos.x + sway, p.Pos.y + p.Height, 0f);
            }
        }

        // =====================================================================
        // COURT NOIR : voile plein cadre, puis silhouettes par-dessus
        // =====================================================================

        internal void BeginVeil(Transform host, Camera cam, float alpha)
        {
            EnsureRoot(host);
            if (_veil == null)
            {
                _veil = NewRenderer("CourtNoir", VeilOrder);
                _veil.sprite = SacrificeShowArt.GetQuad();
            }
            _veilAlpha = alpha;
            _shapesUsed = 0;
            float h = cam.orthographicSize * 2.4f;
            Vector3 c = cam.transform.position;
            _veil.transform.position = new Vector3(c.x, c.y, 0f);
            _veil.transform.localScale = new Vector3(h * Mathf.Max(1f, cam.aspect), h, 1f);
            _veil.color = new Color(0.020f, 0.004f, 0.016f, alpha);
            _veil.enabled = true;
        }

        /// <summary>Copie rouge d'une image du jeu, au-dessus du noir. layer : ordre entre silhouettes.</summary>
        internal void AddShape(SpriteRenderer source, Color color, bool detail, int layer)
        {
            if (source == null || !source.enabled || source.sprite == null || !source.gameObject.activeInHierarchy) return;
            Material mat = detail ? SacrificeShowArt.GetDetail() : SacrificeShowArt.GetFlat();
            if (mat == null) return;
            if (_shapesUsed == _shapes.Count) _shapes.Add(NewRenderer("Silhouette", 0));
            SpriteRenderer sr = _shapes[_shapesUsed++];
            Transform from = source.transform;
            Transform to = sr.transform;
            to.position = from.position;
            to.rotation = from.rotation;
            to.localScale = from.lossyScale;
            sr.sprite = source.sprite;
            sr.flipX = source.flipX;
            sr.flipY = source.flipY;
            sr.sharedMaterial = mat;
            sr.sortingOrder = VeilOrder + 2 + layer;
            color.a = (detail ? source.color.a : 1f) * _veilAlpha; // un corps qui s'efface reste une silhouette pleine
            sr.color = color;
            sr.enabled = true;
        }

        internal void EndShapes()
        {
            for (int i = _shapesUsed; i < _shapesShown; i++) _shapes[i].enabled = false;
            _shapesShown = _shapesUsed;
        }

        internal void HideVeil()
        {
            if (_veilAlpha <= 0f) return;
            _veilAlpha = 0f;
            if (_veil != null) _veil.enabled = false;
            _shapesUsed = 0;
            EndShapes();
        }

        // =====================================================================
        // VIE DES OBJETS
        // =====================================================================

        /// <summary>Cree quelques petales par image pendant le rituel : rien a creer au moment de l'impact.</summary>
        /// <summary>Vrai du debut du noir a la fin de la gerbe, autour de l'autel : rien d'autre ne couvre les corps.</summary>
        internal bool Hides(Vector2 pos)
        {
            return _calmAge < BodiesClearSeconds && (pos - _calmCenter).sqrMagnitude < 25f;
        }

        /// <summary>Le sceau dore passe au rouge du rituel a l'impact, puis reprend sa couleur.</summary>
        internal Color RedSeal(Color seal)
        {
            float w = Mathf.Clamp01((CalmSeconds - _calmAge) / 1.2f);
            return Color.Lerp(seal, new Color(1f, 0.34f, 0.72f, seal.a), w);
        }

        internal void Prewarm(Transform host, Vector2 center)
        {
            _calmAge = 0f;
            _calmCenter = center;
            EnsureRoot(host);
            for (int n = 0; n < PrewarmPerTick && _petalPool < MaxPetals; _petalPool++, n++)
                if (_petals[_petalPool].Sr == null) _petals[_petalPool].Sr = NewRenderer("Petale", 0);
        }

        internal void Clear()
        {
            HideVeil();
            ClearPetals();
            for (int i = 0; i < MaxBursts; i++)
            {
                _bursts[i].Live = false;
                if (_bursts[i].Sr != null) _bursts[i].Sr.enabled = false;
            }
            _waveAge = _stainAge = -1f;
            _calmAge = CalmSeconds;
            HeldFlash = 0f;
            if (_wave != null) _wave.enabled = false;
            if (_stain != null) _stain.enabled = false;
        }

        private void ClearPetals()
        {
            for (int i = 0; i < MaxPetals; i++)
            {
                _petals[i].State = 0;
                if (_petals[i].Sr != null) _petals[i].Sr.enabled = false;
            }
            _livePetals = 0;
        }

        private void EnsureRoot(Transform host)
        {
            if (_root != null) return;
            _root = new GameObject("SacrificeShow").transform;
            _root.SetParent(host, false);
        }

        private SpriteRenderer NewRenderer(string name, int order)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(_root, false);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = order;
            sr.enabled = false;
            return sr;
        }
    }
}
