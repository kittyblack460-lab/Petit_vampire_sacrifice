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
        private RetroHarpsichordCascadePlayer _harpCascade;
        private RetroAmbiencePlayer _ambience;
        private RetroMusicPlayer _music;
        private bool _shuttingDown;

        private bool _invisAudioActive;
        private bool _slowMoAudioActive;
        private bool _freezeAudioActive;
        private float _musicIntensity;
        private float _musicPitch = 1f;
        private float _ambiencePitch = 1f;
        private float _sfxPitch = 1f;
        private Vector2 _listenerPos;

        private AudioLowPassFilter _lowPassFilter;
        private float _lowPassCutoff = NormalLowPassHz;
        private bool _lowPassUnavailable;

        private AudioReverbFilter _reverbFilter;
        private float _reverbBlend;
        private float _reverbStyleBlend; // 0 = spectral (Invisibilite), 1 = cristallin (Gel Glacial)
        private bool _reverbUnavailable;

        public bool SoundEnabled = true;
        public float MasterVolume = 1f;
        public float SfxVolume = 1f;
        public float MusicVolume = 1f;
        public float EnemyAlertBoost = 1f;
        public bool MusicSuppressed = false;
        public bool MenuDimmed = false;
        public bool GameOverMusicActive = false;

        internal RetroSfxBank DebugBank => _bank;
        internal RetroSfxPlayer DebugPlayer => _player;

        // La scene CI est vide. Ajouter une Camera par code ne lui donne pas
        // l'AudioListener de la camera par defaut de l'editeur.
        internal static void EnsureListener(Camera camera)
        {
            if (camera == null) return;
            AudioListener listener = camera.GetComponent<AudioListener>();
            if (listener != null && listener.isActiveAndEnabled) return;
#if UNITY_2023_1_OR_NEWER
            var listeners = UnityEngine.Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None);
#else
            var listeners = UnityEngine.Object.FindObjectsOfType<AudioListener>();
#endif
            foreach (AudioListener other in listeners)
                if (other.isActiveAndEnabled) return;
            if (listener == null) camera.gameObject.AddComponent<AudioListener>();
            else listener.enabled = true;
        }

        private void Awake()
        {
            _bank = new RetroSfxBank();
            _bank.Build();
            _player = new RetroSfxPlayer(gameObject, _bank);
            _harpCascade = new RetroHarpsichordCascadePlayer(gameObject, _bank);
            _ambience = new RetroAmbiencePlayer(gameObject, _bank.AmbienceClip);
            _music = new RetroMusicPlayer(gameObject);
            _player.SetAmbience(_ambience);
            _player.SetMusic(_music);
            _harpCascade.SetMixTargets(_music, _ambience);
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            AudioSettings.OnAudioConfigurationChanged += OnAudioConfigurationChanged;
#endif
        }

#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
        private bool _mobilePaused, _audioRecoveryPending;

        private void OnApplicationPause(bool paused)
        {
            _mobilePaused = paused;
            if (!paused) _audioRecoveryPending = true;
        }

        private void OnApplicationFocus(bool focused)
        {
            if (focused) _audioRecoveryPending = true;
        }

        private void OnAudioConfigurationChanged(bool deviceChanged)
        {
            _audioRecoveryPending = true;
        }
#endif

        public void SetSuperPowerAudioState(bool invisActive, bool slowMoActive, bool freezeActive = false)
        {
            _invisAudioActive = invisActive;
            _slowMoAudioActive = slowMoActive;
            _freezeAudioActive = freezeActive;
        }

        public void SetMusicIntensity(float intensity)
        {
            _musicIntensity = Mathf.Clamp01(intensity);
        }

        public void SetListenerPosition(Vector2 worldPos)
        {
            _listenerPos = worldPos;
        }

        private void Update()
        {
            if (_shuttingDown) return;
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            if (_mobilePaused) return;
            if (_audioRecoveryPending && Application.isFocused)
            {
                // Regrouper les callbacks de reprise et de changement de sortie.
                // Tick reprend les boucles autorisees par le mixage du joueur.
                _audioRecoveryPending = false;
                EnsureListener(Camera.main);
                _ambience?.RestoreClip(_bank.AmbienceClip);
                _music?.RestoreClips();
            }
#endif
            float udt = Time.unscaledDeltaTime;
            float safeUdt = Mathf.Clamp(udt, 0f, 0.1f);
            float masterVol = Mathf.Clamp01(MasterVolume);
            float sfxVol = Mathf.Clamp01(SfxVolume) * masterVol;
            float musicVol = Mathf.Clamp01(MusicVolume) * masterVol;

            UpdateDynamicAndSuperPowerAudio(safeUdt);

            bool effectiveSound = SoundEnabled && masterVol > 0.001f;
            _player?.SetVolume(sfxVol);
            _player?.SetEnemyAlertBoost(EnemyAlertBoost);
            _player?.SetMenuDimmed(MenuDimmed);
            _player?.SyncSoundEnabled(effectiveSound && sfxVol > 0.001f);
            _player?.Tick(safeUdt);
            _harpCascade?.SyncState(effectiveSound && sfxVol > 0.001f, sfxVol, MenuDimmed);
            _music?.Tick(udt, effectiveSound, musicVol, MusicSuppressed, MenuDimmed, GameOverMusicActive);
            bool musicPlaying = _music != null && _music.IsActivelyPlaying;
            _ambience?.Tick(udt, effectiveSound, musicPlaying, sfxVol, MenuDimmed);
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
            else if (_freezeAudioActive)
            {
                targetMusicPitch = 0.96f;
                targetAmbPitch = 1.08f;
                targetSfxPitch = 1.04f;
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

            bool anyReverbActive = _invisAudioActive || _freezeAudioActive;
            float target = anyReverbActive ? 1f : 0f;
            if (_reverbFilter == null && !anyReverbActive)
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

                if (anyReverbActive)
                {
                    float targetStyle = _invisAudioActive ? 0f : 1f;
                    if (_reverbBlend <= 0.02f)
                        _reverbStyleBlend = targetStyle;
                    else
                        _reverbStyleBlend = Mathf.MoveTowards(_reverbStyleBlend, targetStyle, dt * 5.0f);
                }

                float speed = target > _reverbBlend ? 4.2f : 3.0f;
                _reverbBlend = Mathf.MoveTowards(_reverbBlend, target, dt * speed);

                bool shouldEnable = _reverbBlend > 0.02f;
                if (_reverbFilter.enabled != shouldEnable)
                    _reverbFilter.enabled = shouldEnable;
                if (shouldEnable)
                {
                    // 0 = reverb spectrale sombre longue (Invisibilite), 1 = reverb cristalline froide (Gel Glacial)
                    float s = _reverbStyleBlend;
                    _reverbFilter.decayTime = Mathf.Lerp(3.1f, 1.85f, s);
                    _reverbFilter.roomHF = Mathf.Lerp(-600f, -120f, s);
                    _reverbFilter.decayHFRatio = Mathf.Lerp(0.65f, 0.95f, s);

                    float targetReverbLevel = Mathf.Lerp(350f, 120f, s);
                    float targetReflectionsLevel = Mathf.Lerp(-350f, -250f, s);
                    float targetDryLevel = Mathf.Lerp(-260f, -120f, s);

                    _reverbFilter.reverbLevel = Mathf.Lerp(-4200f, targetReverbLevel, _reverbBlend);
                    _reverbFilter.reflectionsLevel = Mathf.Lerp(-3600f, targetReflectionsLevel, _reverbBlend);
                    _reverbFilter.dryLevel = Mathf.Lerp(0f, targetDryLevel, _reverbBlend);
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

            // Invisibilite filtre a 1600 Hz; Gel Glacial conserve NormalLowPassHz pour garder les aigus cristallins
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

        public void BeginShutdown()
        {
            if (_shuttingDown) return;
            _shuttingDown = true;
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            AudioSettings.OnAudioConfigurationChanged -= OnAudioConfigurationChanged;
#endif
            try { _ambience?.Stop(); } catch { }
            try { _player?.StopAllVoices(); } catch { }
            try { _harpCascade?.StopAll(); } catch { }
            try { _music?.Dispose(); } catch { }
        }

        private void OnDestroy()
        {
            BeginShutdown();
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
            _bank?.Dispose();
        }

        public void Play(string key)
        {
            Play(key, 1f);
        }

        public void Play(string key, float volumeScale)
        {
            Play(key, volumeScale, 1f);
        }

        public void Play(string key, float volumeScale, float pitchMultiplier)
        {
            if (_player == null) return;
            float masterVol = Mathf.Clamp01(MasterVolume);
            float sfxVol = Mathf.Clamp01(SfxVolume) * masterVol;
            _player.SetVolume(sfxVol);
            _player.SetEnemyAlertBoost(EnemyAlertBoost);
            _player.Play(key, SoundEnabled && masterVol > 0.001f && sfxVol > 0.001f, volumeScale, false, default, default, pitchMultiplier);
        }

        public void PlayAt(string key, Vector2 worldPos, float volumeScale = 1f, float pitchMultiplier = 1f)
        {
            if (_player == null) return;
            float masterVol = Mathf.Clamp01(MasterVolume);
            float sfxVol = Mathf.Clamp01(SfxVolume) * masterVol;
            _player.SetVolume(sfxVol);
            _player.SetEnemyAlertBoost(EnemyAlertBoost);
            _player.Play(key, SoundEnabled && masterVol > 0.001f && sfxVol > 0.001f, volumeScale, true, worldPos, _listenerPos, pitchMultiplier);
        }

        public void ScheduleSacrificeHarp(int scaleIndex, double delaySec, float volumeScale, Vector2 worldPos)
        {
            if (_harpCascade == null) return;
            float masterVol = Mathf.Clamp01(MasterVolume);
            float sfxVol = Mathf.Clamp01(SfxVolume) * masterVol;
            _harpCascade.SyncState(SoundEnabled && masterVol > 0.001f && sfxVol > 0.001f, sfxVol, MenuDimmed);
            _harpCascade.ScheduleHarpNote(scaleIndex, delaySec, volumeScale, worldPos, _listenerPos);
        }

        public void ScheduleSacrificeBell(int bellVariantIndex, double delaySec, float volumeScale, Vector2 worldPos)
        {
            if (_harpCascade == null) return;
            float masterVol = Mathf.Clamp01(MasterVolume);
            float sfxVol = Mathf.Clamp01(SfxVolume) * masterVol;
            _harpCascade.SyncState(SoundEnabled && masterVol > 0.001f && sfxVol > 0.001f, sfxVol, MenuDimmed);
            _harpCascade.ScheduleMilestoneBell(bellVariantIndex, delaySec, volumeScale, worldPos, _listenerPos);
        }

        public void PlaySacrificeHarpPreview()
        {
            if (_harpCascade == null) return;
            float masterVol = Mathf.Clamp01(MasterVolume);
            float sfxVol = Mathf.Clamp01(SfxVolume) * masterVol;
            _harpCascade.SyncState(SoundEnabled && masterVol > 0.001f && sfxVol > 0.001f, sfxVol, false);
            _harpCascade.PlayPreviewFlourish();
        }

        public void StopSacrificeCascade()
        {
            _harpCascade?.StopAll();
        }
    }
}
