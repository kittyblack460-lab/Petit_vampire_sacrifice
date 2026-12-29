using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Gel Glacial, depart et fin : crete de cristaux qui jaillit du sol en cercle puis retombe, souffle de poudrin,
    /// et eclatement des prisons (leurs vrais morceaux qui s'envolent). Images reservees une fois.
    /// </summary>
    public partial class CrimsonCampusManager
    {
        private const int FrostCrestMax = 170;
        private const int FrostPuffMax = 72;
        private const int FrostBurstMax = 12;
        private const float FrostCrestSpeed = 17f;       // unites par seconde
        private const float FrostCrestFirstRadius = 1.25f;
        private const float FrostCrestStep = 0.92f;
        private const float FrostCrestEndRadius = 12.5f;
        private const float FrostCrestFrameSec = 0.023f;
        private const float FrostBurstFrameSec = 0.050f;

        private struct FrostCrest
        {
            public SpriteRenderer Sr;
            public float Age;
            public int Kind;
            public bool On;
        }

        private struct FrostPuff
        {
            public SpriteRenderer Sr;
            public Vector2 Pos;
            public Vector2 Vel;
            public float Age;
            public float Life;
            public int Kind;
            public bool On;
        }

        private struct FrostBurst
        {
            public SpriteRenderer Front;
            public SpriteRenderer Back;
            public float Age;
            public int Size;
            public bool On;
        }

        private readonly FrostCrest[] _frostCrests = new FrostCrest[FrostCrestMax];
        private readonly FrostPuff[] _frostPuffs = new FrostPuff[FrostPuffMax];
        private readonly FrostBurst[] _frostBursts = new FrostBurst[FrostBurstMax];
        private int _frostCrestNext;
        private int _frostPuffNext;
        private int _frostBurstNext;
        private float _frostCrestRadius;

        private void BuildFrostCrestPools()
        {
            for (int i = 0; i < FrostCrestMax; i++) _frostCrests[i].Sr = NewFrostRenderer("IceCrest", 0);
            for (int i = 0; i < FrostPuffMax; i++) _frostPuffs[i].Sr = NewFrostRenderer("FrostPuff", 0);
            for (int i = 0; i < FrostBurstMax; i++)
            {
                _frostBursts[i].Front = NewFrostRenderer("IceBurstFront", 0);
                _frostBursts[i].Back = NewFrostRenderer("IceBurstBack", 0);
            }
        }

        private void HideFrostCrest()
        {
            for (int i = 0; i < FrostCrestMax; i++) { _frostCrests[i].On = false; _frostCrests[i].Sr.enabled = false; }
            for (int i = 0; i < FrostPuffMax; i++) { _frostPuffs[i].On = false; _frostPuffs[i].Sr.enabled = false; }
            for (int i = 0; i < FrostBurstMax; i++)
            {
                _frostBursts[i].On = false;
                _frostBursts[i].Front.enabled = false;
                _frostBursts[i].Back.enabled = false;
            }
        }

        /// <summary>Moment ou la crete visible atteint ce point : la glace y jaillit a cet instant precis.</summary>
        private float FrostCrestArrival(Vector2 pos)
        {
            return Mathf.Max(0f, (Vector2.Distance(_freezeWaveOrigin, pos) - FrostCrestFirstRadius) / FrostCrestSpeed);
        }

        private void StartFrostCrest(Vector2 feet)
        {
            _frostCrestRadius = FrostCrestFirstRadius;
            // Souffle de depart, au ras du sol, de part et d'autre des pieds
            int n = CrimsonVfxSettings.ScaleCount(6, 2);
            for (int i = 0; i < n; i++)
            {
                float side = (i & 1) == 0 ? 1f : -1f;
                AddFrostPuff(feet + new Vector2(side * (0.75f + 0.25f * (i / 2)), -0.10f - 0.12f * (i / 2)), new Vector2(side * (5.5f - i * 0.5f), 0f), 0.42f);
            }
        }

        private void EmitFrostCrest()
        {
            float front = FrostCrestFirstRadius + _frostWorldTime * FrostCrestSpeed;
            while (_frostCrestRadius <= front && _frostCrestRadius <= FrostCrestEndRadius)
            {
                EmitFrostCrestRing(_frostCrestRadius);
                _frostCrestRadius += FrostCrestStep;
            }
        }

        private void EmitFrostCrestRing(float radius)
        {
            if (_cam == null) return;
            float halfH = _cam.orthographicSize + 0.8f, halfW = _cam.orthographicSize * _cam.aspect + 0.8f;
            Vector2 cam = _cam.transform.position;
            int count = Mathf.Max(5, Mathf.RoundToInt(2f * Mathf.PI * radius / 0.82f));
            count = Mathf.Max(5, CrimsonVfxSettings.ScaleCount(count, count / 2));
            float turn = UnityEngine.Random.value * Mathf.PI * 2f;
            for (int i = 0; i < count; i++)
            {
                float ang = turn + (i + UnityEngine.Random.Range(-0.28f, 0.28f)) / count * Mathf.PI * 2f;
                Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                Vector2 pos = _frostWorldOrigin + dir * (radius + UnityEngine.Random.Range(-0.22f, 0.22f));
                if (Mathf.Abs(pos.x - cam.x) > halfW || Mathf.Abs(pos.y - cam.y) > halfH) continue;
                // Rien ne se dresse devant le vampire ni juste derriere son visage
                Vector2 fromFeet = pos - _playerPos;
                bool overBody = Mathf.Abs(fromFeet.x) < 0.95f && fromFeet.y < 0.80f && fromFeet.y > -1.35f;
                if (!overBody && !IsInsideIcePrison(pos)) AddFrostCrest(pos, dir.x);
                if (i % 4 == 0) AddFrostPuff(pos + new Vector2(0f, -0.06f), dir * UnityEngine.Random.Range(3.0f, 5.0f), UnityEngine.Random.Range(0.34f, 0.50f));
            }
        }

        private void AddFrostCrest(Vector2 pos, float dirX)
        {
            ref FrostCrest c = ref _frostCrests[_frostCrestNext];
            _frostCrestNext = (_frostCrestNext + 1) % FrostCrestMax;
            c.On = true;
            c.Age = UnityEngine.Random.Range(-0.012f, 0.012f);
            c.Kind = UnityEngine.Random.Range(0, FreezeArt.CrestKinds);
            c.Sr.flipX = Mathf.Abs(dirX) > 0.35f ? dirX < 0f : UnityEngine.Random.value < 0.5f;
            c.Sr.sortingOrder = Mathf.RoundToInt(-pos.y * 100f);
            c.Sr.transform.position = SnapToFrostGrid(pos);
            c.Sr.enabled = false;
        }

        private void AddFrostPuff(Vector2 pos, Vector2 vel, float life)
        {
            ref FrostPuff p = ref _frostPuffs[_frostPuffNext];
            _frostPuffNext = (_frostPuffNext + 1) % FrostPuffMax;
            p.On = true;
            p.Pos = pos;
            p.Vel = vel;
            p.Age = 0f;
            p.Life = life;
            p.Kind = UnityEngine.Random.Range(0, 2);
            p.Sr.flipX = vel.x < 0f;
            p.Sr.sortingOrder = Mathf.RoundToInt(-pos.y * 100f) + 1;
            p.Sr.sprite = FreezeArt.Puff(p.Kind, 0);
            p.Sr.transform.position = SnapToFrostGrid(pos);
            p.Sr.enabled = true;
        }

        // Neige soulevee au pied d'une prison qui jaillit
        private void SpawnPrisonBirthPuffs(Vector2 feet, int size)
        {
            if (!CrimsonVfxSettings.DecorativeFxEnabled) return;
            EnsureFrostWorld();
            float w = FreezeArt.PrisonExtent(size).x;
            AddFrostPuff(feet + new Vector2(w * 0.7f, -0.30f), new Vector2(3.0f, 0.1f), 0.46f);
            AddFrostPuff(feet + new Vector2(-w * 0.7f, -0.30f), new Vector2(-3.0f, 0.1f), 0.46f);
        }

        private void SpawnPrisonBurst(Vector2 feet, int size, bool flip)
        {
            if (!CrimsonVfxSettings.DecorativeFxEnabled) return;
            EnsureFrostWorld();
            ref FrostBurst b = ref _frostBursts[_frostBurstNext];
            _frostBurstNext = (_frostBurstNext + 1) % FrostBurstMax;
            b.On = true;
            b.Age = 0f;
            b.Size = size;
            int order = Mathf.RoundToInt(-feet.y * 100f);
            // Vampire colle derriere la prison : les morceaux passent derriere lui, son visage reste degage
            Vector2 toPlayer = _playerPos - feet;
            Vector2 ext = FreezeArt.PrisonExtent(size);
            if (toPlayer.y > 0f && toPlayer.y < ext.y && Mathf.Abs(toPlayer.x) < ext.x + 0.6f)
                order = Mathf.Min(order, Mathf.RoundToInt(-_playerPos.y * 100f) - 4);
            b.Front.sortingOrder = order + 2;
            b.Back.sortingOrder = order - 1;
            b.Front.flipX = flip;
            b.Back.flipX = flip;
            b.Front.transform.position = b.Back.transform.position = new Vector3(feet.x, feet.y, 0f);
            b.Front.sprite = FreezeArt.PrisonFront(size, FreezeArt.PrisonBurst);
            b.Back.sprite = FreezeArt.PrisonBack(size, FreezeArt.PrisonBurst);
            b.Front.color = b.Back.color = Color.white;
            b.Front.enabled = b.Back.enabled = true;

            float w = ext.x;
            int n = CrimsonVfxSettings.ScaleCount(size == FreezeArt.Narrow ? 5 : 7, 2);
            for (int i = 0; i < n; i++)
            {
                float side = (i & 1) == 0 ? 1f : -1f, k = (i + 1f) / n;
                AddFrostPuff(feet + new Vector2(side * w * (0.35f + 0.55f * k), Mathf.Lerp(-0.35f, 0.30f, k)),
                    new Vector2(side * UnityEngine.Random.Range(1.6f, 3.6f), UnityEngine.Random.Range(0f, 0.5f)), UnityEngine.Random.Range(0.45f, 0.70f));
            }
        }

        private void UpdateFrostCrest(float dt)
        {
            for (int i = 0; i < FrostCrestMax; i++)
            {
                ref FrostCrest c = ref _frostCrests[i];
                if (!c.On) continue;
                c.Age += dt;
                int f = Mathf.FloorToInt(c.Age / FrostCrestFrameSec);
                c.On = f < FreezeArt.CrestFrames;
                c.Sr.enabled = c.On && f >= 0;
                if (c.Sr.enabled) c.Sr.sprite = FreezeArt.Crest(c.Kind, f);
            }
            for (int i = 0; i < FrostPuffMax; i++)
            {
                ref FrostPuff p = ref _frostPuffs[i];
                if (!p.On) continue;
                p.Age += dt;
                p.On = p.Age < p.Life;
                p.Sr.enabled = p.On;
                if (!p.On) continue;
                p.Vel *= Mathf.Exp(-3.2f * dt);
                p.Pos += p.Vel * dt;
                p.Sr.sprite = FreezeArt.Puff(p.Kind, Mathf.FloorToInt(p.Age / p.Life * FreezeArt.PuffFrames));
                p.Sr.transform.position = SnapToFrostGrid(p.Pos);
            }
            for (int i = 0; i < FrostBurstMax; i++)
            {
                ref FrostBurst b = ref _frostBursts[i];
                if (!b.On) continue;
                b.Age += dt;
                int f = Mathf.FloorToInt(b.Age / FrostBurstFrameSec);
                b.On = f < FreezeArt.PrisonBurstCount;
                b.Front.enabled = b.Back.enabled = b.On;
                if (!b.On) continue;
                b.Front.sprite = FreezeArt.PrisonFront(b.Size, FreezeArt.PrisonBurst + f);
                b.Back.sprite = FreezeArt.PrisonBack(b.Size, FreezeArt.PrisonBurst + f);
                b.Front.color = b.Back.color = new Color(1f, 1f, 1f, f == FreezeArt.PrisonBurstCount - 1 ? 0.75f : 1f);
            }
        }

        // Les images restent sur la grille de pixels du jeu
        private static Vector3 SnapToFrostGrid(Vector2 p)
        {
            return new Vector3(Mathf.Round(p.x * FreezeArt.Ppu) / FreezeArt.Ppu, Mathf.Round(p.y * FreezeArt.Ppu) / FreezeArt.Ppu, 0f);
        }
    }
}
