using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Integrates the animated Vampire-Fangs-Biting-Unity-Logo splash screen at launch
    /// right before the "Vampire Ascension" landing screen.
    /// </summary>
    public partial class CrimsonCampusManager
    {
        private bool _onSplashScreen = true;
        private bool _splashClosedThisFrame;
        private VampireSplashScreen _splashScreen;

        private void InitSplashScreen()
        {
            _splashScreen = new VampireSplashScreen();
            _splashScreen.Initialize();
            _onSplashScreen = true;
            _splashClosedThisFrame = false;
        }

        private void UpdateSplashScreen(float udt)
        {
            if (_splashScreen == null)
            {
                FinishSplashScreen();
                return;
            }

            if (!Mathf.Approximately(Time.timeScale, 1f))
                Time.timeScale = 1f;

            _splashScreen.Update(udt);

            if (_splashScreen.ConsumeEyesCue())
                _audio?.Play("bat_dash");

            if (_splashScreen.ConsumeBiteImpact())
            {
                _audio?.Play("splash_bite");
                TriggerHapticSplashBite();
            }

            bool wantsSkip = _splashScreen.CanSkip && (
                Input.GetMouseButtonDown(0) ||
                Input.GetKeyDown(KeyCode.Space) ||
                Input.GetKeyDown(KeyCode.Return) ||
                Input.GetKeyDown(KeyCode.KeypadEnter) ||
                Input.GetKeyDown(KeyCode.Escape) ||
                PadDown(PadButton.A) ||
                PadDown(PadButton.B) ||
                PadDown(PadButton.Start));

            if (wantsSkip)
                _splashScreen.RequestSkip();

            if (_splashScreen.IsFinished)
                FinishSplashScreen();
        }

        private void FinishSplashScreen()
        {
            _onSplashScreen = false;
            _splashClosedThisFrame = true;
            _landingFadeInTimer = LandingFadeInDuration;
            if (!HasSeenIntroStory())
                OpenStoryCinematic(false);
            else
                _landingTitle?.Reset();
        }

        private void DrawSplashScreen()
        {
            _splashScreen?.Draw(UiW, UiH, _whiteTex, _bloodVignetteTex, _smallStyle);
        }
    }
}
