using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // Temps Ralenti : le monde est fige, lui court. Echos dores de sa vraie pose, ruban de lumiere et sable derriere lui.
        private const int TimeEchoMax = 20;
        private const float TimeTrailLife = 0.55f;
        private const float TimeEchoLife = 0.40f;   // les echos fondent avant le ruban : la queue reste fluide
        private const float TimeEchoSpacing = 0.56f;
        private const float TimeTrailFullSpeed = 6.5f; // un vampire sans amelioration court a 7,8
        private const int TimeSandOrder = 5594;        // juste derriere le vampire (5600)
        private static readonly Vector2 TimeRibbonHeight = new Vector2(0f, 0.60f);

        private struct TimeEcho
        {
            public SpriteRenderer Sr;
            public Vector2 Pos;
            public Vector4 Run;
            public float Age;
            public float Life;
        }

        private readonly TimeEcho[] _timeEchoes = new TimeEcho[TimeEchoMax];
        private int _timeEchoNext;
        private int _timeEchoAlive;
        private SlowMoRibbonMesh _timeRibbon;
        private SlowMoSandMesh _timeSand;
        private Material _timeEchoMat;
        private MaterialPropertyBlock _timeEchoProps;
        private bool _timeTrailReady;
        private bool _timeTrailTracking;
        private object _timeTrailMap;
        private Vector2 _timeTrailPrev;
        private float _timeTrailSpeed;
        private float _timeTrailDist;     // depuis le dernier echo
        private float _timeTrailStepDist; // depuis la derniere foulee
        private float _timeSandDebt;

        private static readonly int TimeEchoShape = Shader.PropertyToID("_Shape");
        private static readonly int TimeEchoCell = Shader.PropertyToID("_Cell");
        private static readonly int TimeEchoRun = Shader.PropertyToID("_Run");

        private bool EnsureTimeTrail()
        {
            if (_timeTrailReady) return _timeEchoMat != null;
            _timeTrailReady = true;
            _timeEchoMat = SlowMoArt.LoadMaterial("CrimsonTimeTrail", null);
            _timeEchoProps = new MaterialPropertyBlock();
            Material ribbon = SlowMoArt.LoadMaterial("CrimsonTimeRibbon", "ruban");
            if (ribbon != null) _timeRibbon = new SlowMoRibbonMesh(transform, ribbon);
            Material sand = SlowMoArt.LoadSandMaterial();
            if (sand != null) _timeSand = new SlowMoSandMesh(transform, sand, TimeSandOrder);
            return _timeEchoMat != null;
        }

        private void ResetTimeTrail()
        {
            _timeTrailTracking = false;
            _timeTrailSpeed = 0f;
            _timeSandDebt = 0f;
            _timeRibbon?.Clear();
            _timeSand?.Clear();
            ClearTimeEchoes();
        }

        private void ClearTimeEchoes()
        {
            for (int i = 0; i < TimeEchoMax; i++)
            {
                _timeEchoes[i].Life = 0f;
                if (_timeEchoes[i].Sr != null) _timeEchoes[i].Sr.enabled = false;
            }
            _timeEchoAlive = 0;
        }

        private void LateUpdateTimeTrail(float dt)
        {
            bool on = IsSlowMoSuperActive() && CrimsonVfxSettings.DecorativeFxEnabled && _playerSr != null && _playerSr.enabled
                && !IsPlayerClimbingOrDropping() && !IsAscensionAnimActive();
            if (on) EnsureTimeTrail();
            if (!_timeTrailReady) return;

            if (dt > 0f)
            {
                if (on) TrackTimeTrail(dt);
                else _timeTrailTracking = false;
                _timeRibbon?.Age(dt, TimeTrailLife);
            }
            if (_timeEchoAlive > 0 || (_timeRibbon != null && _timeRibbon.Alive))
            {
                int order = GetTimeTrailOrder();
                if (dt > 0f) AgeTimeEchoes(dt, order);
                _timeRibbon?.Draw(order, Time.time * 34f);
            }
            else _timeRibbon?.Clear();
            _timeSand?.Step(dt);
        }

        private void TrackTimeTrail(float dt)
        {
            Vector2 pos = _playerPos;
            Vector2 move = pos - _timeTrailPrev;
            float dist = move.magnitude;
            bool jump = dist > Mathf.Max(1.6f, 45f * dt) || !ReferenceEquals(_timeTrailMap, _activeMap);
            if (jump && _timeTrailTracking)
            {
                // Teleportation ou nouvelle carte : rien ne relie les deux endroits
                _timeRibbon?.Clear();
                ClearTimeEchoes();
                _timeTrailTracking = false;
            }
            _timeTrailPrev = pos;
            _timeTrailMap = _activeMap;
            if (!_timeTrailTracking)
            {
                _timeTrailTracking = true;
                _timeTrailSpeed = 0f;
                _timeTrailDist = TimeEchoSpacing * 0.6f;
                _timeTrailStepDist = 0.8f;
                return;
            }

            bool dashing = _dashTimer > 0f;
            float speed = Mathf.Min(dist / dt, 16f);
            _timeTrailSpeed = Mathf.Lerp(_timeTrailSpeed, speed, 1f - Mathf.Exp(-(speed > _timeTrailSpeed ? 22f : 9f) * dt));
            if (dist < 0.004f) return;

            float power = Mathf.Clamp01(_timeTrailSpeed / TimeTrailFullSpeed);
            Vector2 lift = TimeRibbonHeight + Vector2.up * (_playerGo.transform.position.y - pos.y);
            _timeRibbon?.Follow(pos + lift, dashing ? 0.75f : power);

            // Pendant un dash, la chauve-souris a deja ses propres echos : seul le ruban continue
            if (dashing)
            {
                _timeTrailDist = 0f;
                return;
            }
            Vector2 dir = move / dist;
            _timeTrailDist += dist;
            float spacing = CrimsonVfxSettings.VfxLevel == CrimsonVfxSettings.LevelLow ? TimeEchoSpacing * 1.8f : TimeEchoSpacing;
            if (_timeTrailDist >= spacing)
            {
                _timeTrailDist = Mathf.Min(_timeTrailDist - spacing, spacing * 0.5f);
                DropTimeEcho(dir, power);
            }
            _timeTrailStepDist += dist;
            if (_timeTrailStepDist >= 1.05f)
            {
                _timeTrailStepDist = 0f;
                KickTimeSand(pos, dir, power);
            }
        }

        private void DropTimeEcho(Vector2 dir, float power)
        {
            Sprite sprite = _playerSr.sprite;
            if (_timeEchoMat == null || sprite == null || power < 0.12f) return;
            int i = _timeEchoNext;
            _timeEchoNext = (_timeEchoNext + 1) % TimeEchoMax;
            SpriteRenderer sr = _timeEchoes[i].Sr;
            if (sr == null)
            {
                sr = _timeEchoes[i].Sr = CreateSlowMoBadgePart("TimeEcho", null);
                sr.sharedMaterial = _timeEchoMat;
            }
            if (_timeEchoes[i].Life <= 0f) _timeEchoAlive++;
            Transform body = _playerSr.transform;
            sr.sprite = sprite;
            sr.flipX = _playerSr.flipX;
            sr.transform.position = body.position;
            sr.transform.rotation = body.rotation;
            sr.transform.localScale = body.lossyScale;
            _timeEchoes[i].Pos = _playerPos;
            _timeEchoes[i].Age = 0f;
            _timeEchoes[i].Life = TimeEchoLife * Mathf.Lerp(0.7f, 1f, power);
            _timeEchoes[i].Run = new Vector4(sr.flipX ? -dir.x : dir.x, dir.y, 0f, power);

            Texture2D tex = sprite.texture;
            Rect r = sprite.rect;
            // Un pixel du dessin d'origine peut couvrir 2 ou 3 pixels de l'image a contour fin
            float step = Mathf.Max(1f, sprite.pixelsPerUnit / Mathf.Max(1f, CharacterContour.GetSource(sprite).pixelsPerUnit));
            _timeEchoProps.Clear();
            _timeEchoProps.SetTexture("_MainTex", tex);
            _timeEchoProps.SetVector(TimeEchoShape, new Vector4(tex.width, tex.height, step, i + 1));
            _timeEchoProps.SetVector(TimeEchoCell, new Vector4(r.xMin / tex.width, r.yMin / tex.height, r.xMax / tex.width, r.yMax / tex.height));
            _timeEchoProps.SetVector(TimeEchoRun, _timeEchoes[i].Run);
            sr.SetPropertyBlock(_timeEchoProps);
            sr.enabled = true;
        }

        private void AgeTimeEchoes(float dt, int order)
        {
            if (_timeEchoAlive == 0) return;
            float grains = 0f;
            for (int i = 0; i < TimeEchoMax; i++)
            {
                if (_timeEchoes[i].Life <= 0f) continue;
                _timeEchoes[i].Age += dt;
                float t = _timeEchoes[i].Age / _timeEchoes[i].Life;
                SpriteRenderer sr = _timeEchoes[i].Sr;
                if (t >= 1f)
                {
                    _timeEchoes[i].Life = 0f;
                    sr.enabled = false;
                    _timeEchoAlive--;
                    continue;
                }
                Vector4 run = _timeEchoes[i].Run;
                run.z = t;
                sr.GetPropertyBlock(_timeEchoProps);
                _timeEchoProps.SetVector(TimeEchoRun, run);
                sr.SetPropertyBlock(_timeEchoProps);
                sr.color = new Color(1f, 1f, 1f, Mathf.Lerp(0.92f, 0.50f, t));
                sr.sortingOrder = order - 1 - Mathf.CeilToInt(t * 20f);

                // Le sable part de l'echo, d'autant plus qu'il s'effrite
                grains += dt * 26f * run.w * CrimsonVfxSettings.ParticleScale;
                if (t > 0.12f && _timeSandDebt + grains >= 1f)
                {
                    _timeSandDebt = Mathf.Max(0f, _timeSandDebt + grains - 1f);
                    grains = 0f;
                    Vector2 dir = new Vector2(sr.flipX ? -run.x : run.x, run.y);
                    float height = Random.Range(0.10f, 1.25f);
                    Vector2 at = _timeEchoes[i].Pos + new Vector2(Random.Range(-0.30f, 0.30f), 0f) - dir * 0.15f;
                    _timeSand?.Add(Random.value < 0.35f ? SlowMoSandMesh.BigGrain : SlowMoSandMesh.Grain, at, height,
                        -dir * Random.Range(0.2f, 1.5f), Random.Range(-0.2f, 0.9f), 5.5f, 2.2f, Random.Range(0.28f, 0.55f));
                }
            }
            _timeSandDebt = Mathf.Min(1f, _timeSandDebt + grains);
        }

        // Chaque foulee souleve une bouffee de sable, et parfois un morceau d'engrenage
        private void KickTimeSand(Vector2 pos, Vector2 dir, float power)
        {
            if (_timeSand == null || power < 0.35f) return;
            Vector2 foot = pos - dir * 0.22f + Vector2.up * 0.04f;
            _timeSand.Add(SlowMoSandMesh.Puff, foot, 0.06f, -dir * 0.7f, 0.25f, 0f, 3f, 0.34f);
            int n = Mathf.RoundToInt(4f * CrimsonVfxSettings.ParticleScale);
            for (int i = 0; i < n; i++)
            {
                Vector2 v = -dir * Random.Range(0.6f, 2.4f) + new Vector2(Random.Range(-0.7f, 0.7f), Random.Range(-0.4f, 0.4f));
                _timeSand.Add(i % 2, foot, 0.05f, v, Random.Range(1.2f, 2.6f), 9f, 1.2f, Random.Range(0.35f, 0.55f));
            }
            if (Random.value < 0.55f * CrimsonVfxSettings.ParticleScale)
                _timeSand.Add(Random.value < 0.5f ? SlowMoSandMesh.Gear : SlowMoSandMesh.Shard, foot, 0.05f,
                    -dir * Random.Range(0.8f, 1.8f) + new Vector2(Random.Range(-0.6f, 0.6f), 0f), Random.Range(2.2f, 3.0f), 9f, 0.8f, 0.62f);
        }

        // Le declenchement projette du sable qui reste fige en l'air : le temps vient de s'arreter
        private void BurstTimeSand(Vector2 center, bool enter)
        {
            if (!CrimsonVfxSettings.DecorativeFxEnabled) return;
            EnsureTimeTrail();
            if (_timeSand == null) return;
            if (!enter) _timeSand.Release();
            int n = Mathf.RoundToInt((enter ? 64f : 30f) * CrimsonVfxSettings.ParticleScale);
            for (int i = 0; i < n; i++)
            {
                float ang = (i + Random.value) / n * Mathf.PI * 2f;
                Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang) * 0.86f);
                bool part = i % 9 == 4;
                int cell = part ? (i % 2 == 0 ? SlowMoSandMesh.Gear : SlowMoSandMesh.Shard) : (i % 5 < 2 ? SlowMoSandMesh.BigGrain : SlowMoSandMesh.Grain);
                if (enter)
                {
                    bool hang = i % 5 != 0;
                    _timeSand.Add(cell, center + dir * 0.4f, 0.5f, dir * Random.Range(5f, 21f), Random.Range(0.5f, 4.2f), 8f,
                        hang ? 5.2f : 3f, hang ? 30f : Random.Range(0.45f, 0.8f), hang);
                }
                else
                {
                    _timeSand.Add(cell, center + dir * Random.Range(2.4f, 3.3f), 0.2f, -dir * Random.Range(3f, 7f), Random.Range(1.4f, 3.4f), 13f,
                        2f, Random.Range(0.5f, 0.8f));
                }
            }
        }

        // Le ruban se range comme un corps au sol et passe devant les echos ; toute la trainee reste derriere les ennemis qu'elle croise
        private int GetTimeTrailOrder()
        {
            int order = Mathf.RoundToInt(-_playerPos.y * 100f) + 30;
            if (_timeRibbon == null || !_timeRibbon.Alive) return order;
            Rect area = _timeRibbon.GetArea();
            order = Mathf.Max(order, Mathf.RoundToInt(-(area.yMin - TimeRibbonHeight.y) * 100f) + 30);
            area = Rect.MinMaxRect(area.xMin - 0.5f, area.yMin - 0.65f, area.xMax + 0.5f, area.yMax + 0.9f);
            for (int i = 0; i < _enemies.Count; i++)
            {
                EnemyEntity e = _enemies[i];
                if (e != null) order = StayBehind(order, area, e.Sr);
            }
            if (_bossActive) order = StayBehind(order, area, _bossSr);
            return Mathf.Clamp(order, -9900, TimeSandOrder - 1);
        }

        private static int StayBehind(int order, Rect area, SpriteRenderer other)
        {
            if (other == null || !other.enabled || other.sprite == null) return order;
            return area.Overlaps(GetSlowMoBodyRect(other, GetSlowMoSpriteInfo(other.sprite))) ? Mathf.Min(order, other.sortingOrder - 4) : order;
        }
    }
}
