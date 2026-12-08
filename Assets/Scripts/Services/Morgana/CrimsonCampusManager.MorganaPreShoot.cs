using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // ANIMATION DE PRE-SHOOT (TELEGRAPHIE D'ANTICIPATION) DE MORGANA
        // - Pose dediee PreShootWindup (frames 0..3 synchronisees sur la charge)
        // - Anneau qui se contracte autour de Morgana + orbe de charge lumineux
        // - Lignes de visee verrouillees (eventail d'orbes / tempete de lances)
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

        private const int MorganaPreShootMaxLines = 8;

        private MorganaPreShootKind _morganaPreShootKind = MorganaPreShootKind.None;
        private float _morganaPreShootElapsed;
        private float _morganaPreShootDuration = 0.68f;
        private float _morganaPreShootAimAngle;
        private float _morganaPreShootSpreadDeg = 62f;
        private float _morganaPreShootGlobalGap;
        private float _morganaPreShootSparkCd;

        private GameObject _morganaPreShootRingGo;
        private SpriteRenderer _morganaPreShootRingSr;
        private GameObject _morganaPreShootCoreGo;
        private SpriteRenderer _morganaPreShootCoreSr;
        private GameObject[] _morganaPreShootLineGos;
        private SpriteRenderer[] _morganaPreShootLineSrs;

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
            _morganaPreShootSpreadDeg = 62f;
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
                _morganaPreShootSpreadDeg = _morganaDuelPhase >= 3 ? 104f : (_morganaDuelPhase == 2 ? 76f : 60f);
            }
            else if (kind == MorganaPreShootKind.LanceStorm)
            {
                _morganaLanceWaveAngleOffset = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                _morganaPreShootAimAngle = _morganaLanceWaveAngleOffset;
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

            // Suivi doux de la visee sur les premiers 45%, puis verrouillage net pour que le joueur puisse esquiver
            if (_morganaPreShootKind == MorganaPreShootKind.OrbFan && prog < 0.45f && !IsPlayerInvisible())
            {
                Vector2 origin = _morganaPos + Vector2.up * 0.68f;
                Vector2 toPlayer = (_morganaLastKnownPlayerPos + Vector2.up * 0.35f) - origin;
                if (toPlayer.sqrMagnitude > 0.04f)
                {
                    float targetAng = Mathf.Atan2(toPlayer.y, toPlayer.x);
                    _morganaPreShootAimAngle = Mathf.LerpAngle(_morganaPreShootAimAngle * Mathf.Rad2Deg, targetAng * Mathf.Rad2Deg, Mathf.Min(1f, bossDt * 6.5f)) * Mathf.Deg2Rad;
                }
            }

            // Etincelles convergentes vers le baton pendant la charge
            if (CrimsonVfxSettings.DecorativeFxEnabled)
            {
                _morganaPreShootSparkCd -= bossDt;
                if (_morganaPreShootSparkCd <= 0f)
                {
                    _morganaPreShootSparkCd = 0.14f;
                    float ang = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                    float rad = Mathf.Lerp(2.1f, 0.55f, prog);
                    Vector2 sparkPos = _morganaPos + Vector2.up * 0.85f + new Vector2(Mathf.Cos(ang) * rad, Mathf.Sin(ang) * rad * 0.72f);
                    Color sparkCol = prog > 0.68f ? GameCatalog.Hex("#fef08a") : GameCatalog.Hex("#ff2a55");
                    SpawnBurst(sparkPos, 2, sparkCol);
                }
            }

            UpdateMorganaPreShootVisuals(prog);

            if (_morganaPreShootElapsed >= _morganaPreShootDuration)
            {
                MorganaPreShootKind firedKind = _morganaPreShootKind;
                float lockedAng = _morganaPreShootAimAngle;
                _morganaPreShootKind = MorganaPreShootKind.None;
                _morganaPreShootElapsed = 0f;
                HideMorganaPreShootVisuals();
                ExecuteMorganaPreShootRelease(firedKind, lockedAng, ngScale);
                _morganaPreShootGlobalGap = (_morganaDuelPhase >= 3 ? 0.42f : 0.52f) * ngScale;
            }

            return true;
        }

        private void ExecuteMorganaPreShootRelease(MorganaPreShootKind kind, float lockedAngle, float ngScale)
        {
            switch (kind)
            {
                case MorganaPreShootKind.OrbFan:
                    FireMorganaOrbFan(lockedAngle);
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
                    _morganaLanceSecondWaveLeft = 0.68f * ngScale;
                    break;
                case MorganaPreShootKind.Shockwave:
                    _morganaCastPoseTimer = 0.52f;
                    SpawnMorganaShockwave(_morganaPos, _morganaIsNgPlusDuel ? 9.4f : 8.2f);
                    break;
            }
        }

        private void EnsureMorganaPreShootVisuals()
        {
            if (_morganaPreShootRingGo == null)
            {
                _morganaPreShootRingGo = new GameObject("MorganaPreShootRing");
                _morganaPreShootRingSr = _morganaPreShootRingGo.AddComponent<SpriteRenderer>();
                _morganaPreShootRingSr.sprite = PixelSpriteFactory.GetRingSprite(
                    "morgana_preshoot_ring",
                    64,
                    new Color(1f, 0.25f, 0.42f, 0.14f),
                    GameCatalog.Hex("#fde047"),
                    4.2f);
                _morganaPreShootRingSr.sortingOrder = 5460;
            }

            if (_morganaPreShootCoreGo == null)
            {
                _morganaPreShootCoreGo = new GameObject("MorganaPreShootCore");
                _morganaPreShootCoreSr = _morganaPreShootCoreGo.AddComponent<SpriteRenderer>();
                _morganaPreShootCoreSr.sprite = PixelSpriteFactory.GetRingSprite(
                    "morgana_preshoot_core",
                    32,
                    new Color(1f, 0.94f, 0.65f, 0.85f),
                    Color.white,
                    3.2f);
                _morganaPreShootCoreSr.sortingOrder = 5495;
            }

            if (_morganaPreShootLineGos == null || _morganaPreShootLineGos.Length != MorganaPreShootMaxLines)
            {
                _morganaPreShootLineGos = new GameObject[MorganaPreShootMaxLines];
                _morganaPreShootLineSrs = new SpriteRenderer[MorganaPreShootMaxLines];
            }

            Sprite rectSp = PixelSpriteFactory.GetSolidRectSprite("morgana_preshoot_line_rect", 8, 8, Color.white, 8f);
            for (int i = 0; i < MorganaPreShootMaxLines; i++)
            {
                if (_morganaPreShootLineGos[i] == null)
                {
                    GameObject go = new GameObject("MorganaPreShootLine_" + i);
                    SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                    sr.sprite = rectSp;
                    sr.sortingOrder = 5425;
                    go.SetActive(false);
                    _morganaPreShootLineGos[i] = go;
                    _morganaPreShootLineSrs[i] = sr;
                }
            }
        }

        private void UpdateMorganaPreShootVisuals(float prog)
        {
            if (_morganaPreShootRingGo == null || _morganaPreShootCoreGo == null) return;

            GetMorganaThemeColors(out Color primary, out Color secondary, out Color accent);
            Color warnCrimson = GameCatalog.Hex("#ff2a55");
            Color warnGold = GameCatalog.Hex("#fef08a");
            Color chargeCol = Color.Lerp(warnCrimson, warnGold, prog * 0.78f);
            if (prog > 0.82f)
                chargeCol = Color.Lerp(chargeCol, Color.white, (prog - 0.82f) / 0.18f);

            float hover = Mathf.Sin(_morganaAnimT * 3.8f) * 0.20f + 0.34f * EaseOutCubic(prog);
            Vector2 center = _morganaPos + Vector2.up * (0.78f + hover);
            float pulse = 0.5f + 0.5f * Mathf.Sin(prog * Mathf.PI * 6f);

            // 1. Contracting telegraph ring closing onto Morgana as shot nears release
            _morganaPreShootRingGo.SetActive(true);
            _morganaPreShootRingGo.transform.position = new Vector3(center.x, center.y, 0f);
            _morganaPreShootRingGo.transform.Rotate(0f, 0f, Time.deltaTime * (160f + prog * 220f));
            float ringScale = _morganaPreShootKind == MorganaPreShootKind.Shockwave
                ? Mathf.Lerp(1.10f, 3.30f, prog)
                : Mathf.Lerp(3.20f, 0.62f, EaseOutCubic(prog));
            _morganaPreShootRingGo.transform.localScale = Vector3.one * ringScale;
            if (_morganaPreShootRingSr != null)
                _morganaPreShootRingSr.color = new Color(chargeCol.r, chargeCol.g, chargeCol.b, 0.36f + 0.62f * prog);

            // 2. Growing blazing charge orb on Morgana's raised staff tip
            bool facingLeft = _playerPos.x < _morganaPos.x;
            float sideOff = facingLeft ? -0.58f : 0.58f;
            Vector2 orbPos = new Vector2(_morganaPos.x + sideOff, _morganaPos.y + 1.48f + hover);
            _morganaPreShootCoreGo.SetActive(true);
            _morganaPreShootCoreGo.transform.position = new Vector3(orbPos.x, orbPos.y, 0f);
            float coreScale = Mathf.Lerp(0.18f, 1.08f, prog) * (0.90f + 0.18f * pulse);
            _morganaPreShootCoreGo.transform.localScale = Vector3.one * coreScale;
            if (_morganaPreShootCoreSr != null)
                _morganaPreShootCoreSr.color = new Color(chargeCol.r, chargeCol.g, chargeCol.b, 0.55f + 0.45f * prog);

            // 3. Directional aim preview lines (OrbFan cone / LanceStorm radial spokes)
            if (_morganaPreShootLineGos == null) return;
            for (int i = 0; i < _morganaPreShootLineGos.Length; i++)
            {
                if (_morganaPreShootLineGos[i] != null)
                    _morganaPreShootLineGos[i].SetActive(false);
            }

            if (_morganaPreShootKind == MorganaPreShootKind.OrbFan && !IsPlayerInvisible())
            {
                float halfRad = (_morganaPreShootSpreadDeg * 0.5f) * Mathf.Deg2Rad;
                float[] angles = { _morganaPreShootAimAngle - halfRad, _morganaPreShootAimAngle, _morganaPreShootAimAngle + halfRad };
                bool locked = prog >= 0.45f;
                float lineLen = Mathf.Lerp(4.2f, 9.5f, EaseOutCubic(prog));
                float lineW = locked ? Mathf.Lerp(0.08f, 0.16f, prog) : 0.07f;
                float lineAlpha = (locked ? (0.34f + 0.36f * pulse) : 0.24f) * Mathf.Lerp(0.45f, 1.0f, prog);
                Color lineCol = locked ? chargeCol : Color.Lerp(primary, warnCrimson, 0.55f);

                for (int i = 0; i < angles.Length && i < _morganaPreShootLineGos.Length; i++)
                {
                    float a = angles[i];
                    Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                    Vector2 mid = center + dir * (lineLen * 0.5f);
                    GameObject go = _morganaPreShootLineGos[i];
                    SpriteRenderer sr = _morganaPreShootLineSrs[i];
                    go.SetActive(true);
                    go.transform.position = new Vector3(mid.x, mid.y, 0f);
                    go.transform.rotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg);
                    go.transform.localScale = new Vector3(lineLen, i == 1 ? lineW * 1.25f : lineW, 1f);
                    sr.color = new Color(lineCol.r, lineCol.g, lineCol.b, i == 1 ? lineAlpha : lineAlpha * 0.72f);
                }
            }
            else if (_morganaPreShootKind == MorganaPreShootKind.LanceStorm)
            {
                int spokeCount = Mathf.Min(MorganaPreShootMaxLines, _morganaIsNgPlusDuel ? 8 : 8);
                float lineLen = Mathf.Lerp(3.0f, 7.6f, EaseOutCubic(prog));
                float lineW = Mathf.Lerp(0.06f, 0.14f, prog);
                float lineAlpha = (0.26f + 0.42f * pulse) * prog;
                Color lineCol = Color.Lerp(secondary, warnGold, prog * 0.65f);

                for (int i = 0; i < spokeCount; i++)
                {
                    float a = _morganaLanceWaveAngleOffset + i * (Mathf.PI * 2f / spokeCount);
                    Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                    Vector2 mid = center + dir * (lineLen * 0.5f);
                    GameObject go = _morganaPreShootLineGos[i];
                    SpriteRenderer sr = _morganaPreShootLineSrs[i];
                    go.SetActive(true);
                    go.transform.position = new Vector3(mid.x, mid.y, 0f);
                    go.transform.rotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg);
                    go.transform.localScale = new Vector3(lineLen, lineW, 1f);
                    sr.color = new Color(lineCol.r, lineCol.g, lineCol.b, lineAlpha);
                }
            }
            else if (_morganaPreShootKind == MorganaPreShootKind.CurseWave || _morganaPreShootKind == MorganaPreShootKind.EclipseBeams)
            {
                float lineLen = Mathf.Lerp(1.6f, 4.2f, prog);
                float lineW = Mathf.Lerp(0.06f, 0.12f, prog);
                float lineAlpha = (0.25f + 0.35f * pulse) * prog;
                Color lineCol = Color.Lerp(primary, accent, prog * 0.75f);
                for (int i = 0; i < 4; i++)
                {
                    float a = _morganaAnimT * 2.2f + i * (Mathf.PI * 0.5f);
                    Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                    Vector2 mid = center + dir * (lineLen * 0.5f);
                    GameObject go = _morganaPreShootLineGos[i];
                    SpriteRenderer sr = _morganaPreShootLineSrs[i];
                    go.SetActive(true);
                    go.transform.position = new Vector3(mid.x, mid.y, 0f);
                    go.transform.rotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg);
                    go.transform.localScale = new Vector3(lineLen, lineW, 1f);
                    sr.color = new Color(lineCol.r, lineCol.g, lineCol.b, lineAlpha);
                }
            }
        }

        private void HideMorganaPreShootVisuals()
        {
            if (_morganaPreShootRingGo != null) _morganaPreShootRingGo.SetActive(false);
            if (_morganaPreShootCoreGo != null) _morganaPreShootCoreGo.SetActive(false);
            if (_morganaPreShootLineGos != null)
            {
                for (int i = 0; i < _morganaPreShootLineGos.Length; i++)
                {
                    if (_morganaPreShootLineGos[i] != null)
                        _morganaPreShootLineGos[i].SetActive(false);
                }
            }
        }

        private void DestroyMorganaPreShootVisuals()
        {
            if (_morganaPreShootRingGo != null) Destroy(_morganaPreShootRingGo);
            if (_morganaPreShootCoreGo != null) Destroy(_morganaPreShootCoreGo);
            _morganaPreShootRingGo = null;
            _morganaPreShootRingSr = null;
            _morganaPreShootCoreGo = null;
            _morganaPreShootCoreSr = null;
            if (_morganaPreShootLineGos != null)
            {
                for (int i = 0; i < _morganaPreShootLineGos.Length; i++)
                {
                    if (_morganaPreShootLineGos[i] != null)
                        Destroy(_morganaPreShootLineGos[i]);
                    _morganaPreShootLineGos[i] = null;
                    if (_morganaPreShootLineSrs != null)
                        _morganaPreShootLineSrs[i] = null;
                }
            }
            _morganaPreShootKind = MorganaPreShootKind.None;
            _morganaPreShootElapsed = 0f;
            _morganaPreShootGlobalGap = 0f;
            _morganaPreShootSparkCd = 0f;
        }
    }
}
