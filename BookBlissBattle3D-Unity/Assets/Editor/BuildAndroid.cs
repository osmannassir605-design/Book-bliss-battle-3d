using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace BookBlissBattle3D.EditorTools
{
    /// <summary>
    /// One-click Android APK build.
    /// Menu: Build > Android APK
    /// Command line: Unity -batchmode -quit -projectPath . -executeMethod
    /// BookBlissBattle3D.EditorTools.BuildAndroid.BuildFromCommandLine
    /// Requires Unity 2022.3 LTS with Android Build Support (SDK, NDK, OpenJDK).
    /// </summary>
    public static class BuildAndroid
    {
        [MenuItem("Build/Android APK")]
        public static void BuildFromMenu()
        {
            Build();
        }

        public static void BuildFromCommandLine()
        {
            bool ok = Build();
            EditorApplication.Exit(ok ? 0 : 1);
        }

        static bool Build()
        {
            PlayerSettings.companyName = "Book Bliss";
            PlayerSettings.productName = "Book Bliss Battle 3D";
            PlayerSettings.SetApplicationIdentifier(
                BuildTargetGroup.Android, "com.bookbliss.battle3d");
            PlayerSettings.bundleVersion = "1.0";
            PlayerSettings.Android.bundleVersionCode = 1;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            EditorUserBuildSettings.buildAppBundle = false; // APK, not AAB

            string outputDir = Path.Combine(
                Directory.GetParent(Application.dataPath).FullName, "Builds");
            Directory.CreateDirectory(outputDir);
            string outputPath = Path.Combine(outputDir, "BookBlissBattle3D.apk");

            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/Main.unity" },
                locationPathName = outputPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            bool success = report.summary.result == BuildResult.Succeeded;
            Debug.Log(success
                ? "APK built: " + outputPath
                : "APK build failed: " + report.summary.result);
            return success;
        }
    }
}
