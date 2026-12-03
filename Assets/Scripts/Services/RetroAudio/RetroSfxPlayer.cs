using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    // Moteur de lecture SFX: pool de voix avec priorites, variations subtiles,
    // escalade musicale de pitch sur combos et anti-spam intelligent.
    public class RetroSfxPlayer
    {
        private const int VoicePoolSize = 10;
        private const float MasterVolume = 0.34f;

        private const int PrioLow = 25;
        private const int PrioNormal = 50;
        private const int PrioHigh = 75;
        private const int PrioCritical = 100;

        private struct VoiceSlot
        {
            public AudioSource Source;
            public int Priority;
            public float StartTime;
            public float EndTime;
            public float BaseVolume;
            public float BasePitch;
            public bool IgnoreGlobalPitch;
        }

        private readonly struct SfxProfile
        {
            public readonly float Gain;
            public readonly int Priority;
            public readonly float MinInterval;
            public readonly float PitchJitter;
            public readonly float VolJitter;
            public readonly float ComboWindow;
            public readonly float[] ComboSemitones;
            public readonly float TensionPulse;
            public readonly float DuckAmount;
            public readonly bool IgnoreGlobalPitch;

            public SfxProfile(
                float gain,
                int priority,
                float minInterval,
                float pitchJitter,
                float volJitter,
                float comboWindow = 0f,
                float[] comboSemitones = null,
                float tensionPulse = 0f,
                float duckAmount = 0f,
                bool ignoreGlobalPitch = false)
            {
                Gain = gain;
                Priority = priority;
                MinInterval = minInterval;
                PitchJitter = pitchJitter;
                VolJitter = volJitter;
                ComboWindow = comboWindow;
                ComboSemitones = comboSemitones;
                TensionPulse = tensionPulse;
                DuckAmount = duckAmount;
                IgnoreGlobalPitch = ignoreGlobalPitch;
            }
        }

        private sealed class KeyPlayState
        {
            public float LastPlayTime = -999f;
            public int ComboCount;
            public int LastVariant = -1;
        }

        private static readonly float[] WooComboScale = { 0f, 2f, 4f, 5f, 7f, 9f, 11f, 12f };
        private static readonly float[] SacrificeComboScale = { 0f, 1f, 2f, 3.5f, 5f };
        private static readonly float[] BossHitComboScale = { 0f, 1f, 2f, 3f, 4f, 5f, 6f };
        private static readonly float[] DodgeComboScale = { 0f, 2f, 4f, 7f };
        private static readonly float[] BuyComboScale = { 0f, 2f, 4f, 5f, 7f };

        private static readonly SfxProfile DefaultProfile = new SfxProfile(0.85f, PrioNormal, 0.04f, 0.02f, 0.05f);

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

        public RetroSfxPlayer(GameObject host, RetroSfxBank bank)
        {
            _bank = bank;
            _rng = new ProceduralDsp.DeterministicRng(19873);
            _voices = new VoiceSlot[VoicePoolSize];

            for (int i = 0; i < VoicePoolSize; i++)
            {
                AudioSource src = host.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.loop = false;
                src.spatialBlend = 0f;
                src.volume = MasterVolume;
                _voices[i] = new VoiceSlot
                {
                    Source = src,
                    Priority = 0,
                    StartTime = -999f,
                    EndTime = -999f
                };
            }

            _profiles = BuildProfiles();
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

        public void SetVolume(float volume)
        {
            float clamped = Mathf.Clamp01(volume);
            if (Mathf.Approximately(clamped, _sfxVolume)) return;
            _sfxVolume = clamped;
            for (int i = 0; i < _voices.Length; i++)
            {
                AudioSource src = _voices[i].Source;
                if (src != null && src.isPlaying)
                    src.volume = Mathf.Clamp(_voices[i].BaseVolume * _sfxVolume, 0f, 0.92f);
            }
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
                bool active = src.isPlaying || now < _voices[i].EndTime;
                if (!active) continue;

                float oldPitch = Mathf.Max(0.25f, src.pitch);
                float basePitch = _voices[i].BasePitch > 0.01f ? _voices[i].BasePitch : 1f;
                float newPitch = Mathf.Clamp(basePitch * _globalPitchMultiplier, 0.42f, 2.25f);
                src.pitch = newPitch;
                if (_voices[i].EndTime > now)
                {
                    float remaining = _voices[i].EndTime - now;
                    _voices[i].EndTime = now + remaining * (oldPitch / newPitch);
                }
            }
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
                if (src != null && src.isPlaying)
                    src.Stop();
                _voices[i].EndTime = -999f;
                _voices[i].Priority = 0;
            }
        }

        public void Play(string key, bool soundEnabled)
        {
            if (!soundEnabled)
            {
                SyncSoundEnabled(false);
                return;
            }

            if (string.IsNullOrEmpty(key) || _bank == null) return;

            int variantCount = _bank.GetVariantCount(key);
            if (variantCount <= 0) return;

            SfxProfile profile = _profiles.TryGetValue(key, out SfxProfile p) ? p : DefaultProfile;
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
                // Meme si le son est throttle (ex: 4 charmes dans la meme frame), on avance le combo!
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

            int voiceIndex = AllocateVoice(profile.Priority, now);
            if (voiceIndex < 0) return;

            float pitchJitter = _rng.NextSigned() * profile.PitchJitter;
            float volJitter = 1f + _rng.NextSigned() * profile.VolJitter;

            float basePitch = Mathf.Clamp(comboPitchMult * (1f + pitchJitter), 0.72f, 2.15f);
            float appliedGlobalPitch = profile.IgnoreGlobalPitch ? 1f : _globalPitchMultiplier;
            float finalPitch = Mathf.Clamp(basePitch * appliedGlobalPitch, 0.42f, 2.25f);
            float baseVolume = Mathf.Clamp(MasterVolume * profile.Gain * volJitter, 0.02f, 0.92f);
            float finalVolume = Mathf.Clamp(baseVolume * _sfxVolume, 0f, 0.92f);

            AudioSource src = _voices[voiceIndex].Source;
            if (src == null) return;

            src.Stop();
            src.clip = clip;
            src.pitch = finalPitch;
            src.volume = finalVolume;
            src.priority = Mathf.Clamp(200 - profile.Priority, 32, 200);
            src.Play();

            float duration = clip.length / Mathf.Max(0.25f, finalPitch);
            _voices[voiceIndex].Priority = profile.Priority;
            _voices[voiceIndex].StartTime = now;
            _voices[voiceIndex].EndTime = now + duration;
            _voices[voiceIndex].BaseVolume = baseVolume;
            _voices[voiceIndex].BasePitch = basePitch;
            _voices[voiceIndex].IgnoreGlobalPitch = profile.IgnoreGlobalPitch;

            state.LastPlayTime = now;
            state.LastVariant = chosenVariant;

            if (_ambience != null)
            {
                if (profile.TensionPulse > 0f)
                    _ambience.PulseTension(profile.TensionPulse);
                if (profile.DuckAmount > 0f)
                    _ambience.Duck(profile.DuckAmount);
            }
            if (_music != null && profile.DuckAmount > 0f)
            {
                _music.Duck(profile.DuckAmount);
            }
        }

        private int AllocateVoice(int incomingPriority, float now)
        {
            // 1. Chercher une voix libre
            for (int i = 0; i < _voices.Length; i++)
            {
                AudioSource src = _voices[i].Source;
                if (src == null) continue;
                bool finishedByClock = now >= _voices[i].EndTime;
                if (finishedByClock && !src.isPlaying)
                    return i;
            }

            // 2. En mode headless/CI (isPlaying peut rester faux), reutiliser toute voix expiree a l'horloge
            for (int i = 0; i < _voices.Length; i++)
            {
                if (_voices[i].Source != null && now >= _voices[i].EndTime)
                    return i;
            }

            // 3. Vol de voix: on vole la voix de plus faible priorite (<= incomingPriority), la plus proche de sa fin
            int victim = -1;
            int lowestPrio = int.MaxValue;
            float earliestEnd = float.MaxValue;

            for (int i = 0; i < _voices.Length; i++)
            {
                if (_voices[i].Source == null) continue;
                int vp = _voices[i].Priority;
                if (vp > incomingPriority) continue;

                if (vp < lowestPrio || (vp == lowestPrio && _voices[i].EndTime < earliestEnd))
                {
                    lowestPrio = vp;
                    earliestEnd = _voices[i].EndTime;
                    victim = i;
                }
            }

            return victim;
        }

        private static Dictionary<string, SfxProfile> BuildProfiles()
        {
            return new Dictionary<string, SfxProfile>
            {
                // Gameplay frequent & combos
                { "woo",             new SfxProfile(0.78f, PrioLow,      0.055f, 0.018f, 0.06f, 2.4f, WooComboScale) },
                { "pulse",           new SfxProfile(0.88f, PrioNormal,   0.080f, 0.025f, 0.05f) },
                { "bat_dash",        new SfxProfile(0.92f, PrioNormal,   0.060f, 0.042f, 0.07f) },
                { "buy",             new SfxProfile(0.80f, PrioNormal,   0.050f, 0.012f, 0.05f, 1.8f, BuyComboScale) },
                { "meta_buy",        new SfxProfile(0.90f, PrioNormal,   0.060f, 0.010f, 0.04f) },

                // Combat, esquive, projectiles & ennemis
                { "hunter_alert",    new SfxProfile(0.84f, PrioLow,      0.095f, 0.032f, 0.07f, 0f, null, 0.30f) },
                { "wolf_howl",       new SfxProfile(0.92f, PrioNormal,   0.180f, 0.038f, 0.06f, 0f, null, 0.45f) },
                { "alpha_howl",      new SfxProfile(1.02f, PrioHigh,     0.220f, 0.025f, 0.05f, 0f, null, 0.72f) },
                { "perfect_dodge",   new SfxProfile(0.95f, PrioHigh,     0.070f, 0.015f, 0.05f, 3.5f, DodgeComboScale) },
                { "shield_break",    new SfxProfile(1.05f, PrioHigh,     0.120f, 0.022f, 0.04f, 0f, null, 0.55f) },
                { "threat_up",       new SfxProfile(0.98f, PrioHigh,     0.200f, 0.012f, 0.04f, 0f, null, 0.70f) },

                // Rituels & Lune de Sang
                { "sacrifice_start", new SfxProfile(0.86f, PrioHigh,     0.120f, 0.016f, 0.04f, 0f, null, 0.55f) },
                { "sacrifice_boom",  new SfxProfile(1.08f, PrioHigh,     0.080f, 0.020f, 0.05f, 5.5f, SacrificeComboScale, 0.65f, 0.25f) },
                { "moon",            new SfxProfile(1.06f, PrioCritical, 0.150f, 0.008f, 0.03f, 0f, null, 0.90f, 0.45f) },
                { "moon_offer",      new SfxProfile(0.94f, PrioHigh,     0.120f, 0.012f, 0.04f, 0f, null, 0.40f) },

                // Boss, Mystere, Missions & jalons majeurs
                { "boss_spawn",      new SfxProfile(1.10f, PrioCritical, 0.250f, 0.010f, 0.03f, 0f, null, 1.00f, 0.55f) },
                { "boss_hit",        new SfxProfile(0.88f, PrioLow,      0.065f, 0.035f, 0.07f, 1.4f, BossHitComboScale, 0.25f) },
                { "boss_defeat",     new SfxProfile(1.08f, PrioCritical, 0.000f, 0.005f, 0.02f, 0f, null, 0.35f, 0.70f) },
                { "mystery_chime",   new SfxProfile(0.84f, PrioNormal,   0.085f, 0.014f, 0.05f) },
                { "mission_complete",new SfxProfile(0.94f, PrioHigh,     0.120f, 0.008f, 0.04f, 0f, null, 0f, 0.30f) },
                { "prestige_ascend", new SfxProfile(1.08f, PrioCritical, 0.000f, 0.005f, 0.02f, 0f, null, 0.50f, 0.75f) },
                { "eternal_night",      new SfxProfile(1.12f, PrioCritical, 0.000f, 0.004f, 0.02f, 0f, null, 1.00f, 0.80f) },
                { "victory_moon_quake", new SfxProfile(1.15f, PrioCritical, 0.000f, 0.003f, 0.02f, 0f, null, 1.00f, 0.85f, ignoreGlobalPitch: true) },
                { "death",              new SfxProfile(1.08f, PrioCritical, 0.000f, 0.008f, 0.02f, 0f, null, 0f, 0.90f) },
                { "splash_bite",     new SfxProfile(1.10f, PrioCritical, 0.000f, 0.005f, 0.02f, 0f, null, 0.55f, 0.50f) },

                // Cinematique d'histoire (doux et feerique, en harmonie avec la valse)
                { "story_page_turn",         new SfxProfile(0.42f, PrioNormal, 0.180f, 0.008f, 0.03f) },
                { "story_ink_sketch",        new SfxProfile(0.48f, PrioNormal, 0.250f, 0.003f, 0.03f) },
                { "story_watercolor_splash", new SfxProfile(0.42f, PrioNormal, 0.250f, 0.003f, 0.03f) },
                { "story_ink_reveal",        new SfxProfile(0.56f, PrioHigh,   0.300f, 0.002f, 0.02f, 0f, null, 0f, 0.12f) },

                // Super-pouvoirs (Temps Ralenti, Gel Glacial, Invisibilite)
                { "clock_tick",      new SfxProfile(0.88f, PrioHigh,     0.080f, 0.008f, 0.03f, 0f, null, 0f, 0f, ignoreGlobalPitch: true) },
                { "clock_tock",      new SfxProfile(0.86f, PrioHigh,     0.080f, 0.008f, 0.03f, 0f, null, 0f, 0f, ignoreGlobalPitch: true) },
                { "ice_freeze",      new SfxProfile(1.04f, PrioHigh,     0.120f, 0.020f, 0.04f, 0f, null, 0.50f, 0.25f) },
                { "ice_shatter",     new SfxProfile(0.96f, PrioHigh,     0.120f, 0.025f, 0.05f, 0f, null, 0.25f, 0f) },
                { "invis_enter",     new SfxProfile(0.94f, PrioHigh,     0.120f, 0.016f, 0.04f, 0f, null, 0.35f, 0.18f) }
            };
        }
    }
}
