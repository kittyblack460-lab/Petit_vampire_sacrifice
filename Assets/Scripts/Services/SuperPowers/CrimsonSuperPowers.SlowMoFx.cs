using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // Temps Ralenti : onde de depart en pixels nets et traits de temps laisses derriere les projectiles ralentis
        private const int ChronoWaveOrder = -9960; // au sol, au-dessus du cadran, sous les personnages
        private const float ChronoWaveEnterSec = 0.46f;
        private const float ChronoWaveExitSec = 0.30f;
        private const int ChronoWaveExitFrame = 7; // le retour part d'une onde encore entiere

        private readonly SpriteRenderer[] _chronoWaveQuarters = new SpriteRenderer[4];
        private float _chronoWaveTime = -1f;
        private bool _chronoWaveEnter;

        private const int TimeDashMax = 48;
        private const int TimeDashOrder = 5395; // sous les fleches (5400) et le vampire
        private const float TimeDashSpacing = 0.56f;
        private const float TimeDashBehind = 0.86f; // juste derriere l'empennage

        private struct TimeDash
        {
            public SpriteRenderer Sr;
            public float Age;
            public float Life;
        }

        private readonly TimeDash[] _timeDashes = new TimeDash[TimeDashMax];
        private readonly Dictionary<object, Vector2> _timeDashLast = new Dictionary<object, Vector2>();
        private int _timeDashNext;
        private int _timeDashAlive;
        private bool _timeDashSeed;

        private void StartChronoWave(Vector2 center, bool enter)
        {
            if (enter) _timeDashSeed = true;
            BurstTimeSand(center, enter);
            StartSlowMoDial(enter);
            if (!CrimsonVfxSettings.DecorativeFxEnabled) return;
            for (int i = 0; i < 4; i++)
            {
                if (_chronoWaveQuarters[i] == null)
                    _chronoWaveQuarters[i] = CreateSlowMoBadgePart("ChronoWave", null);
                SpriteRenderer sr = _chronoWaveQuarters[i];
                sr.sortingOrder = ChronoWaveOrder;
                sr.transform.position = new Vector3(center.x, center.y, 0f);
                sr.transform.rotation = Quaternion.Euler(0f, 0f, 90f * i);
            }
            _chronoWaveEnter = enter;
            _chronoWaveTime = 0f;
        }

        private void ResetSlowMoFx()
        {
            HideChronoWave();
            ResetSlowMoDial();
            ResetTimeTrail();
            for (int i = 0; i < TimeDashMax; i++)
            {
                _timeDashes[i].Life = 0f;
                if (_timeDashes[i].Sr != null) _timeDashes[i].Sr.enabled = false;
            }
            _timeDashAlive = 0;
            _timeDashSeed = false;
            _timeDashLast.Clear();
        }

        private void HideChronoWave()
        {
            _chronoWaveTime = -1f;
            for (int i = 0; i < 4; i++)
                if (_chronoWaveQuarters[i] != null) _chronoWaveQuarters[i].enabled = false;
        }

        private void LateUpdateSlowMoFx(float dt)
        {
            UpdateChronoWave(dt);
            LateUpdateSlowMoDial(dt);
            LateUpdateTimeTrail(dt);
            if (_timeDashAlive > 0) AgeTimeDashes(dt);

            if (!IsSlowMoSuperActive())
            {
                if (_timeDashLast.Count > 0) _timeDashLast.Clear();
                return;
            }
            if (!CrimsonVfxSettings.DecorativeFxEnabled) return;

            for (int i = 0; i < _projectiles.Count; i++)
            {
                ProjectileEntity p = _projectiles[i];
                if (p != null && p.Go != null) TrackTimeDashes(p, p.Pos, p.Vel);
            }
            for (int i = 0; i < _bossProjectiles.Count; i++)
            {
                BossProjectile p = _bossProjectiles[i];
                if (p != null && p.Go != null) TrackTimeDashes(p, p.Pos, p.Vel);
            }
            _timeDashSeed = false;
        }

        private static int GetChronoWaveFrame(float t, bool enter) => enter
            ? Mathf.FloorToInt(t * SlowMoArt.WaveFrames)
            : Mathf.FloorToInt((1f - t * t) * ChronoWaveExitFrame);

        /// <summary>Rayon interieur de l'onde affichee, en pixels : le cadran s'ouvre et se referme avec elle.</summary>
        private float GetChronoWaveRadius()
        {
            if (_chronoWaveTime < 0f) return -1f;
            float t = Mathf.Clamp01(_chronoWaveTime / (_chronoWaveEnter ? ChronoWaveEnterSec : ChronoWaveExitSec));
            float f = GetChronoWaveFrame(t, _chronoWaveEnter) / (SlowMoArt.WaveFrames - 1f);
            return 30f + 219f * (1f - Mathf.Pow(1f - Mathf.Clamp01(f), 2.3f)) - 9f;
        }

        private void UpdateChronoWave(float dt)
        {
            if (_chronoWaveTime < 0f) return;
            float t = _chronoWaveTime / (_chronoWaveEnter ? ChronoWaveEnterSec : ChronoWaveExitSec);
            if (t >= 1f)
            {
                HideChronoWave();
                return;
            }
            int frame = GetChronoWaveFrame(t, _chronoWaveEnter);
            Sprite sp = SlowMoArt.GetWaveQuarter(frame);
            Color col = new Color(1f, 1f, 1f, _chronoWaveEnter ? 0.92f : Mathf.Lerp(0.30f, 0.85f, t));
            for (int i = 0; i < 4; i++)
            {
                _chronoWaveQuarters[i].sprite = sp;
                _chronoWaveQuarters[i].color = col;
                _chronoWaveQuarters[i].enabled = sp != null;
            }
            _chronoWaveTime += dt;
        }

        // Des traits immobiles, a intervalle regulier : on lit d'un coup d'oeil le chemin et la lenteur du tir
        private void TrackTimeDashes(object key, Vector2 pos, Vector2 vel)
        {
            float speed = vel.magnitude * 0.20f;
            if (speed < 0.05f) return;
            Vector2 dir = vel.normalized;
            int perShot = CrimsonVfxSettings.VfxLevel == CrimsonVfxSettings.LevelLow ? 2 : 4;
            float life = Mathf.Clamp(perShot * TimeDashSpacing / speed, 0.5f, 1.8f);

            if (!_timeDashLast.TryGetValue(key, out Vector2 last))
            {
                _timeDashLast[key] = pos;
                // Tirs deja en vol au declenchement : leur trainee existe tout de suite
                if (_timeDashSeed)
                    for (int n = perShot - 1; n >= 0; n--)
                        DropTimeDash(pos - dir * (TimeDashBehind + n * TimeDashSpacing), dir, life, life * n / perShot);
                return;
            }
            if ((pos - last).sqrMagnitude < TimeDashSpacing * TimeDashSpacing) return;
            _timeDashLast[key] = pos;
            DropTimeDash(pos - dir * TimeDashBehind, dir, life, 0f);
        }

        private void DropTimeDash(Vector2 pos, Vector2 dir, float life, float age)
        {
            int i = _timeDashNext;
            _timeDashNext = (_timeDashNext + 1) % TimeDashMax;
            if (_timeDashes[i].Sr == null) _timeDashes[i].Sr = CreateSlowMoBadgePart("TimeDash", null);
            if (_timeDashes[i].Life <= 0f) _timeDashAlive++;
            SpriteRenderer sr = _timeDashes[i].Sr;
            sr.sortingOrder = TimeDashOrder;
            sr.transform.position = new Vector3(pos.x, pos.y, 0f);
            sr.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
            _timeDashes[i].Life = life;
            _timeDashes[i].Age = age;
            ShowTimeDash(i);
        }

        private void AgeTimeDashes(float dt)
        {
            for (int i = 0; i < TimeDashMax; i++)
            {
                if (_timeDashes[i].Life <= 0f) continue;
                _timeDashes[i].Age += dt;
                if (_timeDashes[i].Age >= _timeDashes[i].Life)
                {
                    _timeDashes[i].Life = 0f;
                    _timeDashes[i].Sr.enabled = false;
                    _timeDashAlive--;
                    continue;
                }
                ShowTimeDash(i);
            }
        }

        private void ShowTimeDash(int i)
        {
            float t = _timeDashes[i].Age / _timeDashes[i].Life;
            SpriteRenderer sr = _timeDashes[i].Sr;
            sr.sprite = SlowMoArt.GetTimeDash(Mathf.FloorToInt(t * SlowMoArt.DashStages));
            sr.color = new Color(1f, 1f, 1f, Mathf.Lerp(1f, 0.70f, t));
            sr.enabled = sr.sprite != null;
        }
    }
}
