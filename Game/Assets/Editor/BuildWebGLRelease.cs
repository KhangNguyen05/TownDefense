using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace TowerDefense.Editor
{
    public static class BuildWebGLRelease
    {
        [MenuItem("TowerDefense/Build WebGL Release (Itch.io)")]
        public static void Run()
        {
            string buildsRoot = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Builds"));
            string buildDir = Path.Combine(buildsRoot, "WebGL");
            string zipPath = Path.Combine(buildsRoot, "TowerDefensePixel_WebGL.zip");
            if (Directory.Exists(buildDir))
                Directory.Delete(buildDir, true);
            Directory.CreateDirectory(buildDir);

            // Itch.io friendly WebGL settings (Gzip + Decompression Fallback works everywhere without custom headers!)
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.defaultWebScreenWidth = 1280;
            PlayerSettings.defaultWebScreenHeight = 720;
            PlayerSettings.runInBackground = true;

            var scenes = new List<string> { "Assets/Scenes/MainMenu.unity" };
            for (int i = 1; i <= 30; i++)
                scenes.Add($"Assets/Scenes/Stage_{i:D2}.unity");
            scenes.Add("Assets/Scenes/Stage_Endless.unity");

            var opts = new BuildPlayerOptions
            {
                scenes = scenes.ToArray(),
                locationPathName = buildDir,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(opts);
            Debug.Log($"[BuildWebGLRelease] Result={report.summary.result}, Errors={report.summary.totalErrors}, Size={report.summary.totalSize} bytes, Output={buildDir}");
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new System.Exception($"WebGL build failed: {report.summary.result} ({report.summary.totalErrors} errors)");
            }

            if (File.Exists(zipPath)) File.Delete(zipPath);
            ZipFile.CreateFromDirectory(buildDir, zipPath, System.IO.Compression.CompressionLevel.Optimal, false);
            Debug.Log($"[BuildWebGLRelease] Itch.io ZIP ready: {zipPath}");
        }
    }
}
