using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace RogueLike25D.Editor
{
    [InitializeOnLoad]
    public static class SootAnimationBuilder
    {
        private const string SourceFolder = "Assets/Art/Characters/Soot/SourceSheets";
        private const string ResourceFolder = "Assets/Resources/Characters/Soot";
        private const string LibraryPath = ResourceFolder + "/SootLibrary.asset";
        private const string CleanSourceFolder = "Assets/Art/Characters/Soot/SourceSheetsClean";
        private const string CleanResourceFolder = ResourceFolder + "/Clean";
        private const string CleanLibraryPath = CleanResourceFolder + "/SootLibrary.asset";
        private static readonly string[] Facings = { "front", "front_right", "right", "back_right", "back" };
        private static readonly string[] Parts = { "Head", "Torso", "Tail", "LeftArm", "RightArm", "ScarfCollar", "LeftLeg", "RightLeg", "ScarfEnds" };
        private static readonly float[] Heights = { 0.94f, 0.74f, 1.10f, 0.64f, 0.64f, 0.21f, 0.78f, 0.78f, 0.61f };
        private static readonly Vector2[] Pivots = {
            new Vector2(0.5f, 0.07f), new Vector2(0.5f, 0f), new Vector2(0.93f, 0.06f),
            new Vector2(0.5f, 0.94f), new Vector2(0.5f, 0.94f), new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.95f), new Vector2(0.5f, 0.95f), new Vector2(0.90f, 0.92f)
        };

        static SootAnimationBuilder()
        {
            EditorApplication.delayCall += BuildOnce;
            EditorApplication.playModeStateChanged += state => {
                if (state == PlayModeStateChange.EnteredEditMode) EditorApplication.delayCall += BuildOnce;
            };
        }

        private static void BuildOnce()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += BuildOnce;
                return;
            }
            bool cleanReady = true;
            foreach (var facing in Facings)
                cleanReady &= File.Exists(CleanSourceFolder + "/soot-" + facing + "-parts.png");
            if (cleanReady && !File.Exists(CleanLibraryPath))
            {
                try { BuildClean(); } catch (Exception error) { Debug.LogException(error); }
                return;
            }
            if (cleanReady && File.Exists(CleanLibraryPath)) RepairCleanBodyBounds();
            if (File.Exists(LibraryPath)) return;
            foreach (var facing in Facings)
                if (!File.Exists(SourceFolder + "/soot-" + facing + "-parts.png")) return;
            try { Build(); }
            catch (Exception error) { Debug.LogException(error); }
        }

        [MenuItem("Tools/Soot/Export animation previews")]
        public static void ExportPreviews()
        {
            var library = AssetDatabase.LoadAssetAtPath<SootAnimationLibrary>(CleanLibraryPath);
            bool clean = library;
            if (!library) library = AssetDatabase.LoadAssetAtPath<SootAnimationLibrary>(LibraryPath);
            if (!library) { Debug.LogError("[SootAnimation] Build the library first."); return; }
            Export(library, clean ? "Design/Animation/Soot/v2-clean/Frames" : "Design/Animation/Soot/v1/Frames");
        }

        public static void Build()
        {
            BuildVariant(SourceFolder, ResourceFolder, "Assets/Prefabs/SootCharacter.prefab", "Design/Animation/Soot/v1/Frames");
        }

        [MenuItem("Tools/Soot/Build clean gameplay artwork")]
        public static void BuildClean()
        {
            if (File.Exists(CleanLibraryPath)) { RepairCleanBodyBounds(); return; }
            BuildVariant(CleanSourceFolder, CleanResourceFolder, "Assets/Prefabs/SootCharacterClean.prefab", "Design/Animation/Soot/v2-clean/Frames");
        }

        private static void BuildVariant(string sourceFolder, string resourceFolder, string prefabPath, string outputPath)
        {
            Directory.CreateDirectory(resourceFolder + "/Parts");
            Directory.CreateDirectory(resourceFolder + "/Materials");
            Directory.CreateDirectory("Assets/Prefabs");
            AssetDatabase.Refresh();
            var library = ScriptableObject.CreateInstance<SootAnimationLibrary>();
            library.directions = new SootDirectionParts[5];
            var layout = new List<string>();
            for (int facing = 0; facing < 5; facing++)
            {
                string texturePath = sourceFolder + "/soot-" + Facings[facing] + "-parts.png";
                var importer = (TextureImporter)AssetImporter.GetAtPath(texturePath);
                importer.textureType = TextureImporterType.Default;
                importer.isReadable = true;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.filterMode = FilterMode.Bilinear;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.maxTextureSize = 2048;
                importer.SaveAndReimport();
                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
                var pixels = texture.GetPixels32();
                var direction = new SootDirectionParts {direction = Facings[facing], parts = new Sprite[9]};
                for (int part = 0; part < 9; part++)
                {
                    Rect rect = FindBounds(pixels, texture.width, texture.height, part);
                    string path = resourceFolder + "/Parts/" + Facings[facing] + "_" + Parts[part] + ".asset";
                    var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                    if (!sprite)
                    {
                        sprite = Sprite.Create(texture, rect, Pivots[part], rect.height / Heights[part], 0, SpriteMeshType.FullRect);
                        sprite.name = Facings[facing] + "_" + Parts[part];
                        AssetDatabase.CreateAsset(sprite, path);
                    }
                    direction.parts[part] = sprite;
                    layout.Add(Facings[facing] + "/" + Parts[part] + ": " + rect);
                }
                string materialPath = resourceFolder + "/Materials/" + Facings[facing] + ".mat";
                var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
                if (!material)
                {
                    var shader = Shader.Find(resourceFolder == CleanResourceFolder ? "RogueLike25D/PaperCutout" : "Universal Render Pipeline/Unlit");
                    if (!shader) throw new InvalidDataException("Paper cutout shader has not imported yet.");
                    material = new Material(shader);
                    material.name = "Soot_" + Facings[facing];
                    AssetDatabase.CreateAsset(material, materialPath);
                }
                material.SetTexture("_BaseMap", texture);
                material.SetColor("_BaseColor", Color.white);
                material.SetFloat("_Cutoff", 0.12f);
                if (material.HasProperty("_AlphaClip")) material.SetFloat("_AlphaClip", 1f);
                if (material.HasProperty("_AlphaToMask")) material.SetFloat("_AlphaToMask", 0f);
                if (material.HasProperty("_Cull")) material.SetFloat("_Cull", 0f);
                if (resourceFolder != CleanResourceFolder) material.EnableKeyword("_ALPHATEST_ON");
                material.renderQueue = (int)RenderQueue.AlphaTest;
                EditorUtility.SetDirty(material);
                direction.material = material;
                library.directions[facing] = direction;
            }
            CalibratePalms(library);
            ValidateDirections(library);
            AssetDatabase.CreateAsset(library, resourceFolder + "/SootLibrary.asset");
            AssetDatabase.SaveAssets();
            Directory.CreateDirectory("Logs");
            File.WriteAllLines(resourceFolder == CleanResourceFolder ? "Logs/Soot-PartBounds-Clean.txt" : "Logs/Soot-PartBounds.txt", layout);
            CreatePrefab(library, prefabPath);
            Debug.Log("[SootAnimation] Library ready: 5 views, 45 parts, 8 facings, idle + walk + run pacing.");
            Export(library, outputPath);
        }

        public static void RepairCleanBodyBounds()
        {
            var library=AssetDatabase.LoadAssetAtPath<SootAnimationLibrary>(CleanLibraryPath);
            if(!library||!library.IsReady)return;
            int changed=0;
            foreach(var direction in library.directions)
            {
                var sprite=direction.parts[1];var texture=sprite.texture;
                Rect rect=SootBodyBounds.Find(texture.GetPixels32(),texture.width,texture.height);
                if(sprite.rect==rect)continue;
                var repaired=Sprite.Create(texture,rect,Pivots[1],rect.height/Heights[1],0,SpriteMeshType.FullRect);
                repaired.name=sprite.name;
                EditorUtility.CopySerialized(repaired,sprite);EditorUtility.SetDirty(sprite);
                UnityEngine.Object.DestroyImmediate(repaired);changed++;
            }
            if(CalibratePalms(library))changed++;
            if(changed>0){AssetDatabase.SaveAssets();Debug.Log("[SootAlignment] Updated "+changed+" body/hand calibrations; existing sprite GUIDs preserved.");}
        }
        private static bool CalibratePalms(SootAnimationLibrary library)
        {
            bool changed=false;
            foreach(var direction in library.directions)
            {
                var pixels=direction.parts[3].texture.GetPixels32();
                var left=PalmCentre(direction.parts[3],pixels);var right=PalmCentre(direction.parts[4],pixels);
                if((direction.leftPalm-left).sqrMagnitude<0.0000001f&&(direction.rightPalm-right).sqrMagnitude<0.0000001f)continue;
                direction.leftPalm=left;direction.rightPalm=right;changed=true;
            }
            if(changed)EditorUtility.SetDirty(library);
            return changed;
        }
        private static Vector2 PalmCentre(Sprite sprite,Color32[] pixels)
        {
            var rect=sprite.rect;double xTotal=0,yTotal=0,weight=0;
            for(int y=(int)rect.y;y<rect.y+rect.height*0.22f;y++)for(int x=(int)rect.x;x<rect.xMax;x++)
            {
                int alpha=pixels[y*sprite.texture.width+x].a;if(alpha<128)continue;
                xTotal+=(x+0.5)*alpha;yTotal+=(y+0.5)*alpha;weight+=alpha;
            }
            if(weight<1)throw new InvalidDataException("Missing palm silhouette: "+sprite.name);
            return new Vector2(((float)(xTotal/weight)-rect.x-sprite.pivot.x)/sprite.pixelsPerUnit,
                ((float)(yTotal/weight)-rect.y-sprite.pivot.y)/sprite.pixelsPerUnit);
        }
        private static Rect FindBounds(Color32[] pixels, int width, int height, int part)
        {
            if(part==1)return SootBodyBounds.Find(pixels,width,height);
            int column = part % 3, row = part / 3;
            int x0 = column * width / 3, x1 = (column + 1) * width / 3;
            int y0 = height - (row + 1) * height / 3, y1 = height - row * height / 3;
            int left = x1, right = x0, bottom = y1, top = y0, count = 0;
            for (int y = y0; y < y1; y++) for (int x = x0; x < x1; x++)
            {
                if (pixels[y * width + x].a < 20) continue;
                left = Mathf.Min(left, x); right = Mathf.Max(right, x);
                bottom = Mathf.Min(bottom, y); top = Mathf.Max(top, y); count++;
            }
            if (count < 100) throw new InvalidDataException("Empty puppet part: " + Parts[part]);
            left = Mathf.Max(x0, left - 2); right = Mathf.Min(x1 - 1, right + 2);
            bottom = Mathf.Max(y0, bottom - 2); top = Mathf.Min(y1 - 1, top + 2);
            return new Rect(left, bottom, right - left + 1, top - bottom + 1);
        }

        private static void ValidateDirections(SootAnimationLibrary library)
        {
            var inputs = new[] {Vector2.down, new Vector2(1,-1), Vector2.right, Vector2.one,
                Vector2.up, new Vector2(-1,1), Vector2.left, new Vector2(-1,-1)};
            var expected = new[] {0, 1, 2, 3, 4, 3, 2, 1};
            for (int i = 0; i < inputs.Length; i++)
            {
                SootPaperAnimator.ResolveFacing(inputs[i], out int facing, out bool mirror);
                if (facing != expected[i] || mirror != (i >= 5))
                    throw new InvalidDataException("Incorrect facing at " + inputs[i]);
            }
            foreach (var direction in library.directions)
                foreach (var part in direction.parts)
                    if (!part) throw new InvalidDataException("A directional sprite is missing.");
            Debug.Log("[SootAnimation] PASS: all 8 direction mappings and 45 sprite references.");
        }

        private static void CreatePrefab(SootAnimationLibrary library, string path)
        {
            if (File.Exists(path)) return;
            var preview = EditorSceneManager.NewPreviewScene();
            try
            {
                var player = new GameObject("Soot - Coal Cat");
                SceneManager.MoveGameObjectToScene(player, preview);
                var controller = player.AddComponent<CharacterController>();
                controller.height = 1.9f; controller.radius = 0.28f;
                controller.center = new Vector3(0f, 0.95f, 0f);
                var visual = new GameObject("Paper Visual");
                visual.transform.SetParent(player.transform, false);
                visual.AddComponent<SootPaperAnimator>().Configure(library);
                player.AddComponent<PlayerController25D>().paperVisual = visual.transform;
                PrefabUtility.SaveAsPrefabAsset(player, path);
            }
            finally {EditorSceneManager.ClosePreviewScene(preview);}
        }

        private static void Export(SootAnimationLibrary library, string outputPath)
        {
            const int tileWidth = 320, tileHeight = 400, columns = 4, rows = 2, frameCount = 24;
            string output = Path.GetFullPath(outputPath);
            Directory.CreateDirectory(output);
            var preview = EditorSceneManager.NewPreviewScene();
            RenderTexture target = null;
            Texture2D tile = null, canvas = null;
            try
            {
                var rigObject = new GameObject("Soot Preview Rig");
                SceneManager.MoveGameObjectToScene(rigObject, preview);
                var rig = rigObject.AddComponent<SootPaperAnimator>();
                rig.animateAutomatically = false; rig.Configure(library);
                var cameraObject = new GameObject("Soot Preview Camera", typeof(Camera));
                SceneManager.MoveGameObjectToScene(cameraObject, preview);
                var camera = cameraObject.GetComponent<Camera>();
                camera.scene = preview;
                camera.enabled = false; camera.orthographic = true;
                camera.orthographicSize = 1.45f;
                camera.aspect = (float)tileWidth / tileHeight;
                camera.transform.position = new Vector3(0f, 1.10f, -10f);
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0.91f, 0.88f, 0.81f, 1f);
                camera.nearClipPlane = 0.1f; camera.farClipPlane = 30f;
                camera.allowHDR = false; camera.allowMSAA = false;
                camera.GetUniversalAdditionalCameraData().renderPostProcessing = false;
                var labelObject = new GameObject("Direction label", typeof(TextMesh));
                SceneManager.MoveGameObjectToScene(labelObject, preview);
                labelObject.transform.position = new Vector3(0f, -0.14f, -0.2f);
                var label = labelObject.GetComponent<TextMesh>();
                label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                label.GetComponent<MeshRenderer>().sharedMaterial = label.font.material;
                label.anchor = TextAnchor.MiddleCenter; label.alignment = TextAlignment.Center;
                label.fontSize = 40; label.characterSize = 0.065f;
                label.color = new Color(0.19f, 0.20f, 0.20f);
                target = new RenderTexture(tileWidth, tileHeight, 24, RenderTextureFormat.ARGB32);
                target.Create();
                tile = new Texture2D(tileWidth, tileHeight, TextureFormat.RGBA32, false);
                canvas = new Texture2D(tileWidth * columns, tileHeight * rows, TextureFormat.RGBA32, false);
                string[] names = {"DOWN", "DOWN-RIGHT", "RIGHT", "UP-RIGHT", "UP", "UP-LEFT", "LEFT", "DOWN-LEFT"};
                int[] directions = {0, 1, 2, 3, 4, 3, 2, 1};
                var request = new UniversalRenderPipeline.SingleCameraRequest {destination = target};
                for (int mode = 0; mode < 2; mode++)
                {
                    bool walking = mode == 1;
                    string modeName = walking ? "walk" : "idle";
                    for (int frame = 0; frame < frameCount; frame++)
                    {
                        float time = frame * 2.4f / frameCount;
                        var framePixels = new Color32[tileWidth * columns * tileHeight * rows];
                        for (int direction = 0; direction < 8; direction++)
                        {
                            rig.SetDirection(directions[direction], direction >= 5);
                            rig.SamplePose(time, walking);
                            label.text = names[direction];
                            RenderPipeline.SubmitRenderRequest(camera, request);
                            var previous = RenderTexture.active;
                            RenderTexture.active = target;
                            tile.ReadPixels(new Rect(0, 0, tileWidth, tileHeight), 0, 0, false);
                            tile.Apply(false);
                            RenderTexture.active = previous;
                            var colors = tile.GetPixels32();
                            int startX = direction % columns * tileWidth;
                            int startY = (rows - 1 - direction / columns) * tileHeight;
                            for (int y = 0; y < tileHeight; y++)
                                Array.Copy(colors, y * tileWidth, framePixels,
                                    (startY + y) * tileWidth * columns + startX, tileWidth);
                        }
                        canvas.SetPixels32(framePixels); canvas.Apply(false);
                        File.WriteAllBytes(Path.Combine(output, modeName + "_" + frame.ToString("D3") + ".png"), canvas.EncodeToPNG());
                        if (frame % 8 == 0) Debug.Log("[SootAnimation] Export " + modeName + ": " + (frame + 1) + "/" + frameCount);
                    }
                }
                File.WriteAllText(Path.Combine(output, "complete.txt"), "24 frames each; 10 fps; 8 directions; 2.4-second loops.");
                Debug.Log("[SootAnimation] Preview export complete: " + output);
            }
            finally
            {
                if (target) {target.Release(); UnityEngine.Object.DestroyImmediate(target);}
                if (tile) UnityEngine.Object.DestroyImmediate(tile);
                if (canvas) UnityEngine.Object.DestroyImmediate(canvas);
                EditorSceneManager.ClosePreviewScene(preview);
            }
        }
    }
}
