using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Gel Glacial, effets au sol : givre qui se propage puis fond, petites pousses de cristal,
    /// eclats de fin qui tournoient, retombent et rebondissent. Images reservees une fois, rien n'est cree pendant l'effet.
    /// </summary>
    public partial class CrimsonCampusManager
    {
        private const int FrostDebrisMax = 84;
        private const int FrostSproutMax = 9;
        private const int FrostGroundOrder = -9971; // au sol, sous les personnages
        private const float FrostGroundGrowSec = 0.62f;
        private const float FrostGroundMeltSec = 1.15f;
        private const float FrostSproutFrameSec = 0.045f;

        private struct FrostDebris
        {
            public SpriteRenderer Sr;
            public Vector2 Ground;   // position au sol
            public Vector2 Vel;
            public float Height;     // hauteur au-dessus du sol
            public float RiseVel;
            public float Spin;       // images de rotation par seconde
            public float Turn;       // image de rotation courante
            public int Kind;
            public float Life;
            public float Radius;
        }

        private struct FrostSprout
        {
            public SpriteRenderer Sr;
            public float Delay;
            public int Kind;
        }

        private Transform _frostRoot;
        private SpriteRenderer _frostGroundSr;
        private readonly FrostDebris[] _frostDebris = new FrostDebris[FrostDebrisMax];
        private readonly FrostSprout[] _frostSprouts = new FrostSprout[FrostSproutMax];
        private int _frostDebrisNext;
        private bool _frostWorldOn;
        private float _frostWorldTime;
        private float _frostMeltTime = -1f;
        private Vector2 _frostWorldOrigin;

        private void EnsureFrostWorld()
        {
            if (_frostRoot != null) return;
            _frostRoot = new GameObject("FreezeWorldFx").transform;
            _frostGroundSr = NewFrostRenderer("FrostGround", FrostGroundOrder);
            for (int i = 0; i < FrostDebrisMax; i++) _frostDebris[i].Sr = NewFrostRenderer("IceDebris", 0);
            for (int i = 0; i < FrostSproutMax; i++) _frostSprouts[i].Sr = NewFrostRenderer("IceSprout", 0);
            BuildFrostCrestPools();
        }

        private SpriteRenderer NewFrostRenderer(string name, int order)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(_frostRoot, false);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = order;
            sr.enabled = false;
            return sr;
        }

        private void StartFrostWorld(Vector2 feet)
        {
            HideFrostWorld();
            if (!CrimsonVfxSettings.DecorativeFxEnabled) return;
            EnsureFrostWorld();
            _frostWorldOn = true;
            _frostWorldTime = 0f;
            _frostMeltTime = -1f;
            _frostWorldOrigin = feet;
            _frostGroundSr.transform.position = SnapToFrostGrid(feet + new Vector2(0f, -0.10f));
            StartFrostCrest(feet);

            // Petites pousses prises dans le givre : tout autour, jamais devant le vampire
            int count = Mathf.Min(FrostSproutMax, CrimsonVfxSettings.ScaleCount(FrostSproutMax, 4));
            for (int i = 0; i < FrostSproutMax; i++)
            {
                SpriteRenderer sr = _frostSprouts[i].Sr;
                sr.enabled = false;
                _frostSprouts[i].Delay = -1f;
                if (i >= count) continue;
                float ang = (i + UnityEngine.Random.Range(-0.3f, 0.3f)) / count * Mathf.PI * 2f + 0.4f;
                float r = UnityEngine.Random.Range(1.7f, 3.9f);
                Vector2 off = new Vector2(Mathf.Cos(ang) * r, Mathf.Sin(ang) * r * 0.62f);
                if (Mathf.Abs(off.x) < 0.9f && off.y < 0.1f) off.x += off.x < 0f ? -0.9f : 0.9f;
                Vector2 pos = feet + off;
                if (IsInsideIcePrison(pos)) continue;
                _frostSprouts[i].Kind = FreezeArt.CrestKinds + i % FreezeArt.SproutKinds;
                _frostSprouts[i].Delay = 0.05f + r / 9f;
                sr.flipX = off.x < 0f;
                sr.sortingOrder = Mathf.RoundToInt(-pos.y * 100f);
                sr.transform.position = SnapToFrostGrid(pos);
            }
        }

        // Pas de cristaux du depart par-dessus un ennemi gele tout proche
        private bool IsInsideIcePrison(Vector2 pos)
        {
            for (int i = 0; i < _enemies.Count; i++)
            {
                EnemyEntity e = _enemies[i];
                if (e == null || e.Kind == EnemyKind.Varehim) continue;
                Vector2 d = pos - e.Pos;
                if (Mathf.Abs(d.x) < FreezeArt.PrisonExtent(GetIcePrisonSize(e.Kind)).x + 0.45f && d.y > -0.9f && d.y < 1.6f) return true;
            }
            return false;
        }

        private void MeltFrostWorld()
        {
            if (_frostWorldOn && _frostMeltTime < 0f) _frostMeltTime = 0f;
        }

        private void HideFrostWorld()
        {
            _frostWorldOn = false;
            _frostMeltTime = -1f;
            if (_frostRoot == null) return;
            _frostGroundSr.enabled = false;
            HideFrostCrest();
            for (int i = 0; i < FrostSproutMax; i++) _frostSprouts[i].Sr.enabled = false;
            for (int i = 0; i < FrostDebrisMax; i++)
            {
                _frostDebris[i].Life = 0f;
                _frostDebris[i].Sr.enabled = false;
            }
        }

        private void UpdateFrostWorld(float dt)
        {
            if (_frostRoot == null) return;
            UpdateFrostDebris(dt);
            UpdateFrostCrest(dt);
            if (!_frostWorldOn) return;
            _frostWorldTime += dt;
            if (_frostMeltTime < 0f) EmitFrostCrest();
            else _frostMeltTime += dt;

            for (int i = 0; i < FrostSproutMax; i++) UpdateFrostSprout(ref _frostSprouts[i]);

            // Givre au sol : les nervures courent du centre vers le bord, puis tout s'amincit et fond
            float alpha = CrimsonVfxSettings.VfxLevel == CrimsonVfxSettings.LevelLow ? 0.70f : 0.92f;
            float grow = Mathf.Clamp01(_frostWorldTime / FrostGroundGrowSec);
            int frame = Mathf.Min(FreezeArt.GroundGrow - 1, Mathf.FloorToInt(grow * FreezeArt.GroundGrow));
            if (_frostMeltTime >= 0f)
            {
                float m = _frostMeltTime / FrostGroundMeltSec;
                if (m >= 1f)
                {
                    _frostWorldOn = false;
                    _frostGroundSr.enabled = false;
                    for (int i = 0; i < FrostSproutMax; i++) _frostSprouts[i].Sr.enabled = false;
                    return;
                }
                if (grow >= 1f) frame = FreezeArt.GroundGrow + Mathf.FloorToInt(m * FreezeArt.GroundMelt);
                alpha *= 1f - m * m;
            }
            _frostGroundSr.sprite = FreezeArt.Ground(frame);
            _frostGroundSr.color = new Color(1f, 1f, 1f, alpha);
            _frostGroundSr.enabled = true;
        }

        private void UpdateFrostSprout(ref FrostSprout s)
        {
            float t = _frostWorldTime - s.Delay;
            if (s.Delay < 0f || t < 0f) { s.Sr.enabled = false; return; }
            // 0-4 pousse et tient ; 5-7 rentre pendant la fonte
            int frame = Mathf.Min(4, Mathf.FloorToInt(t / FrostSproutFrameSec));
            if (_frostMeltTime >= 0f) frame = 4 + Mathf.FloorToInt(_frostMeltTime / FrostGroundMeltSec * 5f);
            s.Sr.enabled = frame < FreezeArt.CrestFrames;
            if (s.Sr.enabled) s.Sr.sprite = FreezeArt.Crest(s.Kind, frame);
        }

        // Eclats qui partent des bords de la prison vers l'exterieur : l'ennemi libere reste visible
        private void SpawnPrisonDebris(Vector2 feet, int size, int baseCount)
        {
            // Grande horde : moins d'eclats chacun, pour que tous en aient
            int share = Mathf.Max(3, (FrostDebrisMax - 8) / Mathf.Max(1, _enemies.Count));
            int n = CrimsonVfxSettings.ScaleCount(Mathf.Min(baseCount, share), 3);
            if (n <= 0) return;
            EnsureFrostWorld();
            Vector2 ext = FreezeArt.PrisonExtent(size);
            for (int i = 0; i < n; i++)
            {
                float dir = (i & 1) == 0 ? 1f : -1f;
                bool big = i % 3 != 2;
                // Un eclat sur trois part de derriere l'ennemi, les autres des cotes, a des hauteurs regulierement reparties
                bool behind = i % 3 == 1;
                float up = (i + UnityEngine.Random.value) / n;
                Vector2 ground = feet + (behind
                    ? new Vector2(dir * ext.x * UnityEngine.Random.Range(0.15f, 0.75f), UnityEngine.Random.Range(0.25f, 0.60f))
                    : new Vector2(dir * ext.x * UnityEngine.Random.Range(0.75f, 1.10f), UnityEngine.Random.Range(-0.45f, 0.20f)));
                Vector2 vel = new Vector2(dir * UnityEngine.Random.Range(behind ? 0.8f : 1.8f, 6.0f), UnityEngine.Random.Range(-0.9f, 0.9f));
                AddFrostDebris(big ? UnityEngine.Random.Range(0, FreezeArt.ShardKinds) : FreezeArt.ShardKinds + i % FreezeArt.ChipKinds, ground, vel,
                    Mathf.Lerp(0.3f, ext.y, up), UnityEngine.Random.Range(0.8f, 4.6f), big ? 0.20f : 0.09f);
            }
        }

        private void SpawnBoltDebris(Vector2 pos)
        {
            int n = CrimsonVfxSettings.ScaleCount(4, 2);
            if (n <= 0) return;
            EnsureFrostWorld();
            for (int i = 0; i < n; i++)
            {
                float dir = (i & 1) == 0 ? 1f : -1f;
                AddFrostDebris(FreezeArt.ShardKinds + i % FreezeArt.ChipKinds, pos + new Vector2(dir * UnityEngine.Random.Range(0.1f, 0.6f), -0.6f),
                    new Vector2(dir * UnityEngine.Random.Range(0.5f, 1.8f), UnityEngine.Random.Range(-0.3f, 0.3f)),
                    0.6f, UnityEngine.Random.Range(0.8f, 2.4f), 0.10f);
            }
        }

        // Copeaux qui sautent de la prison a chaque fissure
        private void SpawnCrackChips(Vector2 feet, int size, int count)
        {
            int n = CrimsonVfxSettings.ScaleCount(count, 1);
            if (n <= 0) return;
            EnsureFrostWorld();
            Vector2 ext = FreezeArt.PrisonExtent(size);
            for (int i = 0; i < n; i++)
            {
                float dir = UnityEngine.Random.value < 0.5f ? 1f : -1f;
                AddFrostDebris(FreezeArt.ShardKinds + UnityEngine.Random.Range(0, FreezeArt.ChipKinds),
                    feet + new Vector2(dir * ext.x * UnityEngine.Random.Range(0.5f, 0.9f), -0.35f), new Vector2(dir * UnityEngine.Random.Range(0.6f, 2.2f), 0f),
                    ext.y * UnityEngine.Random.Range(0.35f, 0.75f), UnityEngine.Random.Range(0.5f, 2.6f), 0.09f);
            }
        }

        private void AddFrostDebris(int kind, Vector2 ground, Vector2 vel, float height, float rise, float radius)
        {
            FrostDebris d = _frostDebris[_frostDebrisNext];
            d.Ground = ground;
            d.Vel = vel;
            d.Height = height;
            d.RiseVel = rise;
            d.Kind = kind;
            d.Turn = UnityEngine.Random.Range(0f, FreezeArt.TumbleFrames);
            d.Spin = (UnityEngine.Random.value < 0.5f ? -1f : 1f) * UnityEngine.Random.Range(10f, 20f);
            d.Life = UnityEngine.Random.Range(0.90f, 1.30f);
            d.Radius = radius;
            d.Sr.sprite = FreezeArt.Tumble(kind, Mathf.FloorToInt(d.Turn));
            d.Sr.flipX = vel.x < 0f;
            d.Sr.color = Color.white;
            d.Sr.transform.position = SnapToFrostGrid(new Vector2(ground.x, ground.y + height));
            d.Sr.sortingOrder = Mathf.RoundToInt(-ground.y * 100f);
            d.Sr.enabled = true;
            _frostDebris[_frostDebrisNext] = d;
            _frostDebrisNext = (_frostDebrisNext + 1) % FrostDebrisMax;
        }

        private void UpdateFrostDebris(float dt)
        {
            for (int i = 0; i < FrostDebrisMax; i++)
            {
                if (_frostDebris[i].Life <= 0f) continue;
                FrostDebris d = _frostDebris[i];
                d.Life -= dt;
                if (d.Life <= 0f)
                {
                    d.Sr.enabled = false;
                    _frostDebris[i] = d;
                    continue;
                }
                d.RiseVel -= 21f * dt;
                d.Height += d.RiseVel * dt;
                d.Ground += d.Vel * dt;
                if (d.Height <= d.Radius)
                {
                    d.Height = d.Radius;
                    bool bounce = d.RiseVel < -2.2f;
                    d.RiseVel = bounce ? d.RiseVel * -0.40f : 0f;
                    d.Vel *= bounce ? 0.55f : 0f;
                    d.Spin *= bounce ? 0.45f : 0f;
                }
                d.Turn += d.Spin * dt;
                d.Sr.sprite = FreezeArt.Tumble(d.Kind, Mathf.FloorToInt(d.Turn));
                d.Sr.transform.position = SnapToFrostGrid(new Vector2(d.Ground.x, d.Ground.y + d.Height));
                d.Sr.sortingOrder = Mathf.RoundToInt(-d.Ground.y * 100f);
                d.Sr.color = new Color(1f, 1f, 1f, Mathf.Clamp01(d.Life / 0.30f));
                _frostDebris[i] = d;
            }
        }
    }
}
