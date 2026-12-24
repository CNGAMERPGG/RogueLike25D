using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace RogueLike25D.Editor
{
    [InitializeOnLoad]
    public static class StarterSceneSetup
    {
        private const string ScenePath = "Assets/Scenes/RogueLike25D.unity";
        private const string PreviewKey = "RogueLike25D.InitialPreviewPending";
        private static double captureAt, stopAt;
        private static int runtimeErrors;
        private static bool captured;

        static StarterSceneSetup()
        {
            EditorApplication.delayCall += BuildOnce;
            EditorApplication.playModeStateChanged += OnPlayState;
        }

        private static void BuildOnce()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || File.Exists(ScenePath)) return;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += BuildOnce;
                return;
            }
            Directory.CreateDirectory("Assets/Art");
            Directory.CreateDirectory("Assets/Materials");
            Directory.CreateDirectory("Assets/Scenes");
            AssetDatabase.Refresh();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.65f, 0.69f, 0.75f);
            var groundMaterial = MaterialAsset("Ground", new Color(0.27f, 0.39f, 0.31f));
            var rockMaterial = MaterialAsset("Stone", new Color(0.42f, 0.47f, 0.49f));
            var edgeMaterial = MaterialAsset("Trail", new Color(0.45f, 0.40f, 0.30f));
            Cube("Ground", new Vector3(0f, -0.16f, 0f), new Vector3(36f, 0.3f, 36f), groundMaterial);
            Cube("Trail", new Vector3(0f, -0.025f, 0f), new Vector3(3.5f, 0.03f, 32f), edgeMaterial);
            for (int i = 0; i < 6; i++)
            {
                float x = (i % 2 == 0 ? -1f : 1f) * (3f + i * 0.35f);
                float z = -4f + i * 1.6f;
                var rock = Cube("Rock_" + (i + 1), new Vector3(x, 0.42f, z),
                    new Vector3(0.8f + i * 0.08f, 0.85f, 0.9f), rockMaterial);
                rock.transform.rotation = Quaternion.Euler(0f, i * 23f, 0f);
            }
            var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            cameraObject.tag = "MainCamera";
            var camera = cameraObject.GetComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 6.5f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 100f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.13f, 0.19f, 0.19f);
            camera.transform.SetPositionAndRotation(new Vector3(0f, 10f, -8f), Quaternion.Euler(50f, 0f, 0f));
            var sunlight = new GameObject("Sun", typeof(Light));
            var light = sunlight.GetComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.5f;
            light.shadows = LightShadows.Soft;
            sunlight.transform.rotation = Quaternion.Euler(50f, -35f, 0f);
            var player = new GameObject("Player");
            player.transform.position = new Vector3(0f, 0.05f, 0f);
            var controller = player.AddComponent<CharacterController>();
            controller.height = 1.4f;
            controller.radius = 0.28f;
            controller.center = new Vector3(0f, 0.7f, 0f);
            var paper = new GameObject("Paper Visual", typeof(SpriteRenderer));
            paper.transform.SetParent(player.transform, false);
            paper.transform.rotation = camera.transform.rotation;
            var spriteRenderer = paper.GetComponent<SpriteRenderer>();
            spriteRenderer.sprite = MakeSprite();
            var paperMaterial = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            paperMaterial.name = "Paper Character";
            paperMaterial.SetTexture("_BaseMap", spriteRenderer.sprite.texture);
            paperMaterial.SetFloat("_AlphaClip", 1f);
            paperMaterial.SetFloat("_Cutoff", 0.5f);
            paperMaterial.SetFloat("_Cull", 0f);
            paperMaterial.EnableKeyword("_ALPHATEST_ON");
            paperMaterial.renderQueue = (int)RenderQueue.AlphaTest;
            AssetDatabase.CreateAsset(paperMaterial, "Assets/Materials/PaperCharacter.mat");
            spriteRenderer.sharedMaterial = paperMaterial;
            var movement = player.AddComponent<PlayerController25D>();
            movement.followCamera = camera;
            movement.paperVisual = paper.transform;
            PlayerSettings.productName = "RogueLike25D";
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] {new EditorBuildSettingsScene(ScenePath, true)};
            AssetDatabase.SaveAssets();
            Selection.activeGameObject = player;
            if (SceneView.lastActiveSceneView)
                SceneView.lastActiveSceneView.LookAt(new Vector3(0f, 0.5f, 0f), camera.transform.rotation, 9f);
            Debug.Log("[RogueLike25D] Starter scene saved: " + ScenePath);
            SessionState.SetBool(PreviewKey, true);
            EditorApplication.delayCall += () => EditorApplication.isPlaying = true;
        }

        private static Material MaterialAsset(string name, Color color)
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.name = name;
            material.color = color;
            material.SetFloat("_Smoothness", 0f);
            AssetDatabase.CreateAsset(material, "Assets/Materials/" + name + ".mat");
            return material;
        }

        private static GameObject Cube(string name, Vector3 position, Vector3 scale, Material material)
        {
            var item = GameObject.CreatePrimitive(PrimitiveType.Cube);
            item.name = name;
            item.transform.position = position;
            item.transform.localScale = scale;
            item.GetComponent<Renderer>().sharedMaterial = material;
            return item;
        }

        private static Sprite MakeSprite()
        {
            const string path = "Assets/Art/Player.png";
            var texture = new Texture2D(32, 48, TextureFormat.RGBA32, false);
            var pixels = new Color32[32 * 48];
            Color32 outline = new Color32(33, 43, 53, 255);
            Color32 cloak = new Color32(196, 116, 72, 255);
            for (int y = 0; y < 48; y++)
            for (int x = 0; x < 32; x++)
            {
                float dx = x - 15.5f;
                Color32 color = new Color32(0, 0, 0, 0);
                if (y >= 3 && y <= 8 && ((x >= 8 && x <= 14) || (x >= 18 && x <= 24))) color = outline;
                if (y >= 8 && y <= 29 && Mathf.Abs(dx) < 13f - (y - 8) * 0.22f)
                    color = Mathf.Abs(dx) > 11f - (y - 8) * 0.22f || y < 10 ? outline : cloak;
                if (dx * dx + (y - 35f) * (y - 35f) < 100f) color = outline;
                if (dx * dx + (y - 34f) * (y - 34f) < 49f) color = new Color32(235, 195, 148, 255);
                if (y >= 34 && y <= 36 && (x == 13 || x == 19)) color = outline;
                pixels[y * 32 + x] = color;
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 28f;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = new Vector2(0.5f, 0f);
            importer.SetTextureSettings(settings);
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static void OnPlayState(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(PreviewKey, false)) return;
            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                runtimeErrors = 0;
                captured = false;
                captureAt = EditorApplication.timeSinceStartup + 3d;
                stopAt = captureAt + 3d;
                Application.logMessageReceived += CountErrors;
                EditorApplication.update += PreviewTick;
            }
        }

        private static void CountErrors(string condition, string stackTrace, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) runtimeErrors++;
        }

        private static void PreviewTick()
        {
            if (!EditorApplication.isPlaying) { EditorApplication.update -= PreviewTick; return; }
            if (!captured && EditorApplication.timeSinceStartup >= captureAt)
            {
                captured = true;
                Directory.CreateDirectory("Logs");
                ScreenCapture.CaptureScreenshot(Path.GetFullPath("Logs/RogueLike25D-Preview.png"));
            }
            if (EditorApplication.timeSinceStartup < stopAt) return;
            EditorApplication.update -= PreviewTick;
            Application.logMessageReceived -= CountErrors;
            SessionState.SetBool(PreviewKey, false);
            Debug.Log("[RogueLike25D] Play preview finished. Runtime errors: " + runtimeErrors);
            EditorApplication.isPlaying = false;
        }
    }
}
