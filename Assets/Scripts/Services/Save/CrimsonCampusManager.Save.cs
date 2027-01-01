using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // SAUVEGARDE v3, MIGRATION v2 & MIROIR FICHIER STEAM CLOUD / PORTABLE
        // =====================================================================
        private const string CloudSaveFileName = "crimson_save.json";
        private bool _hasSavedThisSession;

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern string PortableSave_GetInitial();

        [DllImport("__Internal")]
        private static extern void PortableSave_Write(string json);

        [DllImport("__Internal")]
        private static extern void PortableSave_Delete();
#endif

        private static bool IsPortableWindowsMode()
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            try
            {
                string exeDir = Path.GetDirectoryName(Application.dataPath);
                if (!string.IsNullOrEmpty(exeDir))
                {
                    if (File.Exists(Path.Combine(exeDir, "portable.txt")))
                        return true;
                }
            }
            catch { }
#endif
            return false;
        }

        private static string GetCloudSaveFilePath()
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            try
            {
                string exeDir = Path.GetDirectoryName(Application.dataPath);
                if (!string.IsNullOrEmpty(exeDir))
                {
                    string marker = Path.Combine(exeDir, "portable.txt");
                    string portableDir = Path.Combine(exeDir, "SaveData");
                    if (File.Exists(marker) || Directory.Exists(portableDir))
                        return Path.Combine(portableDir, CloudSaveFileName);
                }
            }
            catch { }
#endif
            return Path.Combine(Application.persistentDataPath, CloudSaveFileName);
        }

        private static SaveState TryLoadSaveFile()
        {
            try
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                string json = PortableSave_GetInitial();
                if (string.IsNullOrWhiteSpace(json)) return null;
                SaveState parsed = JsonUtility.FromJson<SaveState>(json);
                parsed?.EnsureValid();
                return parsed;
#else
                string path = GetCloudSaveFilePath();
                if (!File.Exists(path)) return null;
                string json = File.ReadAllText(path, Encoding.UTF8);
                if (string.IsNullOrWhiteSpace(json)) return null;
                SaveState parsed = JsonUtility.FromJson<SaveState>(json);
                parsed?.EnsureValid();
                return parsed;
#endif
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
#if UNITY_WEBGL && !UNITY_EDITOR
                PortableSave_Write(json);
                return;
#else
                string path = GetCloudSaveFilePath();
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                    Directory.CreateDirectory(dir);

                string tmp = path + ".tmp";
                File.WriteAllText(tmp, json, Encoding.UTF8);
                if (File.Exists(path)) File.Delete(path);
                File.Move(tmp, path);
#endif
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
#if UNITY_WEBGL && !UNITY_EDITOR
                PortableSave_Delete();
                return;
#else
                string path = GetCloudSaveFilePath();
                if (File.Exists(path)) File.Delete(path);
                if (File.Exists(path + ".tmp")) File.Delete(path + ".tmp");
#endif
            }
            catch { }
        }

        private static bool IsSaveMoreProgressed(SaveState candidate, SaveState baseline)
        {
            if (candidate == null) return false;
            if (baseline == null) return true;
            if (candidate.savedAtUnixSec > 0L && baseline.savedAtUnixSec > 0L && candidate.savedAtUnixSec != baseline.savedAtUnixSec)
                return candidate.savedAtUnixSec > baseline.savedAtUnixSec;
            if (candidate.saveRevision > 0 && baseline.saveRevision > 0 && candidate.saveRevision != baseline.saveRevision)
                return candidate.saveRevision > baseline.saveRevision;
            if (candidate.totalPlayTimeSec > baseline.totalPlayTimeSec + 1f) return true;
            if (baseline.totalPlayTimeSec > candidate.totalPlayTimeSec + 1f) return false;
            if (candidate.lifetimeRoses != baseline.lifetimeRoses) return candidate.lifetimeRoses > baseline.lifetimeRoses;
            if (candidate.lifetimeSacrificed != baseline.lifetimeSacrificed) return candidate.lifetimeSacrificed > baseline.lifetimeSacrificed;
            return candidate.totalRuns > baseline.totalRuns;
        }

        private void LoadGame()
        {
            bool migrated = false;
            bool portableWin = IsPortableWindowsMode();
            SaveState prefsState = null;

            if (!portableWin && PlayerPrefs.HasKey(WorldConfig.SaveKey))
            {
                try
                {
                    prefsState = JsonUtility.FromJson<SaveState>(PlayerPrefs.GetString(WorldConfig.SaveKey));
                    prefsState?.EnsureValid();
                }
                catch { prefsState = null; }
            }
            else if (!portableWin && PlayerPrefs.HasKey(WorldConfig.LegacySaveKeyV3))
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
            else if (!portableWin && PlayerPrefs.HasKey(WorldConfig.LegacySaveKeyV2))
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

#if UNITY_WEBGL && !UNITY_EDITOR
            if (migrated || fileState == null)
#else
            if (migrated || !File.Exists(GetCloudSaveFilePath()))
#endif
            {
                SaveGame(false);
            }
        }

        private bool CanSaveCurrentAliveRun()
        {
            return _state != null
                && !_isDead
                && !_onSplashScreen
                && !_onStoryScreen
                && !_onLandingScreen
                && _playerGo != null;
        }

        private void CaptureAliveRunSnapshotToState()
        {
            if (!CanSaveCurrentAliveRun()) return;
            Vector2 safePos = FindSafeWalkablePos(_playerPos, 0.72f);
            _state.runInProgressAlive = true;
            _state.hasSavedPlayerPos = true;
            _state.savedPlayerPosX = safePos.x;
            _state.savedPlayerPosY = safePos.y;
            _state.savedPlayerDir = Mathf.Clamp(_playerDir, 0, 3);
            _state.savedHunterHeat = Mathf.Clamp(_hunterHeat, 0f, 100f);
        }

        private void MarkDeadRunForSave()
        {
            // Mort en plein duel de Morgana : la run reste vivante, CONTINUER ramene au duel
            _state.runInProgressAlive = _deathRetriesMorganaDuel;
            _state.hasSavedPlayerPos = false;
            if (!_deathRetriesMorganaDuel) _state.savedHunterHeat = 0f;
        }

        private void SaveGame(bool toast)
        {
            if (_state == null || _menuCaptureActive) return;

            if (_isDead)
            {
                MarkDeadRunForSave();
            }
            else if (CanSaveCurrentAliveRun() &&
                     (_state.runInProgressAlive || _state.runSurvivalTimeSec >= 0.5f || _state.runBlood > 0.0 || GetTotalGirls() > 0))
            {
                CaptureAliveRunSnapshotToState();
            }

            _state.saveRevision++;
            _state.savedAtUnixSec = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            string json = JsonUtility.ToJson(_state);
            if (!IsPortableWindowsMode())
            {
                PlayerPrefs.SetString(WorldConfig.SaveKey, json);
                PlayerPrefs.Save();
            }
            WriteSaveFileAtomic(json);

            _saveAccum = 0f;
            _hasSavedThisSession = true;

            if (toast) ShowToast(CrimsonLoc.Pick("Partie sauvegardee !", "Game saved!", "Partida guardada!"));
        }

        private void ShowToast(string msg)
        {
            // Sur téléphone, seules les explications demandées par une action restent visibles.
            if (!_touchMode) QueueToast(msg);
        }

        private void ShowBlockedAction(string msg) => QueueToast(msg);

        private void QueueToast(string msg)
        {
            _toasts.Add((msg, 2.6f));
            if (_toasts.Count > 2) _toasts.RemoveAt(0);
        }
    }
}
