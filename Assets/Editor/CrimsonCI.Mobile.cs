#if UNITY_EDITOR && UNITY_6000_0_OR_NEWER
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static partial class CrimsonCI
{
    public static void BuildMobile()
    {
        const int mobileBuild = 5;
        BuildTarget target = EditorUserBuildSettings.activeBuildTarget;
        bool android = target == BuildTarget.Android;
        bool simulator = !android && Arg("-mobileSDK", "device") == "simulator";
        if (!android && target != BuildTarget.iOS)
            throw new BuildFailedException("Use -buildTarget Android or iOS.");

        ConfigureMacPlayerSettings(); // Identite, icone, axes du gestionnaire historique et rendu Gamma.
        NamedBuildTarget mobile = android ? NamedBuildTarget.Android : NamedBuildTarget.iOS;
        PlayerSettings.SetApplicationIdentifier(mobile, "com.crimsoncampus.game");
        PlayerSettings.SetScriptingBackend(mobile, ScriptingImplementation.IL2CPP);
        PlayerSettings.bundleVersion = Arg("-gameVersion", "1.0.0");
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;
        if (android)
        {
            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.exportAsGoogleAndroidProject = false;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.Android.useCustomKeystore = false;
            PlayerSettings.Android.optimizedFramePacing = true;
            PlayerSettings.Android.bundleVersionCode = mobileBuild;
        }
        else
        {
            PlayerSettings.iOS.sdkVersion = simulator ? iOSSdkVersion.SimulatorSDK : iOSSdkVersion.DeviceSDK;
            if (simulator) PlayerSettings.iOS.simulatorSdkArchitecture = AppleMobileArchitectureSimulator.ARM64;
            PlayerSettings.iOS.targetOSVersionString = "15.0";
            PlayerSettings.iOS.requiresFullScreen = true;
            PlayerSettings.iOS.buildNumber = mobileBuild.ToString();
            PlayerSettings.iOS.appleEnableAutomaticSigning = true;
        }

        string path = Path.Combine(Arg("-buildOutput", "Builds"), android ? "VampireAscension.apk" : "iOS");
        var result = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { ScenePath() },
            locationPathName = path,
            target = target,
            options = BuildOptions.CompressWithLz4 | (simulator ? BuildOptions.Development : BuildOptions.None)
        });
        if (result.summary.result != BuildResult.Succeeded)
            throw new BuildFailedException("Mobile build failed: " + result.summary.result);
    }
}
#endif
