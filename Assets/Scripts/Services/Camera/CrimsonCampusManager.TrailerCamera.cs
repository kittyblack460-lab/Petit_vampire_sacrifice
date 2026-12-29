using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Cameras du mode trailer. Une methode par plan (TrailerFollow, TrailerDolly, TrailerPushIn, TrailerPullBack,
    /// TrailerOrbit), appelable par une touche ou par une scene filmee ; TrailerCut place la camera d'un coup.
    /// Chaque plan ne donne qu'un but : un amorti commun s'en approche, donc ni saut ni arret sec.
    /// </summary>
    public partial class CrimsonCampusManager
    {
        private enum TrailerShot { Follow, Dolly, PushIn, PullBack, Orbit, Count }

        private const float TrailerWideSize = 18.5f;  // montre un bon tiers du campus
        private const float TrailerCloseSize = 5.2f;
        private const float TrailerMoveIn = 2.4f;     // secondes pour quitter le plan precedent

        private TrailerShot _trailerShot;
        private float _trailerShotT;
        private Vector2 _trailerPos;
        private Vector2 _trailerVel;
        private float _trailerSize;
        private float _trailerSizeVel;
        private Vector2 _trailerFrom;
        private Vector2 _trailerDir;
        private Vector2 _trailerCenter;
        private float _trailerDistance;
        private float _trailerSpeed;
        private float _trailerRadius;
        private float _trailerPeriod;
        private float _trailerPhase;
        private float _trailerSizeFrom;
        private float _trailerSizeTo;
        private float _trailerDuration = 1f;
        private float _trailerReturnLeft;
        private bool _trailerWasView;
        private MapVariantDefinition _trailerMap;

        // =====================================================================
        // PLANS
        // =====================================================================
        /// <summary>Suivi doux du vampire, avec un leger retard. size 0 : cadrage habituel.</summary>
        private void TrailerFollow(float size = 0f)
        {
            BeginTrailerShot(TrailerShot.Follow, size > 0f ? size : TrailerBaseSize(), 3f);
        }

        /// <summary>Travelling lent et regulier, depuis la position actuelle de la camera.</summary>
        private void TrailerDolly(Vector2 dir, float distance = 16f, float speed = 1.7f, float size = 0f)
        {
            BeginTrailerShot(TrailerShot.Dolly, size > 0f ? size : TrailerBaseSize(), 4f);
            _trailerDir = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector2.right;
            _trailerDistance = distance;
            _trailerSpeed = Mathf.Max(0.05f, speed);
            _trailerFrom = ClampTrailerToMap(_trailerPos, _trailerSizeTo);
        }

        /// <summary>Zoom avant lent sur le vampire.</summary>
        private void TrailerPushIn(float toSize = TrailerCloseSize, float seconds = 9f)
        {
            BeginTrailerShot(TrailerShot.PushIn, toSize, seconds);
        }

        /// <summary>Recul lent qui revele le campus autour du vampire.</summary>
        private void TrailerPullBack(float toSize = TrailerWideSize, float seconds = 11f)
        {
            BeginTrailerShot(TrailerShot.PullBack, toSize, seconds);
        }

        /// <summary>Derive en ellipse autour d'un point (l'autel), un tour en period secondes.</summary>
        private void TrailerOrbit(Vector2 center, float radius = 4.4f, float period = 26f, float size = 8.4f)
        {
            BeginTrailerShot(TrailerShot.Orbit, size, 5f);
            _trailerCenter = center;
            _trailerRadius = radius;
            _trailerPeriod = Mathf.Max(4f, period);
            Vector2 d = _trailerPos - center;
            _trailerPhase = d.sqrMagnitude > 0.04f ? Mathf.Atan2(d.y / 0.6f, d.x) : -Mathf.PI * 0.5f; // le tour part du cote d'ou l'on vient
        }

        /// <summary>Place la camera d'un coup, a l'arret : pour ouvrir un plan de demonstration.</summary>
        private void TrailerCut(Vector2 pos, float size = 0f)
        {
            _trailerSize = size > 0f ? size : TrailerBaseSize();
            _trailerPos = ClampTrailerToMap(pos, _trailerSize);
            _trailerVel = Vector2.zero;
            _trailerSizeVel = 0f;
            _trailerWasView = true;
            if (_cam == null) return;
            _cam.orthographicSize = _trailerSize;
            _cam.transform.position = new Vector3(_trailerPos.x, _trailerPos.y, -10f);
        }

        private void TrailerNextShot()
        {
            switch ((TrailerShot)(((int)_trailerShot + 1) % (int)TrailerShot.Count))
            {
                case TrailerShot.Dolly: TrailerDolly(PickTrailerDollyDir()); break;
                case TrailerShot.PushIn: TrailerPushIn(); break;
                case TrailerShot.PullBack: TrailerPullBack(); break;
                case TrailerShot.Orbit: TrailerOrbit(GetActiveMap().AltarPos); break;
                default: TrailerFollow(); break;
            }
        }

        // La ou regarde le vampire ; dans l'autre sens s'il n'y a plus de place avant le bord de la carte
        private Vector2 PickTrailerDollyDir()
        {
            Vector2 dir = _playerDir == 3 ? Vector2.right : _playerDir == 2 ? Vector2.left : _playerDir == 1 ? Vector2.up : Vector2.down;
            float size = TrailerBaseSize();
            Vector2 from = ClampTrailerToMap(_trailerPos, size);
            float ahead = (ClampTrailerToMap(from + dir * 16f, size) - from).magnitude;
            float behind = (ClampTrailerToMap(from - dir * 16f, size) - from).magnitude;
            return ahead >= 7f || ahead >= behind ? dir : -dir;
        }

        private void BeginTrailerShot(TrailerShot shot, float toSize, float seconds)
        {
            _trailerShot = shot;
            _trailerShotT = 0f;
            _trailerSizeFrom = _trailerSize > 0.1f ? _trailerSize : TrailerBaseSize();
            _trailerSizeTo = Mathf.Clamp(toSize, 2.5f, WorldConfig.WorldH * 0.5f);
            _trailerDuration = Mathf.Max(0.5f, seconds);
        }

        // =====================================================================
        // MOUVEMENT
        // =====================================================================
        private float TrailerBaseSize()
        {
            float baseSize = _baseCamOrthoSize > 0.1f ? _baseCamOrthoSize : 9.8f;
            return baseSize * CrimsonBalance.CalcCameraFovMultForLevel(CrimsonBalance.GetMetaLevel(_state, "meta_fov"));
        }

        private void TrailerSyncCamera()
        {
            if (_cam == null) return;
            _trailerPos = _cam.transform.position;
            _trailerSize = _cam.orthographicSize;
            _trailerVel = Vector2.zero;
            _trailerSizeVel = 0f;
            _trailerMap = GetActiveMap();
        }

        private void BeginTrailerReturn()
        {
            _trailerReturnLeft = 1.6f;
            TrailerFollow();
        }

        private Vector2 ClampTrailerToMap(Vector2 p, float size)
        {
            float halfH = size, halfW = size * (_cam != null ? _cam.aspect : 16f / 9f);
            p.x = halfW * 2f >= WorldConfig.WorldW ? WorldConfig.WorldW * 0.5f : Mathf.Clamp(p.x, halfW, WorldConfig.WorldW - halfW);
            p.y = halfH * 2f >= WorldConfig.WorldH ? WorldConfig.WorldH * 0.5f : Mathf.Clamp(p.y, halfH, WorldConfig.WorldH - halfH);
            return p;
        }

        private static float TrailerEase(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * t * (t * (t * 6f - 15f) + 10f);
        }

        /// <summary>Remplace la camera du jeu tant que le mode est a l'image. Faux : la camera habituelle travaille.</summary>
        private bool UpdateTrailerCamera(float gameDt)
        {
            if (!_trailerOn && _trailerReturnLeft <= 0f) return false;
            if (!IsTrailerPlayTime())
            {
                _trailerWasView = false;
                _trailerReturnLeft = 0f;
                return false;
            }
            if (!_trailerWasView)
            {
                TrailerSyncCamera();
                _trailerWasView = true;
            }
            _drawerCamBlend = 0f;
            float dt = TrailerDt();
            _trailerShotT += dt;

            bool returning = !_trailerOn;
            bool tracksPlayer = _trailerShot != TrailerShot.Dolly && _trailerShot != TrailerShot.Orbit;
            Vector2 goal = _playerPos;
            float size = Mathf.Lerp(_trailerSizeFrom, _trailerSizeTo, TrailerEase(_trailerShotT / _trailerDuration));
            float smooth = 0.42f;
            switch (_trailerShot)
            {
                case TrailerShot.Dolly:
                    goal = _trailerFrom + _trailerDir * Mathf.Min(_trailerDistance, _trailerSpeed * _trailerShotT);
                    smooth = 1.1f;
                    break;
                case TrailerShot.PushIn:
                case TrailerShot.PullBack:
                    // Vitesse de zoom reguliere a l'oeil : on interpole le rapport, pas la taille
                    size = _trailerSizeFrom * Mathf.Pow(_trailerSizeTo / _trailerSizeFrom, TrailerEase(_trailerShotT / _trailerDuration));
                    if (_trailerShot == TrailerShot.PushIn) goal += Vector2.up * 0.7f;
                    smooth = 0.6f;
                    break;
                case TrailerShot.Orbit:
                    float a = _trailerPhase + _trailerShotT * Mathf.PI * 2f / _trailerPeriod;
                    goal = _trailerCenter + new Vector2(Mathf.Cos(a), Mathf.Sin(a) * 0.6f) * _trailerRadius;
                    smooth = 1.1f;
                    break;
            }

            if (_trailerMap != GetActiveMap()) // autre carte : on y coupe, on ne traverse pas
            {
                _trailerMap = GetActiveMap();
                TrailerFollow();
                TrailerCut(_playerPos);
                goal = _playerPos;
            }

            float settle = TrailerEase(_trailerShotT / TrailerMoveIn);
            smooth = Mathf.Lerp(Mathf.Max(smooth, 1.3f), smooth, settle);
            if (returning) smooth = Mathf.Lerp(0.45f, 0.12f, Mathf.Clamp01(_trailerShotT / 1.4f));
            else if (tracksPlayer)
            {
                // Course ou dash : le retard diminue avant que le vampire n'approche du bord
                float far = Mathf.Max(Mathf.Abs(_playerPos.x - _trailerPos.x) / (_trailerSize * _cam.aspect), Mathf.Abs(_playerPos.y - _trailerPos.y) / _trailerSize);
                if (_trailerShotT > TrailerMoveIn) smooth *= Mathf.Lerp(1f, 0.35f, Mathf.InverseLerp(0.3f, 0.75f, far));
            }

            _trailerSize = Mathf.SmoothDamp(_trailerSize, size, ref _trailerSizeVel, returning ? 0.3f : 0.5f, Mathf.Infinity, dt);
            if (Mathf.Abs(_trailerSize - size) < 0.004f && Mathf.Abs(_trailerSizeVel) < 0.02f && _trailerShotT >= _trailerDuration)
            {
                _trailerSize = size;
                _trailerSizeVel = 0f;
            }
            goal = ClampTrailerToMap(goal, Mathf.Max(_trailerSize, size));
            float maxSpeed = returning || (tracksPlayer && settle >= 1f) ? Mathf.Infinity : 12f;
            _trailerPos = ClampTrailerToMap(Vector2.SmoothDamp(_trailerPos, goal, ref _trailerVel, smooth, maxSpeed, dt), _trailerSize);

            Vector2 shown = _trailerPos;
            float zoom = GetSacrificeCameraZoomFactor(dt);
            if (_shakeTimer > 0f)
            {
                _shakeTimer = Mathf.Max(0f, _shakeTimer - gameDt);
                // Choc garde mais souple et borne : a l'image, le tremblement habituel saute d'une unite entiere
                float amp = Mathf.Min(0.28f, _shakeIntensity * 0.4f) * Mathf.Clamp01(_shakeTimer / 0.35f);
                float n = Time.unscaledTime * 7f;
                shown += new Vector2(Mathf.PerlinNoise(n, 3.1f) - 0.5f, Mathf.PerlinNoise(8.7f, n) - 0.5f) * (2f * amp);
            }
            // Zoom fixe : la camera glisse de pixel en pixel, le decor ne scintille pas
            if (_trailerSizeVel == 0f && zoom >= 0.9999f && !(tracksPlayer && _playerMoving))
            {
                float px = _trailerSize * 2f / Mathf.Max(1, _cam.pixelHeight);
                shown.x = Mathf.Round(shown.x / px) * px;
                shown.y = Mathf.Round(shown.y / px) * px;
            }
            _cam.orthographicSize = _trailerSize * zoom;
            _cam.transform.position = new Vector3(shown.x, shown.y, -10f);

            if (returning)
            {
                _trailerReturnLeft -= dt;
                if ((_trailerPos - goal).sqrMagnitude < 0.02f && Mathf.Abs(_trailerSize - size) < 0.05f && _trailerShotT > 0.5f) _trailerReturnLeft = 0f;
                if (_trailerReturnLeft <= 0f) _trailerWasView = false;
            }
            return true;
        }
    }
}
