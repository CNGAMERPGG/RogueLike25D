using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace RogueLike25D.CraterArena.Editor
{
    public static class CraterArena001Builder
    {
        private const string Root = "Assets/Art/CraterArena001";
        private const string MeshRoot = Root + "/Meshes";
        private const string MaterialRoot = Root + "/Materials";
        private const string TextureRoot = Root + "/Textures";
        private const string PrefabRoot = Root + "/Prefabs";
        private const string BlenderModelPath = Root + "/Blender/CraterArena001_Concept_Map.fbx";
        private const string ScenePath = "Assets/Scenes/CraterArena001.unity";

        private static readonly Color Ink = new Color(0.105f, 0.075f, 0.055f, 1f);
        private static readonly Color Ground = new Color(0.58f, 0.55f, 0.47f, 1f);
        private static readonly Color GroundLight = new Color(0.68f, 0.65f, 0.56f, 1f);
        private static readonly Color GroundDark = new Color(0.50f, 0.45f, 0.36f, 1f);
        private static readonly Color Rock = new Color(0.34f, 0.36f, 0.34f, 1f);
        private static readonly Color RockLight = new Color(0.46f, 0.47f, 0.42f, 1f);
        private static readonly Color Bark = new Color(0.25f, 0.20f, 0.15f, 1f);
        private static readonly Color Grass = new Color(0.35f, 0.39f, 0.25f, 1f);
        private static readonly Color Boundary = new Color(0.22f, 0.27f, 0.19f, 1f);

        [MenuItem("RogueLike25D/Build Crater Arena 001")]
        public static void BuildCraterArena001()
        {
            EnsureFolders();
            AssetDatabase.SaveAssets();
            BuildTextures();
            BuildMaterials();
            BuildMeshes();
            BuildPrefabs();
            BuildScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Debug.Log("CRATER ARENA 001 build completed at " + ScenePath);
        }

        private static void EnsureFolders()
        {
            EnsureFolder("Assets/Art", "CraterArena001");
            EnsureFolder(Root, "Meshes");
            EnsureFolder(Root, "Materials");
            EnsureFolder(Root, "Textures");
            EnsureFolder(Root, "Prefabs");
        }

        private static void EnsureFolder(string parent, string child)
        {
            if (!AssetDatabase.IsValidFolder(parent + "/" + child))
                AssetDatabase.CreateFolder(parent, child);
        }

        private static void BuildTextures()
        {
            CreateTexture("CraterGround_HandPainted", Ground, 2201, 512);
            CreateTexture("CraterRock_HandPainted", Rock, 2202, 256);
            CreateTexture("CraterBark_HandPainted", Bark, 2203, 256);
            CreateTexture("CraterGrass_HandPainted", Grass, 2204, 128);
            CreateTexture("CraterStain", new Color(0.22f, 0.17f, 0.12f, 1f), 2205, 128);
            var conceptFloor = TextureRoot + "/CraterArena001_ConceptFloor.png";
            if (File.Exists(conceptFloor))
                AssetDatabase.ImportAsset(conceptFloor, ImportAssetOptions.ForceSynchronousImport);
        }

        private static void CreateTexture(string name, Color baseColor, int seed, int size)
        {
            string path = TextureRoot + "/" + name + ".png";
            if (File.Exists(path)) return;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false, false);
            texture.name = name;
            var random = new System.Random(seed);
            float phaseA = (float)random.NextDouble() * 10f;
            float phaseB = (float)random.NextDouble() * 10f;
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = x / (float)size;
                float v = y / (float)size;
                float n = Mathf.PerlinNoise(u * 7.2f + phaseA, v * 6.6f + phaseB);
                float blotch = Mathf.PerlinNoise(u * 2.2f + phaseB, v * 2.6f + phaseA);
                float value = Mathf.Lerp(0.82f, 1.16f, n) * Mathf.Lerp(0.92f, 1.08f, blotch);
                float fleck = (float)random.NextDouble() * 0.06f;
                pixels[y * size + x] = new Color(
                    Mathf.Clamp01(baseColor.r * value + fleck),
                    Mathf.Clamp01(baseColor.g * value + fleck),
                    Mathf.Clamp01(baseColor.b * value + fleck), 1f);
            }
            texture.SetPixels(pixels);
            texture.Apply(false, false);
            File.WriteAllBytes(path, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var imported = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (imported)
            {
                imported.wrapMode = TextureWrapMode.Repeat;
                imported.filterMode = FilterMode.Bilinear;
                EditorUtility.SetDirty(imported);
            }
        }

        private static void BuildMaterials()
        {
            CreateMaterial("CraterGround", Ground, "CraterGround_HandPainted");
            CreateMaterial("CraterGroundLight", GroundLight, "CraterGround_HandPainted");
            CreateMaterial("CraterGroundDark", GroundDark, "CraterGround_HandPainted");
            CreateMaterial("CraterRock", Rock, "CraterRock_HandPainted");
            CreateMaterial("CraterRockLight", RockLight, "CraterRock_HandPainted");
            CreateMaterial("CraterBark", Bark, "CraterBark_HandPainted");
            CreateMaterial("CraterGrass", Grass, "CraterGrass_HandPainted");
            CreateMaterial("CraterBush", new Color(0.29f, 0.34f, 0.25f, 1f), "CraterGrass_HandPainted");
            CreateMaterial("CraterBoundary", Boundary, "CraterGrass_HandPainted");
            CreateMaterial("CraterConceptFloor", Color.white, "CraterArena001_ConceptFloor");
            CreateMaterial("CraterInk", Ink, null);
            CreateMaterial("CraterStain", new Color(0.24f, 0.18f, 0.12f, 1f), null);
            CreateMaterial("CraterPlayer", new Color(0.67f, 0.43f, 0.30f, 1f), null);
            CreateMaterial("CraterPlayerInk", new Color(0.10f, 0.07f, 0.06f, 1f), null);
        }

        private static Material CreateMaterial(string name, Color color, string textureName)
        {
            string path = MaterialRoot + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                material = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(material, path);
            }
            else
            {
                var shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                if (shader) material.shader = shader;
            }
            material.color = color;
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.05f);
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0f);
            if (!string.IsNullOrEmpty(textureName))
            {
                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(TextureRoot + "/" + textureName + ".png");
                if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", texture);
                else if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", texture);
            }
            else
            {
                if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", null);
                if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", null);
            }
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void BuildMeshes()
        {
            CreateMeshAsset("CraterGround_24m", CreateArenaMesh(12f, 0.62f, 16, 4201));
            CreateMeshAsset("CraterRock_A", CreateRockMesh(1.35f, 1.20f, 1.10f, 7, 4202));
            CreateMeshAsset("CraterRock_B", CreateRockMesh(1.75f, 1.45f, 1.30f, 8, 4203));
            CreateMeshAsset("CraterRock_C", CreateRockMesh(2.20f, 1.85f, 1.60f, 9, 4204));
            CreateMeshAsset("CraterRock_D", CreateRockMesh(2.90f, 2.15f, 1.90f, 10, 4205));
            CreateMeshAsset("CraterStump", CreateStumpMesh(1.00f, 1.15f, 9, 4206));
            CreateMeshAsset("CraterRoot", CreateRootMesh(4207));
            CreateMeshAsset("CraterGrassTuft", CreateGrassMesh(4208));
            CreateMeshAsset("CraterBush", CreateBushMesh(4209));
            CreateMeshAsset("CraterPatch", CreatePatchMesh(1.0f, 0.8f, 9, 4210));
            CreateMeshAsset("CraterCrack", CreateCrackMesh(4211));
        }

        private static void CreateMeshAsset(string name, Mesh mesh)
        {
            string path = MeshRoot + "/" + name + ".asset";
            var old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (old) AssetDatabase.DeleteAsset(path);
            mesh.name = name;
            AssetDatabase.CreateAsset(mesh, path);
        }

        private static void BuildPrefabs()
        {
            CreateVisualPrefab("CraterGround", "CraterGround_24m", "CraterGround", null, true, false);
            CreateVisualPrefab("CraterRock_A", "CraterRock_A", "CraterRock", "CraterInk", true, true);
            CreateVisualPrefab("CraterRock_B", "CraterRock_B", "CraterRockLight", "CraterInk", true, true);
            CreateVisualPrefab("CraterRock_C", "CraterRock_C", "CraterRock", "CraterInk", true, true);
            CreateVisualPrefab("CraterRock_D", "CraterRock_D", "CraterRockLight", "CraterInk", true, true);
            CreateVisualPrefab("CraterStump", "CraterStump", "CraterBark", "CraterInk", true, true);
            CreateVisualPrefab("CraterRoot", "CraterRoot", "CraterBark", "CraterInk", true, false);
            CreateVisualPrefab("CraterGrassTuft", "CraterGrassTuft", "CraterGrass", "CraterInk", false, false);
            CreateVisualPrefab("CraterBush", "CraterBush", "CraterBush", "CraterInk", true, false);
        }

        private static void CreateVisualPrefab(string prefabName, string meshName, string materialName, string outlineName, bool collider, bool outline)
        {
            string path = PrefabRoot + "/" + prefabName + ".prefab";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(MeshRoot + "/" + meshName + ".asset");
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialRoot + "/" + materialName + ".mat");
            var go = new GameObject(prefabName);
            if (outline && !string.IsNullOrEmpty(outlineName))
            {
                var back = new GameObject("Ink outline");
                back.transform.SetParent(go.transform, false);
                back.transform.localScale = Vector3.one * 1.045f;
                back.AddComponent<MeshFilter>().sharedMesh = mesh;
                back.AddComponent<MeshRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(MaterialRoot + "/" + outlineName + ".mat");
            }
            var body = new GameObject("Hand painted body");
            body.transform.SetParent(go.transform, false);
            body.AddComponent<MeshFilter>().sharedMesh = mesh;
            body.AddComponent<MeshRenderer>().sharedMaterial = material;
            if (collider)
            {
                var meshCollider = go.AddComponent<MeshCollider>();
                meshCollider.sharedMesh = mesh;
                meshCollider.convex = false;
            }
            PrefabUtility.SaveAsPrefabAsset(go, path);
            UnityEngine.Object.DestroyImmediate(go);
        }

        private static void BuildScene()
        {
            if (File.Exists(ScenePath)) AssetDatabase.DeleteAsset(ScenePath);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.34f, 0.36f, 0.31f);
            RenderSettings.ambientEquatorColor = new Color(0.22f, 0.23f, 0.20f);
            RenderSettings.ambientGroundColor = new Color(0.08f, 0.075f, 0.06f);
            RenderSettings.ambientIntensity = 0.9f;

            var arena = new GameObject("CRATER ARENA 001 - Wild Meteor Crater");
            arena.AddComponent<CraterArenaMarker>();
            var blenderModel = AssetDatabase.LoadAssetAtPath<GameObject>(BlenderModelPath);
            if (blenderModel)
            {
                var imported = PrefabUtility.InstantiatePrefab(blenderModel, arena.transform) as GameObject;
                imported.name = "Blender imported CRATER ARENA 001";
                imported.transform.localPosition = Vector3.zero;
                imported.transform.localRotation = Quaternion.identity;
                imported.transform.localScale = new Vector3(0.95f, 1f, 1.45f);
                ApplyBlenderMaterials(imported);
                AddBlenderColliders(imported);
                HideConceptModelRenderers(imported);
                CreateConceptBoundaryAccent(arena.transform);
                CreateUnityVegetation(arena.transform);
                CreatePlayableArea(arena.transform);
                CreateConceptFloorOverlay(arena.transform);
            }
            else
            {
                var groundPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabRoot + "/CraterGround.prefab");
                var ground = PrefabUtility.InstantiatePrefab(groundPrefab, arena.transform) as GameObject;
                ground.name = "Ground - irregular 24m crater floor";
                ground.transform.localPosition = Vector3.zero;
                CreateGroundPatches(arena.transform);
                CreateCracksAndStains(arena.transform);
                PlaceEnvironment(arena.transform);
            }
            CreatePlayerAndCamera(arena.transform);
            CreateLighting(arena.transform);

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        private static void AddBlenderColliders(GameObject root)
        {
            foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!filter.sharedMesh) continue;
                var size = filter.sharedMesh.bounds.size;
                var name = filter.name.ToLowerInvariant();
                bool terrain = name.Contains("ground") || name.Contains("rock") || name.Contains("boulder") || name.Contains("cliff") || name.Contains("meteor") || name.Contains("stump") || name.Contains("rim debris");
                if (!terrain && size.y < 0.45f) continue;
                if (filter.GetComponent<MeshCollider>()) continue;
                var collider = filter.gameObject.AddComponent<MeshCollider>();
                collider.sharedMesh = filter.sharedMesh;
                collider.convex = false;
            }
        }

        private static void ApplyBlenderMaterials(GameObject root)
        {
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                var name = renderer.gameObject.name.ToLowerInvariant();
                Material primary;
                if (name.Contains("cliff face")) primary = LoadMaterial("CraterGroundDark");
                else if (name.Contains("cliff top")) primary = LoadMaterial("CraterGroundLight");
                else if (name.Contains("ground color patch")) primary = LoadMaterial("CraterGround");
                else if (name.Contains("ground color block")) primary = LoadMaterial("CraterGroundLight");
                else if (name.Contains("ground")) primary = LoadMaterial("CraterGround");
                else if (name.Contains("meteor")) primary = LoadMaterial("CraterRock");
                else if (name.Contains("mud stain") || name.Contains("impact center")) primary = LoadMaterial("CraterStain");
                else if (name.Contains("crack")) primary = LoadMaterial("CraterInk");
                else if (name.Contains("rock") || name.Contains("boulder") || name.Contains("rim debris")) primary = LoadMaterial(name.EndsWith("02") || name.EndsWith("04") || name.EndsWith("06") || name.EndsWith("08") || name.EndsWith("10") || name.EndsWith("12") ? "CraterRockLight" : "CraterRock");
                else if (name.Contains("tree") || name.Contains("bark")) primary = LoadMaterial("CraterBark");
                else if (name.Contains("stump") || name.Contains("root")) primary = LoadMaterial("CraterBark");
                else if (name.Contains("grass")) primary = LoadMaterial("CraterGrass");
                else if (name.Contains("bush")) primary = LoadMaterial("CraterBush");
                else primary = LoadMaterial("CraterGround");
                if (!primary) continue;
                var materials = renderer.sharedMaterials;
                if (materials == null || materials.Length == 0) materials = new Material[1];
                for (var i = 0; i < materials.Length; i++) materials[i] = primary;
                renderer.sharedMaterials = materials;
                if (name.Contains("ground") && !name.Contains("color block"))
                {
                    var filter = renderer.GetComponent<MeshFilter>();
                    var subMeshCount = filter && filter.sharedMesh ? filter.sharedMesh.subMeshCount : 1;
                    if (subMeshCount > 1)
                        renderer.sharedMaterials = new[] { LoadMaterial("CraterGround"), LoadMaterial("CraterGroundDark") };
                }
            }
        }

        private static void CreateCraterRimAccent(Transform parent)
        {
            if (parent.Find("Unity crater rim color accent")) return;
            const int segments = 24;
            const float innerRadius = 6.85f;
            const float outerRadius = 7.55f;
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            for (var i = 0; i < segments; i++)
            {
                var angle = (i / (float)segments) * Mathf.PI * 2f;
                var jitter = 1f + ((i % 3) - 1) * 0.035f;
                vertices.Add(new Vector3(Mathf.Cos(angle) * innerRadius * jitter, 0.28f, Mathf.Sin(angle) * innerRadius * jitter));
                vertices.Add(new Vector3(Mathf.Cos(angle) * outerRadius * jitter, 0.28f, Mathf.Sin(angle) * outerRadius * jitter));
            }
            for (var i = 0; i < segments; i++)
            {
                var next = (i + 1) % segments;
                triangles.Add(i * 2);
                triangles.Add(next * 2);
                triangles.Add(next * 2 + 1);
                triangles.Add(i * 2);
                triangles.Add(next * 2 + 1);
                triangles.Add(i * 2 + 1);
            }
            var mesh = new Mesh { name = "UnityCraterRimAccentMesh" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var accent = new GameObject("Unity crater rim color accent");
            accent.transform.SetParent(parent, false);
            accent.AddComponent<MeshFilter>().sharedMesh = mesh;
            accent.AddComponent<MeshRenderer>().sharedMaterial = LoadMaterial("CraterGroundDark");
        }

        private static void CreateConceptBoundaryAccent(Transform parent)
        {
            if (parent.Find("Unity crater rim color accent"))
                UnityEngine.Object.DestroyImmediate(parent.Find("Unity crater rim color accent").gameObject);
        }

        private static void CreateUnityVegetation(Transform parent)
        {
            var grass = LoadPrefab("CraterGrassTuft");
            var bush = LoadPrefab("CraterBush");
            if (!grass || !bush) return;

            var clusterRoot = new GameObject("Unity vegetation clusters");
            clusterRoot.transform.SetParent(parent, false);
            var random = new System.Random(5127);
            for (var i = 0; i < 30; i++)
            {
                var angle = i * 2.399963f + 0.18f;
                var radius = 8.75f + (float)random.NextDouble() * 1.55f;
                var item = PrefabUtility.InstantiatePrefab(grass, clusterRoot.transform) as GameObject;
                item.name = "Unity dry grass cluster " + (i + 1).ToString("00");
                item.transform.localPosition = new Vector3(Mathf.Cos(angle) * radius, 0.02f, Mathf.Sin(angle) * radius);
                item.transform.localRotation = Quaternion.Euler(0f, (float)random.NextDouble() * 360f, 0f);
                var scale = 0.72f + (float)random.NextDouble() * 0.48f;
                item.transform.localScale = new Vector3(scale, scale * (0.85f + (float)random.NextDouble() * 0.35f), scale);
            }

            var bushes = new[]
            {
                new Vector3(-9.6f, 0.02f, 4.8f), new Vector3(-8.8f, 0.02f, -6.4f),
                new Vector3(9.4f, 0.02f, 5.8f), new Vector3(8.9f, 0.02f, -6.7f),
                new Vector3(-3.7f, 0.02f, 10.0f), new Vector3(3.6f, 0.02f, -10.0f)
            };
            for (var i = 0; i < bushes.Length; i++)
            {
                var item = PrefabUtility.InstantiatePrefab(bush, clusterRoot.transform) as GameObject;
                item.name = "Unity thorn bush " + (i + 1).ToString("00");
                item.transform.localPosition = bushes[i];
                item.transform.localRotation = Quaternion.Euler(0f, i * 47f, 0f);
                item.transform.localScale = Vector3.one * (0.82f + (i % 3) * 0.14f);
            }
            foreach (var renderer in clusterRoot.GetComponentsInChildren<Renderer>(true))
                renderer.enabled = false;
        }

        private static void CreatePlayableArea(Transform parent)
        {
            if (parent.Find("Playable area boundary")) return;
            var area = new GameObject("Playable area boundary");
            area.transform.SetParent(parent, false);
            var bounds = area.AddComponent<CraterPlayableArea>();
            bounds.OuterRadius = 10.55f;
            bounds.Center = Vector3.zero;
            bounds.HalfExtents = new Vector2(11.3f, 6.15f);
        }

        private static void CreateConceptFloorOverlay(Transform parent)
        {
            if (parent.Find("Concept art floor detail")) return;
            var floor = new GameObject("Concept art floor detail");
            floor.transform.SetParent(parent, false);
            floor.transform.localPosition = new Vector3(0f, 0.20f, 0f);
            var mesh = new Mesh { name = "ConceptFloorOverlayMesh" };
            mesh.SetVertices(new[]
            {
                new Vector3(-12f, 0f, -6.7f), new Vector3(12f, 0f, -6.7f),
                new Vector3(12f, 0f, 6.7f), new Vector3(-12f, 0f, 6.7f)
            });
            mesh.SetUVs(0, new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f) });
            mesh.SetTriangles(new[] { 0, 2, 1, 0, 3, 2 }, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            floor.AddComponent<MeshFilter>().sharedMesh = mesh;
            floor.AddComponent<MeshRenderer>().sharedMaterial = LoadMaterial("CraterConceptFloor");
        }

        private static void HideConceptModelRenderers(GameObject imported)
        {
            foreach (var renderer in imported.GetComponentsInChildren<Renderer>(true))
                renderer.enabled = false;
        }

        private static Mesh CreateAnnulusMesh(string name, float innerRadius, float outerRadius, int segments, float height)
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            for (var i = 0; i < segments; i++)
            {
                var angle = i / (float)segments * Mathf.PI * 2f;
                var jitter = 1f + ((i % 5) - 2) * 0.012f;
                vertices.Add(new Vector3(Mathf.Cos(angle) * innerRadius * jitter, height, Mathf.Sin(angle) * innerRadius * jitter));
                vertices.Add(new Vector3(Mathf.Cos(angle) * outerRadius * jitter, height, Mathf.Sin(angle) * outerRadius * jitter));
            }
            for (var i = 0; i < segments; i++)
            {
                var next = (i + 1) % segments;
                triangles.Add(i * 2); triangles.Add(next * 2); triangles.Add(next * 2 + 1);
                triangles.Add(i * 2); triangles.Add(next * 2 + 1); triangles.Add(i * 2 + 1);
            }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Material LoadMaterial(string name)
        {
            return AssetDatabase.LoadAssetAtPath<Material>(MaterialRoot + "/" + name + ".mat");
        }

        private static void AddInkOutline(GameObject parent, Mesh mesh)
        {
            if (!mesh || parent.transform.Find("Ink outline")) return;
            var outline = new GameObject("Ink outline");
            outline.transform.SetParent(parent.transform, false);
            outline.transform.localScale = Vector3.one * 1.045f;
            outline.AddComponent<MeshFilter>().sharedMesh = mesh;
            outline.AddComponent<MeshRenderer>().sharedMaterial = LoadMaterial("CraterInk");
        }

        private static void CreateGroundPatches(Transform parent)
        {
            var patchMesh = AssetDatabase.LoadAssetAtPath<Mesh>(MeshRoot + "/CraterPatch.asset");
            var mats = new[] { "CraterGroundLight", "CraterGroundDark", "CraterStain" };
            var data = new[]
            {
                new Vector3(-5.6f, 0.018f, 5.0f), new Vector3(-1.5f, 0.025f, 6.1f), new Vector3(3.2f, 0.02f, 4.8f),
                new Vector3(-7.0f, 0.02f, 1.2f), new Vector3(5.9f, 0.02f, 1.2f), new Vector3(-4.6f, 0.02f, -4.0f),
                new Vector3(1.4f, 0.022f, -5.7f), new Vector3(6.1f, 0.02f, -4.4f), new Vector3(0.2f, 0.03f, 2.5f)
            };
            for (int i = 0; i < data.Length; i++)
            {
                var go = new GameObject("Ground color block " + (i + 1).ToString("00"));
                go.transform.SetParent(parent, false);
                go.transform.localPosition = data[i];
                go.transform.localRotation = Quaternion.Euler(0f, (i * 37) % 180, 0f);
                go.transform.localScale = Vector3.one * (i == 8 ? 1.2f : 1f + (i % 3) * 0.24f);
                go.AddComponent<MeshFilter>().sharedMesh = patchMesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(MaterialRoot + "/" + mats[i % mats.Length] + ".mat");
            }
        }

        private static void CreateCracksAndStains(Transform parent)
        {
            var crackMesh = AssetDatabase.LoadAssetAtPath<Mesh>(MeshRoot + "/CraterCrack.asset");
            var stain = AssetDatabase.LoadAssetAtPath<Material>(MaterialRoot + "/CraterStain.mat");
            var crackMaterial = AssetDatabase.LoadAssetAtPath<Material>(MaterialRoot + "/CraterInk.mat");
            for (int i = 0; i < 7; i++)
            {
                var crack = new GameObject("Hand painted crack " + (i + 1).ToString("00"));
                crack.transform.SetParent(parent, false);
                crack.transform.localPosition = new Vector3(-7.2f + i * 2.35f, 0.045f, -1.7f + Mathf.Sin(i * 1.7f) * 4.2f);
                crack.transform.localRotation = Quaternion.Euler(0f, -24f + i * 31f, 0f);
                crack.transform.localScale = Vector3.one * (0.75f + (i % 3) * 0.22f);
                crack.AddComponent<MeshFilter>().sharedMesh = crackMesh;
                crack.AddComponent<MeshRenderer>().sharedMaterial = crackMaterial;
            }
            for (int i = 0; i < 8; i++)
            {
                var spot = new GameObject("Mud stain " + (i + 1).ToString("00"));
                spot.transform.SetParent(parent, false);
                spot.transform.localPosition = new Vector3(-8f + (i * 2.15f) % 15f, 0.04f, -8.5f + (i * 3.17f) % 15f);
                spot.transform.localRotation = Quaternion.Euler(0f, i * 29f, 0f);
                spot.transform.localScale = new Vector3(0.8f + (i % 3) * 0.3f, 1f, 0.55f + (i % 2) * 0.35f);
                spot.AddComponent<MeshFilter>().sharedMesh = crackMesh;
                spot.AddComponent<MeshRenderer>().sharedMaterial = stain;
            }
        }

        private static void PlaceEnvironment(Transform parent)
        {
            var rockA = LoadPrefab("CraterRock_A");
            var rockB = LoadPrefab("CraterRock_B");
            var rockC = LoadPrefab("CraterRock_C");
            var rockD = LoadPrefab("CraterRock_D");
            var stump = LoadPrefab("CraterStump");
            var root = LoadPrefab("CraterRoot");
            var grass = LoadPrefab("CraterGrassTuft");
            var bush = LoadPrefab("CraterBush");

            var perimeter = new[]
            {
                new Vector3(-10.1f, 0f, 9.4f), new Vector3(-5.5f, 0f, 10.7f), new Vector3(0.7f, 0f, 10.5f),
                new Vector3(7.0f, 0f, 10.4f), new Vector3(10.3f, 0f, 7.2f), new Vector3(10.2f, 0f, 1.7f),
                new Vector3(10.6f, 0f, -5.0f), new Vector3(6.2f, 0f, -10.4f), new Vector3(0.5f, 0f, -10.6f),
                new Vector3(-5.2f, 0f, -10.3f), new Vector3(-10.6f, 0f, -7.0f), new Vector3(-10.4f, 0f, -1.1f)
            };
            GameObject[] rocks = { rockA, rockB, rockC, rockD };
            for (int i = 0; i < perimeter.Length; i++)
            {
                var item = PrefabUtility.InstantiatePrefab(rocks[i % rocks.Length], parent) as GameObject;
                item.name = "Perimeter rock " + (i + 1).ToString("00");
                item.transform.localPosition = perimeter[i];
                item.transform.localRotation = Quaternion.Euler(0f, 21f * i, 0f);
                item.transform.localScale = Vector3.one * (0.72f + (i % 4) * 0.15f);
            }
            var middleRocks = new[] { new Vector3(-6.2f, 0f, 3.8f), new Vector3(5.0f, 0f, 4.3f), new Vector3(-5.6f, 0f, -3.0f), new Vector3(6.2f, 0f, -2.4f) };
            for (int i = 0; i < middleRocks.Length; i++)
            {
                var item = PrefabUtility.InstantiatePrefab(i % 2 == 0 ? rockA : rockB, parent) as GameObject;
                item.name = "Middle rock " + (i + 1).ToString("00");
                item.transform.localPosition = middleRocks[i];
                item.transform.localRotation = Quaternion.Euler(0f, 33f * i, 0f);
                item.transform.localScale = Vector3.one * 0.72f;
            }
            var stumpPositions = new[] { new Vector3(-9.0f, 0f, 5.7f), new Vector3(8.4f, 0f, 5.4f), new Vector3(-7.7f, 0f, -8.4f), new Vector3(8.2f, 0f, -8.4f) };
            for (int i = 0; i < stumpPositions.Length; i++)
            {
                var item = PrefabUtility.InstantiatePrefab(stump, parent) as GameObject;
                item.name = "Broken stump " + (i + 1).ToString("00");
                item.transform.localPosition = stumpPositions[i];
                item.transform.localRotation = Quaternion.Euler(0f, i * 77f, 0f);
                item.transform.localScale = Vector3.one * (0.82f + i * 0.08f);
            }
            var roots = new[] { new Vector3(-8.1f, 0f, 7.8f), new Vector3(8.0f, 0f, 7.8f), new Vector3(-8.5f, 0f, -5.2f), new Vector3(7.4f, 0f, -6.2f) };
            for (int i = 0; i < roots.Length; i++)
            {
                var item = PrefabUtility.InstantiatePrefab(root, parent) as GameObject;
                item.name = "Exposed root " + (i + 1).ToString("00");
                item.transform.localPosition = roots[i];
                item.transform.localRotation = Quaternion.Euler(0f, i * 91f, 0f);
                item.transform.localScale = Vector3.one * 0.95f;
            }
            for (int i = 0; i < 24; i++)
            {
                float angle = i * 2.399963f;
                float radius = 7.4f + (i % 5) * 0.7f;
                var item = PrefabUtility.InstantiatePrefab(grass, parent) as GameObject;
                item.name = "Dry grass " + (i + 1).ToString("00");
                item.transform.localPosition = new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
                item.transform.localRotation = Quaternion.Euler(0f, angle * Mathf.Rad2Deg, 0f);
                item.transform.localScale = Vector3.one * (0.75f + (i % 4) * 0.13f);
            }
            var bushes = new[] { new Vector3(-9.0f, 0f, 1.6f), new Vector3(9.1f, 0f, -1.6f), new Vector3(-3.3f, 0f, 9.1f), new Vector3(3.2f, 0f, -9.0f), new Vector3(8.7f, 0f, 8.7f) };
            for (int i = 0; i < bushes.Length; i++)
            {
                var item = PrefabUtility.InstantiatePrefab(bush, parent) as GameObject;
                item.name = "Dry thorn bush " + (i + 1).ToString("00");
                item.transform.localPosition = bushes[i];
                item.transform.localRotation = Quaternion.Euler(0f, i * 48f, 0f);
                item.transform.localScale = Vector3.one * (0.8f + (i % 2) * 0.18f);
            }
        }

        private static GameObject LoadPrefab(string name) => AssetDatabase.LoadAssetAtPath<GameObject>(PrefabRoot + "/" + name + ".prefab");

        private static void CreatePlayerAndCamera(Transform parent)
        {
            var player = new GameObject("Player Placeholder - 1.7m");
            player.transform.SetParent(parent, false);
            player.transform.localPosition = new Vector3(0f, 0.05f, -0.8f);
            var controller = player.AddComponent<CharacterController>();
            controller.height = 1.7f;
            controller.radius = 0.32f;
            controller.center = new Vector3(0f, 0.85f, 0f);
            controller.stepOffset = 0.25f;
            controller.slopeLimit = 45f;
            player.AddComponent<PlayerMovement>();
            var movement = player.GetComponent<PlayerMovement>();
            movement.PlayableRadius = 10.55f;
            movement.PlayableHalfExtents = new Vector2(11.3f, 6.15f);

            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Low poly placeholder body";
            body.transform.SetParent(player.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.88f, 0f);
            body.transform.localScale = new Vector3(0.52f, 0.78f, 0.52f);
            UnityEngine.Object.DestroyImmediate(body.GetComponent<Collider>());
            body.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(MaterialRoot + "/CraterPlayer.mat");
            var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            head.name = "Placeholder head";
            head.transform.SetParent(player.transform, false);
            head.transform.localPosition = new Vector3(0f, 1.66f, 0f);
            head.transform.localScale = Vector3.one * 0.42f;
            UnityEngine.Object.DestroyImmediate(head.GetComponent<Collider>());
            head.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(MaterialRoot + "/CraterPlayer.mat");

            var cameraObject = new GameObject("Crater Arena Camera");
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = new Vector3(0f, 20f, 0f);
            cameraObject.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            var camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 6.85f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 100f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.16f, 0.18f, 0.15f, 1f);
            cameraObject.AddComponent<AudioListener>();
            var follow = cameraObject.AddComponent<CameraFollow>();
            follow.Target = player.transform;
            follow.Offset = new Vector3(0f, 20f, 0f);
            follow.Pitch = 90f;
            follow.OrthographicSize = 6.85f;
            follow.ArenaHalfExtents = new Vector2(12f, 6.7f);
        }

        private static void CreateLighting(Transform parent)
        {
            var lightObject = new GameObject("Warm overcast key light");
            lightObject.transform.SetParent(parent, false);
            lightObject.transform.rotation = Quaternion.Euler(48f, -32f, 0f);
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(0.96f, 0.98f, 1f);
            light.intensity = 1.1f;
            light.shadows = LightShadows.Soft;
            light.shadowStrength = 0.72f;

            var fillObject = new GameObject("Cool ambient fill");
            fillObject.transform.SetParent(parent, false);
            var fill = fillObject.AddComponent<Light>();
            fill.type = LightType.Point;
            fill.color = new Color(0.62f, 0.68f, 0.76f);
            fill.intensity = 0.35f;
            fill.range = 18f;
            fill.transform.localPosition = new Vector3(0f, 5f, 1f);
        }

        private static Mesh CreateArenaMesh(float radius, float depth, int sides, int seed)
        {
            var random = new System.Random(seed);
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            for (int i = 0; i < sides; i++)
            {
                float a = i / (float)sides * Mathf.PI * 2f;
                float r = radius * (0.88f + (float)random.NextDouble() * 0.14f);
                vertices.Add(new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r));
                uvs.Add(new Vector2(Mathf.Cos(a) * 0.5f + 0.5f, Mathf.Sin(a) * 0.5f + 0.5f));
            }
            for (int i = 0; i < sides; i++)
            {
                float a = i / (float)sides * Mathf.PI * 2f;
                float r = radius * (0.88f + (float)random.NextDouble() * 0.14f);
                vertices.Add(new Vector3(Mathf.Cos(a) * r, -depth, Mathf.Sin(a) * r));
                uvs.Add(new Vector2(Mathf.Cos(a) * 0.5f + 0.5f, Mathf.Sin(a) * 0.5f + 0.5f));
            }
            int topCenter = vertices.Count; vertices.Add(Vector3.zero); uvs.Add(new Vector2(0.5f, 0.5f));
            int bottomCenter = vertices.Count; vertices.Add(new Vector3(0f, -depth, 0f)); uvs.Add(new Vector2(0.5f, 0.5f));
            var triangles = new List<int>();
            for (int i = 0; i < sides; i++)
            {
                int next = (i + 1) % sides;
                triangles.Add(topCenter); triangles.Add(i); triangles.Add(next);
                triangles.Add(bottomCenter); triangles.Add(sides + next); triangles.Add(sides + i);
                triangles.Add(i); triangles.Add(sides + i); triangles.Add(sides + next);
                triangles.Add(i); triangles.Add(sides + next); triangles.Add(next);
            }
            return FinishMesh(vertices, triangles, uvs);
        }

        private static Mesh CreateRockMesh(float width, float height, float depth, int sides, int seed)
        {
            var random = new System.Random(seed);
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            for (int ring = 0; ring < 3; ring++)
            {
                float y = ring == 0 ? 0f : ring == 1 ? height * 0.50f : height;
                for (int i = 0; i < sides; i++)
                {
                    float angle = i / (float)sides * Mathf.PI * 2f;
                    float variation = 0.76f + (float)random.NextDouble() * 0.35f;
                    float ringScale = ring == 1 ? 0.88f : ring == 2 ? 0.56f + (float)random.NextDouble() * 0.25f : 1f;
                    vertices.Add(new Vector3(Mathf.Cos(angle) * width * variation * ringScale, y, Mathf.Sin(angle) * depth * variation * ringScale));
                    uvs.Add(new Vector2(i / (float)sides, ring / 2f));
                }
            }
            int top = vertices.Count; vertices.Add(new Vector3(0f, height * 1.04f, 0f)); uvs.Add(new Vector2(.5f, 1f));
            int bottom = vertices.Count; vertices.Add(Vector3.zero); uvs.Add(new Vector2(.5f, 0f));
            var triangles = new List<int>();
            for (int i = 0; i < sides; i++)
            {
                int n = (i + 1) % sides;
                triangles.Add(bottom); triangles.Add(n); triangles.Add(i);
                for (int ring = 0; ring < 2; ring++)
                {
                    int a = ring * sides + i, b = ring * sides + n, c = (ring + 1) * sides + i, d = (ring + 1) * sides + n;
                    triangles.Add(a); triangles.Add(c); triangles.Add(d);
                    triangles.Add(a); triangles.Add(d); triangles.Add(b);
                }
                triangles.Add(top); triangles.Add(2 * sides + i); triangles.Add(2 * sides + n);
            }
            return FinishMesh(vertices, triangles, uvs);
        }

        private static Mesh CreateStumpMesh(float radius, float height, int sides, int seed)
        {
            var random = new System.Random(seed);
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            for (int i = 0; i < sides; i++)
            {
                float a = i / (float)sides * Mathf.PI * 2f;
                float r = radius * (0.85f + (float)random.NextDouble() * 0.25f);
                vertices.Add(new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r)); uvs.Add(new Vector2(i / (float)sides, 0f));
            }
            for (int i = 0; i < sides; i++)
            {
                float a = i / (float)sides * Mathf.PI * 2f;
                float r = radius * (0.72f + (float)random.NextDouble() * 0.25f);
                float y = height * (0.82f + (float)random.NextDouble() * 0.24f);
                vertices.Add(new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r)); uvs.Add(new Vector2(i / (float)sides, 1f));
            }
            int top = vertices.Count; vertices.Add(new Vector3(0f, height, 0f)); uvs.Add(new Vector2(.5f, 1f));
            int bottom = vertices.Count; vertices.Add(Vector3.zero); uvs.Add(new Vector2(.5f, 0f));
            var triangles = new List<int>();
            for (int i = 0; i < sides; i++)
            {
                int n = (i + 1) % sides;
                triangles.Add(bottom); triangles.Add(n); triangles.Add(i);
                triangles.Add(i); triangles.Add(sides + i); triangles.Add(sides + n);
                triangles.Add(i); triangles.Add(sides + n); triangles.Add(n);
                triangles.Add(top); triangles.Add(sides + i); triangles.Add(sides + n);
            }
            return FinishMesh(vertices, triangles, uvs);
        }

        private static Mesh CreateRootMesh(int seed)
        {
            var random = new System.Random(seed);
            var centers = new[] { new Vector3(-1.5f, 0.14f, 0f), new Vector3(-0.6f, 0.25f, 0.12f), new Vector3(0.35f, 0.17f, -0.05f), new Vector3(1.25f, 0.08f, 0.15f) };
            int sides = 6;
            var vertices = new List<Vector3>(); var uvs = new List<Vector2>(); var triangles = new List<int>();
            for (int p = 0; p < centers.Length; p++)
            {
                Vector3 tangent = p == centers.Length - 1 ? centers[p] - centers[p - 1] : centers[p + 1] - centers[p];
                tangent.Normalize();
                Vector3 side = Vector3.Cross(Vector3.up, tangent).normalized;
                float radius = Mathf.Lerp(0.28f, 0.08f, p / (float)(centers.Length - 1));
                for (int i = 0; i < sides; i++)
                {
                    float a = i / (float)sides * Mathf.PI * 2f;
                    vertices.Add(centers[p] + (Vector3.up * Mathf.Cos(a) + side * Mathf.Sin(a)) * radius * (0.9f + (float)random.NextDouble() * .2f));
                    uvs.Add(new Vector2(i / (float)sides, p / (float)(centers.Length - 1)));
                }
            }
            for (int p = 0; p < centers.Length - 1; p++)
            for (int i = 0; i < sides; i++)
            {
                int n = (i + 1) % sides; int a = p * sides + i, b = p * sides + n, c = (p + 1) * sides + i, d = (p + 1) * sides + n;
                triangles.Add(a); triangles.Add(c); triangles.Add(d); triangles.Add(a); triangles.Add(d); triangles.Add(b);
            }
            return FinishMesh(vertices, triangles, uvs);
        }

        private static Mesh CreateGrassMesh(int seed)
        {
            var random = new System.Random(seed);
            var vertices = new List<Vector3>(); var uvs = new List<Vector2>(); var triangles = new List<int>();
            for (int i = 0; i < 6; i++)
            {
                float angle = i / 6f * Mathf.PI * 2f;
                float x = Mathf.Cos(angle) * (float)random.NextDouble() * 0.22f;
                float z = Mathf.Sin(angle) * (float)random.NextDouble() * 0.22f;
                float width = 0.08f + (float)random.NextDouble() * 0.08f;
                float height = 0.65f + (float)random.NextDouble() * 0.6f;
                Vector3 side = new Vector3(-Mathf.Sin(angle), 0f, Mathf.Cos(angle)) * width;
                Vector3 basePoint = new Vector3(x, 0f, z);
                Vector3 mid = basePoint + Vector3.up * height * 0.48f + new Vector3(Mathf.Cos(angle) * .08f, 0f, Mathf.Sin(angle) * .08f);
                Vector3 tip = basePoint + Vector3.up * height + new Vector3(Mathf.Cos(angle) * .17f, 0f, Mathf.Sin(angle) * .17f);
                int start = vertices.Count;
                vertices.Add(basePoint - side); vertices.Add(mid - side * .35f); vertices.Add(tip); vertices.Add(mid + side * .35f); vertices.Add(basePoint + side);
                for (int v = 0; v < 5; v++) uvs.Add(new Vector2(v / 4f, v / 4f));
                triangles.Add(start); triangles.Add(start + 1); triangles.Add(start + 2); triangles.Add(start + 2); triangles.Add(start + 3); triangles.Add(start + 4);
                triangles.Add(start + 4); triangles.Add(start + 3); triangles.Add(start + 2); triangles.Add(start + 2); triangles.Add(start + 1); triangles.Add(start);
            }
            return FinishMesh(vertices, triangles, uvs);
        }

        private static Mesh CreateBushMesh(int seed)
        {
            var vertices = new List<Vector3>(); var uvs = new List<Vector2>(); var triangles = new List<int>();
            AppendLobe(vertices, uvs, triangles, new Vector3(-0.42f, .45f, 0f), new Vector3(.58f, .58f, .55f), 7, seed + 1);
            AppendLobe(vertices, uvs, triangles, new Vector3(.25f, .52f, .08f), new Vector3(.72f, .7f, .62f), 8, seed + 2);
            AppendLobe(vertices, uvs, triangles, new Vector3(.72f, .33f, -.18f), new Vector3(.45f, .43f, .42f), 7, seed + 3);
            return FinishMesh(vertices, triangles, uvs);
        }

        private static void AppendLobe(List<Vector3> vertices, List<Vector2> uvs, List<int> triangles, Vector3 center, Vector3 scale, int sides, int seed)
        {
            var random = new System.Random(seed); int start = vertices.Count; int rings = 3;
            for (int ring = 0; ring < rings; ring++)
            {
                float v = ring / (float)(rings - 1); float y = Mathf.Lerp(-1f, 1f, v);
                float radius = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y));
                for (int i = 0; i < sides; i++)
                {
                    float a = i / (float)sides * Mathf.PI * 2f;
                    float jitter = 0.87f + (float)random.NextDouble() * .22f;
                    vertices.Add(center + new Vector3(Mathf.Cos(a) * radius * scale.x * jitter, y * scale.y * .5f, Mathf.Sin(a) * radius * scale.z * jitter));
                    uvs.Add(new Vector2(i / (float)sides, v));
                }
            }
            for (int ring = 0; ring < rings - 1; ring++)
            for (int i = 0; i < sides; i++)
            {
                int n = (i + 1) % sides; int a = start + ring * sides + i, b = start + ring * sides + n, c = start + (ring + 1) * sides + i, d = start + (ring + 1) * sides + n;
                triangles.Add(a); triangles.Add(c); triangles.Add(d); triangles.Add(a); triangles.Add(d); triangles.Add(b);
            }
        }

        private static Mesh CreatePatchMesh(float width, float depth, int sides, int seed)
        {
            var random = new System.Random(seed); var vertices = new List<Vector3>(); var uvs = new List<Vector2>(); var triangles = new List<int>();
            for (int i = 0; i < sides; i++)
            {
                float a = i / (float)sides * Mathf.PI * 2f; float r = 0.72f + (float)random.NextDouble() * .4f;
                vertices.Add(new Vector3(Mathf.Cos(a) * width * r, 0f, Mathf.Sin(a) * depth * r)); uvs.Add(new Vector2(Mathf.Cos(a) * .5f + .5f, Mathf.Sin(a) * .5f + .5f));
            }
            vertices.Add(Vector3.zero); uvs.Add(new Vector2(.5f, .5f)); int center = vertices.Count - 1;
            for (int i = 0; i < sides; i++) { int n = (i + 1) % sides; triangles.Add(center); triangles.Add(i); triangles.Add(n); }
            return FinishMesh(vertices, triangles, uvs);
        }

        private static Mesh CreateCrackMesh(int seed)
        {
            var vertices = new List<Vector3>(); var uvs = new List<Vector2>(); var triangles = new List<int>();
            var points = new[] { new Vector3(-1.2f, 0f, 0f), new Vector3(-.55f, 0f, .13f), new Vector3(-.1f, 0f, -.1f), new Vector3(.52f, 0f, .17f), new Vector3(1.25f, 0f, -.02f) };
            for (int i = 0; i < points.Length - 1; i++)
            {
                Vector3 dir = (points[i + 1] - points[i]).normalized; Vector3 side = Vector3.Cross(Vector3.up, dir) * .025f; int start = vertices.Count;
                vertices.Add(points[i] - side); vertices.Add(points[i] + side); vertices.Add(points[i + 1] + side); vertices.Add(points[i + 1] - side);
                uvs.Add(Vector2.zero); uvs.Add(Vector2.right); uvs.Add(Vector2.one); uvs.Add(Vector2.up);
                triangles.Add(start); triangles.Add(start + 1); triangles.Add(start + 2); triangles.Add(start); triangles.Add(start + 2); triangles.Add(start + 3);
            }
            return FinishMesh(vertices, triangles, uvs);
        }

        private static Mesh FinishMesh(List<Vector3> vertices, List<int> triangles, List<Vector2> uvs)
        {
            var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(vertices); mesh.SetTriangles(triangles, 0); mesh.SetUVs(0, uvs); mesh.RecalculateNormals(); mesh.RecalculateBounds();
            return mesh;
        }
    }
}
