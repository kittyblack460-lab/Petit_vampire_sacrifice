#if UNITY_EDITOR
using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static partial class CrimsonCI
{
    // Build natif Windows 8 / 8.1 / 7 SP1 / 10 / 11 portable (.exe x64 + SaveData\ local) via Unity 2021.3 LTS.
    public static void BuildWindows8Portable()
    {
        ConfigureMacPlayerSettings();
        ConfigureHdrDisplayPlayerSettings(false);

        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64))
        {
            Debug.LogError("CrimsonCI: Module 'Windows Build Support (Mono)' manquant dans Unity 2021.3 sur le Mac mini.");
            EditorApplication.Exit(2);
            return;
        }

        // Direct3D 11 prioritaire (natif Windows 8 / 8.1) avec repli OpenGLCore — jamais Direct3D 12 (Windows 10+ uniquement)
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, new[]
        {
            GraphicsDeviceType.Direct3D11,
            GraphicsDeviceType.OpenGLCore
        });
        PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
        PlayerSettings.defaultIsNativeResolution = true;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.runInBackground = false;

        string outDir = Arg("-buildOutput", "Builds");
        string stageDir = Path.Combine(outDir, "VampireAscension_Win8_Portable");
        if (Directory.Exists(stageDir)) Directory.Delete(stageDir, true);
        Directory.CreateDirectory(stageDir);

        string exePath = Path.Combine(stageDir, "VampireAscension.exe");
        var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { ScenePath() },
            locationPathName = exePath,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        });
        if (r.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
        {
            EditorApplication.Exit(1);
            return;
        }

        // Mode portable : dossier SaveData\ + marqueur portable.txt a cote de VampireAscension.exe
        string saveDir = Path.Combine(stageDir, "SaveData");
        Directory.CreateDirectory(saveDir);
        File.WriteAllText(
            Path.Combine(stageDir, "portable.txt"),
            "Portable mode enabled: saves are stored in SaveData\\crimson_save.json next to VampireAscension.exe.\r\n",
            new UTF8Encoding(false));

        string readme =
            "====================================================================\r\n" +
            "  VAMPIRE ASCENSION - Windows 8 / 8.1 Portable Edition (64-bit)\r\n" +
            "====================================================================\r\n\r\n" +
            "MODE D'EMPLOI (FRANCAIS)\r\n" +
            "------------------------\r\n" +
            "1. Decompressez tout le fichier ZIP dans un dossier (ou sur une cle USB).\r\n" +
            "2. Double-cliquez directement sur : VampireAscension.exe\r\n" +
            "3. Aucune installation ni connexion Internet requise.\r\n" +
            "4. Vos sauvegardes sont conservees dans le dossier \"SaveData\" a cote du jeu.\r\n\r\n" +
            "HOW TO PLAY (ENGLISH)\r\n" +
            "---------------------\r\n" +
            "1. Extract the entire ZIP archive into any folder (or USB drive).\r\n" +
            "2. Double-click: VampireAscension.exe\r\n" +
            "3. No installation or internet connection required.\r\n" +
            "4. Saves are stored inside the local \"SaveData\" folder (portable.txt).\r\n\r\n" +
            "COMPATIBILITY\r\n" +
            "-------------\r\n" +
            "- Built natively for Windows 7 SP1 / Windows 8 / Windows 8.1 / 10 / 11 (64-bit).\r\n" +
            "- Uses DirectX 11 (with OpenGL fallback).\r\n";
        File.WriteAllText(Path.Combine(stageDir, "README_Windows8.txt"), readme, new UTF8Encoding(false));

        string archive = Path.Combine(outDir, "VampireAscension_Win8_Portable.zip");
        if (File.Exists(archive)) File.Delete(archive);
        int rc = RunTool("/usr/bin/ditto", $"-c -k --norsrc --keepParent \"{stageDir}\" \"{archive}\"");
        EditorApplication.Exit(rc);
    }
}
#endif
