#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class CrimsonCI
{
    static string Arg(string name, string def)
    {
        var a = Environment.GetCommandLineArgs();
        for (int i = 0; i < a.Length - 1; i++) if (a[i] == name) return a[i + 1];
        return def;
    }

    static string ScenePath()
    {
        const string p = "Assets/Scenes/Main.unity";
        Directory.CreateDirectory("Assets/Scenes");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var go = new GameObject("CrimsonCampusGame");
        go.AddComponent<CrimsonCampus.CrimsonCampusManager>();
        EditorSceneManager.SaveScene(scene, p);
        return p;
    }

    public static void Compile() { EditorApplication.Exit(0); }

    static void ConfigureGamepadInputManager()
    {
        try
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/InputManager.asset");
            if (assets == null || assets.Length == 0) return;
            var so = new SerializedObject(assets[0]);
            var axes = so.FindProperty("m_Axes");
            if (axes == null || !axes.isArray) return;

            EnsureJoystickAxis(axes, "PadMoveX", 0, false, 0.15f);
            EnsureJoystickAxis(axes, "PadMoveY", 1, true, 0.15f);
            EnsureJoystickAxis(axes, "PadDpadX", 4, false, 0.25f);
            EnsureJoystickAxis(axes, "PadDpadY", 5, true, 0.25f);
            EnsureJoystickAxis(axes, "PadDpadX2", 6, false, 0.25f);
            EnsureJoystickAxis(axes, "PadDpadY2", 7, true, 0.25f);
            EnsureJoystickAxis(axes, "PadLT", 8, false, 0.2f);
            EnsureJoystickAxis(axes, "PadRT", 9, false, 0.2f);

            so.ApplyModifiedProperties();
            AssetDatabase.SaveAssets();
        }
        catch (Exception ex)
        {
            Debug.LogWarning("CrimsonCI: InputManager config skipped: " + ex.Message);
        }
    }

    static void EnsureJoystickAxis(SerializedProperty axes, string name, int axisIndex, bool invert, float dead)
    {
        for (int i = 0; i < axes.arraySize; i++)
        {
            var item = axes.GetArrayElementAtIndex(i);
            var n = item.FindPropertyRelative("m_Name");
            if (n != null && n.stringValue == name) return;
        }
        int idx = axes.arraySize;
        axes.InsertArrayElementAtIndex(idx);
        var prop = axes.GetArrayElementAtIndex(idx);
        prop.FindPropertyRelative("m_Name").stringValue = name;
        prop.FindPropertyRelative("descriptiveName").stringValue = "";
        prop.FindPropertyRelative("descriptiveNegativeName").stringValue = "";
        prop.FindPropertyRelative("negativeButton").stringValue = "";
        prop.FindPropertyRelative("positiveButton").stringValue = "";
        prop.FindPropertyRelative("altNegativeButton").stringValue = "";
        prop.FindPropertyRelative("altPositiveButton").stringValue = "";
        prop.FindPropertyRelative("gravity").floatValue = 0f;
        prop.FindPropertyRelative("dead").floatValue = dead;
        prop.FindPropertyRelative("sensitivity").floatValue = 1f;
        prop.FindPropertyRelative("snap").boolValue = false;
        prop.FindPropertyRelative("invert").boolValue = invert;
        prop.FindPropertyRelative("type").intValue = 2; // Joystick Axis
        prop.FindPropertyRelative("axis").intValue = axisIndex;
        prop.FindPropertyRelative("joyNum").intValue = 0; // All Joysticks
    }

    static void ConfigureMacPlayerSettings()
    {
        PlayerSettings.companyName = "CrimsonCampus";
        PlayerSettings.productName = "CrimsonCampus";
        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Standalone, "com.crimsoncampus.game");
        ConfigureGamepadInputManager();
    }

    static int RunTool(string fileName, string arguments)
    {
        var psi = new System.Diagnostics.ProcessStartInfo(fileName, arguments)
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        var p = System.Diagnostics.Process.Start(psi);
        p.WaitForExit();
        return p.ExitCode;
    }

    static void PatchMacGamepadPlistAndResign(string appPath)
    {
        string plist = Path.Combine(appPath, "Contents", "Info.plist");
        if (!File.Exists(plist)) return;
        RunTool("/usr/libexec/PlistBuddy", $"-c \"Delete :GCSupportsControllerUserInteraction\" \"{plist}\"");
        RunTool("/usr/libexec/PlistBuddy", $"-c \"Add :GCSupportsControllerUserInteraction bool true\" \"{plist}\"");
        RunTool("/usr/libexec/PlistBuddy", $"-c \"Delete :GCSupportedGameControllers\" \"{plist}\"");
        RunTool("/usr/libexec/PlistBuddy", $"-c \"Add :GCSupportedGameControllers array\" \"{plist}\"");
        RunTool("/usr/libexec/PlistBuddy", $"-c \"Add :GCSupportedGameControllers:0 dict\" \"{plist}\"");
        RunTool("/usr/libexec/PlistBuddy", $"-c \"Add :GCSupportedGameControllers:0:ProfileName string ExtendedGamepad\" \"{plist}\"");
        RunTool("codesign", $"--force --deep --sign - \"{appPath}\"");
    }

    // Lancee sans -quit : entre en Play puis sort apres quelques secondes sans exception.
    public static void RunSmokeTest()
    {
        ConfigureMacPlayerSettings();
        ScenePath();
        SessionState.SetBool("cc_smoke", true);
        SessionState.SetBool("cc_failed", false);
        SessionState.SetFloat("cc_end", -1f);
        EditorApplication.isPlaying = true;
    }

    // Enregistre des frames PNG de demonstration de la mecanique d'escalade d'arbre.
    public static void RecordTreeClimbDemo()
    {
        ConfigureMacPlayerSettings();
        ScenePath();
        SessionState.SetBool("cc_tree_demo", true);
        SessionState.SetBool("cc_tree_demo_init", false);
        SessionState.SetInt("cc_tree_demo_frame", 0);
        EditorApplication.isPlaying = true;
    }

    [InitializeOnLoadMethod]
    static void HookTreeDemo()
    {
        if (!SessionState.GetBool("cc_tree_demo", false)) return;
        const int width = 640;
        const int height = 400;
        const float fps = 15f;
        const int totalFrames = 112; // ~7.46s at 15fps
        RenderTexture rt = null;
        Texture2D tex = null;

        EditorApplication.update += () =>
        {
            if (!EditorApplication.isPlaying) return;
            var mgr = UnityEngine.Object.FindFirstObjectByType<CrimsonCampus.CrimsonCampusManager>();
            if (mgr == null) return;

            if (!SessionState.GetBool("cc_tree_demo_init", false))
            {
                SessionState.SetBool("cc_tree_demo_init", true);
                mgr.SetupTreeClimbDemo();
            }

            int frameIdx = SessionState.GetInt("cc_tree_demo_frame", 0);
            if (frameIdx >= totalFrames)
            {
                SessionState.SetBool("cc_tree_demo", false);
                if (rt != null) rt.Release();
                EditorApplication.Exit(0);
                return;
            }

            // Step simulation deterministically (2 sub-steps of 1/30s per 15fps frame)
            float subDt = 1f / (fps * 2f);
            float baseElapsed = frameIdx / fps;
            mgr.AdvanceDemoSimulation(subDt, baseElapsed);
            mgr.AdvanceDemoSimulation(subDt, baseElapsed + subDt);

            Camera cam = mgr.GetDemoCamera();
            if (cam != null)
            {
                if (rt == null) rt = new RenderTexture(width, height, 24);
                if (tex == null) tex = new Texture2D(width, height, TextureFormat.RGB24, false);

                RenderTexture prevTarget = cam.targetTexture;
                RenderTexture prevActive = RenderTexture.active;
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                tex.Apply();
                cam.targetTexture = prevTarget;
                RenderTexture.active = prevActive;

                string framesDir = Path.Combine(Arg("-buildOutput", "."), "frames");
                Directory.CreateDirectory(framesDir);
                File.WriteAllBytes(Path.Combine(framesDir, $"frame_{frameIdx:D3}.png"), tex.EncodeToPNG());
            }

            SessionState.SetInt("cc_tree_demo_frame", frameIdx + 1);
        };
    }

    // Enregistre une sequence PNG de l'ecran d'accueil Petit Vampires (180 frames @ 15fps = 12s).
    public static void RecordLandingDemo()
    {
        ConfigureMacPlayerSettings();
        LandingDemoRecorder.Record(Arg("-buildOutput", "."));
        EditorApplication.Exit(0);
    }

    // Les lambdas sont perdus au rechargement de domaine (entree en Play) : on se reabonne ici.
    [InitializeOnLoadMethod]
    static void HookSmoke()
    {
        if (!SessionState.GetBool("cc_smoke", false)) return;
        Application.logMessageReceived += (c, s, t) =>
        {
            if (t == LogType.Exception && (s.Contains("CrimsonCampus") || s.Contains("Assets/Scripts"))) SessionState.SetBool("cc_failed", true);
        };
        EditorApplication.update += () =>
        {
            if (!EditorApplication.isPlaying) return;
            float now = (float)EditorApplication.timeSinceStartup;
            if (SessionState.GetFloat("cc_end", -1f) < 0f) SessionState.SetFloat("cc_end", now + 8f);
            if (now < SessionState.GetFloat("cc_end", 0f)) return;
            bool failed = SessionState.GetBool("cc_failed", false);
            SessionState.SetBool("cc_smoke", false);
            File.WriteAllText(Path.Combine(Arg("-buildOutput", "."), "report.json"),
                "{\"passed\":" + (failed ? "false" : "true") + "}");
            EditorApplication.Exit(failed ? 1 : 0);
        };
    }

    // Build macOS .app puis .dmg (hdiutil) dans -buildOutput.
    public static void BuildMac()
    {
        ConfigureMacPlayerSettings();
        string outDir = Arg("-buildOutput", "Builds");
        string app = Path.Combine(outDir, "CrimsonCampus.app");
        var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { ScenePath() },
            locationPathName = app,
            target = BuildTarget.StandaloneOSX,
            options = BuildOptions.None
        });
        if (r.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) EditorApplication.Exit(1);
        PatchMacGamepadPlistAndResign(app);
        var p = System.Diagnostics.Process.Start("hdiutil",
            $"create -volname CrimsonCampus -srcfolder \"{app}\" -ov -format UDZO \"{Path.Combine(outDir, "CrimsonCampus.dmg")}\"");
        p.WaitForExit();
        EditorApplication.Exit(p.ExitCode);
    }
}
#endif
