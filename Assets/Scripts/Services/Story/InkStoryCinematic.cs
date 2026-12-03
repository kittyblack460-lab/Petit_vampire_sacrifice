using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Pure state machine driving the 6-page animated ink-on-parchment story cinematic:
    /// manages page index, page-turn wipe timing, progressive caption ink reveal,
    /// toggleable auto-advance, fade-in / fade-out, and audio cue handshakes.
    /// </summary>
    public sealed class InkStoryCinematic
    {
        public const float FadeInDuration = 0.50f;
        public const float FadeOutDuration = 0.45f;
        public const float PageTurnDuration = 0.65f;
        public const float TextRevealDelay = 0.55f;
        public const float TextRevealDuration = 2.35f;
        public const float InputUnlockTime = 0.25f;

        public const float SketchStartDelay = 0.06f;
        public const float SketchDuration = 1.85f;
        public const float WashStartDelay = 0.72f;
        public const float WashDuration = 2.15f;
        public const float PaintCompleteTime = 3.05f;

        private readonly InkStoryAnimator _animator = new InkStoryAnimator();

        private int _pageIndex;
        private int _outgoingPageIndex = -1;
        private float _totalElapsed;
        private float _pageElapsed;
        private float _outgoingPageElapsed;
        private float _paintElapsed;
        private float _outgoingPaintElapsed = PaintCompleteTime;
        private float _textRevealProgress;
        private bool _isTurning;
        private float _turnElapsed;
        private int _turnDirection = 1;
        private bool _autoPlay = true;
        private bool _returnToPause;
        private bool _isFadingOut;
        private float _fadeOutElapsed;
        private bool _isFinished;

        private bool _pageTurnCuePending;
        private bool _revealCuePending;
        private bool _revealCueFiredForCurrentPage;
        private bool _sketchCuePending;
        private bool _sketchCueFiredForCurrentPage;
        private bool _splashCuePending;
        private bool _splashCueFiredForCurrentPage;

        public int PageIndex => _pageIndex;
        public int OutgoingPageIndex => _outgoingPageIndex;
        public float TotalElapsed => _totalElapsed;
        public float PageElapsed => _pageElapsed;
        public float OutgoingPageElapsed => _outgoingPageElapsed;
        public float PaintElapsed => _paintElapsed;
        public float OutgoingPaintElapsed => _outgoingPaintElapsed;
        public float SketchProgress => ComputeSketchProgress(_paintElapsed);
        public float WashProgress => ComputeWashProgress(_paintElapsed);
        public bool IsPainting => _paintElapsed < PaintCompleteTime - 0.05f;
        public float TextRevealProgress => _textRevealProgress;
        public bool IsTurning => _isTurning;
        public float TurnProgress => _isTurning ? Mathf.Clamp01(_turnElapsed / PageTurnDuration) : 1f;
        public int TurnDirection => _turnDirection;
        public bool AutoPlay => _autoPlay;
        public bool ReturnToPause => _returnToPause;
        public bool IsFadingOut => _isFadingOut;
        public bool CanAcceptInput => _totalElapsed >= InputUnlockTime && !_isFadingOut && !_isFinished;
        public bool IsFinished => _isFinished;

        public static float ComputeSketchProgress(float paintElapsed)
        {
            return Mathf.Clamp01((paintElapsed - SketchStartDelay) / SketchDuration);
        }

        public static float ComputeWashProgress(float paintElapsed)
        {
            return Mathf.Clamp01((paintElapsed - WashStartDelay) / WashDuration);
        }

        public float FadeOverlayAlpha
        {
            get
            {
                if (_isFinished) return 1f;
                if (_isFadingOut)
                {
                    float t = Mathf.Clamp01(_fadeOutElapsed / FadeOutDuration);
                    return t * t * (3f - 2f * t);
                }
                if (_totalElapsed < FadeInDuration)
                {
                    float t = 1f - Mathf.Clamp01(_totalElapsed / FadeInDuration);
                    return t * t * (3f - 2f * t);
                }
                return 0f;
            }
        }

        public float AutoAdvanceProgress
        {
            get
            {
                if (!_autoPlay || _isTurning || _isFadingOut || _isFinished) return 0f;
                float target = GetAutoTargetDuration();
                return target > 0.01f ? Mathf.Clamp01(_pageElapsed / target) : 0f;
            }
        }

        public void Initialize()
        {
            StoryPageCatalog.PreloadAll();
        }

        public void Open(bool returnToPause = false)
        {
            StoryPageCatalog.PreloadAll();
            _pageIndex = 0;
            _outgoingPageIndex = -1;
            _totalElapsed = 0f;
            _pageElapsed = 0f;
            _outgoingPageElapsed = 0f;
            _paintElapsed = 0f;
            _outgoingPaintElapsed = PaintCompleteTime;
            _textRevealProgress = 0f;
            _isTurning = false;
            _turnElapsed = 0f;
            _turnDirection = 1;
            _autoPlay = true;
            _returnToPause = returnToPause;
            _isFadingOut = false;
            _fadeOutElapsed = 0f;
            _isFinished = false;

            _pageTurnCuePending = true;
            _revealCuePending = false;
            _revealCueFiredForCurrentPage = false;
            _sketchCuePending = false;
            _sketchCueFiredForCurrentPage = false;
            _splashCuePending = false;
            _splashCueFiredForCurrentPage = false;
        }

        public bool ConsumePageTurnCue()
        {
            if (!_pageTurnCuePending) return false;
            _pageTurnCuePending = false;
            return true;
        }

        public bool ConsumeRevealCue()
        {
            if (!_revealCuePending) return false;
            _revealCuePending = false;
            return true;
        }

        public bool ConsumeSketchCue()
        {
            if (!_sketchCuePending) return false;
            _sketchCuePending = false;
            return true;
        }

        public bool ConsumeSplashCue()
        {
            if (!_splashCuePending) return false;
            _splashCuePending = false;
            return true;
        }

        public void Update(float dt)
        {
            if (_isFinished) return;

            float step = Mathf.Min(0.05f, Mathf.Max(0f, dt));
            _totalElapsed += step;

            if (_isFadingOut)
            {
                _fadeOutElapsed += step;
                if (_fadeOutElapsed >= FadeOutDuration)
                    _isFinished = true;
                return;
            }

            if (_isTurning)
            {
                _turnElapsed += step;
                _outgoingPageElapsed += step;
                _outgoingPaintElapsed += step;
                if (_turnElapsed >= PageTurnDuration)
                {
                    _isTurning = false;
                    _turnElapsed = PageTurnDuration;
                    _outgoingPageIndex = -1;
                }
            }

            _pageElapsed += step;

            // Begin live dip-pen drawing as soon as page starts uncovering
            if (!_isTurning || TurnProgress >= 0.35f)
                _paintElapsed += step;

            // Audio cue: dry dip-pen nib sketching as Stage 1 begins (~0.08s after page start / turn midpoint)
            if (!_sketchCueFiredForCurrentPage && (!_isTurning || TurnProgress >= 0.45f) && _paintElapsed >= 0.08f)
            {
                _sketchCueFiredForCurrentPage = true;
                _sketchCuePending = true;
            }

            // Audio cue: wet watercolor splash burst as Stage 2 primary splash hits (~0.76s)
            if (!_splashCueFiredForCurrentPage && _paintElapsed >= 0.76f)
            {
                _splashCueFiredForCurrentPage = true;
                _splashCuePending = true;
            }

            // Fire dramatic ink-reveal audio shimmer once page settles (Page III Morgana & Page VI Solution)
            StoryPageDef current = StoryPageCatalog.GetPage(_pageIndex);
            if (!_revealCueFiredForCurrentPage && current.TriggerRevealCue)
            {
                bool ready = !_isTurning || TurnProgress >= 0.55f;
                if (ready && _paintElapsed >= 0.45f)
                {
                    _revealCueFiredForCurrentPage = true;
                    _revealCuePending = true;
                }
            }

            // Progressive ink-reveal for the caption text alongside live painting
            if (_textRevealProgress < 1f)
            {
                float revealStart = _isTurning ? Mathf.Max(PageTurnDuration * 0.65f, TextRevealDelay) : TextRevealDelay;
                float effective = Mathf.Max(0f, _pageElapsed - revealStart);
                float computed = Mathf.Clamp01(effective / TextRevealDuration);
                if (computed > _textRevealProgress)
                    _textRevealProgress = computed;
            }

            // Gentle automatic page-turn when Auto-Play is enabled and live painting + text have finished
            if (_autoPlay && !_isTurning && !IsPainting && _textRevealProgress >= 0.995f)
            {
                float autoTarget = GetAutoTargetDuration();
                if (_pageElapsed >= autoTarget)
                {
                    if (_pageIndex < StoryPageCatalog.PageCount - 1)
                        StartPageTurn(_pageIndex + 1, 1);
                    else
                        BeginFinish();
                }
            }
        }

        public void NextOrReveal()
        {
            if (!CanAcceptInput) return;

            if (_isTurning || IsPainting || _textRevealProgress < 0.995f)
            {
                _isTurning = false;
                _turnElapsed = PageTurnDuration;
                _outgoingPageIndex = -1;
                _paintElapsed = PaintCompleteTime;
                _textRevealProgress = 1f;
                _sketchCueFiredForCurrentPage = true;
                _splashCueFiredForCurrentPage = true;
                EnsureAutoGraceTime(2.6f);
                return;
            }

            if (_pageIndex < StoryPageCatalog.PageCount - 1)
                StartPageTurn(_pageIndex + 1, 1);
            else
                BeginFinish();
        }

        public void PrevPage()
        {
            if (!CanAcceptInput) return;
            if (_pageIndex <= 0) return;
            StartPageTurn(_pageIndex - 1, -1);
        }

        public void JumpToPage(int targetIndex)
        {
            if (!CanAcceptInput) return;
            int clamped = Mathf.Clamp(targetIndex, 0, StoryPageCatalog.PageCount - 1);
            if (clamped == _pageIndex && !_isTurning) return;
            int dir = clamped >= _pageIndex ? 1 : -1;
            StartPageTurn(clamped, dir);
        }

        public void ToggleAuto()
        {
            if (_isFadingOut || _isFinished) return;
            _autoPlay = !_autoPlay;
            if (_autoPlay)
                EnsureAutoGraceTime(2.6f);
        }

        public void Skip()
        {
            if (!CanAcceptInput) return;
            BeginFinish();
        }

        public void Draw(
            float uiW,
            float uiH,
            Texture2D whiteTex,
            Font displayFont,
            Font bodyBoldFont,
            Font bodyFont,
            bool usingGamepad)
        {
            _animator.Draw(this, uiW, uiH, whiteTex, displayFont, bodyBoldFont, bodyFont, usingGamepad);
        }

        private void StartPageTurn(int newIndex, int direction)
        {
            _outgoingPageIndex = _pageIndex;
            _outgoingPageElapsed = _pageElapsed;
            _outgoingPaintElapsed = Mathf.Max(_paintElapsed, PaintCompleteTime);
            _pageIndex = Mathf.Clamp(newIndex, 0, StoryPageCatalog.PageCount - 1);
            _pageElapsed = 0f;
            _paintElapsed = 0f;
            _textRevealProgress = 0f;
            _isTurning = true;
            _turnElapsed = 0f;
            _turnDirection = direction >= 0 ? 1 : -1;
            _pageTurnCuePending = true;
            _revealCueFiredForCurrentPage = false;
            _sketchCuePending = false;
            _sketchCueFiredForCurrentPage = false;
            _splashCuePending = false;
            _splashCueFiredForCurrentPage = false;
        }

        private void BeginFinish()
        {
            if (_isFadingOut) return;
            _isFadingOut = true;
            _fadeOutElapsed = 0f;
        }

        private float GetAutoTargetDuration()
        {
            StoryPageDef def = StoryPageCatalog.GetPage(_pageIndex);
            float baseDur = Mathf.Max(5.5f, def.AutoDurationSec);
            return _pageIndex == StoryPageCatalog.PageCount - 1 ? baseDur + 1.0f : baseDur;
        }

        private void EnsureAutoGraceTime(float minRemainingSec)
        {
            float target = GetAutoTargetDuration();
            float maxAllowedElapsed = Mathf.Max(0f, target - minRemainingSec);
            if (_pageElapsed > maxAllowedElapsed)
                _pageElapsed = maxAllowedElapsed;
        }
    }
}
