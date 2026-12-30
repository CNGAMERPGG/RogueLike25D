using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RogueLike25D.CraterArena.Editor
{
    public static class CraterArena001Verification
    {
        private const string ScenePath = "Assets/Scenes/CraterArena001.unity";
        private const string ReportPath = "Design/CraterArena001/Verification/editor-result.json";
        private const string PreviewPath = "Design/CraterArena001/Verification/unity-crater-preview.png";

        [MenuItem("RogueLike25D/Verify Crater Arena 001")]
        public static void Verify()
        {
            var checks = new List<string>();
            var passed = true;
            try
            {
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                var marker = UnityEngine.Object.FindFirstObjectByType<CraterArenaMarker>();
                var imported = GameObject.Find("Blender imported CRATER ARENA 001");
                var camera = Camera.main;
                var player = GameObject.Find("Player Placeholder - 1.7m");
                var playableArea = GameObject.Find("Playable area boundary");
                var vegetation = GameObject.Find("Unity vegetation clusters");
                var conceptFloor = GameObject.Find("Concept art floor detail");
                var filters = imported ? imported.GetComponentsInChildren<MeshFilter>(true) : Array.Empty<MeshFilter>();
                var ground = filters.FirstOrDefault(f => f.name.IndexOf("ground playable floor", StringComparison.OrdinalIgnoreCase) >= 0)
                    ?? filters.FirstOrDefault(f => f.name.IndexOf("ground", StringComparison.OrdinalIgnoreCase) >= 0);
                var renderers = imported ? imported.GetComponentsInChildren<Renderer>(true) : Array.Empty<Renderer>();
                var bounds = new Bounds();
                if (renderers.Length > 0)
                {
                    bounds = renderers[0].bounds;
                    for (var i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
                }
                Check(marker, "scene marker is present", checks, ref passed);
                Check(imported, "Blender FBX root is instantiated", checks, ref passed);
                Check(filters.Length >= 60, "imported map has at least 60 mesh parts", checks, ref passed);
                Check(ground && ground.sharedMesh && ground.sharedMesh.vertexCount >= 8, "concept playable floor mesh is imported", checks, ref passed);
                Check(bounds.size.x > 15f && bounds.size.z > 12f, "concept arena has usable rectangular bounds", checks, ref passed);
                Check(camera && camera.orthographic, "gameplay camera is orthographic", checks, ref passed);
                Check(player && player.GetComponent<CharacterController>(), "player placeholder has a controller", checks, ref passed);
                Check(playableArea && playableArea.GetComponent<CraterPlayableArea>() && playableArea.GetComponent<CraterPlayableArea>().OuterRadius > 10f, "playable area boundary is configured", checks, ref passed);
                Check(player && player.GetComponent<PlayerMovement>() && player.GetComponent<PlayerMovement>().PlayableHalfExtents.x > 10f && player.GetComponent<PlayerMovement>().PlayableHalfExtents.y > 5f, "player movement is clamped to the rectangular playable area", checks, ref passed);
                Check(vegetation && vegetation.GetComponentsInChildren<Renderer>(true).Length >= 30, "Unity vegetation clusters are present", checks, ref passed);
                Check(conceptFloor && conceptFloor.GetComponent<MeshRenderer>() && conceptFloor.GetComponent<MeshRenderer>().sharedMaterial, "concept floor reference detail is present", checks, ref passed);
                CapturePreview(camera, PreviewPath);
            }
            catch (Exception exception)
            {
                passed = false;
                checks.Add("FAIL exception " + exception.GetType().Name + " " + exception.Message);
                Debug.LogException(exception);
            }
            finally
            {
                WriteReport(passed, checks);
                Debug.Log("CRATER ARENA 001 verification " + (passed ? "passed" : "failed"));
                EditorApplication.Exit(passed ? 0 : 1);
            }
        }

        [MenuItem("RogueLike25D/Build Crater Arena 001 Standalone")]
        public static void BuildStandalone()
        {
            var output = "Build/CraterArena001/CraterArena001.exe";
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = output,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.Development,
            });
            Debug.Log("CRATER ARENA 001 standalone " + report.summary.result + " errors=" + report.summary.totalErrors);
            EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
        }

        private static void Check(bool condition, string message, List<string> checks, ref bool passed)
        {
            checks.Add((condition ? "PASS " : "FAIL ") + message);
            passed &= condition;
        }

        private static void CapturePreview(Camera camera, string path)
        {
            if (!camera) return;
            var directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
            var oldTarget = camera.targetTexture;
            var texture = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
            var image = new Texture2D(1280, 720, TextureFormat.RGBA32, false);
            camera.targetTexture = texture;
            camera.Render();
            RenderTexture.active = texture;
            image.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            image.Apply();
            File.WriteAllBytes(path, image.EncodeToPNG());
            camera.targetTexture = oldTarget;
            RenderTexture.active = null;
            UnityEngine.Object.DestroyImmediate(image);
            texture.Release();
            UnityEngine.Object.DestroyImmediate(texture);
        }

        private static void WriteReport(bool passed, List<string> checks)
        {
            var directory = Path.GetDirectoryName(ReportPath);
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
            var lines = new List<string> { "{", "  \"passed\": " + (passed ? "true" : "false") + ",", "  \"checks\": [" };
            for (var i = 0; i < checks.Count; i++)
            {
                var escaped = checks[i].Replace("\\", "\\\\").Replace("\"", "\\\"");
                lines.Add("    \"" + escaped + "\"" + (i + 1 == checks.Count ? string.Empty : ","));
            }
            lines.Add("  ]");
            lines.Add("}");
            File.WriteAllLines(ReportPath, lines);
        }
    }
}
