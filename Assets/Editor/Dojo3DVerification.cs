#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Moonwell.Dojo3D.Editor
{
    public static class Dojo3DVerification
    {
        const string Menu = "RogueLike25D/Open Moonwell Dojo 3D";
        const string SceneName = "MoonwellDojo3D";

        static string ScenePath()
        {
            foreach (string guid in AssetDatabase.FindAssets(SceneName + " t:Scene", new[] { "Assets" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileNameWithoutExtension(path) == SceneName)
                    return path;
            }
            throw new FileNotFoundException("Missing " + SceneName + ".unity under Assets.");
        }

        [MenuItem(Menu, true)]
        static bool CanOpen() => !EditorApplication.isPlayingOrWillChangePlaymode;

        [MenuItem(Menu)]
        static void Open()
        {
            string scene = ScenePath();
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(scene, OpenSceneMode.Single);
        }

        // -batchmode -quit -executeMethod Moonwell.Dojo3D.Editor.Dojo3DVerification.Build
        public static void Build()
        {
            string dojo = ScenePath();
            var scenes = new List<string> { dojo };
            foreach (var entry in EditorBuildSettings.scenes)
                if (entry.enabled && !string.Equals(entry.path, dojo, StringComparison.OrdinalIgnoreCase))
                    scenes.Add(entry.path);

            string directory = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Build", "DojoCheck"));
            Directory.CreateDirectory(directory);
            string exe = Path.Combine(directory, "DojoCheck.exe");
            Debug.Log($"[DojoCheck] Windows x64 Development -> {exe}\n{string.Join("\n", scenes)}");
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes.ToArray(),
                locationPathName = exe,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.Development
            });
            var result = report.summary;
            if (result.result != BuildResult.Succeeded || !File.Exists(exe))
                throw new BuildFailedException($"[DojoCheck] {result.result}, {result.totalErrors} errors. Expected {exe}");
            Debug.Log($"[DojoCheck] Succeeded in {result.totalTime}, {result.totalWarnings} warnings, {result.totalSize} bytes. {exe}");
        }
    }
}
#endif
