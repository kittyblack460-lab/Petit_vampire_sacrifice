using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Joue l'ouverture au lancement : V2 (OFG Studio) par defaut, V1 (logo Unity) conservee,
    /// right before the "Vampire Ascension" landing screen.
    /// </summary>
    public partial class CrimsonCampusManager
    {
        // Mettre a true pour revoir l'ancienne ouverture (logo Unity mordu).
        private static readonly bool UseSplashV1 = false;

        private bool _onSplashScreen = true;
        private bool _splashClosedThisFrame;
        private ISplashSequence _splashScreen;

        private void InitSplashScreen()
        {
            _splashScreen = CreateSplashSequence();
            _onSplashScreen = true;
            _splashClosedThisFrame = false;
        }

        private static ISplashSequence CreateSplashSequence()
        {
            if (!UseSplashV1)
            {
                var v2 = new OfgSplashScreenV2();
                v2.Initialize();
                if (v2.HasArt) return v2;
                v2.Release();
                Debug.LogWarning("Ouverture V2 : planches ofg_sheet introuvables, retour a l'ouverture V1.");
            }

            var v1 = new VampireSplashScreen();
            v1.Initialize();
            return v1;
        }

        private void PlaySplashCue(SplashCue cue)
        {
            switch (cue)
            {
                case SplashCue.EyesDash: _audio?.Play("bat_dash"); break;
                case SplashCue.Wind: _audio?.Play("splash_wind"); break;
                case SplashCue.Heartbeat: _audio?.Play("splash_heartbeat"); break;
                case SplashCue.Breath: _audio?.Play("splash_breath"); break;
                case SplashCue.Drip: _audio?.Play("splash_drip"); break;
                case SplashCue.Organ: _audio?.Play("splash_organ"); break;
                case SplashCue.Bite:
                    _audio?.Play("splash_bite");
                    TriggerHapticSplashBite();
                    break;
            }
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

            while (_splashScreen.TryConsumeCue(out SplashCue cue))
                PlaySplashCue(cue);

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
            _splashScreen?.Release();
            _splashScreen = null;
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
