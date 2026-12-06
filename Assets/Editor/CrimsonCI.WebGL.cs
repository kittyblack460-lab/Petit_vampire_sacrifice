#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static partial class CrimsonCI
{
    // Build WebGL 100% hors-ligne + lanceur portable Windows 8 / 8.1 / 10 / 11 (.zip) dans -buildOutput.
    public static void BuildWebGL()
    {
        ConfigureMacPlayerSettings();
        ConfigureHdrDisplayPlayerSettings(false);

        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL))
        {
            Debug.LogError("CrimsonCI: Module 'WebGL Build Support' manquant dans cet editeur Unity sur le Mac mini.");
            EditorApplication.Exit(2);
            return;
        }

        // Reglages WebGL strictement compatibles navigateurs Windows 8 / 8.1 (Chrome 109, Firefox 115 ESR, Edge 109, Supermium)
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.WebGL, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.WebGL, new[] { GraphicsDeviceType.OpenGLES3 });
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
        PlayerSettings.WebGL.decompressionFallback = false;
        PlayerSettings.WebGL.threadsSupport = false;
        PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
#if UNITY_6000_0_OR_NEWER
        PlayerSettings.WebGL.wasm2023 = false;
        PlayerSettings.WebGL.powerPreference = WebGLPowerPreference.HighPerformance;
        PlayerSettings.WebGL.memoryGrowthMode = WebGLMemoryGrowthMode.Geometric;
        PlayerSettings.WebGL.initialMemorySize = 64;
        PlayerSettings.WebGL.maximumMemorySize = 512;
#endif
        PlayerSettings.WebGL.template = "PROJECT:Win8Portable";
        PlayerSettings.runInBackground = true;

        string outDir = Arg("-buildOutput", "Builds");
        string stageRoot = Path.Combine(outDir, "VampireAscension_Win8_Portable");
        string gameDir = Path.Combine(stageRoot, "game");
        string serverDir = Path.Combine(stageRoot, "server");
        string saveDir = Path.Combine(stageRoot, "SaveData");

        if (Directory.Exists(stageRoot)) Directory.Delete(stageRoot, true);
        Directory.CreateDirectory(gameDir);
        Directory.CreateDirectory(serverDir);
        Directory.CreateDirectory(saveDir);

        var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { ScenePath() },
            locationPathName = gameDir,
            target = BuildTarget.WebGL,
            options = BuildOptions.None
        });
        if (r.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
        {
            EditorApplication.Exit(1);
            return;
        }

        // Favicon hors-ligne dans game/
        string iconSrc = Path.Combine("Assets", "Editor", "AppIcon", "AppIcon.png");
        if (File.Exists(iconSrc))
            File.Copy(iconSrc, Path.Combine(gameDir, "favicon.png"), true);

        // Copie des fichiers du lanceur portable Windows 8 (zero installation requise)
        CopyIfExists(Path.Combine("tools", "win8_portable", "Play_VampireAscension.bat"), Path.Combine(stageRoot, "Play_VampireAscension.bat"));
        CopyIfExists(Path.Combine("tools", "win8_portable", "README_Windows8.txt"), Path.Combine(stageRoot, "README_Windows8.txt"));
        CopyIfExists(Path.Combine("tools", "win8_portable", "server", "local_server.ps1"), Path.Combine(serverDir, "local_server.ps1"));

        string archive = Path.Combine(outDir, "VampireAscension_Win8_Portable.zip");
        if (File.Exists(archive)) File.Delete(archive);
        // Archive ZIP propre compatible Windows Explorer (sans dossier __MACOSX)
        int rc = RunTool("/usr/bin/ditto", $"-c -k --norsrc --keepParent \"{stageRoot}\" \"{archive}\"");
        EditorApplication.Exit(rc);
    }

    static void CopyIfExists(string src, string dst)
    {
        if (!File.Exists(src))
        {
            Debug.LogWarning("CrimsonCI: Fichier portable introuvable : " + src);
            return;
        }
        string dir = Path.GetDirectoryName(dst);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
        File.Copy(src, dst, true);
    }
}
#endif
