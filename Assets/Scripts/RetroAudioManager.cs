using UnityEngine;

namespace CrimsonCampus
{
    // Facade audio procedurale: delegue a RetroSfxBank (clips/variantes),
    // RetroSfxPlayer (pool de voix, combos, anti-spam) et RetroAmbiencePlayer (nuit gothique).
    public class RetroAudioManager : MonoBehaviour
    {
        private RetroSfxBank _bank;
        private RetroSfxPlayer _player;
        private RetroAmbiencePlayer _ambience;
        public bool SoundEnabled = true;

        private void Awake()
        {
            _bank = new RetroSfxBank();
            _bank.Build();
            _player = new RetroSfxPlayer(gameObject, _bank);
            _ambience = new RetroAmbiencePlayer(gameObject, _bank.AmbienceClip);
            _player.SetAmbience(_ambience);
        }

        private void Update()
        {
            _player?.SyncSoundEnabled(SoundEnabled);
            _ambience?.Tick(Time.unscaledDeltaTime, SoundEnabled);
        }

        private void OnDestroy()
        {
            _player?.StopAllVoices();
            _bank?.Dispose();
        }

        public void Play(string key)
        {
            if (_player == null) return;
            _player.Play(key, SoundEnabled);
        }
    }
}
