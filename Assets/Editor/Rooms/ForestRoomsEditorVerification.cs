using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace RogueLike25D.Editor
{
    public static class ForestRoomsEditorVerification
    {
        private static double startedAt;
        private static bool finished;
        private static string reportPath;

        public static void Run()
        {
            reportPath = Path.GetFullPath("Design/Rooms/ForestRooms-v1/Verification/editor-result.json");
            Directory.CreateDirectory(Path.GetDirectoryName(reportPath));
            ForestRoomsTestBuilder.Build();
            EditorSceneManager.OpenScene(ForestRoomsTestBuilder.ScenePath);
            finished = false;
            startedAt = EditorApplication.timeSinceStartup;
            EditorApplication.update += Tick;
            EditorApplication.isPlaying = true;
        }

        private static void Tick()
        {
            if (finished) return;
            if (!EditorApplication.isPlaying)
            {
                EditorApplication.update -= Tick;
                return;
            }
            if (EditorApplication.timeSinceStartup - startedAt < 1.5d) return;
            var bootstrap = UnityEngine.Object.FindAnyObjectByType<RogueLike25D.Rooms.ForestRoomsTestBootstrap>();
            string message = string.Empty;
            bool ok = bootstrap && bootstrap.RunEditorSmokeTest(out message);
            if (!bootstrap) message = "ForestRoomsTestBootstrap was not found";
            var json = "{\n  \"passed\": " + (ok ? "true" : "false") + ",\n  \"message\": \"" + Escape(message) + "\"\n}\n";
            File.WriteAllText(reportPath, json);
            AssetDatabase.Refresh();
            finished = true;
            EditorApplication.update -= Tick;
            EditorApplication.isPlaying = false;
            EditorApplication.delayCall += () => EditorApplication.Exit(ok ? 0 : 1);
        }

        private static string Escape(string value)
        {
            return (value ?? string.Empty).Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\r", "").Replace("\n", " ");
        }
    }
}
