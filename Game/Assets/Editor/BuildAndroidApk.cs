using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace TowerDefense.Editor
{
    public static class BuildAndroidApk
    {
        [MenuItem("TowerDefense/Build Android APK (.apk)")]
        public static void Run()
        {
            string buildsRoot = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Builds"));
            Directory.CreateDirectory(buildsRoot);
            string apkPath = Path.Combine(buildsRoot, "TowerDefensePixel.apk");

            PlayerSettings.productName = "Tower Defense Pixel";
            PlayerSettings.companyName = "KhangStudio";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.khangstudio.towerdefensepixel");
            PlayerSettings.bundleVersion = "2.0";
            PlayerSettings.Android.bundleVersionCode = 2;

            // Force Landscape orientation for Tower Defense gameplay
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;

            // Modern Android 64-bit APK settings (compatible with Android 8.0 - Android 15+)
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            EditorUserBuildSettings.buildAppBundle = false; // Output direct .apk for easy sideload testing

            var scenes = new List<string> { "Assets/Scenes/MainMenu.unity" };
            for (int i = 1; i <= 30; i++)
                scenes.Add($"Assets/Scenes/Stage_{i:D2}.unity");
            scenes.Add("Assets/Scenes/Stage_Endless.unity");

            var opts = new BuildPlayerOptions
            {
                scenes = scenes.ToArray(),
                locationPathName = apkPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(opts);
            BuildSummary s = report.summary;
            if (s.result == BuildResult.Succeeded)
            {
                Debug.Log($"[BuildAndroidApk] APK SUCCEEDED! Path={apkPath} Size={s.totalSize / (1024f * 1024f):0.0} MB Time={s.totalTime.TotalSeconds:0.0}s");
            }
            else
            {
                Debug.LogError($"[BuildAndroidApk] APK FAILED: {s.result} ({s.totalErrors} errors)");
                throw new System.Exception($"Android APK build failed: {s.result} ({s.totalErrors} errors)");
            }
        }
    }
}
