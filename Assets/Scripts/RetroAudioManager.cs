using System;
using UnityEngine;

namespace CrimsonCampus
{
    // Facade audio procedurale: delegue a RetroSfxBank (clips/variantes),
    // RetroSfxPlayer (pool de voix, combos, anti-spam), RetroAmbiencePlayer (nuit gothique)
    // et RetroMusicPlayer (bande-son V3 "Elan Pointe & Balancement de Bal").
    public class RetroAudioManager : MonoBehaviour
    {
        private const float NormalLowPassHz = 22000f;
        private const float InvisLowPassHz = 1600f;

        private RetroSfxBank _bank;
        private RetroSfxPlayer _player;
        private RetroAmbiencePlayer _ambience;
        private RetroMusicPlayer _music;

        private bool _invisAudioActive;
        private bool _slowMoAudioActive;
        private float _musicIntensity;
        private float _musicPitch = 1f;
        private float _ambiencePitch = 1f;
        private float _sfxPitch = 1f;

        private AudioLowPassFilter _lowPassFilter;
        private float _lowPassCutoff = NormalLowPassHz;
        private bool _lowPassUnavailable;

        private AudioReverbFilter _reverbFilter;
        private float _reverbBlend;
        private bool _reverbUnavailable;

        public bool SoundEnabled = true;
        public float SfxVolume = 1f;
        public float MusicVolume = 1f;
        public bool MusicSuppressed = false;
        public bool MenuDimmed = false;
        public bool GameOverMusicActive = false;

        private void Awake()
        {
            _bank = new RetroSfxBank();
            _bank.Build();
            _player = new RetroSfxPlayer(gameObject, _bank);
            _ambience = new RetroAmbiencePlayer(gameObject, _bank.AmbienceClip);
            _music = new RetroMusicPlayer(gameObject);
            _player.SetAmbience(_ambience);
            _player.SetMusic(_music);
        }

        public void SetSuperPowerAudioState(bool invisActive, bool slowMoActive)
        {
            _invisAudioActive = invisActive;
            _slowMoAudioActive = slowMoActive;
        }

        public void SetMusicIntensity(float intensity)
        {
            _musicIntensity = Mathf.Clamp01(intensity);
        }

        private void Update()
        {
            float udt = Time.unscaledDeltaTime;
            float safeUdt = Mathf.Clamp(udt, 0f, 0.1f);
            float sfxVol = Mathf.Clamp01(SfxVolume);
            float musicVol = Mathf.Clamp01(MusicVolume);

            UpdateDynamicAndSuperPowerAudio(safeUdt);

            _player?.SetVolume(sfxVol);
            _player?.SyncSoundEnabled(SoundEnabled && sfxVol > 0.001f);
            _music?.Tick(udt, SoundEnabled, musicVol, MusicSuppressed, MenuDimmed, GameOverMusicActive);
            bool musicPlaying = _music != null && _music.IsActivelyPlaying;
            _ambience?.Tick(udt, SoundEnabled, musicPlaying, sfxVol);
        }

        private void UpdateDynamicAndSuperPowerAudio(float dt)
        {
            // Justesse de concert pure (A4 = 440 Hz, pitch = 1.0) en jeu normal :
            // l'acceleration se fait par vrai changement de tempo (96 -> 112 -> 128 BPM) au debut du compas.
            float targetMusicPitch = 1f;
            float targetAmbPitch = 1f;
            float targetSfxPitch = 1f;

            if (_slowMoAudioActive)
            {
                targetMusicPitch = 0.68f;
                targetAmbPitch = 0.74f;
                targetSfxPitch = 0.88f;
            }
            else if (_invisAudioActive)
            {
                targetMusicPitch = 0.80f;
                targetAmbPitch = 0.75f;
                targetSfxPitch = 0.68f;
            }

            _musicPitch = SmoothPitch(_musicPitch, targetMusicPitch, dt);
            _ambiencePitch = SmoothPitch(_ambiencePitch, targetAmbPitch, dt);
            _sfxPitch = SmoothPitch(_sfxPitch, targetSfxPitch, dt);

            _music?.SetPitchMultiplier(_musicPitch);
            _music?.SetIntensity((MenuDimmed || GameOverMusicActive) ? 0f : _musicIntensity);
            _ambience?.SetPitchMultiplier(_ambiencePitch);
            _player?.SetGlobalPitchMultiplier(_sfxPitch);

            UpdateInvisLowPass(dt);
            UpdateInvisEtherealReverb(dt);
        }

        private void UpdateInvisEtherealReverb(float dt)
        {
            if (_reverbUnavailable) return;

            float target = _invisAudioActive ? 1f : 0f;
            if (_reverbFilter == null && !_invisAudioActive)
                return;

            try
            {
                if (_reverbFilter == null)
                {
                    Camera cam = Camera.main;
                    if (cam == null) return;
                    AudioListener listener = cam.GetComponent<AudioListener>();
                    if (listener == null) return;

                    _reverbFilter = cam.GetComponent<AudioReverbFilter>();
                    if (_reverbFilter == null)
                        _reverbFilter = cam.gameObject.AddComponent<AudioReverbFilter>();

                    _reverbFilter.reverbPreset = AudioReverbPreset.User;
                    _reverbFilter.dryLevel = 0f;
                    _reverbFilter.room = -400f;
                    _reverbFilter.roomHF = -600f;
                    _reverbFilter.decayTime = 3.1f;
                    _reverbFilter.decayHFRatio = 0.65f;
                    _reverbFilter.reflectionsLevel = -700f;
                    _reverbFilter.reflectionsDelay = 0.032f;
                    _reverbFilter.reverbLevel = -10000f;
                    _reverbFilter.reverbDelay = 0.055f;
                    _reverbFilter.diffusion = 100f;
                    _reverbFilter.density = 95f;
                    _reverbFilter.enabled = false;
                }

                float speed = target > _reverbBlend ? 4.2f : 3.0f;
                _reverbBlend = Mathf.MoveTowards(_reverbBlend, target, dt * speed);

                bool shouldEnable = _reverbBlend > 0.02f;
                if (_reverbFilter.enabled != shouldEnable)
                    _reverbFilter.enabled = shouldEnable;
                if (shouldEnable)
                {
                    // Fondu vers une reverb spectrale etheree qui enveloppe les sons graves
                    _reverbFilter.reverbLevel = Mathf.Lerp(-4200f, 350f, _reverbBlend);
                    _reverbFilter.reflectionsLevel = Mathf.Lerp(-3600f, -350f, _reverbBlend);
                    _reverbFilter.dryLevel = Mathf.Lerp(0f, -260f, _reverbBlend);
                }
            }
            catch (Exception)
            {
                _reverbUnavailable = true;
                _reverbFilter = null;
            }
        }

        private void UpdateInvisLowPass(float dt)
        {
            if (_lowPassUnavailable) return;

            float targetCutoff = _invisAudioActive ? InvisLowPassHz : NormalLowPassHz;
            if (_lowPassFilter == null && !_invisAudioActive)
                return;

            try
            {
                if (_lowPassFilter == null)
                {
                    Camera cam = Camera.main;
                    if (cam == null) return;
                    AudioListener listener = cam.GetComponent<AudioListener>();
                    if (listener == null) return;

                    _lowPassFilter = cam.GetComponent<AudioLowPassFilter>();
                    if (_lowPassFilter == null)
                        _lowPassFilter = cam.gameObject.AddComponent<AudioLowPassFilter>();

                    _lowPassFilter.lowpassResonanceQ = 1.0f;
                    _lowPassFilter.cutoffFrequency = _lowPassCutoff;
                }

                float speed = targetCutoff < _lowPassCutoff ? 5.5f : 3.8f;
                float blend = 1f - Mathf.Exp(-speed * dt);
                // Interpolation logarithmique pour un balayage frequentiel naturel a l'oreille
                float logCur = Mathf.Log(Mathf.Max(200f, _lowPassCutoff));
                float logTgt = Mathf.Log(Mathf.Max(200f, targetCutoff));
                _lowPassCutoff = Mathf.Exp(Mathf.Lerp(logCur, logTgt, blend));

                if (Mathf.Abs(_lowPassCutoff - targetCutoff) < 25f)
                    _lowPassCutoff = targetCutoff;

                bool shouldEnable = _lowPassCutoff < (NormalLowPassHz - 350f);
                if (_lowPassFilter.enabled != shouldEnable)
                    _lowPassFilter.enabled = shouldEnable;
                if (shouldEnable)
                    _lowPassFilter.cutoffFrequency = Mathf.Clamp(_lowPassCutoff, 400f, NormalLowPassHz);
            }
            catch (Exception)
            {
                _lowPassUnavailable = true;
                _lowPassFilter = null;
            }
        }

        private static float SmoothPitch(float current, float target, float dt)
        {
            float speed = target < current ? 5.5f : 3.8f;
            float next = Mathf.Lerp(current, target, 1f - Mathf.Exp(-speed * dt));
            return Mathf.Abs(next - target) < 0.001f ? target : next;
        }

        private void OnDestroy()
        {
            if (_lowPassFilter != null)
            {
                try
                {
                    _lowPassFilter.cutoffFrequency = NormalLowPassHz;
                    _lowPassFilter.enabled = false;
                }
                catch (Exception)
                {
                    // Ignore en mode headless/fermeture
                }
                _lowPassFilter = null;
            }
            if (_reverbFilter != null)
            {
                try
                {
                    _reverbFilter.enabled = false;
                }
                catch (Exception)
                {
                    // Ignore en mode headless/fermeture
                }
                _reverbFilter = null;
            }
            _player?.StopAllVoices();
            _music?.Dispose();
            _bank?.Dispose();
        }

        public void Play(string key)
        {
            if (_player == null) return;
            float sfxVol = Mathf.Clamp01(SfxVolume);
            _player.SetVolume(sfxVol);
            _player.Play(key, SoundEnabled && sfxVol > 0.001f);
        }
    }
}
