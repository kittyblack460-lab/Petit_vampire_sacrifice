using UnityEngine;

namespace CrimsonCampus
{
    // Facade audio procedurale: delegue a RetroSfxBank (clips/variantes),
    // RetroSfxPlayer (pool de voix, combos, anti-spam), RetroAmbiencePlayer (nuit gothique)
    // et RetroMusicPlayer (bande-son V3 "Elan Pointe & Balancement de Bal").
    public class RetroAudioManager : MonoBehaviour
    {
        private RetroSfxBank _bank;
        private RetroSfxPlayer _player;
        private RetroAmbiencePlayer _ambience;
        private RetroMusicPlayer _music;
        public bool SoundEnabled = true;
        public float SfxVolume = 1f;
        public float MusicVolume = 1f;
        public bool MusicSuppressed = false;
        public bool MenuDimmed = false;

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

        private void Update()
        {
            float udt = Time.unscaledDeltaTime;
            float sfxVol = Mathf.Clamp01(SfxVolume);
            float musicVol = Mathf.Clamp01(MusicVolume);
            _player?.SetVolume(sfxVol);
            _player?.SyncSoundEnabled(SoundEnabled && sfxVol > 0.001f);
            _music?.Tick(udt, SoundEnabled, musicVol, MusicSuppressed, MenuDimmed);
            bool musicPlaying = _music != null && _music.IsActivelyPlaying;
            _ambience?.Tick(udt, SoundEnabled, musicPlaying, sfxVol);
        }

        private void OnDestroy()
        {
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
