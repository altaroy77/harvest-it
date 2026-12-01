using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace WheatHarvest
{
    public static class WindowsBuild
    {
        [MenuItem("Harvest It/Build Windows Player")]
        public static void Build()
        {
            string[] arguments = Environment.GetCommandLineArgs();
            if (Array.IndexOf(arguments, "-wheatStageBuild") >= 0 ||
                (Application.isBatchMode && Array.IndexOf(arguments, "-codexCanonicalBuild") < 0))
                throw new BuildFailedException("Use Build-Windows.ps1 to reuse or update the Windows player.");

            PlayerSettings.productName = "Harvest It";
            PlayerSettings.companyName = "Wheat Harvest";
            PlayerSettings.defaultScreenWidth = 1600;
            PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.fullScreenMode = UnityEngine.FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.colorSpace = UnityEngine.ColorSpace.Gamma;
            const string directory = "Build/Windows";
            Directory.CreateDirectory(directory);
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/Harvest.unity" },
                locationPathName = Path.Combine(directory, "WheatHarvest.exe"),
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.StrictMode
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException($"Windows build failed: {report.summary.result}");
        }
    }
}
