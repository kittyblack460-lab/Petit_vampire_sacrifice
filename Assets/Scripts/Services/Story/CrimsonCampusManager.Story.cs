using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Integrates the animated 6-page ink-on-parchment story cinematic into CrimsonCampusManager:
    /// plays once automatically after the splash screen on first launch, persists viewing state,
    /// and supports on-demand replay from the Pause Menu and Codex.
    /// </summary>
    public partial class CrimsonCampusManager
    {
        private const string PrefIntroStorySeen = "cc_intro_story_seen";

        private bool _onStoryScreen;
        private bool _storyClosedThisFrame;
        private bool _storyReturnToPause;
        private bool _storyReturnToVictoryOverlay;
        private StoryChapterId _storyActiveChapter = StoryChapterId.Intro;
        private InkStoryCinematic _storyCinematic;
        private float _storyStickRepeatTimer;

        private void InitStoryCinematic()
        {
            _storyCinematic = new InkStoryCinematic();
            _storyCinematic.Initialize();
            _onStoryScreen = false;
            _storyClosedThisFrame = false;
            _storyReturnToPause = false;
            _storyReturnToVictoryOverlay = false;
            _storyActiveChapter = StoryChapterId.Intro;
        }

        private bool HasSeenIntroStory()
        {
            return (_state != null && _state.introStorySeen) || PlayerPrefs.GetInt(PrefIntroStorySeen, 0) == 1;
        }

        private void MarkIntroStorySeen()
        {
            if (_state != null)
                _state.introStorySeen = true;

            PlayerPrefs.SetInt(PrefIntroStorySeen, 1);
            PlayerPrefs.Save();

            if (_state != null)
                SaveGame(false);
        }

        private void MarkVictoryStorySeen()
        {
            if (_state != null)
            {
                _state.victoryStorySeen = true;
                SaveGame(false);
            }
        }

        private void OpenStoryCinematic(bool returnToPause)
        {
            if (_storyCinematic == null)
            {
                _storyCinematic = new InkStoryCinematic();
                _storyCinematic.Initialize();
            }

            _storyActiveChapter = StoryChapterId.Intro;
            _storyReturnToPause = returnToPause;
            _storyReturnToVictoryOverlay = false;
            _storyCinematic.Open(StoryChapterId.Intro, returnToPause, returnToPause);
            _onStoryScreen = true;
            _storyClosedThisFrame = false;
        }

        private void OpenVictoryStoryCinematic(bool returnToPause, bool returnToVictoryOverlay = true, bool isReplay = false)
        {
            if (_storyCinematic == null)
            {
                _storyCinematic = new InkStoryCinematic();
                _storyCinematic.Initialize();
            }

            _storyActiveChapter = StoryChapterId.Victory;
            _storyReturnToPause = returnToPause;
            _storyReturnToVictoryOverlay = !returnToPause && returnToVictoryOverlay;
            _showVictoryOverlay = false;
            _storyCinematic.Open(StoryChapterId.Victory, returnToPause, isReplay || returnToPause);
            _onStoryScreen = true;
            _storyClosedThisFrame = false;
        }

        private void UpdateStoryCinematic(float udt)
        {
            if (_storyCinematic == null)
            {
                FinishStoryCinematic();
                return;
            }

            float targetScale = _storyReturnToPause ? MenuSlowMotionScale : 1f;
            if (!Mathf.Approximately(Time.timeScale, targetScale))
                Time.timeScale = targetScale;

            _storyCinematic.Update(udt);

            if (_storyCinematic.ConsumePageTurnCue())
                _audio?.Play("story_page_turn");

            if (_storyCinematic.ConsumeSketchCue())
                _audio?.Play("story_ink_sketch");

            if (_storyCinematic.ConsumeSplashCue())
                _audio?.Play("story_watercolor_splash");

            if (_storyCinematic.ConsumeRevealCue())
                _audio?.Play("story_ink_reveal");

            bool skipKey = Input.GetKeyDown(KeyCode.Escape);
            bool skipPad = PadDown(PadButton.B) || PadDown(PadButton.Start);
            if (skipKey || skipPad)
            {
                if (skipPad) _usingGamepad = true;
                else _usingGamepad = false;
                _storyCinematic.Skip();
            }
            else
            {
                bool toggleAutoKey = Input.GetKeyDown(KeyCode.Tab);
                bool toggleAutoPad = PadDown(PadButton.Y);
                if (toggleAutoKey || toggleAutoPad)
                {
                    _usingGamepad = toggleAutoPad;
                    _storyCinematic.ToggleAuto();
                }

                float stickX = CrimsonGamepad.MoveVector.x;
                bool stickPrev = false;
                bool stickNext = false;
                if (Mathf.Abs(stickX) > 0.55f)
                {
                    if (_storyStickRepeatTimer <= 0f)
                    {
                        stickPrev = stickX < 0f;
                        stickNext = stickX > 0f;
                        _storyStickRepeatTimer = 0.28f;
                    }
                    else
                    {
                        _storyStickRepeatTimer = Mathf.Max(0f, _storyStickRepeatTimer - Mathf.Min(0.06f, udt));
                    }
                }
                else
                {
                    _storyStickRepeatTimer = 0f;
                }

                bool prevKey = Input.GetKeyDown(KeyCode.LeftArrow)
                    || Input.GetKeyDown(KeyCode.A)
                    || Input.GetKeyDown(KeyCode.Q);
                bool prevPad = PadDown(PadButton.DpadLeft) || PadDown(PadButton.LB) || stickPrev;

                bool nextKey = Input.GetKeyDown(KeyCode.Space)
                    || Input.GetKeyDown(KeyCode.Return)
                    || Input.GetKeyDown(KeyCode.KeypadEnter)
                    || Input.GetKeyDown(KeyCode.RightArrow)
                    || Input.GetKeyDown(KeyCode.D);
                bool nextPad = PadDown(PadButton.A)
                    || PadDown(PadButton.DpadRight)
                    || PadDown(PadButton.RB)
                    || stickNext;

                if (prevKey || prevPad)
                {
                    if (prevPad) _usingGamepad = true;
                    else _usingGamepad = false;
                    _storyCinematic.PrevPage();
                }
                else if (nextKey || nextPad)
                {
                    if (nextPad) _usingGamepad = true;
                    else _usingGamepad = false;
                    _storyCinematic.NextOrReveal();
                }
            }

            if (_storyCinematic.IsFinished)
                FinishStoryCinematic();
        }

        private void DrawStoryCinematic()
        {
            _storyCinematic?.Draw(
                UiW,
                UiH,
                _whiteTex,
                _gothicDisplayFont,
                _gothicBodyBoldFont,
                _gothicBodyFont,
                _usingGamepad);
        }

        private void FinishStoryCinematic()
        {
            _onStoryScreen = false;
            _storyClosedThisFrame = true;

            if (_storyActiveChapter == StoryChapterId.Victory)
            {
                MarkVictoryStorySeen();
                if (_storyReturnToPause)
                {
                    _storyReturnToPause = false;
                }
                else if (_storyReturnToVictoryOverlay)
                {
                    _storyReturnToVictoryOverlay = false;
                    OpenVictoryOverlayModal();
                }
                _storyActiveChapter = StoryChapterId.Intro;
                return;
            }

            MarkIntroStorySeen();

            if (_storyReturnToPause)
            {
                _storyReturnToPause = false;
            }
            else
            {
                _landingTitle?.Reset();
            }
        }
    }
}
