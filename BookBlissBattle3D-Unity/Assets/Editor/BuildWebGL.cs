using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace BookBlissBattle3D.EditorTools
{
    /// <summary>
    /// One-click WebGL build for Unity Play.
    /// Menu: Build > WebGL (Unity Play)
    /// Requires Unity 2022.3 LTS with WebGL Build Support installed in Unity Hub.
    /// Output: Builds/WebGL — zip that folder and upload it to Unity Play.
    /// </summary>
    public static class BuildWebGL
    {
        [MenuItem("Build/WebGL (Unity Play)")]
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
            PlayerSettings.bundleVersion = "1.0";
            // Gzip + decompression fallback so the build also runs on plain
            // static hosting (for example GitHub Pages) without server headers.
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;

            string outputDir = Path.Combine(
                Directory.GetParent(Application.dataPath).FullName,
                "Builds", "WebGL");
            Directory.CreateDirectory(outputDir);

            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/Main.unity" },
                locationPathName = outputDir,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            bool success = report.summary.result == BuildResult.Succeeded;
            Debug.Log(success
                ? "WebGL built: " + outputDir +
                  " — zip this folder and upload it to Unity Play."
                : "WebGL build failed: " + report.summary.result);
            return success;
        }
    }
}
