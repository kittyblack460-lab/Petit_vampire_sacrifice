using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace CrimsonCampus
{
    // Lecteur de bande-son procedurale multi-tempo en justesse pure (Sol mineur harmonique, A4 = 440 Hz):
    // - Palier 0 : 96 BPM (Valse de reference V3 + Violoncelle baroque subtil, 661,500 frames)
    // - Palier 1 : 112 BPM (Allegro Moderato + Violoncelle + Cordes Pizzicato + Flute baroque, 567,000 frames)
    // - Palier 2 : 128 BPM (Vivace Poursuite + Ensemble de chambre complet + Timbales 3/4, 496,125 frames)
    // - Transitions musicales propres sur le temps 1 exact du compas suivant (zero variation de hauteur/desaccordage).
    public class RetroMusicPlayer
    {
        private const int TierCount = 3;
        private static readonly string[] TierNames = { "crimson_waltz_96", "crimson_waltz_112", "crimson_waltz_128" };
        private const float BaseVolume = 0.235f;
        private const float GameOverBaseVolume = 0.30f;
        private const float MenuDimMultiplier = 0.56f;
        private const float BarFadeInDuration = 0.08f;
        private const float BarFadeOutDuration = 0.16f;
        private const float MinHoldBetweenSwitchesSec = 2.4f;

        private readonly AudioSource[] _tierSources = new AudioSource[TierCount];
        private readonly Task<float[]>[] _tierTasks = new Task<float[]>[TierCount];
        private readonly AudioClip[] _tierClips = new AudioClip[TierCount];
        private readonly float[] _tierBlends = new float[TierCount];

        private readonly AudioSource _gameOverSource;
        private Task<float[]> _gameOverSynthTask;
        private AudioClip _gameOverClip;
#if !(UNITY_WEBGL && !UNITY_EDITOR)
        private readonly CancellationTokenSource _synthCts = new CancellationTokenSource();
#endif

#if UNITY_WEBGL && !UNITY_EDITOR
        private int _webglSynthStage;
        private float _webglNextSynthTime;
#endif

        private bool _disposed;
        private float _fadeFactor;
        private float _gameOverFadeFactor;
        private bool _wasGameOverActive;
        private float _menuDimBlend;
        private float _duck;
        private float _pitchMultiplier = 1f;

        private int _activeTier;
        private int _desiredTier;
        private float _targetIntensity;
        private float _tierHoldTimer;
        private int _lastObservedBar = -1;

        public bool IsActivelyPlaying =>
            (_tierSources[_activeTier] != null && _tierClips[_activeTier] != null && _tierSources[_activeTier].isPlaying && _fadeFactor > 0.05f) ||
            (_gameOverSource != null && _gameOverClip != null && _gameOverSource.isPlaying && _gameOverFadeFactor > 0.05f);

        public RetroMusicPlayer(GameObject host)
        {
            for (int t = 0; t < TierCount; t++)
                _tierSources[t] = CreateMusicSource(host, 180 + t);
            _tierBlends[0] = 1f;

            _gameOverSource = CreateMusicSource(host, 175);

#if UNITY_WEBGL && !UNITY_EDITOR
            // WebGL est mono-thread (Task.Run non supporte) : synthese progressive sur le thread principal
            _webglSynthStage = 0;
            _webglNextSynthTime = Time.unscaledTime + 0.15f;
#else
            // Synthese hors thread principal : palier 0 (96 BPM) d'abord pour un demarrage instantane,
            // puis paliers 112 BPM, 128 BPM et Requiem en parallele juste apres (annulables proprement a la fermeture).
            CancellationToken ct = _synthCts.Token;
            _tierTasks[0] = Task.Run(() => RetroMusicSynth.SynthesizeV3WaltzPcm(0, ct), ct);
            _tierTasks[1] = _tierTasks[0].ContinueWith(_ => RetroMusicSynth.SynthesizeV3WaltzPcm(1, ct), ct, TaskContinuationOptions.OnlyOnRanToCompletion, TaskScheduler.Default);
            _tierTasks[2] = _tierTasks[0].ContinueWith(_ => RetroMusicSynth.SynthesizeV3WaltzPcm(2, ct), ct, TaskContinuationOptions.OnlyOnRanToCompletion, TaskScheduler.Default);
            _gameOverSynthTask = _tierTasks[0].ContinueWith(_ => RetroGameOverMusicSynth.SynthesizeGameOverRequiemPcm(ct), ct, TaskContinuationOptions.OnlyOnRanToCompletion, TaskScheduler.Default);
#endif
        }

        private static AudioSource CreateMusicSource(GameObject host, int priority)
        {
            AudioSource src = host.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = true;
            src.spatialBlend = 0f;
            src.priority = priority;
            src.volume = 0f;
            src.pitch = 1f;
            return src;
        }

        public void Duck(float amount)
        {
            _duck = Mathf.Clamp01(Mathf.Max(_duck, amount));
        }

        public void SetIntensity(float intensity)
        {
            _targetIntensity = Mathf.Clamp01(intensity);
        }

        public void SetPitchMultiplier(float pitchMultiplier)
        {
            _pitchMultiplier = Mathf.Clamp(pitchMultiplier, 0.45f, 1.5f);
            for (int t = 0; t < TierCount; t++)
            {
                if (_tierSources[t] != null)
                    _tierSources[t].pitch = _pitchMultiplier;
            }
        }

        public void Tick(float dt, bool soundEnabled, float musicVolume, bool suppressed, bool menuDimmed, bool gameOverActive = false)
        {
            if (_disposed || _tierSources[0] == null) return;

            TryFinalizeAllClips();

            float clampedVol = Mathf.Clamp01(musicVolume);
            bool musicOn = soundEnabled && clampedVol > 0.001f;
            float safeDt = Mathf.Clamp(dt, 0f, 0.1f);

            if (!musicOn)
            {
                _fadeFactor = 0f;
                _gameOverFadeFactor = 0f;
                _wasGameOverActive = gameOverActive;
                _duck = 0f;
                PauseAllTierSources();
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
                ApplyTierVolumes(clampedVol, 1f, 1f);
                if (_fadeFactor <= 0.001f)
                    PauseAllTierSources();
                if (_gameOverSource != null)
                {
                    _gameOverSource.volume = GameOverBaseVolume * clampedVol * _gameOverFadeFactor;
                    if (_gameOverFadeFactor <= 0.001f && _gameOverSource.isPlaying)
                        _gameOverSource.Pause();
                }
                _wasGameOverActive = gameOverActive;
                return;
            }

            // Transition vers la musique de Game Over (fondu rapide de la valse + entree du Requiem)
            if (gameOverActive)
            {
                _fadeFactor = Mathf.MoveTowards(_fadeFactor, 0f, safeDt * 2.8f);
                ApplyTierVolumes(clampedVol, 1f, 1f);
                if (_fadeFactor <= 0.001f)
                    PauseAllTierSources();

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

            if (_tierClips[_activeTier] == null)
            {
                if (_tierClips[0] == null) return;
                _activeTier = 0;
            }

            AudioSource activeSrc = _tierSources[_activeTier];
            AudioClip activeClip = _tierClips[_activeTier];
            if (!activeSrc.isPlaying)
            {
                activeSrc.pitch = _pitchMultiplier;
                activeSrc.Play();
                _lastObservedBar = GetCurrentBar(activeSrc, activeClip);
            }

            if (_tierHoldTimer > 0f)
                _tierHoldTimer = Mathf.Max(0f, _tierHoldTimer - safeDt);

            UpdateDesiredTierWithHysteresis(menuDimmed);

            int curBar = GetCurrentBar(activeSrc, activeClip);
            bool crossedBarBoundary = _lastObservedBar >= 0 && curBar != _lastObservedBar;
            _lastObservedBar = curBar;

            // Transition musicale exacte sur le temps 1 du compas suivant ("piu mosso" / retour calme)
            bool urgentBossJump = _desiredTier == 2 && _activeTier == 0 && _targetIntensity >= 0.72f;
            if (crossedBarBoundary && _desiredTier != _activeTier && _tierClips[_desiredTier] != null && (_tierHoldTimer <= 0f || urgentBossJump))
            {
                SwitchToTierOnBarDownbeat(_desiredTier, curBar);
            }

            // Mise a jour des fondus propres entre le palier entrant (80ms) et la queue de reverb sortante (160ms)
            float fadeInRate = 1f / BarFadeInDuration;
            float fadeOutRate = 1f / BarFadeOutDuration;
            for (int t = 0; t < TierCount; t++)
            {
                if (t == _activeTier)
                {
                    _tierBlends[t] = Mathf.MoveTowards(_tierBlends[t], 1f, safeDt * fadeInRate);
                }
                else
                {
                    _tierBlends[t] = Mathf.MoveTowards(_tierBlends[t], 0f, safeDt * fadeOutRate);
                    if (_tierBlends[t] <= 0.001f && _tierSources[t] != null && _tierSources[t].isPlaying)
                    {
                        _tierSources[t].volume = 0f;
                        _tierSources[t].Pause();
                    }
                }
            }

            _fadeFactor = Mathf.MoveTowards(_fadeFactor, 1f, safeDt * 0.85f);
            _menuDimBlend = Mathf.MoveTowards(_menuDimBlend, menuDimmed ? 1f : 0f, safeDt * 2.6f);
            if (_duck > 0f)
            {
                _duck *= Mathf.Exp(-safeDt * 2.1f);
                if (_duck < 0.002f) _duck = 0f;
            }

            float menuMult = Mathf.Lerp(1f, MenuDimMultiplier, _menuDimBlend);
            float duckMult = 1f - _duck * 0.52f;
            ApplyTierVolumes(clampedVol, menuMult, duckMult);

            for (int t = 0; t < TierCount; t++)
            {
                if (_tierSources[t] != null && _tierSources[t].isPlaying)
                    _tierSources[t].pitch = _pitchMultiplier;
            }
        }

        private void UpdateDesiredTierWithHysteresis(bool menuDimmed)
        {
            if (menuDimmed)
            {
                _desiredTier = 0;
                return;
            }

            float x = _targetIntensity;
            if (_activeTier == 0)
            {
                if (x >= 0.64f) _desiredTier = 2;
                else if (x >= 0.28f) _desiredTier = 1;
                else _desiredTier = 0;
            }
            else if (_activeTier == 1)
            {
                if (x >= 0.64f) _desiredTier = 2;
                else if (x <= 0.16f) _desiredTier = 0;
                else _desiredTier = 1;
            }
            else
            {
                if (x <= 0.16f) _desiredTier = 0;
                else if (x <= 0.48f) _desiredTier = 1;
                else _desiredTier = 2;
            }

            // Si le palier vise est encore en cours de synthese au tout debut du lancement, on reste sur un palier pret
            while (_desiredTier > 0 && _tierClips[_desiredTier] == null)
                _desiredTier--;
        }

        private static int GetCurrentBar(AudioSource src, AudioClip clip)
        {
            if (src == null || clip == null || clip.samples <= 0) return 0;
            double barPos = (src.timeSamples / (double)clip.samples) * RetroMusicScore.NumBars;
            return Mathf.Clamp((int)barPos, 0, RetroMusicScore.NumBars - 1);
        }

        private void SwitchToTierOnBarDownbeat(int nextTier, int barIndex)
        {
            AudioSource nextSrc = _tierSources[nextTier];
            AudioClip nextClip = _tierClips[nextTier];
            if (nextSrc == null || nextClip == null) return;

            int barStartSample = (int)Math.Round((barIndex / (double)RetroMusicScore.NumBars) * nextClip.samples);
            nextSrc.Stop();
            nextSrc.timeSamples = Mathf.Clamp(barStartSample, 0, Math.Max(0, nextClip.samples - 1));
            nextSrc.pitch = _pitchMultiplier;
            nextSrc.volume = 0f;
            nextSrc.Play();

            _activeTier = nextTier;
            _tierBlends[nextTier] = 0.08f;
            _tierHoldTimer = MinHoldBetweenSwitchesSec;
            _lastObservedBar = barIndex;
        }

        private void ApplyTierVolumes(float clampedVol, float menuMult, float duckMult)
        {
            float sharedScale = BaseVolume * clampedVol * _fadeFactor * menuMult * duckMult;
            for (int t = 0; t < TierCount; t++)
            {
                AudioSource src = _tierSources[t];
                if (src == null) continue;
                float b = _tierBlends[t];
                float smooth = b * b * (3f - 2f * b);
                src.volume = Mathf.Clamp(sharedScale * smooth, 0f, 0.40f);
            }
        }

        private void PauseAllTierSources()
        {
            for (int t = 0; t < TierCount; t++)
            {
                AudioSource src = _tierSources[t];
                if (src == null) continue;
                src.volume = 0f;
                if (src.isPlaying)
                    src.Pause();
            }
        }

        internal void RestoreClips()
        {
            if (_disposed) return;
            for (int i = 0; i < TierCount; i++)
            {
                AudioSource source = _tierSources[i];
                if (source != null && source.clip == null && _tierClips[i] != null)
                    source.clip = _tierClips[i];
            }
            if (_gameOverSource != null && _gameOverSource.clip == null && _gameOverClip != null)
                _gameOverSource.clip = _gameOverClip;
        }

        private void TryFinalizeAllClips()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            if (_webglSynthStage < 4 && Time.unscaledTime >= _webglNextSynthTime)
            {
                try
                {
                    if (_webglSynthStage < TierCount)
                    {
                        int t = _webglSynthStage;
                        if (_tierClips[t] == null)
                        {
                            float[] pcm = RetroMusicSynth.SynthesizeV3WaltzPcm(t);
                            int expectedFrames = RetroMusicScore.GetTierLoopFrames(t);
                            _tierClips[t] = BuildLoopClipFromPcm(pcm, TierNames[t], expectedFrames, RetroMusicScore.SampleRate, _tierSources[t]);
                        }
                    }
                    else if (_gameOverClip == null)
                    {
                        float[] pcm = RetroGameOverMusicSynth.SynthesizeGameOverRequiemPcm();
                        _gameOverClip = BuildLoopClipFromPcm(pcm, "crimson_gameover_requiem", RetroGameOverMusicSynth.LoopFrames, RetroGameOverMusicSynth.SampleRate, _gameOverSource);
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogWarning("RetroMusicPlayer (WebGL): echec synthese stage " + _webglSynthStage + ": " + ex.Message);
                }
                _webglSynthStage++;
                _webglNextSynthTime = Time.unscaledTime + (_webglSynthStage == 1 ? 1.2f : 1.5f);
            }
            return;
#else
            for (int t = 0; t < TierCount; t++)
            {
                if (_tierClips[t] != null || _tierTasks[t] == null || !_tierTasks[t].IsCompleted) continue;
                Task<float[]> done = _tierTasks[t];
                _tierTasks[t] = null;
                int expectedFrames = RetroMusicScore.GetTierLoopFrames(t);
                _tierClips[t] = BuildLoopClip(done, TierNames[t], expectedFrames, RetroMusicScore.SampleRate, _tierSources[t]);
            }

            if (_gameOverClip == null && _gameOverSynthTask != null && _gameOverSynthTask.IsCompleted)
            {
                Task<float[]> done = _gameOverSynthTask;
                _gameOverSynthTask = null;
                _gameOverClip = BuildLoopClip(done, "crimson_gameover_requiem", RetroGameOverMusicSynth.LoopFrames, RetroGameOverMusicSynth.SampleRate, _gameOverSource);
            }
#endif
        }

        private static AudioClip BuildLoopClip(Task<float[]> done, string clipName, int frames, int sampleRate, AudioSource targetSource)
        {
            if (done.IsFaulted || done.IsCanceled)
            {
                if (done.Exception != null)
                    Debug.LogWarning("RetroMusicPlayer: echec synthese " + clipName + ": " + done.Exception.GetBaseException().Message);
                return null;
            }

            return BuildLoopClipFromPcm(done.Result, clipName, frames, sampleRate, targetSource);
        }

        private static AudioClip BuildLoopClipFromPcm(float[] pcm, string clipName, int frames, int sampleRate, AudioSource targetSource)
        {
            if (pcm == null || pcm.Length != frames * 2) return null;

            try
            {
                AudioClip clip = AudioClip.Create(clipName, frames, 2, sampleRate, false);
                clip.SetData(pcm, 0);
                if (targetSource != null)
                    targetSource.clip = clip;
                return clip;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("RetroMusicPlayer: echec creation AudioClip " + clipName + ": " + ex.Message);
                return null;
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
#if !(UNITY_WEBGL && !UNITY_EDITOR)
            try
            {
                _synthCts.Cancel();
            }
            catch
            {
            }

            List<Task> pending = null;
            for (int t = 0; t < TierCount; t++)
            {
                if (_tierTasks[t] != null && !_tierTasks[t].IsCompleted)
                {
                    if (pending == null) pending = new List<Task>(4);
                    pending.Add(_tierTasks[t]);
                }
                _tierTasks[t] = null;
            }
            if (_gameOverSynthTask != null && !_gameOverSynthTask.IsCompleted)
            {
                if (pending == null) pending = new List<Task>(1);
                pending.Add(_gameOverSynthTask);
            }
            _gameOverSynthTask = null;

            bool allCompleted = true;
            if (pending != null && pending.Count > 0)
            {
                try
                {
                    // Courte attente cooperative pour eviter les threads ThreadPool actifs pendant la fermeture Mono
                    allCompleted = Task.WaitAll(pending.ToArray(), 180);
                }
                catch
                {
                    allCompleted = false;
                }
            }

            if (allCompleted)
            {
                try { _synthCts.Dispose(); } catch { }
            }
#endif
            for (int t = 0; t < TierCount; t++)
                StopAndDestroy(ref _tierClips[t], _tierSources[t]);
            StopAndDestroy(ref _gameOverClip, _gameOverSource);
        }

        private static void StopAndDestroy(ref AudioClip clip, AudioSource src)
        {
            if (src != null && src.isPlaying)
                src.Stop();
            if (clip != null)
            {
                UnityEngine.Object.Destroy(clip);
                clip = null;
            }
        }
    }
}
