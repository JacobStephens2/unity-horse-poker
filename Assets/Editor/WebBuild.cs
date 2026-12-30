using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace CardGame.EditorTools
{
    // Browser build: -executeMethod CardGame.EditorTools.WebBuild.Build
    public static class WebBuild
    {
        public static void Build()
        {
            CIBuild.SetupScene();
            PlayerSettings.productName = "Unity HORSE";
            PlayerSettings.runInBackground = true;
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL, ManagedStrippingLevel.High);
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled; // the web server compresses
            PlayerSettings.WebGL.template = "PROJECT:Horse"; // Assets/WebGLTemplates/Horse
            PlayerSettings.WebGL.nameFilesAsHashes = true; // so browsers can cache each build for good
            var output = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Builds", "Web");
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/Game.unity" },
                locationPathName = output,
                target = BuildTarget.WebGL,
                targetGroup = BuildTargetGroup.WebGL,
            });
            Debug.Log($"WebBuild: {report.summary.result} errors={report.summary.totalErrors} time={report.summary.totalTime}");
            EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
        }
    }
}
