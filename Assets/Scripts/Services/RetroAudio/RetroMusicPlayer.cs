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
        private const float MenuDimMultiplier = 0.56f;

        private readonly AudioSource _source;
        private Task<float[]> _synthTask;
        private AudioClip _clip;
        private bool _disposed;
        private float _fadeFactor;
        private float _menuDimBlend;
        private float _duck;

        public bool IsActivelyPlaying => _source != null && _clip != null && _source.isPlaying && _fadeFactor > 0.05f;

        public RetroMusicPlayer(GameObject host)
        {
            _source = host.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.loop = true;
            _source.spatialBlend = 0f;
            _source.priority = 180;
            _source.volume = 0f;
            _source.pitch = 1f;

            _synthTask = Task.Run(() => RetroMusicSynth.SynthesizeV3WaltzPcm());
        }

        public void Duck(float amount)
        {
            _duck = Mathf.Clamp01(Mathf.Max(_duck, amount));
        }

        public void Tick(float dt, bool soundEnabled, float musicVolume, bool suppressed, bool menuDimmed)
        {
            if (_disposed || _source == null) return;

            TryFinalizeClip();

            float clampedVol = Mathf.Clamp01(musicVolume);
            bool musicOn = soundEnabled && clampedVol > 0.001f;
            bool shouldPlay = musicOn && !suppressed && _clip != null;
            float safeDt = Mathf.Clamp(dt, 0f, 0.1f);

            if (!musicOn)
            {
                _fadeFactor = 0f;
                _duck = 0f;
                _source.volume = 0f;
                if (_source.isPlaying)
                    _source.Pause();
                return;
            }

            if (suppressed)
            {
                _fadeFactor = Mathf.MoveTowards(_fadeFactor, 0f, safeDt * 2.2f);
                _source.volume = BaseVolume * clampedVol * _fadeFactor;
                if (_fadeFactor <= 0.001f && _source.isPlaying)
                    _source.Pause();
                return;
            }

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
            _source.pitch = 1f;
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
            if (_clip != null)
            {
                UnityEngine.Object.Destroy(_clip);
                _clip = null;
            }
        }
    }
}
