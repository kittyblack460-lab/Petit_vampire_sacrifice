using System;
using UnityEngine;

namespace CrimsonCampus
{
    // Lecteur polyphonique dedie a la cascade acoustique au clavecin :
    // - 14 voix en anneau -> ZERO coupure brutale (src.Stop()) sur les notes en train de resonner
    // - PlayScheduled(AudioSettings.dspTime + delay) -> precision a l'echantillon (44.1 kHz), ZERO saccade 60 FPS
    // - Pitch verrouille a 1.0 (notes natives pre-synthetisees) -> caisse bois epicea 100 % authentique
    // - Ducking automatique de la musique de fond pendant le rituel pour eviter tout conflit tonal
    public sealed class RetroHarpsichordCascadePlayer
    {
        private const int VoiceCount = 14;
        private const float HarpBaseGain = 0.29f;
        private const float BellBaseGain = 0.25f;
        private const float MenuDimMultiplier = 0.58f;

        private struct Voice
        {
            public AudioSource Source;
            public double EndDspTime;
            public float BaseVol;
        }

        private readonly RetroSfxBank _bank;
        private readonly Voice[] _voices;
        private RetroMusicPlayer _music;
        private RetroAmbiencePlayer _ambience;
        private int _nextCursor;
        private float _sfxVolume = 1f;
        private bool _menuDimmed;
        private bool _soundEnabled = true;

        public RetroHarpsichordCascadePlayer(GameObject host, RetroSfxBank bank)
        {
            _bank = bank;
            _voices = new Voice[VoiceCount];
            for (int i = 0; i < VoiceCount; i++)
            {
                AudioSource src = host.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.loop = false;
                src.spatialBlend = 0f;
                src.pitch = 1f;
                src.panStereo = 0f;
                src.volume = 0f;
                src.priority = 96;
                src.Stop();
                _voices[i] = new Voice
                {
                    Source = src,
                    EndDspTime = -1.0,
                    BaseVol = 0f
                };
            }
        }

        public void SetMixTargets(RetroMusicPlayer music, RetroAmbiencePlayer ambience)
        {
            _music = music;
            _ambience = ambience;
        }

        public void SyncState(bool soundEnabled, float sfxVolume, bool menuDimmed)
        {
            _sfxVolume = Mathf.Clamp01(sfxVolume);
            _menuDimmed = menuDimmed;
            if (!soundEnabled && _soundEnabled)
            {
                StopAll();
            }
            _soundEnabled = soundEnabled;
            RefreshVolumes();
        }

        public void StopAll()
        {
            for (int i = 0; i < _voices.Length; i++)
            {
                AudioSource src = _voices[i].Source;
                if (src != null)
                {
                    src.Stop();
                    src.clip = null;
                }
                _voices[i].EndDspTime = -1.0;
                _voices[i].BaseVol = 0f;
            }
        }

        public void ScheduleHarpNote(int scaleIndex, double delaySec, float volumeScale, Vector2 worldPos, Vector2 listenerPos)
        {
            if (!_soundEnabled || _sfxVolume <= 0.001f || _bank == null) return;
            if (!_bank.TryGetVariant("sacrifice_harp", scaleIndex, out AudioClip clip) || clip == null) return;

            RetroSfxPlayer.ComputeSpatialParameters(worldPos, listenerPos, 0.80f, out float pan, out float spatialGain);
            float baseVol = Mathf.Clamp(HarpBaseGain * Mathf.Clamp(volumeScale, 0.2f, 1.35f) * spatialGain, 0.02f, 0.48f);
            ScheduleClip(clip, delaySec, baseVol, pan);
        }

        public void ScheduleMilestoneBell(int bellVariantIndex, double delaySec, float volumeScale, Vector2 worldPos, Vector2 listenerPos)
        {
            if (!_soundEnabled || _sfxVolume <= 0.001f || _bank == null) return;
            if (!_bank.TryGetVariant("sacrifice_milestone_bell", bellVariantIndex, out AudioClip clip) || clip == null) return;

            RetroSfxPlayer.ComputeSpatialParameters(worldPos, listenerPos, 0.85f, out float pan, out float spatialGain);
            float baseVol = Mathf.Clamp(BellBaseGain * Mathf.Clamp(volumeScale, 0.2f, 1.35f) * spatialGain, 0.02f, 0.42f);
            ScheduleClip(clip, delaySec, baseVol, pan * 0.5f);
        }

        public void PlayPreviewFlourish()
        {
            if (!_soundEnabled || _sfxVolume <= 0.001f || _bank == null) return;
            // Petit arpege acoustique grave -> medium (D2 -> A2 -> D3 -> F3 -> A3) pour ecouter le vrai timbre dans Options
            int[] previewIndices = { 0, 4, 7, 9, 11 };
            for (int i = 0; i < previewIndices.Length; i++)
            {
                if (_bank.TryGetVariant("sacrifice_harp", previewIndices[i], out AudioClip clip) && clip != null)
                {
                    float pan = Mathf.Lerp(-0.26f, 0.26f, i / 4f);
                    ScheduleClip(clip, i * 0.095, HarpBaseGain * Mathf.Lerp(0.85f, 1.05f, i / 4f), pan);
                }
            }
        }

        private void ScheduleClip(AudioClip clip, double delaySec, float baseVol, float pan)
        {
            double now = AudioSettings.dspTime;
            double clampedDelay = delaySec < 0.004 ? 0.004 : (delaySec > 0.25 ? 0.25 : delaySec);
            double startDsp = now + clampedDelay;

            int slot = PickFreeVoice(now);
            if (slot < 0) return;

            AudioSource src = _voices[slot].Source;
            if (src == null) return;

            // Ne jamais couper une voix encore forte : PickFreeVoice privilegie toujours une voix deja terminee
            src.Stop();
            src.clip = clip;
            src.pitch = 1f;
            src.panStereo = Mathf.Clamp(pan, -0.60f, 0.60f);

            _voices[slot].BaseVol = baseVol;
            _voices[slot].EndDspTime = startDsp + clip.length + 0.015;

            int activeCount = CountActive(now);
            src.volume = ComputeEffectiveVolume(baseVol, activeCount);
            src.PlayScheduled(startDsp);

            // Ecarte doucement la musique de fond pendant le rituel pour laisser le clavecin solo cristallin
            _music?.Duck(0.95f);
            _ambience?.Duck(0.55f);
            RefreshVolumes();
        }

        private int PickFreeVoice(double now)
        {
            // 1. Chercher en anneau une voix completement terminee
            for (int step = 0; step < _voices.Length; step++)
            {
                int idx = (_nextCursor + step) % _voices.Length;
                AudioSource src = _voices[idx].Source;
                if (src != null && now >= _voices[idx].EndDspTime && !src.isPlaying)
                {
                    _nextCursor = (idx + 1) % _voices.Length;
                    return idx;
                }
            }

            // 2. Sinon, reutiliser la voix la plus proche de sa fin naturelle (quasi silencieuse)
            int best = 0;
            double earliestEnd = double.MaxValue;
            for (int i = 0; i < _voices.Length; i++)
            {
                if (_voices[i].EndDspTime < earliestEnd)
                {
                    earliestEnd = _voices[i].EndDspTime;
                    best = i;
                }
            }
            _nextCursor = (best + 1) % _voices.Length;
            return best;
        }

        private int CountActive(double now)
        {
            int c = 0;
            for (int i = 0; i < _voices.Length; i++)
            {
                if (_voices[i].Source != null && (_voices[i].EndDspTime > now || _voices[i].Source.isPlaying))
                    c++;
            }
            return c;
        }

        private float ComputeEffectiveVolume(float baseVol, int activeCount)
        {
            float vol = baseVol * _sfxVolume;
            if (_menuDimmed) vol *= MenuDimMultiplier;
            if (activeCount > 3)
            {
                vol /= Mathf.Sqrt(1f + 0.14f * (activeCount - 3));
            }
            return Mathf.Clamp(vol, 0f, 0.65f);
        }

        private void RefreshVolumes()
        {
            double now = AudioSettings.dspTime;
            int activeCount = CountActive(now);
            if (activeCount <= 0) return;

            for (int i = 0; i < _voices.Length; i++)
            {
                AudioSource src = _voices[i].Source;
                if (src == null) continue;
                if (_voices[i].EndDspTime > now || src.isPlaying)
                {
                    src.volume = ComputeEffectiveVolume(_voices[i].BaseVol, activeCount);
                }
            }
        }
    }
}
