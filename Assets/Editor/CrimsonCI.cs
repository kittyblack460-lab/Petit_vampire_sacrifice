#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static partial class CrimsonCI
{
    static CrimsonCampus.CrimsonCampusManager FindActiveManager()
    {
#if UNITY_2023_1_OR_NEWER
        return UnityEngine.Object.FindFirstObjectByType<CrimsonCampus.CrimsonCampusManager>();
#else
        return UnityEngine.Object.FindObjectOfType<CrimsonCampus.CrimsonCampusManager>();
#endif
    }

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
            EnsureJoystickAxis(axes, "PadAxis2", 2, false, 0.05f);
            EnsureJoystickAxis(axes, "PadAxis3", 3, false, 0.05f);
            EnsureJoystickAxis(axes, "PadAxis4", 4, false, 0.05f);
            EnsureJoystickAxis(axes, "PadAxis5", 5, false, 0.05f);
            EnsureJoystickAxis(axes, "PadAxis6", 6, false, 0.15f);
            EnsureJoystickAxis(axes, "PadAxis7", 7, true, 0.15f);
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

    static void ConfigureAppIcon()
    {
        const string iconPath = "Assets/Editor/AppIcon/AppIcon.png";
        var iconTex = AssetDatabase.LoadAssetAtPath<Texture2D>(iconPath);
        if (iconTex == null)
        {
            Debug.LogWarning("CrimsonCI: AppIcon.png introuvable a " + iconPath);
            return;
        }
        PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { iconTex }, IconKind.Any);
        int[] sizes = PlayerSettings.GetIconSizes(UnityEditor.Build.NamedBuildTarget.Standalone, IconKind.Any);
        if (sizes != null && sizes.Length > 0)
        {
            var icons = new Texture2D[sizes.Length];
            for (int i = 0; i < icons.Length; i++) icons[i] = iconTex;
            PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Standalone, icons, IconKind.Any);
        }
    }

    static void ConfigureHdrDisplayPlayerSettings(bool enableHdr)
    {
        if (enableHdr)
        {
            PlayerSettings.colorSpace = ColorSpace.Linear;
#if UNITY_2022_2_OR_NEWER
            PlayerSettings.allowHDRDisplaySupport = true;
            PlayerSettings.useHDRDisplay = true;
            var setGamutsMethod = typeof(PlayerSettings).GetMethod(
                "SetColorGamuts",
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
            if (setGamutsMethod != null)
            {
                setGamutsMethod.Invoke(null, new object[] { new[] { ColorGamut.DisplayP3, ColorGamut.sRGB } });
            }
#endif
        }
        else
        {
            PlayerSettings.colorSpace = ColorSpace.Gamma;
#if UNITY_2022_2_OR_NEWER
            PlayerSettings.useHDRDisplay = false;
            PlayerSettings.allowHDRDisplaySupport = false;
            var setGamutsMethod = typeof(PlayerSettings).GetMethod(
                "SetColorGamuts",
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
            if (setGamutsMethod != null)
            {
                setGamutsMethod.Invoke(null, new object[] { new[] { ColorGamut.sRGB } });
            }
#endif
        }
    }

    static void ConfigureMacPlayerSettings()
    {
        PlayerSettings.companyName = "CrimsonCampus";
        PlayerSettings.productName = "Vampire Ascension";
        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Standalone, "com.crimsoncampus.game");
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
        PlayerSettings.defaultIsNativeResolution = true;
        PlayerSettings.defaultScreenWidth = 1280;
        PlayerSettings.defaultScreenHeight = 800;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.runInBackground = false;
        PlayerSettings.SplashScreen.show = false;
        PlayerSettings.SplashScreen.showUnityLogo = false;
        PlayerSettings.SplashScreen.backgroundColor = new Color(0.031f, 0.008f, 0.020f, 1f);
        ConfigureHdrDisplayPlayerSettings(false);
        ConfigureAppIcon();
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

        // Install crisp multi-resolution pixel-art macOS icon (.icns)
        string srcIcns = Path.Combine("Assets", "Editor", "AppIcon", "AppIcon.icns");
        if (File.Exists(srcIcns))
        {
            string resDir = Path.Combine(appPath, "Contents", "Resources");
            Directory.CreateDirectory(resDir);
            string dstIcns = Path.Combine(resDir, "AppIcon.icns");
            File.Copy(srcIcns, dstIcns, true);
            string oldUnityIcns = Path.Combine(resDir, "PlayerIcon.icns");
            if (File.Exists(oldUnityIcns)) File.Delete(oldUnityIcns);
            RunTool("/usr/libexec/PlistBuddy", $"-c \"Delete :CFBundleIconFile\" \"{plist}\"");
            RunTool("/usr/libexec/PlistBuddy", $"-c \"Add :CFBundleIconFile string AppIcon.icns\" \"{plist}\"");
        }

        RunTool("/usr/libexec/PlistBuddy", $"-c \"Delete :CFBundleDisplayName\" \"{plist}\"");
        RunTool("/usr/libexec/PlistBuddy", $"-c \"Add :CFBundleDisplayName string Vampire Ascension\" \"{plist}\"");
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
            var mgr = FindActiveManager();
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

    // Enregistre une sequence PNG de demonstration des Super Pouvoirs & Double Dash (150 frames @ 15fps = 10s).
    public static void RecordSuperPowersDemo()
    {
        ConfigureMacPlayerSettings();
        ScenePath();
        SessionState.SetBool("cc_sp_demo", true);
        SessionState.SetBool("cc_sp_demo_init", false);
        SessionState.SetInt("cc_sp_demo_frame", 0);
        EditorApplication.isPlaying = true;
    }

    [InitializeOnLoadMethod]
    static void HookSuperPowersDemo()
    {
        if (!SessionState.GetBool("cc_sp_demo", false)) return;
        const int width = 720;
        const int height = 450;
        const float fps = 15f;
        const int totalFrames = 150; // 10.0s at 15fps
        RenderTexture rt = null;
        Texture2D tex = null;

        EditorApplication.update += () =>
        {
            if (!EditorApplication.isPlaying) return;
            var mgr = FindActiveManager();
            if (mgr == null) return;

            if (!SessionState.GetBool("cc_sp_demo_init", false))
            {
                SessionState.SetBool("cc_sp_demo_init", true);
                mgr.SetupSuperPowersDemo();
            }

            int frameIdx = SessionState.GetInt("cc_sp_demo_frame", 0);
            if (frameIdx >= totalFrames)
            {
                SessionState.SetBool("cc_sp_demo", false);
                if (rt != null) rt.Release();
                EditorApplication.Exit(0);
                return;
            }

            float subDt = 1f / (fps * 2f);
            float baseElapsed = frameIdx / fps;
            mgr.AdvanceSuperPowersDemo(subDt, baseElapsed);
            mgr.AdvanceSuperPowersDemo(subDt, baseElapsed + subDt);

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

            SessionState.SetInt("cc_sp_demo_frame", frameIdx + 1);
        };
    }

    // Enregistre une sequence PNG de demonstration de l'auto-sacrifice (Ascension) et renaissance de sang.
    public static void RecordAscensionDemo()
    {
        ConfigureMacPlayerSettings();
        ScenePath();
        SessionState.SetBool("cc_asc_demo", true);
        SessionState.SetBool("cc_asc_demo_init", false);
        SessionState.SetInt("cc_asc_demo_frame", 0);
        EditorApplication.isPlaying = true;
    }

    [InitializeOnLoadMethod]
    static void HookAscensionDemo()
    {
        if (!SessionState.GetBool("cc_asc_demo", false)) return;
        const int width = 640;
        const int height = 400;
        const float fps = 18f;
        const int totalFrames = 262; // 14.5s : ascension, resurrection, puis marches du vampire dans les 4 directions
        RenderTexture rt = null;
        Texture2D tex = null;

        EditorApplication.update += () =>
        {
            if (!EditorApplication.isPlaying) return;
            var mgr = FindActiveManager();
            if (mgr == null) return;

            if (!SessionState.GetBool("cc_asc_demo_init", false))
            {
                SessionState.SetBool("cc_asc_demo_init", true);
                mgr.SetupAscensionDemo();
            }

            int frameIdx = SessionState.GetInt("cc_asc_demo_frame", 0);
            if (frameIdx >= totalFrames)
            {
                SessionState.SetBool("cc_asc_demo", false);
                if (rt != null) rt.Release();
                EditorApplication.Exit(0);
                return;
            }

            float subDt = 1f / (fps * 2f);
            float baseElapsed = frameIdx / fps;
            mgr.AdvanceAscensionDemo(subDt, baseElapsed);
            mgr.AdvanceAscensionDemo(subDt, baseElapsed + subDt);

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

            SessionState.SetInt("cc_asc_demo_frame", frameIdx + 1);
        };
    }

    // Enregistre une sequence PNG de l'ecran d'accueil Petit Vampires (180 frames @ 15fps = 12s).
    public static void RecordLandingDemo()
    {
        ConfigureMacPlayerSettings();
        LandingDemoRecorder.Record(Arg("-buildOutput", "."));
        EditorApplication.Exit(0);
    }

    // Enregistre une sequence PNG du graphe araignee 8-bit des ameliorations (120 frames @ 15fps = 8s).
    public static void RecordSpiderDemo()
    {
        ConfigureMacPlayerSettings();
        SpiderChartDemoRecorder.Record(Arg("-buildOutput", "."));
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
            if (!SessionState.GetBool("cc_smoke", false) || !EditorApplication.isPlaying) return;
            float now = (float)EditorApplication.timeSinceStartup;
            if (SessionState.GetFloat("cc_end", -1f) < 0f) SessionState.SetFloat("cc_end", now + 8f);
            if (now < SessionState.GetFloat("cc_end", 0f)) return;
            bool failed = SessionState.GetBool("cc_failed", false);
            SessionState.SetBool("cc_smoke", false);
            string outDir = Arg("-buildOutput", ".");
            Directory.CreateDirectory(outDir);
            bool audioOk = CrimsonAudioAudit.RunAudit(outDir, out string audioSummary);
            if (audioOk) Debug.Log(audioSummary);
            else Debug.LogError(audioSummary);
            if (!audioOk) failed = true;
            File.WriteAllText(Path.Combine(outDir, "report.json"),
                "{\"passed\":" + (failed ? "false" : "true") + "}");
            EditorApplication.Exit(failed ? 1 : 0);
        };
    }

    // Build macOS .app puis .dmg (hdiutil) dans -buildOutput.
    public static void BuildMac()
    {
        ConfigureMacPlayerSettings();
        // Sur macOS, demarre en fenetre redimensionnable (avec bouton rouge fermer et barre de menu accessible)
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.defaultIsNativeResolution = false;
        PlayerSettings.defaultScreenWidth = 1280;
        PlayerSettings.defaultScreenHeight = 800;
        Debug.Log($"CrimsonCI.BuildMac: colorSpace={PlayerSettings.colorSpace}, fullScreenMode={PlayerSettings.fullScreenMode}");
        string outDir = Arg("-buildOutput", "Builds");
        string app = Path.Combine(outDir, "Vampire Ascension.app");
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
            $"create -volname \"Vampire Ascension\" -srcfolder \"{app}\" -ov -format UDZO \"{Path.Combine(outDir, "VampireAscension.dmg")}\"");
        p.WaitForExit();
        EditorApplication.Exit(p.ExitCode);
    }

    // Build Linux x86_64 natif SteamOS / Steam Deck (.tar.gz) dans -buildOutput.
    public static void BuildLinux()
    {
        ConfigureMacPlayerSettings();
        // Priorise Vulkan (requis pour Gamescope HDR WSI sur Steam Deck OLED) avec repli OpenGLCore
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneLinux64, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneLinux64, new[]
        {
            UnityEngine.Rendering.GraphicsDeviceType.Vulkan,
            UnityEngine.Rendering.GraphicsDeviceType.OpenGLCore
        });
        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneLinux64))
        {
            Debug.LogError("CrimsonCI: Module 'Linux Build Support (Mono)' manquant dans Unity Hub sur le Mac mini.");
            EditorApplication.Exit(2);
            return;
        }

        string outDir = Arg("-buildOutput", "Builds");
        string stageDir = Path.Combine(outDir, "VampireAscension_SteamDeck");
        Directory.CreateDirectory(stageDir);
        string binPath = Path.Combine(stageDir, "VampireAscension.x86_64");

        var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { ScenePath() },
            locationPathName = binPath,
            target = BuildTarget.StandaloneLinux64,
            options = BuildOptions.None
        });
        if (r.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
        {
            EditorApplication.Exit(1);
            return;
        }

        string launcherSrc = Path.Combine("tools", "steamdeck", "launch_steamdeck.sh");
        string launcherDst = Path.Combine(stageDir, "launch_steamdeck.sh");
        if (File.Exists(launcherSrc))
        {
            File.Copy(launcherSrc, launcherDst, true);
            RunTool("chmod", $"+x \"{launcherDst}\"");
        }
        RunTool("chmod", $"+x \"{binPath}\"");

        string archive = Path.Combine(outDir, "VampireAscension_SteamDeck_Linux.tar.gz");
        int rc = RunTool("tar", $"-czf \"{archive}\" -C \"{outDir}\" \"VampireAscension_SteamDeck\"");
        EditorApplication.Exit(rc);
    }

    // Build Windows x86_64 (compatible Steam Deck via Proton & Windows 11 HDR10) (.zip) dans -buildOutput.
    public static void BuildWindows()
    {
        ConfigureMacPlayerSettings();
        // Direct3D 12 + Vulkan prioritaires pour HDR10 natif Windows 11 et Proton DXVK_HDR=1 sur Steam Deck OLED
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, new[]
        {
            UnityEngine.Rendering.GraphicsDeviceType.Direct3D12,
            UnityEngine.Rendering.GraphicsDeviceType.Vulkan,
            UnityEngine.Rendering.GraphicsDeviceType.Direct3D11
        });
        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64))
        {
            Debug.LogError("CrimsonCI: Module 'Windows Build Support (Mono)' manquant dans Unity Hub sur le Mac mini.");
            EditorApplication.Exit(2);
            return;
        }

        string outDir = Arg("-buildOutput", "Builds");
        string stageDir = Path.Combine(outDir, "VampireAscension_Windows");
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

        string archive = Path.Combine(outDir, "VampireAscension_Windows_Proton.zip");
        int rc = RunTool("ditto", $"-c -k --sequesterRsrc --keepParent \"{stageDir}\" \"{archive}\"");
        EditorApplication.Exit(rc);
    }

    // Exporte 5 captures HD de l'evolution de l'aura (0% Bleu simple -> 100% Rouge/Or royal).
    public static void RecordAuraShowcase()
    {
        ConfigureMacPlayerSettings();
        ScenePath();
        SessionState.SetBool("cc_aura_showcase", true);
        SessionState.SetBool("cc_aura_showcase_init", false);
        SessionState.SetInt("cc_aura_showcase_stage", 0);
        EditorApplication.isPlaying = true;
    }

    [InitializeOnLoadMethod]
    static void HookAuraShowcase()
    {
        if (!SessionState.GetBool("cc_aura_showcase", false)) return;
        const int width = 1280;
        const int height = 800;
        string[] names =
        {
            "aura_01_min_bleu.png",
            "aura_02_debut_indigo.png",
            "aura_03_milieu_magenta.png",
            "aura_04_haut_cramoisi.png",
            "aura_05_max_rouge_or.png"
        };
        RenderTexture rt = null;
        Texture2D tex = null;

        EditorApplication.update += () =>
        {
            if (!EditorApplication.isPlaying) return;
            var mgr = FindActiveManager();
            if (mgr == null) return;

            if (!SessionState.GetBool("cc_aura_showcase_init", false))
            {
                SessionState.SetBool("cc_aura_showcase_init", true);
                mgr.SetupAuraShowcase();
                return;
            }

            int stage = SessionState.GetInt("cc_aura_showcase_stage", 0);
            if (stage >= names.Length)
            {
                SessionState.SetBool("cc_aura_showcase", false);
                if (rt != null) rt.Release();
                EditorApplication.Exit(0);
                return;
            }

            mgr.ApplyAuraShowcaseStage(stage);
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

                string outDir = Path.Combine(Arg("-buildOutput", "."), "aura_showcase");
                Directory.CreateDirectory(outDir);
                File.WriteAllBytes(Path.Combine(outDir, names[stage]), tex.EncodeToPNG());
            }

            SessionState.SetInt("cc_aura_showcase_stage", stage + 1);
        };
    }

    // Enregistre une sequence PNG de l'ecran Game Over (chute vampire + titre sanglant + recap).
    public static void RecordGameOverDemo()
    {
        ConfigureMacPlayerSettings();
        ScenePath();
        SessionState.SetBool("cc_gameover_demo", true);
        SessionState.SetBool("cc_gameover_demo_init", false);
        SessionState.SetInt("cc_gameover_demo_frame", 0);
        EditorApplication.isPlaying = true;
    }

    [InitializeOnLoadMethod]
    static void HookGameOverDemo()
    {
        if (!SessionState.GetBool("cc_gameover_demo", false)) return;
        const int width = 768;
        const int height = 480;
        const float fps = 12f;
        const int totalFrames = 72; // 6.0s at 12fps
        RenderTexture rt = null;
        Texture2D tex = null;
        GameOverDemoOverlay overlay = null;

        EditorApplication.update += () =>
        {
            if (!EditorApplication.isPlaying) return;
            var mgr = FindActiveManager();
            if (mgr == null) return;

            if (!SessionState.GetBool("cc_gameover_demo_init", false))
            {
                SessionState.SetBool("cc_gameover_demo_init", true);
                mgr.SetupGameOverDemo();
                overlay = new GameOverDemoOverlay();
            }

            int frameIdx = SessionState.GetInt("cc_gameover_demo_frame", 0);
            if (frameIdx >= totalFrames)
            {
                SessionState.SetBool("cc_gameover_demo", false);
                overlay?.Dispose();
                if (rt != null) rt.Release();
                EditorApplication.Exit(0);
                return;
            }

            float subDt = 1f / (fps * 2f);
            mgr.AdvanceGameOverDemo(subDt);
            mgr.AdvanceGameOverDemo(subDt);

            Camera cam = mgr.GetDemoCamera();
            if (cam != null)
            {
                if (rt == null) rt = new RenderTexture(width, height, 24);
                if (tex == null) tex = new Texture2D(width, height, TextureFormat.RGB24, false);

                cam.aspect = width / (float)height;
                cam.cullingMask &= ~(1 << 31);

                RenderTexture prevTarget = cam.targetTexture;
                RenderTexture prevActive = RenderTexture.active;
                cam.targetTexture = rt;
                cam.Render();
                cam.targetTexture = prevTarget;

                mgr.GetGameOverDemoState(out float darkA, out float titleT, out float panelT, out float sinceTitle);
                overlay?.UpdateAndRender(rt, (frameIdx + 1) / fps, darkA, titleT, panelT, sinceTitle);

                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                tex.Apply();
                RenderTexture.active = prevActive;

                string framesDir = Path.Combine(Arg("-buildOutput", "."), "frames");
                Directory.CreateDirectory(framesDir);
                File.WriteAllBytes(Path.Combine(framesDir, $"frame_{frameIdx:D3}.png"), tex.EncodeToPNG());
            }

            SessionState.SetInt("cc_gameover_demo_frame", frameIdx + 1);
        };
    }

    // Enregistre une sequence RGBA de la demo du Duel Final contre Morgana dans -buildOutput.
    public static void RecordMorganaDemo()
    {
        ConfigureMacPlayerSettings();
        ScenePath();
        SessionState.SetBool("cc_morgana_demo", true);
        SessionState.SetBool("cc_morgana_demo_init", false);
        SessionState.SetInt("cc_morgana_demo_frame", 0);
        EditorApplication.isPlaying = true;
    }

    [InitializeOnLoadMethod]
    static void HookMorganaDemo()
    {
        if (!SessionState.GetBool("cc_morgana_demo", false)) return;
        const int width = 640;
        const int height = 400;
        const float fps = 12f;
        const int totalFrames = 104; // ~8.6s at 12fps
        RenderTexture rt = null;
        Texture2D tex = null;
        MorganaDuelDemoOverlay overlay = null;

        EditorApplication.update += () =>
        {
            if (!EditorApplication.isPlaying) return;
            var mgr = FindActiveManager();
            if (mgr == null) return;

            if (!SessionState.GetBool("cc_morgana_demo_init", false))
            {
                SessionState.SetBool("cc_morgana_demo_init", true);
                mgr.SetupMorganaDuelDemo();
                overlay = new MorganaDuelDemoOverlay();
            }

            int frameIdx = SessionState.GetInt("cc_morgana_demo_frame", 0);
            if (frameIdx >= totalFrames)
            {
                SessionState.SetBool("cc_morgana_demo", false);
                overlay?.Dispose();
                if (rt != null) rt.Release();
                EditorApplication.Exit(0);
                return;
            }

            float subDt = 1f / (fps * 2f);
            float t0 = frameIdx / fps;
            mgr.AdvanceMorganaDuelDemo(subDt, t0);
            mgr.AdvanceMorganaDuelDemo(subDt, t0 + subDt);

            Camera cam = mgr.GetDemoCamera();
            if (cam != null)
            {
                if (rt == null) rt = new RenderTexture(width, height, 24);
                if (tex == null) tex = new Texture2D(width, height, TextureFormat.RGBA32, false);

                cam.aspect = width / (float)height;
                cam.cullingMask &= ~(1 << 31);

                RenderTexture prevTarget = cam.targetTexture;
                RenderTexture prevActive = RenderTexture.active;
                cam.targetTexture = rt;
                cam.Render();
                cam.targetTexture = prevTarget;

                mgr.GetMorganaDemoHudState(
                    out int shieldsLeft,
                    out int shieldsMax,
                    out int phase,
                    out bool defeated,
                    out float hitFlash,
                    out string quote,
                    out string sub,
                    out float quoteAlpha,
                    out int animFrame);
                overlay?.UpdateAndRender(rt, (frameIdx + 1) / fps, shieldsLeft, shieldsMax, phase, defeated, hitFlash, quote, sub, quoteAlpha, mgr.GetMorganaDemoPortraitSprite(animFrame));

                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                tex.Apply();
                RenderTexture.active = prevActive;

                string framesDir = Path.Combine(Arg("-buildOutput", "."), "frames");
                Directory.CreateDirectory(framesDir);
                File.WriteAllBytes(Path.Combine(framesDir, $"frame_{frameIdx:D3}.rgba"), tex.GetRawTextureData());
            }

            SessionState.SetInt("cc_morgana_demo_frame", frameIdx + 1);
        };
    }

    // Exporte les frames PNG pixel-perfect de tous les monstres (ennemis + boss) dans -buildOutput.
    public static void ExportMonsterSprites()
    {
        string outDir = Arg("-buildOutput", "Builds/MonsterShowcase");
        Directory.CreateDirectory(outDir);
        MonsterShowcaseRecorder.Export(outDir);
        EditorApplication.Exit(0);
    }

    // Exporte les 20 planches PNG d'audit Avant/Apres 8-bit dans -buildOutput.
    public static void ExportTop20Audit()
    {
        string outDir = Arg("-buildOutput", "Builds/Top20Audit");
        Directory.CreateDirectory(outDir);
        Top20AuditRecorder.ExportAll(outDir);
        EditorApplication.Exit(0);
    }

    // Exporte les 3 planches PNG de previsualisation de l'Armoire du Chateau.
    public static void ExportWardrobePreview()
    {
        string outDir = Arg("-buildOutput", "Builds/WardrobePreview");
        Directory.CreateDirectory(outDir);
        WardrobePreviewExporter.Export(outDir);
        EditorApplication.Exit(0);
    }
}
#endif
