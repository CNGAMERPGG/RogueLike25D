using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace RogueLike25D.Rooms
{
    public sealed class ForestRoomInstance : MonoBehaviour
    {
        public int Index { get; private set; }
        public ForestRoomDefinition Definition { get; private set; }
        public Bounds WorldBounds { get; private set; }
        public ForestRoomGate Gate { get; private set; }
        public Transform PropsRoot { get; private set; }
        public bool EntryOpen { get; private set; }
        public bool ExitLocked { get; private set; }

        private readonly List<GameObject> doorLeaves = new List<GameObject>();
        private GameObject entryDoorLeaf;
        private GameObject exitDoorLeaf;
        private Material wallSurfaceMaterial;

        public bool Contains(Vector3 worldPosition)
        {
            return WorldBounds.Contains(new Vector3(worldPosition.x, WorldBounds.center.y, worldPosition.z));
        }

        public Vector3 GetSpawnPosition(int index, int total, int seed)
        {
            var random = new System.Random(unchecked(seed + Index * 173 + index * 47));
            float angle = (index + 0.5f) / Mathf.Max(1, total) * Mathf.PI * 2f;
            float radiusX = Mathf.Max(2.2f, Definition.width * 0.34f);
            float radiusZ = Mathf.Max(1.8f, Definition.height * 0.34f);
            var local = new Vector3(Mathf.Cos(angle) * radiusX, 0.55f, Mathf.Sin(angle) * radiusZ);
            local.x += ((float)random.NextDouble() - 0.5f) * 1.2f;
            local.z += ((float)random.NextDouble() - 0.5f) * 1.0f;
            return transform.TransformPoint(local);
        }

        public void Build(ForestRoomDefinition definition, int index, Vector3 worldCenter, int seed, bool firstRoom, bool entryInitiallyOpen)
        {
            Definition = definition;
            Definition.ApplySizeDefaults();
            Index = index;
            EntryOpen = entryInitiallyOpen;
            ExitLocked = true;
            transform.position = worldCenter;
            transform.name = $"Forest Room {index + 1:00} - {definition.displayName}";
            WorldBounds = new Bounds(worldCenter + Vector3.up * 0.5f, new Vector3(definition.width, 1f, definition.height));

            BuildRoomBackdrop();
            BuildTileLayers(seed);
            BuildBoundaryColliders();
            BuildDoors(firstRoom, entryInitiallyOpen);
            PropsRoot = new GameObject("Prop Anchors").transform;
            PropsRoot.SetParent(transform, false);
            BuildProps(seed);

            Gate = gameObject.AddComponent<ForestRoomGate>();
            Gate.Configure(this, definition.waveOne, definition.waveTwo);
        }

        public void SetExitLocked(bool locked)
        {
            ExitLocked = locked;
            if (exitDoorLeaf) exitDoorLeaf.SetActive(locked);
        }

        public void SetEntryOpen(bool open)
        {
            EntryOpen = open;
            if (entryDoorLeaf) entryDoorLeaf.SetActive(!open);
        }

        private void BuildRoomBackdrop()
        {
            CreateBackdrop("Forest Room Surround", new Vector3(Definition.width + 3.2f, 0.18f, Definition.height + 3.2f), -0.15f, ForestRoomRuntimeArt.GetSurroundMaterial());
            CreateBackdrop("Forest Room Inner Shadow", new Vector3(Definition.width + 1.2f, 0.08f, Definition.height + 1.2f), -0.06f, ForestRoomRuntimeArt.GetInnerShadowMaterial());
        }

        private void CreateBackdrop(string name, Vector3 size, float y, Material material)
        {
            var plate = GameObject.CreatePrimitive(PrimitiveType.Cube);
            plate.name = name;
            plate.transform.SetParent(transform, false);
            plate.transform.localPosition = new Vector3(0f, y, 0f);
            plate.transform.localScale = size;
            var collider = plate.GetComponent<BoxCollider>();
            if (collider) Destroy(collider);
            var renderer = plate.GetComponent<Renderer>();
            if (renderer) renderer.sharedMaterial = material;
        }

        private void BuildTileLayers(int seed)
        {
            var gridObject = new GameObject("Tile Layers", typeof(Grid));
            gridObject.transform.SetParent(transform, false);
            gridObject.transform.localPosition = new Vector3(-Definition.width * 0.5f, 0f, -Definition.height * 0.5f);
            var grid = gridObject.GetComponent<Grid>();
            grid.cellSize = Vector3.one;

            var ground = CreateTilemap(gridObject.transform, "Ground Base", 0);
            var overlay = CreateTilemap(gridObject.transform, "Ground Overlay", 1);
            var boundary = CreateTilemap(gridObject.transform, "Wall Boundary", 2);
            var floorTiles = ForestRoomRuntimeArt.GetFloorTiles(seed + Index * 19);
            var wallTile = ForestRoomRuntimeArt.GetWallTile(seed + Index * 31);
            var wallCorners = ForestRoomRuntimeArt.GetWallCornerTiles(seed + Index * 37);
            var overlayTile = ForestRoomRuntimeArt.GetOverlayTile(seed + Index * 43);
            var innerEdgeTile = ForestRoomRuntimeArt.GetInnerEdgeTile(seed + Index * 47);
            wallSurfaceMaterial = ForestRoomRuntimeArt.GetTileMaterial(wallTile);

            for (int x = 0; x < Definition.width; x++)
            for (int z = 0; z < Definition.height; z++)
            {
                var cell = new Vector3Int(x, z, 0);
                int variation = Mathf.Abs(unchecked(x * 73856093 ^ z * 19349663 ^ seed * 83492791 ^ Index * 265443576));
                int floorVariant = variation % 100 < 90 ? 0 : variation % 100 < 98 ? 1 : 2;
                ground.SetTile(cell, floorTiles[floorVariant]);
                bool edge = x == 0 || z == 0 || x == Definition.width - 1 || z == Definition.height - 1;
                int doorCenter = Definition.height / 2;
                bool doorway = (x == 0 || x == Definition.width - 1) && z >= doorCenter - 1 && z <= doorCenter;
                if (edge && !doorway)
                {
                    bool corner = (x == 0 || x == Definition.width - 1) && (z == 0 || z == Definition.height - 1);
                    int cornerIndex = (x == Definition.width - 1 ? 1 : 0) + (z == Definition.height - 1 ? 2 : 0);
                    boundary.SetTile(cell, corner ? wallCorners[cornerIndex] : wallTile);
                }
                else
                {
                    bool innerEdge = x == 1 || z == 1 || x == Definition.width - 2 || z == Definition.height - 2;
                    bool doorApproach = (x <= 1 || x >= Definition.width - 2) && z >= doorCenter - 1 && z <= doorCenter;
                    if (innerEdge && !doorApproach) overlay.SetTile(cell, innerEdgeTile);
                    else if (((x * 31 + z * 17 + seed + Index) % 19) == 0) overlay.SetTile(cell, overlayTile);
                }
            }
            BuildFloorSurface(floorTiles);
        }

        private void BuildFloorSurface(Tile[] floorTiles)
        {
            var root = new GameObject("High Resolution Floor Surface").transform;
            root.SetParent(transform, false);
            for (int x = 0; x < Definition.width; x++)
            for (int z = 0; z < Definition.height; z++)
            {
                int variation = Mathf.Abs(unchecked(x * 73856093 ^ z * 19349663 ^ Index * 83492791));
                int floorVariant = variation % 100 < 90 ? 0 : variation % 100 < 98 ? 1 : 2;
                var tile = GameObject.CreatePrimitive(PrimitiveType.Cube);
                tile.name = $"Floor Tile {x:00}-{z:00}";
                tile.transform.SetParent(root, false);
                tile.transform.localPosition = new Vector3(x - Definition.width * 0.5f + 0.5f, -0.045f, z - Definition.height * 0.5f + 0.5f);
                tile.transform.localScale = new Vector3(1f, 0.06f, 1f);
                var collider = tile.GetComponent<BoxCollider>();
                if (collider) Destroy(collider);
                var renderer = tile.GetComponent<Renderer>();
                if (renderer) renderer.sharedMaterial = ForestRoomRuntimeArt.GetTileMaterial(floorTiles[floorVariant]);
            }
        }

        private static Tilemap CreateTilemap(Transform parent, string name, int sortingOrder)
        {
            var layer = new GameObject(name, typeof(Tilemap), typeof(TilemapRenderer));
            layer.transform.SetParent(parent, false);
            var tilemap = layer.GetComponent<Tilemap>();
            tilemap.orientation = Tilemap.Orientation.XZ;
            tilemap.tileAnchor = new Vector3(0.5f, 0.5f, 0f);
            var renderer = layer.GetComponent<TilemapRenderer>();
            renderer.sortOrder = TilemapRenderer.SortOrder.TopRight;
            renderer.sortingOrder = sortingOrder;
            return tilemap;
        }

        private void BuildBoundaryColliders()
        {
            float halfWidth = Definition.width * 0.5f;
            float halfHeight = Definition.height * 0.5f;
            const float thickness = 0.45f;
            const float wallHeight = 1.4f;
            const float opening = 2.2f;
            float segmentLength = halfHeight - opening * 0.5f;
            float segmentCenter = opening * 0.5f + segmentLength * 0.5f;
            CreateWall("North Boundary", new Vector3(0f, wallHeight * 0.5f, halfHeight), new Vector3(Definition.width, wallHeight, thickness));
            CreateWall("South Boundary", new Vector3(0f, wallHeight * 0.5f, -halfHeight), new Vector3(Definition.width, wallHeight, thickness));
            CreateWall("West Boundary A", new Vector3(-halfWidth, wallHeight * 0.5f, -segmentCenter), new Vector3(thickness, wallHeight, segmentLength));
            CreateWall("West Boundary B", new Vector3(-halfWidth, wallHeight * 0.5f, segmentCenter), new Vector3(thickness, wallHeight, segmentLength));
            CreateWall("East Boundary A", new Vector3(halfWidth, wallHeight * 0.5f, -segmentCenter), new Vector3(thickness, wallHeight, segmentLength));
            CreateWall("East Boundary B", new Vector3(halfWidth, wallHeight * 0.5f, segmentCenter), new Vector3(thickness, wallHeight, segmentLength));
        }

        private void CreateWall(string name, Vector3 localPosition, Vector3 size)
        {
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.SetParent(transform, false);
            wall.transform.localPosition = localPosition;
            wall.transform.localScale = size;
            var renderer = wall.GetComponent<Renderer>();
            if (renderer) renderer.sharedMaterial = wallSurfaceMaterial;
        }

        private void BuildDoors(bool firstRoom, bool entryInitiallyOpen)
        {
            var doorMaterial = ForestRoomRuntimeArt.GetDoorMaterial();
            entryDoorLeaf = CreateDoor("West Door", -Definition.width * 0.5f - 0.02f, doorMaterial);
            exitDoorLeaf = CreateDoor("East Door", Definition.width * 0.5f + 0.02f, doorMaterial);
            SetEntryOpen(firstRoom || entryInitiallyOpen);
            SetExitLocked(true);
        }

        private GameObject CreateDoor(string name, float x, Material material)
        {
            var door = GameObject.CreatePrimitive(PrimitiveType.Cube);
            door.name = name;
            door.transform.SetParent(transform, false);
            door.transform.localPosition = new Vector3(x, 0.85f, 0f);
            door.transform.localScale = new Vector3(0.38f, 1.7f, 2.15f);
            door.GetComponent<Renderer>().sharedMaterial = material;
            doorLeaves.Add(door);
            return door;
        }

        private void BuildProps(int seed)
        {
            var library = Resources.Load<GAS.WoodlandLibrary>("Environments/Pine/WoodlandLibrary");
            if (library == null || !library.IsReady) return;
            var random = new System.Random(unchecked(seed + Index * 1009));
            int blocking = Mathf.Max(0, Definition.blockingPropCount);
            int decoration = Mathf.Max(0, Definition.decorationCount);
            for (int i = 0; i < blocking + decoration; i++)
            {
                int definitionIndex = i < blocking ? 3 + random.Next(0, 3) : 6 + random.Next(0, 3);
                float x = Mathf.Lerp(-Definition.width * 0.5f + 1.5f, Definition.width * 0.5f - 1.5f, (float)random.NextDouble());
                float z = Mathf.Lerp(-Definition.height * 0.5f + 1.5f, Definition.height * 0.5f - 1.5f, (float)random.NextDouble());
                if (new Vector2(x, z).sqrMagnitude < 5.0f || (Mathf.Abs(z) < 1.25f && Mathf.Abs(x) > Definition.width * 0.5f - 3f)) { i--; continue; }
                var definition = library.props[definitionIndex];
                if (!definition.prefab) continue;
                var item = Instantiate(definition.prefab, transform.TransformPoint(new Vector3(x, 0f, z)), Quaternion.identity, PropsRoot);
                var prop = item.GetComponent<GAS.WoodlandProp>();
                if (prop) { prop.Configure(library, definitionIndex); prop.SetMirrored(random.Next(2) == 0); }
                item.transform.localScale *= 0.92f + (float)random.NextDouble() * 0.18f;
            }
        }
    }

    internal static class ForestRoomRuntimeArt
    {
        private static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
        private static readonly Dictionary<int, Material> tileMaterials = new Dictionary<int, Material>();
        private static Material doorMaterial;
        private static Material surroundMaterial;
        private static Material innerShadowMaterial;

        public static Tile[] GetFloorTiles(int seed)
        {
            return new[]
            {
                MakeTile("Forest Floor Moss", new Color(0.18f, 0.28f, 0.18f), new Color(0.25f, 0.35f, 0.20f), seed),
                MakeTile("Forest Floor Soil", new Color(0.20f, 0.27f, 0.17f), new Color(0.28f, 0.33f, 0.19f), seed + 1),
                MakeTile("Forest Floor Fern", new Color(0.19f, 0.29f, 0.18f), new Color(0.27f, 0.37f, 0.21f), seed + 2)
            };
        }

        public static Tile GetWallTile(int seed) => MakeTile("Forest Wall Moss", new Color(0.12f, 0.18f, 0.12f), new Color(0.31f, 0.36f, 0.20f), seed);
        public static Tile GetOverlayTile(int seed) => MakeTile("Forest Leaf Overlay", new Color(0.32f, 0.44f, 0.18f, 0.34f), new Color(0.60f, 0.51f, 0.19f, 0.44f), seed);
        public static Tile GetInnerEdgeTile(int seed) => MakeTile("Forest Inner Edge", new Color(0.08f, 0.14f, 0.10f, 0.52f), new Color(0.20f, 0.27f, 0.14f, 0.62f), seed);

        public static Tile[] GetWallCornerTiles(int seed)
        {
            return new[]
            {
                MakeTile("Forest Wall Corner NW", new Color(0.10f, 0.15f, 0.10f), new Color(0.27f, 0.32f, 0.18f), seed),
                MakeTile("Forest Wall Corner NE", new Color(0.10f, 0.15f, 0.10f), new Color(0.27f, 0.32f, 0.18f), seed + 1),
                MakeTile("Forest Wall Corner SW", new Color(0.10f, 0.15f, 0.10f), new Color(0.27f, 0.32f, 0.18f), seed + 2),
                MakeTile("Forest Wall Corner SE", new Color(0.10f, 0.15f, 0.10f), new Color(0.27f, 0.32f, 0.18f), seed + 3)
            };
        }

        public static Material GetTileMaterial(Tile tile)
        {
            if (!tile || !tile.sprite || !tile.sprite.texture) return GetInnerShadowMaterial();
            int key = tile.sprite.texture.GetInstanceID();
            if (tileMaterials.TryGetValue(key, out var cached)) return cached;
            var material = CreateFlatMaterial(tile.name + " Material", Color.white);
            material.mainTexture = tile.sprite.texture;
            tileMaterials[key] = material;
            return material;
        }

        public static Material GetSurroundMaterial()
        {
            if (surroundMaterial) return surroundMaterial;
            surroundMaterial = CreateFlatMaterial("Forest Room Surround Material", new Color(0.11f, 0.16f, 0.10f));
            return surroundMaterial;
        }

        public static Material GetInnerShadowMaterial()
        {
            if (innerShadowMaterial) return innerShadowMaterial;
            innerShadowMaterial = CreateFlatMaterial("Forest Room Inner Shadow Material", new Color(0.08f, 0.12f, 0.08f));
            return innerShadowMaterial;
        }

        public static Material GetDoorMaterial()
        {
            if (doorMaterial) return doorMaterial;
            doorMaterial = CreateFlatMaterial("Forest Door Material", new Color(0.20f, 0.10f, 0.06f));
            doorMaterial.color = new Color(0.20f, 0.10f, 0.06f);
            doorMaterial.SetFloat("_Smoothness", 0f);
            return doorMaterial;
        }

        private static Material CreateFlatMaterial(string name, Color color)
        {
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (!shader) shader = Shader.Find("Universal Render Pipeline/Lit");
            var material = new Material(shader) { name = name, color = color };
            if (material.HasProperty("_Surface")) material.SetFloat("_Surface", 0f);
            return material;
        }

        private static Tile MakeTile(string name, Color baseColor, Color accent, int seed)
        {
            var sprite = MakeSprite(name, baseColor, accent, seed);
            var tile = ScriptableObject.CreateInstance<Tile>();
            tile.name = name + " Tile";
            tile.sprite = sprite;
            tile.color = Color.white;
            return tile;
        }

        private static Sprite MakeSprite(string name, Color baseColor, Color accent, int seed)
        {
            string key = name + ":" + seed;
            if (sprites.TryGetValue(key, out var cached)) return cached;
            const int size = 256;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = name + " Texture", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, anisoLevel = 1 };
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float edge = Mathf.Min(Mathf.Min(x, size - 1 - x), Mathf.Min(y, size - 1 - y));
                float broadNoise = Mathf.PerlinNoise((x + seed * 3) * 0.045f, (y - seed * 2) * 0.045f);
                float detailNoise = Mathf.PerlinNoise((x - seed * 5) * 0.12f, (y + seed) * 0.12f);
                float blend = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((broadNoise * 0.78f + detailNoise * 0.22f - 0.34f) * 1.45f));
                if (edge < 6f) blend *= 0.35f;
                pixels[y * size + x] = Color.Lerp(baseColor, accent, blend * 0.30f);
            }
            texture.SetPixels(pixels);
            texture.Apply(false, false);
            var sprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            sprite.name = name + " Sprite";
            sprites[key] = sprite;
            return sprite;
        }
    }
}
