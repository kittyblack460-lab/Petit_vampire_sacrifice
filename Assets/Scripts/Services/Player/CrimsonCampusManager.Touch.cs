using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        private enum TouchAction { Dash, Tree, Super, Cycle, Book, Pause, Count }

        private bool _touchMode;
        private int? _stickFinger;
        private PinchGesture _pinch;
        private float _touchZoom = 1f;
        private Vector2 _touchMove;
        private int _touchPressed;
        private readonly float[] _touchFlash = new float[(int)TouchAction.Count];
        private bool _touchMenuTap;
        private bool _touchScrollCandidate, _touchScrolling;
        private float _touchStartY, _touchScrollStart;
        private const float StickTravel = 70f;

        private void InitTouch()
        {
            _touchMode = Application.isMobilePlatform;
            if (!_touchMode) return;
            // Limiter le nombre de pixels traites par les effets plein ecran.
            int w = Mathf.Max(Screen.width, Screen.height);
            int h = Mathf.Min(Screen.width, Screen.height);
            float scale = Mathf.Sqrt(1152000f / Mathf.Max(1f, (float)w * h));
            if (scale < 0.98f)
                Screen.SetResolution(Mathf.RoundToInt(w * scale), Mathf.RoundToInt(h * scale), FullScreenMode.FullScreenWindow);
            Input.multiTouchEnabled = true;
            // IMGUI conserve le premier doigt pour les menus et les dialogues.
            Input.simulateMouseWithTouches = true;
        }

        private int? _hiddenCameraMask;

        private void UpdateMobileMenuCamera()
        {
            if (_cam == null) return;
            if (_onSplashScreen || _onLandingScreen || _onStoryScreen)
            {
                if (_hiddenCameraMask.HasValue) return;
                _hiddenCameraMask = _cam.cullingMask;
                _cam.cullingMask = 0;
            }
            else if (_hiddenCameraMask.HasValue)
            {
                _cam.cullingMask = _hiddenCameraMask.Value;
                _hiddenCameraMask = null;
            }
        }

        private bool MobileTreeAvailable() => IsPlayerClimbingOrDropping()
            || ((HasAnyActiveEnemy() || IsTutorialClimbTreeStep())
                && FindNearestClimbableTree(_playerPos, TreeClimbInteractRadius, out _) != null);

        private bool ShowTouchControls()
        {
            return _touchMode && _state != null && !_isQuitting && !_hudHidden
                && !_onSplashScreen && !_onStoryScreen && !_onLandingScreen
                && !_splashClosedThisFrame && !_storyClosedThisFrame && !_landingClosedThisFrame
                && !_paused && !_isDead && !_showVictoryOverlay && !IsVictorySequenceActive()
                && !_drawerOpen && !_drawerClosedThisFrame && _drawerAnimT < 0.05f
                && !_showConfirmModal && !_modalClosedThisFrame && !_showMapSelectorModal
                && !_mapSelectorClosedThisFrame && !_showWardrobeModal && !_wardrobeClosedThisFrame
                && !IsMorganaIceHoldActive() && !IsMorganaIntroLocked()
                && !IsMorganaOpeningVisitBlocking() && !IsAscensionAnimActive();
        }

        private void ResetTouch()
        {
            ReleaseStick();
            _pinch = default;
            _touchPressed = 0;
            _touchMenuTap = false;
        }

        private Vector2 StickCenter => new Vector2(HudLeft + 145f, UiH - 138f);

        // Meme geometrie pour le dessin, les tests et la detection de chaque doigt.
        private Rect TouchButton(TouchAction action)
        {
            float x = HudRight, y = UiH;
            switch (action)
            {
                case TouchAction.Dash: return new Rect(x - 155f, y - 168f, 132f, 132f);
                case TouchAction.Tree: return MobileTreeAvailable() ? new Rect(x - 147f, y - 288f, 104f, 104f) : Rect.zero;
                case TouchAction.Super: return new Rect(x - 285f, y - 140f, 116f, 116f);
                case TouchAction.Cycle: return CountOwnedSuperPowers() > 1 ? new Rect(x - 263f, y - 237f, 82f, 82f) : Rect.zero;
                case TouchAction.Book: return new Rect(HudLeft + 37f, y - 338f, 86f, 86f);
                case TouchAction.Pause: return new Rect(x - 228f, 16f, 66f, 66f);
                default: return Rect.zero;
            }
        }

        private bool TouchDown(TouchAction action) => (_touchPressed & (1 << (int)action)) != 0;

        private void PollTouch()
        {
            if (!_touchMode) return;
            _touchPressed = 0;
            _touchMenuTap = false;
            if (!ShowTouchControls())
            {
                ResetTouch();
                return;
            }

            bool sawStick = false;
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch t = Input.GetTouch(i);
                TrackTouch(t.fingerId, ScreenToUi(t.position), t.phase);
                if (_stickFinger == t.fingerId) sawStick = true;
            }
            if (!sawStick) ReleaseStick();
            _touchZoom = _pinch.Resolve(_touchZoom);
        }

        private void ReleaseStick()
        {
            _stickFinger = null;
            _touchMove = Vector2.zero;
        }

        private void TrackTouch(int finger, Vector2 point, TouchPhase phase)
        {
            Vector2 delta = point - StickCenter;
            if (phase == TouchPhase.Began)
            {
                if (delta.sqrMagnitude <= 115f * 115f)
                {
                    if (_stickFinger.HasValue) return;
                    _stickFinger = finger;
                }
                else
                {
                    for (int i = 0; i < (int)TouchAction.Count; i++)
                    {
                        Rect r = TouchButton((TouchAction)i);
                        if (r.width <= 0f || (point - r.center).sqrMagnitude > r.width * r.width * 0.25f) continue;
                        _touchPressed |= 1 << i;
                        _touchFlash[i] = Time.unscaledTime + 0.14f;
                        if (i == (int)TouchAction.Book || i == (int)TouchAction.Pause)
                            _touchMenuTap = true;
                        return;
                    }
                    if (IsHudPoint(point)) return;
                }
            }

            if (_stickFinger != finger)
            {
                _pinch.Track(finger, point, phase);
                return;
            }
            if (phase == TouchPhase.Ended || phase == TouchPhase.Canceled)
            {
                ReleaseStick();
                return;
            }
            delta.y = -delta.y;
            float strength = Mathf.InverseLerp(10f, StickTravel, delta.magnitude);
            _touchMove = delta.normalized * strength;
        }

        // Seuls deux contacts commences sur le terrain sont admis. Leur identite
        // reste fixe meme s'ils traversent un bouton ou si un pouce dirige le joueur.
        private struct PinchGesture
        {
            private int? _a, _b;
            private Vector2 _first, _second;
            private bool _seenA, _seenB;
            private float _distance;
            public bool Active => _a.HasValue && _b.HasValue;

            public void Track(int finger, Vector2 point, TouchPhase phase)
            {
                if (phase == TouchPhase.Began)
                {
                    if (!_a.HasValue) _a = finger;
                    else if (!_b.HasValue) _b = finger;
                    else return;
                    _distance = 0f;
                }
                bool down = phase != TouchPhase.Ended && phase != TouchPhase.Canceled;
                if (_a == finger) { _first = point; _seenA = down; }
                if (_b == finger) { _second = point; _seenB = down; }
            }

            // Une seule mesure apres lecture des deux doigts, meme si Android inverse leur ordre.
            public float Resolve(float zoom)
            {
                if (!_seenA) _a = null;
                if (!_seenB) _b = null;
                _seenA = _seenB = false;
                if (!Active) return zoom;
                float span = Mathf.Max(48f, Vector2.Distance(_first, _second));
                if (_distance > 0f)
                {
                    if (Mathf.Abs(span - _distance) < 3f) return zoom;
                    zoom = Mathf.Clamp(zoom * span / _distance, 1f, 2f);
                }
                _distance = span;
                return zoom;
            }
        }

        // Un seul axe par geste. Le premier doigt pilote aussi les boutons IMGUI.
        private struct TabSwipe
        {
            private Vector2 _start;
            private bool _tracking, _horizontal;
            private float _offset, _releasedAt;
            public float StartY => _start.y;
            public float Offset
            {
                get
                {
                    if (_horizontal) return _offset;
                    float t = Mathf.Clamp01(1f - (Time.unscaledTime - _releasedAt) / 0.21f);
                    return _offset * t * t * t;
                }
            }

            public int Track(Rect panel, float width)
            {
                Event e = Event.current;
                if (!GUI.enabled || !e.isMouse || e.button != 0) return 0;
                if (e.type == EventType.MouseDown)
                {
                    Begin(e.mousePosition, panel.Contains(e.mousePosition));
                    return 0;
                }
                if (e.type != EventType.MouseDrag && e.type != EventType.MouseUp) return 0;
                if (!Move(e.mousePosition, width, e.type == EventType.MouseUp, out int direction)) return 0;
                GUIUtility.hotControl = 0;
                e.Use();
                return direction;
            }

            public void Begin(Vector2 p, bool enabled)
            {
                _start = p;
                _tracking = enabled;
                _horizontal = false;
                _offset = 0f;
            }

            public bool Move(Vector2 p, float width, bool released, out int direction)
            {
                direction = 0;
                if (!_tracking) return false;
                Vector2 d = p - _start;
                if (released) _tracking = false;
                if (!_horizontal)
                {
                    if (Mathf.Max(Mathf.Abs(d.x), Mathf.Abs(d.y)) < 10f) return false;
                    if (Mathf.Abs(d.x) < 1.25f * Mathf.Abs(d.y)) { _tracking = false; return false; }
                    _horizontal = true;
                }
                _offset = Mathf.Clamp(d.x, -width * 0.72f, width * 0.72f);
                if (released)
                {
                    _horizontal = false;
                    _releasedAt = Time.unscaledTime;
                    if (Mathf.Abs(d.x) >= Mathf.Clamp(width * 0.14f, 60f, 94f))
                    {
                        direction = d.x < 0f ? 1 : -1;
                        _offset = direction * (width - Mathf.Abs(_offset));
                    }
                }
                return true;
            }
        }

        private TabSwipe _bookSwipe, _optionsSwipe;

        private Rect BeginSwipePanel(Rect view, float offset)
        {
            GUI.BeginGroup(view);
            if (Mathf.Abs(offset) > 2f && Event.current.type == EventType.Repaint)
            {
                float edge = offset < 0f ? view.width + offset : offset;
                Color old = GUI.color;
                GUI.color = TouchGold;
                GUI.DrawTexture(new Rect(edge - 1f, 0f, 2f, view.height), _whiteTex);
                GUI.color = old;
                if (Mathf.Abs(offset) > 40f)
                    DrawShadowedLabel(new Rect(offset < 0f ? edge : 0f, 0f, Mathf.Abs(offset), view.height),
                        offset < 0f ? ">" : "<", TouchCounter, TouchGold);
            }
            return new Rect(offset, 0f, view.width, view.height);
        }

        private void SwipeGrimoire(int delta, bool header)
        {
            if (header) StepGrimoireMainTab(delta);
            else
            {
                // Parcourir les pages dans l'ordre, y compris les sous-onglets disponibles.
                int count = IsSeleneAwake() && IsPactsSubTabUnlocked() ? 4 : 3;
                int page = _activeTab == GrimoireTabShop ? _shopSubTab : 2 + (count > 3 ? _prestigeSubTab : 0);
                page = (page + delta + count) % count;
                OpenGrimoireTab(page < 2 ? GrimoireTabShop : GrimoireTabEternal, page % 2);
            }
            _grimoireAutoFocusFirstAffordable = false;
            _grimoireAutoScrollPending = false;
            _audio?.Play("click");
        }

        // Un glissement sur une carte doit defiler sans acheter au relachement.
        private void ScrollTouchShop(Rect viewport)
        {
            Event e = Event.current;
            if (!_touchMode || !_drawerOpen || !GUI.enabled || !e.isMouse || e.button != 0) return;
            if (e.type == EventType.MouseDown)
            {
                _touchScrollCandidate = viewport.Contains(e.mousePosition) && e.mousePosition.x < viewport.xMax - 18f;
                _touchScrolling = false;
                _touchStartY = e.mousePosition.y;
                _touchScrollStart = _shopScroll.y;
            }
            if (!_touchScrollCandidate) return;
            float offset = _touchStartY - e.mousePosition.y;
            if ((e.type == EventType.MouseDrag || e.type == EventType.MouseUp) && Mathf.Abs(offset) > 10f) _touchScrolling = true;
            if (_touchScrolling && (e.type == EventType.MouseDrag || e.type == EventType.MouseUp))
            {
                GUIUtility.hotControl = 0;
                _shopScroll.y = Mathf.Max(0f, _touchScrollStart + offset);
                _grimoireAutoScrollPending = false;
                e.Use();
            }
            if (e.rawType == EventType.MouseUp) _touchScrollCandidate = false;
        }

        // Un appui ouvrant le Grimoire ne doit pas aussi le fermer via le clic simule.
        private void FilterTouchMouse()
        {
            if (!_touchMode || Event.current == null || !Event.current.isMouse) return;
            if (_touchMenuTap || ((_stickFinger.HasValue || _pinch.Active) && GUIUtility.hotControl == 0))
                Event.current.Use();
        }
    }
}
