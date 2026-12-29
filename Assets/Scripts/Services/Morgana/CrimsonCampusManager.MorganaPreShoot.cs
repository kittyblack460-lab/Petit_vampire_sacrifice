using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // ANIMATION DE PRE-SHOOT (TELEGRAPHIE D'ANTICIPATION) DE MORGANA
        // - Pose dediee PreShootWindup (frames 0..3 synchronisees sur la charge)
        // - Lueur rouge qui grossit au bout du baton
        // - Zones au sol : MorganaTelegraphs.cs
        // =====================================================================
        private enum MorganaPreShootKind
        {
            None = 0,
            OrbFan = 1,
            CurseWave = 2,
            EclipseBeams = 3,
            LanceStorm = 4,
            Shockwave = 5
        }

        private MorganaPreShootKind _morganaPreShootKind = MorganaPreShootKind.None;
        private float _morganaPreShootElapsed;
        private float _morganaPreShootDuration = 0.68f;
        private float _morganaPreShootAimAngle;
        private float _morganaPreShootGlobalGap;
        private float _morganaPreShootSparkCd;

        private GameObject _morganaPreShootCoreGo;
        private SpriteRenderer _morganaPreShootCoreSr;

        private bool IsMorganaPreShooting()
        {
            return _morganaPreShootKind != MorganaPreShootKind.None;
        }

        private float GetMorganaPreShootProgress01()
        {
            if (_morganaPreShootKind == MorganaPreShootKind.None) return 0f;
            return Mathf.Clamp01(_morganaPreShootElapsed / Mathf.Max(0.05f, _morganaPreShootDuration));
        }

        private int GetMorganaPreShootAnimFrame()
        {
            return Mathf.Clamp(Mathf.FloorToInt(GetMorganaPreShootProgress01() * 4f), 0, 3);
        }

        private void ResetMorganaPreShootState()
        {
            _morganaPreShootKind = MorganaPreShootKind.None;
            _morganaPreShootElapsed = 0f;
            _morganaPreShootDuration = 0.68f;
            _morganaPreShootAimAngle = 0f;
            _morganaPreShootGlobalGap = 0f;
            _morganaPreShootSparkCd = 0f;
            HideMorganaPreShootVisuals();
        }

        private void CancelMorganaPreShoot()
        {
            _morganaPreShootKind = MorganaPreShootKind.None;
            _morganaPreShootElapsed = 0f;
            _morganaPreShootSparkCd = 0f;
            HideMorganaPreShootVisuals();
        }

        private void BeginMorganaPreShoot(MorganaPreShootKind kind, float duration)
        {
            _morganaPreShootKind = kind;
            _morganaPreShootElapsed = 0f;
            _morganaPreShootDuration = Mathf.Max(0.35f, duration);
            _morganaPreShootSparkCd = 0f;

            Vector2 origin = _morganaPos + Vector2.up * 0.68f;
            if (kind == MorganaPreShootKind.OrbFan)
            {
                Vector2 aimTarget = IsPlayerInvisible()
                    ? (origin + new Vector2(Mathf.Cos(UnityEngine.Random.Range(0f, Mathf.PI * 2f)), Mathf.Sin(UnityEngine.Random.Range(0f, Mathf.PI * 2f))) * 6f)
                    : (_morganaLastKnownPlayerPos + Vector2.up * 0.35f);
                Vector2 toTarget = aimTarget - origin;
                _morganaPreShootAimAngle = toTarget.sqrMagnitude > 0.01f ? Mathf.Atan2(toTarget.y, toTarget.x) : -Mathf.PI * 0.5f;
                BeginMorganaOrbAim();
            }
            else if (kind == MorganaPreShootKind.LanceStorm)
            {
                _morganaLanceWaveAngleOffset = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                _morganaPreShootAimAngle = _morganaLanceWaveAngleOffset;
            }
            else if (kind == MorganaPreShootKind.Shockwave)
            {
                _morganaPreShootAimAngle = PickMorganaShockwaveGapAngle(_morganaPos);
            }
            else
            {
                Vector2 toTarget = (_morganaLastKnownPlayerPos + Vector2.up * 0.35f) - origin;
                _morganaPreShootAimAngle = toTarget.sqrMagnitude > 0.01f ? Mathf.Atan2(toTarget.y, toTarget.x) : -Mathf.PI * 0.5f;
            }

            EnsureMorganaPreShootVisuals();
            UpdateMorganaPreShootVisuals(0f);
            _audio?.PlayAt("morgana_curse_warn", _morganaPos);
        }

        private bool UpdateMorganaPreShoot(float bossDt, float ngScale)
        {
            if (_morganaPreShootGlobalGap > 0f)
                _morganaPreShootGlobalGap = Mathf.Max(0f, _morganaPreShootGlobalGap - bossDt);

            if (_morganaPreShootKind == MorganaPreShootKind.None)
            {
                HideMorganaPreShootVisuals();
                return false;
            }

            _morganaPreShootElapsed += bossDt;
            float prog = GetMorganaPreShootProgress01();

            if (_morganaPreShootKind == MorganaPreShootKind.OrbFan)
                UpdateMorganaOrbAim(bossDt, prog);

            // Pre-shoot visual kept calm and minimal (no bright spark storm around Morgana)
            UpdateMorganaPreShootVisuals(prog);

            if (_morganaPreShootElapsed >= _morganaPreShootDuration)
            {
                MorganaPreShootKind firedKind = _morganaPreShootKind;
                _morganaPreShootKind = MorganaPreShootKind.None;
                _morganaPreShootElapsed = 0f;
                HideMorganaPreShootVisuals();
                ExecuteMorganaPreShootRelease(firedKind);
                _morganaPreShootGlobalGap = (_morganaDuelPhase >= 3 ? 0.42f : 0.52f) * ngScale;
            }

            return true;
        }

        private void ExecuteMorganaPreShootRelease(MorganaPreShootKind kind)
        {
            switch (kind)
            {
                case MorganaPreShootKind.OrbFan:
                    FireMorganaOrbFan();
                    break;
                case MorganaPreShootKind.CurseWave:
                {
                    _morganaCastPoseTimer = 0.48f;
                    int circleCount = _morganaDuelPhase >= 3 ? 3 : (_morganaDuelPhase == 2 ? 3 : 2);
                    if (_morganaIsNgPlusDuel) circleCount += 1;
                    SpawnMorganaCurseWave(circleCount);
                    break;
                }
                case MorganaPreShootKind.EclipseBeams:
                    SpawnMorganaRotatingEclipseBeams();
                    break;
                case MorganaPreShootKind.LanceStorm:
                    FireMorganaLanceWave(_morganaLanceWaveAngleOffset);
                    _morganaLanceSecondWaveLeft = MorganaLanceSecondWaveSec;
                    break;
                case MorganaPreShootKind.Shockwave:
                    _morganaCastPoseTimer = 0.52f;
                    SpawnMorganaShockwave(_morganaPos, _morganaIsNgPlusDuel ? 9.0f : 8.2f, _morganaPreShootAimAngle, false);
                    break;
            }
        }

        private void EnsureMorganaPreShootVisuals()
        {
            if (_morganaPreShootCoreGo != null) return;
            _morganaPreShootCoreGo = new GameObject("MorganaPreShootCore");
            _morganaPreShootCoreSr = _morganaPreShootCoreGo.AddComponent<SpriteRenderer>();
            _morganaPreShootCoreSr.sortingOrder = 5495;
        }

        private void UpdateMorganaPreShootVisuals(float prog)
        {
            UpdateMorganaChargeOrbs(prog);
            if (_morganaPreShootCoreGo == null) return;
            _morganaPreShootCoreGo.SetActive(true);
            _morganaPreShootCoreSr.sprite = MorganaFxArt.Once("charge", prog); // filets rouges aspires vers le baton
            Vector2 tip = GetMorganaStaffTip();
            _morganaPreShootCoreGo.transform.position = new Vector3(tip.x, tip.y, 0f);
            _morganaPreShootCoreGo.transform.localScale = Vector3.one * (MorganaUsesBossArt ? 0.95f : 0.70f);
            _morganaPreShootCoreSr.color = new Color(1f, 1f, 1f, Mathf.Lerp(0.55f, 1f, prog));
        }

        private void HideMorganaPreShootVisuals()
        {
            HideMorganaChargeOrbs();
            if (_morganaPreShootCoreGo != null) _morganaPreShootCoreGo.SetActive(false);
        }

        private void DestroyMorganaPreShootVisuals()
        {
            DestroyMorganaChargeOrbs();
            if (_morganaPreShootCoreGo != null) Destroy(_morganaPreShootCoreGo);
            _morganaPreShootCoreGo = null;
            _morganaPreShootCoreSr = null;
            _morganaPreShootKind = MorganaPreShootKind.None;
            _morganaPreShootElapsed = 0f;
            _morganaPreShootGlobalGap = 0f;
            _morganaPreShootSparkCd = 0f;
        }
    }
}
