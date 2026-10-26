using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>Cấu hình và xuất bản APK Android nội bộ; không cấu hình Google Play.</summary>
    public static class TftAndroidBuild
    {
        private const string OutputDirectory = "Builds/android";
        private const string OutputPath = OutputDirectory + "/PixelTactics.apk";

        [MenuItem("Game/TFT/Build Android APK")]
        public static void BuildApk()
        {
            string androidPlayer = Path.Combine(EditorApplication.applicationContentsPath, "PlaybackEngines", "AndroidPlayer");
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android) || !Directory.Exists(androidPlayer))
                throw new BuildFailedException("Thiếu Unity Android Build Support (Android SDK & NDK Tools + OpenJDK). Cài module cho đúng phiên bản Unity rồi chạy lại Game > TFT > Build Android APK.");

            ConfigurePlayer();
            Directory.CreateDirectory(OutputDirectory);
            var options = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/_Game/Scenes/Tft.unity" },
                locationPathName = OutputPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException($"Android build {report.summary.result}: {report.summary.totalErrors} lỗi.");
            Debug.Log($"TFT Android APK: {Path.GetFullPath(OutputPath)} ({report.summary.totalSize:N0} bytes)");
        }

        [MenuItem("Game/TFT/Kiểm tra cấu hình Android")]
        public static void ValidateAndroid()
        {
            ConfigurePlayer();
            string androidPlayer = Path.Combine(EditorApplication.applicationContentsPath, "PlaybackEngines", "AndroidPlayer");
            Debug.Log(Directory.Exists(androidPlayer)
                ? "Android sẵn sàng: IL2CPP, ARM64, landscape trái, scene Tft.unity."
                : "Thiếu Android Build Support cho Unity hiện tại; cấu hình dự án đã được áp dụng nhưng chưa thể xuất APK.");
        }

        private static void ConfigurePlayer()
        {
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            EditorUserBuildSettings.buildAppBundle = false;
        }
    }
}
