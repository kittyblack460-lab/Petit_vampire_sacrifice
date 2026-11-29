using System;
using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // SAUVEGARDE v3, MIGRATION v2 & UTILITAIRES
        // =====================================================================
        private void LoadGame()
        {
            bool migrated = false;
            if (PlayerPrefs.HasKey(WorldConfig.SaveKey))
            {
                try
                {
                    _state = JsonUtility.FromJson<SaveState>(PlayerPrefs.GetString(WorldConfig.SaveKey));
                }
                catch { _state = new SaveState(); }
            }
            else if (PlayerPrefs.HasKey(WorldConfig.LegacySaveKeyV3))
            {
                try
                {
                    _state = JsonUtility.FromJson<SaveState>(PlayerPrefs.GetString(WorldConfig.LegacySaveKeyV3));
                    if (_state != null)
                    {
                        _state.EnsureValid();
                        if (_state.totalRuns > 0 || _state.lifetimeSacrificed > 0)
                            _state.tutorialCompleted = true;
                        migrated = true;
                    }
                }
                catch { _state = new SaveState(); }
            }
            else if (PlayerPrefs.HasKey(WorldConfig.LegacySaveKeyV2))
            {
                try
                {
                    _state = JsonUtility.FromJson<SaveState>(PlayerPrefs.GetString(WorldConfig.LegacySaveKeyV2));
                    if (_state != null)
                    {
                        _state.EnsureValid();
                        _state.runBlood = _state.blood;
                        _state.lifetimeRoses = Math.Max(_state.lifetimeRoses, _state.roses);
                        _state.bloodShieldsLeft = 0;
                        migrated = true;
                    }
                }
                catch { _state = new SaveState(); }
            }

            if (_state == null)
            {
                _state = new SaveState();
                _state.EnsureValid();
                _state.blood = CrimsonBalance.CalcStartBlood(_state);
                _state.bloodShieldsLeft = 0;
            }
            else
            {
                _state.EnsureValid();
                _state.bloodShieldsLeft = 0;
            }

            if (migrated)
            {
                SaveGame(false);
            }
        }

        private void SaveGame(bool toast)
        {
            PlayerPrefs.SetString(WorldConfig.SaveKey, JsonUtility.ToJson(_state));
            PlayerPrefs.Save();
            if (toast) ShowToast(CrimsonLoc.Pick("Partie sauvegardee !", "Game saved!", "Partida guardada!"));
        }

        private void ShowToast(string msg)
        {
            _toasts.Add((msg, 2.6f));
            if (_toasts.Count > 2) _toasts.RemoveAt(0);
        }
    }
}
