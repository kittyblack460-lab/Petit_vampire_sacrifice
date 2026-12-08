using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    // Moteur de lecture SFX: pool de 16 voix avec bus, plafonds par bus/cle, spatialisation 2D,
    // auto-gain polyphonique, ducking des SFX secondaires, combos et anti-spam intelligent.
    public class RetroSfxPlayer
    {
        private const int VoicePoolSize = 16;
        private const float MasterVolume = 0.34f;
        private const float MenuDimWorldMultiplier = 0.62f;

        private struct VoiceSlot
        {
            public AudioSource Source;
            public string Key;
            public AudioBus Bus;
            public int Priority;
            public float StartTime;
            public float EndTime;
            public float BaseVolume;
            public float BasePitch;
            public float Pan;
            public bool IgnoreGlobalPitch;
        }

        private sealed class KeyPlayState
        {
            public float LastPlayTime = -999f;
            public int ComboCount;
            public int LastVariant = -1;
        }

        private readonly RetroSfxBank _bank;
        private readonly VoiceSlot[] _voices;
        private readonly Dictionary<string, SfxProfile> _profiles;
        private readonly Dictionary<string, KeyPlayState> _states;
        private ProceduralDsp.DeterministicRng _rng;
        private RetroAmbiencePlayer _ambience;
        private RetroMusicPlayer _music;
        private bool _wasSoundEnabled = true;
        private float _sfxVolume = 1f;
        private float _globalPitchMultiplier = 1f;
        private float _enemyAlertBoost = 1f;
        private bool _menuDimmed;
        private float _menuDimBlend;
        private float _lowPrioSfxDuck;

        public int VoicePoolCapacity => _voices.Length;
        public float EnemyAlertBoost => _enemyAlertBoost;
        public float CurrentLowPrioDuck => _lowPrioSfxDuck;
        public int ActiveVoiceCount => CountActiveVoices(Time.unscaledTime);

        public RetroSfxPlayer(GameObject host, RetroSfxBank bank)
        {
            _bank = bank;
            _rng = new ProceduralDsp.DeterministicRng(19873);
            _voices = new VoiceSlot[VoicePoolSize];

            for (int i = 0; i < VoicePoolSize; i++)
            {
                AudioSource src = host.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.Stop();
                src.loop = false;
                src.spatialBlend = 0f;
                src.panStereo = 0f;
                src.volume = MasterVolume;
                _voices[i] = new VoiceSlot
                {
                    Source = src,
                    Key = null,
                    Bus = AudioBus.Player,
                    Priority = 0,
                    StartTime = -999f,
                    EndTime = -999f,
                    Pan = 0f
                };
            }

            _profiles = RetroAudioMixConfig.BuildProfiles();
            _states = new Dictionary<string, KeyPlayState>(_profiles.Count);
            foreach (string key in _profiles.Keys)
                _states[key] = new KeyPlayState();
        }

        public void SetAmbience(RetroAmbiencePlayer ambience)
        {
            _ambience = ambience;
        }

        public void SetMusic(RetroMusicPlayer music)
        {
            _music = music;
        }

        public void SetEnemyAlertBoost(float boost)
        {
            float clamped = Mathf.Clamp(boost, 0.8f, 1.5f);
            if (Mathf.Approximately(clamped, _enemyAlertBoost)) return;
            _enemyAlertBoost = clamped;
            RefreshActiveVoiceVolumes(Time.unscaledTime);
        }

        public void SetMenuDimmed(bool dimmed)
        {
            _menuDimmed = dimmed;
        }

        public void SetVolume(float volume)
        {
            float clamped = Mathf.Clamp01(volume);
            if (Mathf.Approximately(clamped, _sfxVolume)) return;
            _sfxVolume = clamped;
            RefreshActiveVoiceVolumes(Time.unscaledTime);
        }

        public void SetGlobalPitchMultiplier(float pitchMultiplier)
        {
            float clamped = Mathf.Clamp(pitchMultiplier, 0.45f, 1.5f);
            if (Mathf.Approximately(clamped, _globalPitchMultiplier)) return;
            _globalPitchMultiplier = clamped;
            float now = Time.unscaledTime;
            for (int i = 0; i < _voices.Length; i++)
            {
                AudioSource src = _voices[i].Source;
                if (src == null || _voices[i].IgnoreGlobalPitch) continue;
                if (!IsVoiceActive(i, now)) continue;

                float oldPitch = Mathf.Max(0.25f, src.pitch);
                float basePitch = _voices[i].BasePitch > 0.01f ? _voices[i].BasePitch : 1f;
                float newPitch = Mathf.Clamp(basePitch * _globalPitchMultiplier, 0.42f, 2.50f);
                src.pitch = newPitch;
                if (_voices[i].EndTime > now)
                {
                    float remaining = _voices[i].EndTime - now;
                    _voices[i].EndTime = now + remaining * (oldPitch / newPitch);
                }
            }
        }

        public void Tick(float dt)
        {
            float safeDt = Mathf.Clamp(dt, 0f, 0.1f);
            if (_lowPrioSfxDuck > 0f)
            {
                _lowPrioSfxDuck *= Mathf.Exp(-safeDt * 4.5f);
                if (_lowPrioSfxDuck < 0.002f) _lowPrioSfxDuck = 0f;
            }

            float targetDim = _menuDimmed ? 1f : 0f;
            _menuDimBlend = Mathf.MoveTowards(_menuDimBlend, targetDim, safeDt * 5.0f);

            RefreshActiveVoiceVolumes(Time.unscaledTime);
        }

        public void SyncSoundEnabled(bool soundEnabled)
        {
            if (!soundEnabled && _wasSoundEnabled)
            {
                StopAllVoices();
            }
            _wasSoundEnabled = soundEnabled;
        }

        public void StopAllVoices()
        {
            for (int i = 0; i < _voices.Length; i++)
            {
                AudioSource src = _voices[i].Source;
                if (src != null)
                {
                    if (src.isPlaying)
                        src.Stop();
                    src.panStereo = 0f;
                }
                _voices[i].Key = null;
                _voices[i].EndTime = -999f;
                _voices[i].Priority = 0;
                _voices[i].Pan = 0f;
            }
            _lowPrioSfxDuck = 0f;
        }

        public void Play(
            string key,
            bool soundEnabled,
            float volumeScale = 1f,
            bool spatial = false,
            Vector2 worldPos = default,
            Vector2 listenerPos = default,
            float pitchMultiplier = 1f)
        {
            if (!soundEnabled)
            {
                SyncSoundEnabled(false);
                return;
            }

            if (string.IsNullOrEmpty(key) || _bank == null || volumeScale <= 0.001f) return;

            int variantCount = _bank.GetVariantCount(key);
            if (variantCount <= 0) return;

            SfxProfile profile = _profiles.TryGetValue(key, out SfxProfile p) ? p : RetroAudioMixConfig.DefaultProfile;
            if (!_states.TryGetValue(key, out KeyPlayState state))
            {
                state = new KeyPlayState();
                _states[key] = state;
            }

            float now = Time.unscaledTime;
            float elapsed = now - state.LastPlayTime;

            // Anti-spam / rate-limiting intelligent sur les sons frequents
            if (profile.MinInterval > 0f && elapsed < profile.MinInterval)
            {
                // Meme si le son est throttle (ex: 4 charmes dans la meme frame), on avance le combo
                if (profile.ComboSemitones != null && profile.ComboWindow > 0f && elapsed <= profile.ComboWindow)
                {
                    if (state.ComboCount < profile.ComboSemitones.Length - 1)
                        state.ComboCount++;
                }
                return;
            }

            // Escalade musicale de pitch sur les combos rapides
            float comboPitchMult = 1f;
            if (profile.ComboSemitones != null && profile.ComboWindow > 0f)
            {
                if (elapsed <= profile.ComboWindow)
                {
                    state.ComboCount = Mathf.Min(state.ComboCount + 1, profile.ComboSemitones.Length - 1);
                }
                else
                {
                    state.ComboCount = 0;
                }
                float semitones = profile.ComboSemitones[state.ComboCount];
                comboPitchMult = Mathf.Pow(2f, semitones / 12f);
            }

            // Selection de variante sans repetition immediate
            int chosenVariant = 0;
            if (variantCount > 1)
            {
                chosenVariant = (int)(_rng.NextUInt() % (uint)variantCount);
                if (chosenVariant == state.LastVariant)
                    chosenVariant = (chosenVariant + 1) % variantCount;
            }

            if (!_bank.TryGetVariant(key, chosenVariant, out AudioClip clip) || clip == null)
                return;

            int voiceIndex = AllocateVoice(key, profile, now);
            if (voiceIndex < 0) return;

            float pan = 0f;
            float spatialGain = 1f;
            if (spatial)
            {
                ComputeSpatialParameters(worldPos, listenerPos, profile.SpatialMinGain, out pan, out spatialGain);
            }

            float pitchJitter = _rng.NextSigned() * profile.PitchJitter;
            float volJitter = 1f + _rng.NextSigned() * profile.VolJitter;

            float safePitchMult = Mathf.Clamp(pitchMultiplier, 0.50f, 2.40f);
            float basePitch = Mathf.Clamp(comboPitchMult * safePitchMult * (1f + pitchJitter), 0.65f, 2.45f);
            float appliedGlobalPitch = profile.IgnoreGlobalPitch ? 1f : _globalPitchMultiplier;
            float finalPitch = Mathf.Clamp(basePitch * appliedGlobalPitch, 0.42f, 2.50f);

            float busGain = RetroAudioMixConfig.GetBusGain(profile.Bus);
            float clampedScale = Mathf.Clamp(volumeScale, 0.05f, 2.0f);
            float baseVolume = Mathf.Clamp(MasterVolume * profile.Gain * busGain * volJitter * clampedScale * spatialGain, 0.015f, 0.94f);

            AudioSource src = _voices[voiceIndex].Source;
            if (src == null) return;

            if (profile.DuckLowPrioSfx > 0f)
            {
                _lowPrioSfxDuck = Mathf.Clamp01(Mathf.Max(_lowPrioSfxDuck, profile.DuckLowPrioSfx));
            }

            float duration = clip.length / Mathf.Max(0.25f, finalPitch);
            _voices[voiceIndex].Key = key;
            _voices[voiceIndex].Bus = profile.Bus;
            _voices[voiceIndex].Priority = profile.Priority;
            _voices[voiceIndex].StartTime = now;
            _voices[voiceIndex].EndTime = now + duration;
            _voices[voiceIndex].BaseVolume = baseVolume;
            _voices[voiceIndex].BasePitch = basePitch;
            _voices[voiceIndex].Pan = pan;
            _voices[voiceIndex].IgnoreGlobalPitch = profile.IgnoreGlobalPitch;

            int activeCount = CountActiveVoices(now);
            float finalVolume = ComputeEffectiveVoiceVolume(_voices[voiceIndex], activeCount);

            src.Stop();
            src.clip = clip;
            src.pitch = finalPitch;
            src.panStereo = pan;
            src.volume = finalVolume;
            src.priority = Mathf.Clamp(200 - profile.Priority, 32, 200);
            src.Play();

            // Reajuste immediatement les voix deja actives (auto-gain polyphonique + ducking)
            RefreshActiveVoiceVolumes(now);

            state.LastPlayTime = now;
            state.LastVariant = chosenVariant;

            if (_ambience != null)
            {
                if (profile.TensionPulse > 0f)
                    _ambience.PulseTension(profile.TensionPulse);
                if (profile.DuckMusic > 0f)
                    _ambience.Duck(profile.DuckMusic);
            }
            if (_music != null && profile.DuckMusic > 0f)
            {
                _music.Duck(profile.DuckMusic);
            }
        }

        public static void ComputeSpatialParameters(
            Vector2 worldPos,
            Vector2 listenerPos,
            float spatialMinGain,
            out float pan,
            out float gain)
        {
            float dx = worldPos.x - listenerPos.x;
            pan = Mathf.Clamp(dx / RetroAudioMixConfig.PanSpanWorld, -RetroAudioMixConfig.PanMax, RetroAudioMixConfig.PanMax);

            float dist = Vector2.Distance(worldPos, listenerPos);
            float minGain = Mathf.Clamp(Mathf.Max(0.35f, spatialMinGain), 0.35f, 1f);
            if (dist <= RetroAudioMixConfig.DistFullGain)
            {
                gain = 1f;
                return;
            }

            float span = Mathf.Max(0.01f, RetroAudioMixConfig.DistMaxAtten - RetroAudioMixConfig.DistFullGain);
            float t = Mathf.Clamp01((dist - RetroAudioMixConfig.DistFullGain) / span);
            float smoothT = t * t * (3f - 2f * t);
            gain = Mathf.Lerp(1f, minGain, smoothT);
        }

        public int CountActiveVoicesForBus(AudioBus bus)
        {
            float now = Time.unscaledTime;
            int count = 0;
            for (int i = 0; i < _voices.Length; i++)
            {
                if (IsVoiceActive(i, now) && _voices[i].Bus == bus)
                    count++;
            }
            return count;
        }

        public int CountActiveVoicesForKey(string key)
        {
            if (string.IsNullOrEmpty(key)) return 0;
            float now = Time.unscaledTime;
            int count = 0;
            for (int i = 0; i < _voices.Length; i++)
            {
                if (IsVoiceActive(i, now) && string.Equals(_voices[i].Key, key, System.StringComparison.Ordinal))
                    count++;
            }
            return count;
        }

        public bool TryGetVoiceSnapshot(
            int index,
            out string key,
            out AudioBus bus,
            out int priority,
            out float pan,
            out float volume,
            out bool active)
        {
            if (index < 0 || index >= _voices.Length)
            {
                key = null;
                bus = AudioBus.Player;
                priority = 0;
                pan = 0f;
                volume = 0f;
                active = false;
                return false;
            }

            VoiceSlot slot = _voices[index];
            key = slot.Key;
            bus = slot.Bus;
            priority = slot.Priority;
            pan = slot.Pan;
            volume = slot.Source != null ? slot.Source.volume : 0f;
            active = IsVoiceActive(index, Time.unscaledTime);
            return true;
        }

        private bool IsVoiceActive(int index, float now)
        {
            if (string.IsNullOrEmpty(_voices[index].Key)) return false;
            AudioSource src = _voices[index].Source;
            if (src == null) return false;
            return src.isPlaying || now < _voices[index].EndTime;
        }

        private int CountActiveVoices(float now)
        {
            int count = 0;
            for (int i = 0; i < _voices.Length; i++)
            {
                if (IsVoiceActive(i, now))
                    count++;
            }
            return count;
        }

        private float ComputeEffectiveVoiceVolume(in VoiceSlot slot, int activeCount)
        {
            float vol = slot.BaseVolume;

            if (RetroAudioMixConfig.IsEnemyAlertBus(slot.Bus))
                vol *= _enemyAlertBoost;

            if (slot.Bus != AudioBus.Ui && _menuDimBlend > 0.001f)
                vol *= Mathf.Lerp(1f, MenuDimWorldMultiplier, _menuDimBlend);

            if (activeCount > 3)
            {
                float excess = activeCount - 3;
                float polyFactor;
                if (slot.Bus == AudioBus.EnemyTelegraph || slot.Bus == AudioBus.BossAndRitual)
                    polyFactor = 0.08f;
                else if (slot.Bus == AudioBus.EnemySpawn || slot.Bus == AudioBus.EnemyAttack)
                    polyFactor = 0.14f;
                else
                    polyFactor = 0.20f;

                vol /= Mathf.Sqrt(1f + polyFactor * excess);
            }

            if (_lowPrioSfxDuck > 0.001f && (slot.Bus == AudioBus.Player || slot.Bus == AudioBus.Hazard))
            {
                vol *= 1f - Mathf.Clamp(_lowPrioSfxDuck, 0f, 0.65f);
            }

            return Mathf.Clamp(vol * _sfxVolume, 0f, 0.94f);
        }

        private void RefreshActiveVoiceVolumes(float now)
        {
            int activeCount = CountActiveVoices(now);
            if (activeCount <= 0) return;

            for (int i = 0; i < _voices.Length; i++)
            {
                if (!IsVoiceActive(i, now)) continue;
                AudioSource src = _voices[i].Source;
                if (src != null)
                    src.volume = ComputeEffectiveVoiceVolume(_voices[i], activeCount);
            }
        }

        private int AllocateVoice(string key, SfxProfile profile, float now)
        {
            int maxConcurrentKey = Mathf.Max(1, profile.MaxConcurrentKey);
            int sameKeyCount = 0;
            int oldestSameKey = -1;
            float oldestSameKeyStart = float.MaxValue;

            int busCap = RetroAudioMixConfig.GetBusMaxVoices(profile.Bus);
            int busCount = 0;
            int oldestBusVictim = -1;
            float oldestBusStart = float.MaxValue;

            for (int i = 0; i < _voices.Length; i++)
            {
                if (!IsVoiceActive(i, now)) continue;

                if (string.Equals(_voices[i].Key, key, System.StringComparison.Ordinal))
                {
                    sameKeyCount++;
                    if (_voices[i].StartTime < oldestSameKeyStart)
                    {
                        oldestSameKeyStart = _voices[i].StartTime;
                        oldestSameKey = i;
                    }
                }

                if (_voices[i].Bus == profile.Bus)
                {
                    busCount++;
                    if (_voices[i].Priority <= profile.Priority && _voices[i].StartTime < oldestBusStart)
                    {
                        oldestBusStart = _voices[i].StartTime;
                        oldestBusVictim = i;
                    }
                }
            }

            // 1. Plafond par cle: on recycle la plus ancienne voix de cette meme cle
            if (sameKeyCount >= maxConcurrentKey && oldestSameKey >= 0)
                return oldestSameKey;

            // 2. Plafond de bus: on vole la plus ancienne voix de ce bus avant de toucher aux autres bus
            if (busCount >= busCap)
                return oldestBusVictim;

            // 3. Chercher une voix totalement libre
            for (int i = 0; i < _voices.Length; i++)
            {
                AudioSource src = _voices[i].Source;
                if (src == null) continue;
                if (now >= _voices[i].EndTime && !src.isPlaying)
                    return i;
            }

            // 4. En mode headless/CI (isPlaying peut rester faux), reutiliser toute voix expiree a l'horloge
            for (int i = 0; i < _voices.Length; i++)
            {
                if (_voices[i].Source != null && now >= _voices[i].EndTime)
                    return i;
            }

            // 5. Vol global de voix: plus faible priorite (<= incoming), la plus proche de sa fin
            int victim = -1;
            int lowestPrio = int.MaxValue;
            float earliestEnd = float.MaxValue;

            for (int i = 0; i < _voices.Length; i++)
            {
                if (_voices[i].Source == null) continue;
                int vp = _voices[i].Priority;
                if (vp > profile.Priority) continue;

                if (vp < lowestPrio || (vp == lowestPrio && _voices[i].EndTime < earliestEnd))
                {
                    lowestPrio = vp;
                    earliestEnd = _voices[i].EndTime;
                    victim = i;
                }
            }

            return victim;
        }
    }
}
