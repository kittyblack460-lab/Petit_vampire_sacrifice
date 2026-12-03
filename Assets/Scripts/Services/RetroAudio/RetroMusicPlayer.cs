using System;
using System.Threading.Tasks;
using UnityEngine;

namespace CrimsonCampus
{
    // Lecteur de bande-son procedurale V3 ("Elan Pointe & Balancement de Bal"):
    // - Synthese PCM stereo hors thread principal (0 freeze au lancement)
    // - Creation du AudioClip stereo 44.1 kHz (15.000 s boucle sans clic) sur le thread principal
    // - Fondu d'entree doux, attenuation en menu/pause (Time.unscaledDeltaTime), ducking sur grandes fanfares.
    public class RetroMusicPlayer
    {
        private const float BaseVolume = 0.25f;
        private const float GameOverBaseVolume = 0.30f;
        private const float MenuDimMultiplier = 0.56f;

        private readonly AudioSource _source;
        private readonly AudioSource _gameOverSource;
        private Task<float[]> _synthTask;
        private Task<float[]> _gameOverSynthTask;
        private AudioClip _clip;
        private AudioClip _gameOverClip;
        private bool _disposed;
        private float _fadeFactor;
        private float _gameOverFadeFactor;
        private bool _wasGameOverActive;
        private float _menuDimBlend;
        private float _duck;
        private float _pitchMultiplier = 1f;

        public bool IsActivelyPlaying =>
            (_source != null && _clip != null && _source.isPlaying && _fadeFactor > 0.05f) ||
            (_gameOverSource != null && _gameOverClip != null && _gameOverSource.isPlaying && _gameOverFadeFactor > 0.05f);

        public RetroMusicPlayer(GameObject host)
        {
            _source = host.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.loop = true;
            _source.spatialBlend = 0f;
            _source.priority = 180;
            _source.volume = 0f;
            _source.pitch = 1f;

            _gameOverSource = host.AddComponent<AudioSource>();
            _gameOverSource.playOnAwake = false;
            _gameOverSource.loop = true;
            _gameOverSource.spatialBlend = 0f;
            _gameOverSource.priority = 175;
            _gameOverSource.volume = 0f;
            _gameOverSource.pitch = 1f;

            _synthTask = Task.Run(() => RetroMusicSynth.SynthesizeV3WaltzPcm());
            // Enchaine la synthese du Requiem Game Over juste apres la valse pour ne pas ralentir le demarrage
            _gameOverSynthTask = _synthTask.ContinueWith(_ => RetroGameOverMusicSynth.SynthesizeGameOverRequiemPcm());
        }

        public void Duck(float amount)
        {
            _duck = Mathf.Clamp01(Mathf.Max(_duck, amount));
        }

        public void SetPitchMultiplier(float pitchMultiplier)
        {
            _pitchMultiplier = Mathf.Clamp(pitchMultiplier, 0.45f, 1.5f);
            if (_source != null)
                _source.pitch = _pitchMultiplier;
        }

        public void Tick(float dt, bool soundEnabled, float musicVolume, bool suppressed, bool menuDimmed, bool gameOverActive = false)
        {
            if (_disposed || _source == null) return;

            TryFinalizeClip();
            TryFinalizeGameOverClip();

            float clampedVol = Mathf.Clamp01(musicVolume);
            bool musicOn = soundEnabled && clampedVol > 0.001f;
            float safeDt = Mathf.Clamp(dt, 0f, 0.1f);

            if (!musicOn)
            {
                _fadeFactor = 0f;
                _gameOverFadeFactor = 0f;
                _wasGameOverActive = gameOverActive;
                _duck = 0f;
                _source.volume = 0f;
                if (_source.isPlaying)
                    _source.Pause();
                if (_gameOverSource != null)
                {
                    _gameOverSource.volume = 0f;
                    if (_gameOverSource.isPlaying)
                        _gameOverSource.Stop();
                }
                return;
            }

            if (suppressed)
            {
                _fadeFactor = Mathf.MoveTowards(_fadeFactor, 0f, safeDt * 2.2f);
                _gameOverFadeFactor = Mathf.MoveTowards(_gameOverFadeFactor, 0f, safeDt * 2.2f);
                _source.volume = BaseVolume * clampedVol * _fadeFactor;
                if (_fadeFactor <= 0.001f && _source.isPlaying)
                    _source.Pause();
                if (_gameOverSource != null)
                {
                    _gameOverSource.volume = GameOverBaseVolume * clampedVol * _gameOverFadeFactor;
                    if (_gameOverFadeFactor <= 0.001f && _gameOverSource.isPlaying)
                        _gameOverSource.Pause();
                }
                _wasGameOverActive = gameOverActive;
                return;
            }

            // Transition vers la musique de Game Over (fondu rapide de la valse + entree du Requiem des le debut)
            if (gameOverActive)
            {
                _fadeFactor = Mathf.MoveTowards(_fadeFactor, 0f, safeDt * 2.8f);
                _source.volume = BaseVolume * clampedVol * _fadeFactor;
                if (_fadeFactor <= 0.001f && _source.isPlaying)
                    _source.Pause();

                if (_gameOverSource != null && _gameOverClip != null)
                {
                    if (!_wasGameOverActive || !_gameOverSource.isPlaying)
                    {
                        _gameOverSource.Stop();
                        _gameOverSource.time = 0f;
                        _gameOverSource.pitch = 1f;
                        _gameOverSource.Play();
                    }
                    _gameOverFadeFactor = Mathf.MoveTowards(_gameOverFadeFactor, 1f, safeDt * 1.45f);
                    _gameOverSource.volume = Mathf.Clamp(GameOverBaseVolume * clampedVol * _gameOverFadeFactor, 0f, 0.45f);
                }

                _wasGameOverActive = true;
                return;
            }

            // Retour au jeu : fondu de sortie du Requiem Game Over puis reprise de la valse principale
            _wasGameOverActive = false;
            if (_gameOverSource != null && (_gameOverFadeFactor > 0.001f || _gameOverSource.isPlaying))
            {
                _gameOverFadeFactor = Mathf.MoveTowards(_gameOverFadeFactor, 0f, safeDt * 2.4f);
                _gameOverSource.volume = GameOverBaseVolume * clampedVol * _gameOverFadeFactor;
                if (_gameOverFadeFactor <= 0.001f && _gameOverSource.isPlaying)
                    _gameOverSource.Stop();
            }

            bool shouldPlay = _clip != null;
            if (!shouldPlay) return;

            if (!_source.isPlaying)
                _source.Play();

            _fadeFactor = Mathf.MoveTowards(_fadeFactor, 1f, safeDt * 0.85f);
            _menuDimBlend = Mathf.MoveTowards(_menuDimBlend, menuDimmed ? 1f : 0f, safeDt * 2.6f);
            _duck = Mathf.MoveTowards(_duck, 0f, safeDt * 0.55f);

            float menuMult = Mathf.Lerp(1f, MenuDimMultiplier, _menuDimBlend);
            float duckMult = 1f - _duck * 0.52f;
            float targetVol = BaseVolume * clampedVol * _fadeFactor * menuMult * duckMult;

            _source.volume = Mathf.Clamp(targetVol, 0f, 0.40f);
            _source.pitch = _pitchMultiplier;
        }

        private void TryFinalizeGameOverClip()
        {
            if (_gameOverClip != null || _gameOverSynthTask == null || !_gameOverSynthTask.IsCompleted) return;

            Task<float[]> done = _gameOverSynthTask;
            _gameOverSynthTask = null;

            if (done.IsFaulted || done.IsCanceled)
            {
                if (done.Exception != null)
                    Debug.LogWarning("RetroMusicPlayer: echec synthese musique Game Over: " + done.Exception.GetBaseException().Message);
                return;
            }

            float[] pcm = done.Result;
            if (pcm == null || pcm.Length != RetroGameOverMusicSynth.LoopFrames * 2) return;

            try
            {
                _gameOverClip = AudioClip.Create(
                    "crimson_gameover_requiem",
                    RetroGameOverMusicSynth.LoopFrames,
                    2,
                    RetroGameOverMusicSynth.SampleRate,
                    false);
                _gameOverClip.SetData(pcm, 0);
                _gameOverSource.clip = _gameOverClip;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("RetroMusicPlayer: echec creation AudioClip Game Over: " + ex.Message);
            }
        }

        private void TryFinalizeClip()
        {
            if (_clip != null || _synthTask == null || !_synthTask.IsCompleted) return;

            Task<float[]> done = _synthTask;
            _synthTask = null;

            if (done.IsFaulted || done.IsCanceled)
            {
                if (done.Exception != null)
                    Debug.LogWarning("RetroMusicPlayer: echec synthese bande-son V3: " + done.Exception.GetBaseException().Message);
                return;
            }

            float[] pcm = done.Result;
            if (pcm == null || pcm.Length != RetroMusicScore.LoopFrames * 2) return;

            try
            {
                _clip = AudioClip.Create(
                    "crimson_waltz_v3",
                    RetroMusicScore.LoopFrames,
                    2,
                    RetroMusicScore.SampleRate,
                    false);
                _clip.SetData(pcm, 0);
                _source.clip = _clip;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("RetroMusicPlayer: echec creation AudioClip: " + ex.Message);
            }
        }

        public void Dispose()
        {
            _disposed = true;
            if (_source != null && _source.isPlaying)
                _source.Stop();
            if (_gameOverSource != null && _gameOverSource.isPlaying)
                _gameOverSource.Stop();
            if (_clip != null)
            {
                UnityEngine.Object.Destroy(_clip);
                _clip = null;
            }
            if (_gameOverClip != null)
            {
                UnityEngine.Object.Destroy(_gameOverClip);
                _gameOverClip = null;
            }
        }
    }
}
