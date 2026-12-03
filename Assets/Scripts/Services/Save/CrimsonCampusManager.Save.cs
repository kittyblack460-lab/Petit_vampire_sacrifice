using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // SAUVEGARDE v3, MIGRATION v2 & MIROIR FICHIER STEAM CLOUD
        // =====================================================================
        private const string CloudSaveFileName = "crimson_save.json";

        private static string GetCloudSaveFilePath()
        {
            return Path.Combine(Application.persistentDataPath, CloudSaveFileName);
        }

        private static SaveState TryLoadSaveFile()
        {
            try
            {
                string path = GetCloudSaveFilePath();
                if (!File.Exists(path)) return null;
                string json = File.ReadAllText(path, Encoding.UTF8);
                if (string.IsNullOrWhiteSpace(json)) return null;
                SaveState parsed = JsonUtility.FromJson<SaveState>(json);
                parsed?.EnsureValid();
                return parsed;
            }
            catch
            {
                return null;
            }
        }

        private static void WriteSaveFileAtomic(string json)
        {
            if (string.IsNullOrEmpty(json)) return;
            try
            {
                string path = GetCloudSaveFilePath();
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                    Directory.CreateDirectory(dir);

                string tmp = path + ".tmp";
                File.WriteAllText(tmp, json, Encoding.UTF8);
                if (File.Exists(path)) File.Delete(path);
                File.Move(tmp, path);
            }
            catch
            {
                // Repli silencieux sur PlayerPrefs si le stockage fichier est indisponible
            }
        }

        private static void DeleteCloudSaveFile()
        {
            try
            {
                string path = GetCloudSaveFilePath();
                if (File.Exists(path)) File.Delete(path);
                if (File.Exists(path + ".tmp")) File.Delete(path + ".tmp");
            }
            catch { }
        }

        private static bool IsSaveMoreProgressed(SaveState candidate, SaveState baseline)
        {
            if (candidate == null) return false;
            if (baseline == null) return true;
            if (candidate.totalPlayTimeSec > baseline.totalPlayTimeSec + 1f) return true;
            if (baseline.totalPlayTimeSec > candidate.totalPlayTimeSec + 1f) return false;
            if (candidate.lifetimeRoses != baseline.lifetimeRoses) return candidate.lifetimeRoses > baseline.lifetimeRoses;
            if (candidate.lifetimeSacrificed != baseline.lifetimeSacrificed) return candidate.lifetimeSacrificed > baseline.lifetimeSacrificed;
            return candidate.totalRuns > baseline.totalRuns;
        }

        private void LoadGame()
        {
            bool migrated = false;
            SaveState prefsState = null;

            if (PlayerPrefs.HasKey(WorldConfig.SaveKey))
            {
                try
                {
                    prefsState = JsonUtility.FromJson<SaveState>(PlayerPrefs.GetString(WorldConfig.SaveKey));
                    prefsState?.EnsureValid();
                }
                catch { prefsState = null; }
            }
            else if (PlayerPrefs.HasKey(WorldConfig.LegacySaveKeyV3))
            {
                try
                {
                    prefsState = JsonUtility.FromJson<SaveState>(PlayerPrefs.GetString(WorldConfig.LegacySaveKeyV3));
                    if (prefsState != null)
                    {
                        prefsState.EnsureValid();
                        if (prefsState.totalRuns > 0 || prefsState.lifetimeSacrificed > 0)
                            prefsState.tutorialCompleted = true;
                        migrated = true;
                    }
                }
                catch { prefsState = null; }
            }
            else if (PlayerPrefs.HasKey(WorldConfig.LegacySaveKeyV2))
            {
                try
                {
                    prefsState = JsonUtility.FromJson<SaveState>(PlayerPrefs.GetString(WorldConfig.LegacySaveKeyV2));
                    if (prefsState != null)
                    {
                        prefsState.EnsureValid();
                        prefsState.runBlood = prefsState.blood;
                        prefsState.lifetimeRoses = Math.Max(prefsState.lifetimeRoses, prefsState.roses);
                        prefsState.bloodShieldsLeft = 0;
                        migrated = true;
                    }
                }
                catch { prefsState = null; }
            }

            SaveState fileState = TryLoadSaveFile();

            if (fileState != null && prefsState != null)
            {
                _state = IsSaveMoreProgressed(fileState, prefsState) ? fileState : prefsState;
                migrated = true;
            }
            else if (fileState != null)
            {
                _state = fileState;
                migrated = true;
            }
            else
            {
                _state = prefsState;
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

            if (migrated || !File.Exists(GetCloudSaveFilePath()))
            {
                SaveGame(false);
            }
        }

        private void SaveGame(bool toast)
        {
            if (_state == null || _menuCaptureActive) return;
            string json = JsonUtility.ToJson(_state);
            PlayerPrefs.SetString(WorldConfig.SaveKey, json);
            PlayerPrefs.Save();
            WriteSaveFileAtomic(json);
            if (toast) ShowToast(CrimsonLoc.Pick("Partie sauvegardee !", "Game saved!", "Partida guardada!"));
        }

        private void ShowToast(string msg)
        {
            _toasts.Add((msg, 2.6f));
            if (_toasts.Count > 2) _toasts.RemoveAt(0);
        }
    }
}
