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
            int decoration = Mathf.Max(0, Definition.decorationCount);
            BuildProceduralDecor(seed, Mathf.Max(10, decoration / 2 + 6));

            var library = Resources.Load<GAS.WoodlandLibrary>("Environments/Pine/WoodlandLibrary");
            if (library == null || !library.IsReady) return;
            var random = new System.Random(unchecked(seed + Index * 1009));
            int blocking = Mathf.Max(0, Definition.blockingPropCount);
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

        private void BuildProceduralDecor(int seed, int count)
        {
            var random = new System.Random(unchecked(seed + Index * 2003));
            for (int i = 0; i < count; i++)
            {
                float x = Mathf.Lerp(-Definition.width * 0.5f + 1.1f, Definition.width * 0.5f - 1.1f, (float)random.NextDouble());
                float z = Mathf.Lerp(-Definition.height * 0.5f + 1.1f, Definition.height * 0.5f - 1.1f, (float)random.NextDouble());
                if (new Vector2(x, z).sqrMagnitude < 6.0f || (Mathf.Abs(z) < 1.15f && Mathf.Abs(x) > Definition.width * 0.5f - 3.0f)) { i--; continue; }

                int type = random.Next(ForestRoomRuntimeArt.DecorCount);
                var item = new GameObject($"Forest Decor {type:00} {i:00}", typeof(SpriteRenderer));
                item.transform.SetParent(PropsRoot, false);
                item.transform.localPosition = new Vector3(x, 0.018f, z);
                item.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                item.transform.localScale = Vector3.one * (0.75f + (float)random.NextDouble() * 0.55f);
                var renderer = item.GetComponent<SpriteRenderer>();
                renderer.sprite = ForestRoomRuntimeArt.GetDecorSprite(type, seed + Index * 97 + i * 31);
                renderer.sharedMaterial = ForestRoomRuntimeArt.GetDecorMaterial();
                renderer.sortingOrder = -5;
                renderer.flipX = random.Next(2) == 0;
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
        private static Material decorMaterial;
        private static readonly Dictionary<string, Sprite> decorSprites = new Dictionary<string, Sprite>();
        private static Texture2D floorTexture;
        private static Texture2D wallTexture;
        private static Texture2D decorAtlasTexture;
        public const int DecorCount = 12;

        public static Tile[] GetFloorTiles(int seed)
        {
            floorTexture = floorTexture ? floorTexture : Resources.Load<Texture2D>("Rooms/Forest/Art/ForestFloorBase_HD");
            if (floorTexture)
            {
                return new[]
                {
                    MakeTextureTile("Forest Floor HD", floorTexture, Color.white),
                    MakeTextureTile("Forest Floor HD Olive", floorTexture, new Color(0.94f, 0.98f, 0.88f, 1f)),
                    MakeTextureTile("Forest Floor HD Moss", floorTexture, new Color(0.88f, 0.96f, 0.82f, 1f))
                };
            }
            return new[]
            {
                MakeTile("Forest Floor Moss", new Color(0.22f, 0.31f, 0.20f), new Color(0.31f, 0.40f, 0.23f), seed),
                MakeTile("Forest Floor Soil", new Color(0.24f, 0.28f, 0.18f), new Color(0.32f, 0.35f, 0.21f), seed + 1),
                MakeTile("Forest Floor Fern", new Color(0.21f, 0.32f, 0.20f), new Color(0.32f, 0.42f, 0.24f), seed + 2)
            };
        }

        public static Tile GetWallTile(int seed)
        {
            wallTexture = wallTexture ? wallTexture : Resources.Load<Texture2D>("Rooms/Forest/Art/ForestWallStraight_HD");
            return wallTexture ? MakeTextureTile("Forest Wall HD", wallTexture, Color.white) : MakeTile("Forest Wall Moss", new Color(0.12f, 0.18f, 0.12f), new Color(0.31f, 0.36f, 0.20f), seed);
        }
        public static Tile GetOverlayTile(int seed) => MakeTile("Forest Leaf Overlay", new Color(0.32f, 0.44f, 0.18f, 0.34f), new Color(0.60f, 0.51f, 0.19f, 0.44f), seed);
        public static Tile GetInnerEdgeTile(int seed) => MakeTile("Forest Inner Edge", new Color(0.08f, 0.14f, 0.10f, 0.52f), new Color(0.20f, 0.27f, 0.14f, 0.62f), seed);

        public static Tile[] GetWallCornerTiles(int seed)
        {
            wallTexture = wallTexture ? wallTexture : Resources.Load<Texture2D>("Rooms/Forest/Art/ForestWallStraight_HD");
            if (wallTexture)
            {
                var tile = MakeTextureTile("Forest Wall HD Corner", wallTexture, Color.white);
                return new[] { tile, tile, tile, tile };
            }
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
            int key = tile.sprite.texture.GetHashCode();
            if (tileMaterials.TryGetValue(key, out var cached)) return cached;
            var material = CreateFlatMaterial(tile.name + " Material", Color.white);
            material.mainTexture = tile.sprite.texture;
            tileMaterials[key] = material;
            return material;
        }

        public static Material GetDecorMaterial()
        {
            if (decorMaterial) return decorMaterial;
            var shader = Shader.Find("Sprites/Default");
            if (!shader) shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            decorMaterial = new Material(shader) { name = "Forest Procedural Decor Material", color = Color.white };
            return decorMaterial;
        }

        public static Sprite GetDecorSprite(int type, int seed)
        {
            decorAtlasTexture = decorAtlasTexture ? decorAtlasTexture : Resources.Load<Texture2D>("Rooms/Forest/Art/ForestDecorAtlas_HD");
            if (decorAtlasTexture)
            {
                string atlasKey = "atlas:" + type;
                if (decorSprites.TryGetValue(atlasKey, out var atlasSprite)) return atlasSprite;
                int columns = 4;
                int rows = 3;
                int cellWidth = decorAtlasTexture.width / columns;
                int cellHeight = decorAtlasTexture.height / rows;
                int column = Mathf.Clamp(type % columns, 0, columns - 1);
                int rowFromTop = Mathf.Clamp(type / columns, 0, rows - 1);
                var rect = new Rect(column * cellWidth, (rows - 1 - rowFromTop) * cellHeight, cellWidth, cellHeight);
                atlasSprite = Sprite.Create(decorAtlasTexture, rect, new Vector2(0.5f, 0.5f), 256f);
                atlasSprite.name = "Forest Decor Atlas " + type;
                decorSprites[atlasKey] = atlasSprite;
                return atlasSprite;
            }
            string key = type + ":" + seed;
            if (decorSprites.TryGetValue(key, out var cached)) return cached;
            const int size = 256;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Forest Decor " + type + " Texture",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                anisoLevel = 1
            };
            var pixels = new Color[size * size];
            switch (type)
            {
                case 0: DrawLeafLitter(pixels, size, seed); break;
                case 1: DrawMushrooms(pixels, size, seed); break;
                case 2: DrawFern(pixels, size, seed); break;
                case 3: DrawPebbles(pixels, size, seed); break;
                case 4: DrawMossPatch(pixels, size, seed); break;
                case 5: DrawRootKnot(pixels, size, seed); break;
                case 6: DrawFlowerCluster(pixels, size, seed); break;
                case 7: DrawPuddle(pixels, size, seed); break;
                case 8: DrawFallenBranch(pixels, size, seed); break;
                default: DrawFireflies(pixels, size, seed); break;
            }
            texture.SetPixels(pixels);
            texture.Apply(false, false);
            var sprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            sprite.name = "Forest Decor " + type + " Sprite";
            decorSprites[key] = sprite;
            return sprite;
        }

        private static void DrawLeafLitter(Color[] pixels, int size, int seed)
        {
            var random = new System.Random(seed);
            for (int i = 0; i < 8; i++)
            {
                var center = new Vector2(80f + random.Next(100), 80f + random.Next(90));
                PaintEllipse(pixels, size, center + Vector2.one * 4f, new Vector2(17f, 8f), new Color(0.05f, 0.10f, 0.05f, 0.55f));
                PaintEllipse(pixels, size, center, new Vector2(15f, 6f), i % 2 == 0 ? new Color(0.57f, 0.34f, 0.15f, 0.95f) : new Color(0.38f, 0.48f, 0.18f, 0.95f));
            }
        }

        private static void DrawMushrooms(Color[] pixels, int size, int seed)
        {
            var random = new System.Random(seed);
            for (int i = 0; i < 3; i++)
            {
                float x = 92f + random.Next(60);
                float y = 82f + random.Next(65);
                PaintEllipse(pixels, size, new Vector2(x, y - 18f), new Vector2(16f, 8f), new Color(0.10f, 0.07f, 0.06f, 0.85f));
                PaintEllipse(pixels, size, new Vector2(x, y - 20f), new Vector2(13f, 6f), new Color(0.63f, 0.24f, 0.19f, 1f));
                PaintEllipse(pixels, size, new Vector2(x, y - 9f), new Vector2(5f, 11f), new Color(0.82f, 0.67f, 0.42f, 1f));
            }
        }

        private static void DrawFern(Color[] pixels, int size, int seed)
        {
            var random = new System.Random(seed);
            var center = new Vector2(128f, 76f);
            PaintEllipse(pixels, size, center + new Vector2(0f, 72f), new Vector2(46f, 12f), new Color(0.03f, 0.08f, 0.04f, 0.45f));
            for (int i = 0; i < 7; i++)
            {
                float angle = Mathf.Lerp(-0.9f, 0.9f, i / 6f);
                float length = 62f + random.Next(26);
                var end = center + new Vector2(Mathf.Sin(angle) * length, -Mathf.Cos(angle) * length);
                PaintLine(pixels, size, center, end, 4f, new Color(0.08f, 0.20f, 0.08f, 0.95f));
                for (int leaf = 1; leaf < 5; leaf++)
                {
                    float t = leaf / 5f;
                    var point = Vector2.Lerp(center, end, t);
                    var side = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (leaf % 2 == 0 ? 13f : -13f);
                    PaintEllipse(pixels, size, point + side, new Vector2(15f, 5f), new Color(0.21f, 0.43f, 0.14f, 0.9f));
                }
            }
        }

        private static void DrawPebbles(Color[] pixels, int size, int seed)
        {
            var random = new System.Random(seed);
            for (int i = 0; i < 5; i++)
            {
                var center = new Vector2(72f + random.Next(112), 96f + random.Next(62));
                PaintEllipse(pixels, size, center + new Vector2(3f, 5f), new Vector2(19f, 12f), new Color(0.04f, 0.06f, 0.05f, 0.58f));
                PaintEllipse(pixels, size, center, new Vector2(17f, 10f), new Color(0.30f, 0.34f, 0.30f, 0.96f));
                PaintEllipse(pixels, size, center - new Vector2(3f, 3f), new Vector2(9f, 4f), new Color(0.52f, 0.54f, 0.44f, 0.44f));
            }
        }

        private static void DrawMossPatch(Color[] pixels, int size, int seed)
        {
            var random = new System.Random(seed);
            for (int i = 0; i < 10; i++)
            {
                var center = new Vector2(66f + random.Next(126), 70f + random.Next(112));
                PaintEllipse(pixels, size, center, new Vector2(24f + random.Next(14), 12f + random.Next(8)), new Color(0.18f, 0.38f, 0.13f, 0.34f));
            }
        }

        private static void DrawRootKnot(Color[] pixels, int size, int seed)
        {
            var random = new System.Random(seed);
            var center = new Vector2(128f, 124f);
            PaintEllipse(pixels, size, center + new Vector2(0f, 42f), new Vector2(52f, 15f), new Color(0.04f, 0.06f, 0.04f, 0.55f));
            for (int i = 0; i < 6; i++)
            {
                var end = center + new Vector2(-76f + i * 30f, 48f + random.Next(34));
                PaintLine(pixels, size, center, end, 9f, new Color(0.18f, 0.10f, 0.06f, 0.96f));
                PaintLine(pixels, size, center - new Vector2(0f, 4f), end - new Vector2(0f, 4f), 3f, new Color(0.45f, 0.28f, 0.12f, 0.72f));
            }
        }

        private static void DrawFlowerCluster(Color[] pixels, int size, int seed)
        {
            var random = new System.Random(seed);
            for (int i = 0; i < 5; i++)
            {
                var center = new Vector2(78f + random.Next(100), 74f + random.Next(94));
                PaintLine(pixels, size, center + new Vector2(0f, 20f), center, 3f, new Color(0.10f, 0.25f, 0.10f, 0.9f));
                PaintEllipse(pixels, size, center, new Vector2(7f, 7f), i % 2 == 0 ? new Color(0.87f, 0.69f, 0.23f, 0.98f) : new Color(0.79f, 0.38f, 0.35f, 0.98f));
                PaintEllipse(pixels, size, center + new Vector2(0f, 1f), new Vector2(2f, 2f), new Color(0.98f, 0.90f, 0.48f, 1f));
            }
        }

        private static void DrawPuddle(Color[] pixels, int size, int seed)
        {
            var random = new System.Random(seed);
            var center = new Vector2(128f, 128f);
            PaintEllipse(pixels, size, center + new Vector2(4f, 5f), new Vector2(70f, 35f), new Color(0.03f, 0.08f, 0.08f, 0.45f));
            PaintEllipse(pixels, size, center, new Vector2(66f, 30f), new Color(0.13f, 0.40f, 0.42f, 0.42f));
            for (int i = 0; i < 4; i++)
            {
                var point = center + new Vector2(-36f + random.Next(72), -12f + random.Next(24));
                PaintLine(pixels, size, point, point + new Vector2(20f, 2f), 2f, new Color(0.54f, 0.83f, 0.74f, 0.42f));
            }
        }

        private static void DrawFallenBranch(Color[] pixels, int size, int seed)
        {
            var random = new System.Random(seed);
            var start = new Vector2(50f, 166f);
            var end = new Vector2(202f, 92f);
            PaintLine(pixels, size, start, end, 13f, new Color(0.04f, 0.05f, 0.04f, 0.70f));
            PaintLine(pixels, size, start, end, 8f, new Color(0.19f, 0.11f, 0.06f, 0.98f));
            for (int i = 0; i < 4; i++)
            {
                var point = Vector2.Lerp(start, end, (i + 1) / 5f);
                PaintLine(pixels, size, point, point + new Vector2(-20f + random.Next(40), -30f - random.Next(22)), 4f, new Color(0.22f, 0.13f, 0.07f, 0.95f));
            }
        }

        private static void DrawFireflies(Color[] pixels, int size, int seed)
        {
            var random = new System.Random(seed);
            for (int i = 0; i < 6; i++)
            {
                var center = new Vector2(54f + random.Next(148), 54f + random.Next(148));
                PaintEllipse(pixels, size, center, new Vector2(14f, 14f), new Color(0.84f, 0.92f, 0.34f, 0.12f));
                PaintEllipse(pixels, size, center, new Vector2(4f, 4f), new Color(1.0f, 0.92f, 0.40f, 0.92f));
            }
        }

        private static void PaintLine(Color[] pixels, int size, Vector2 start, Vector2 end, float width, Color color)
        {
            int steps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(start, end) * 1.5f));
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                PaintEllipse(pixels, size, Vector2.Lerp(start, end, t), new Vector2(width, width), color);
            }
        }

        private static void PaintEllipse(Color[] pixels, int size, Vector2 center, Vector2 radius, Color color)
        {
            int minX = Mathf.Max(0, Mathf.FloorToInt(center.x - radius.x - 2f));
            int maxX = Mathf.Min(size - 1, Mathf.CeilToInt(center.x + radius.x + 2f));
            int minY = Mathf.Max(0, Mathf.FloorToInt(center.y - radius.y - 2f));
            int maxY = Mathf.Min(size - 1, Mathf.CeilToInt(center.y + radius.y + 2f));
            for (int y = minY; y <= maxY; y++)
            for (int x = minX; x <= maxX; x++)
            {
                float dx = (x - center.x) / Mathf.Max(0.001f, radius.x);
                float dy = (y - center.y) / Mathf.Max(0.001f, radius.y);
                float distance = dx * dx + dy * dy;
                if (distance > 1.08f) continue;
                float alpha = color.a * Mathf.Clamp01((1.08f - distance) * 5.0f);
                int index = y * size + x;
                Color destination = pixels[index];
                float outputAlpha = alpha + destination.a * (1f - alpha);
                if (outputAlpha <= 0.001f) continue;
                pixels[index] = new Color(
                    (color.r * alpha + destination.r * destination.a * (1f - alpha)) / outputAlpha,
                    (color.g * alpha + destination.g * destination.a * (1f - alpha)) / outputAlpha,
                    (color.b * alpha + destination.b * destination.a * (1f - alpha)) / outputAlpha,
                    outputAlpha);
            }
        }

        public static Material GetSurroundMaterial()
        {
            if (surroundMaterial) return surroundMaterial;
            surroundMaterial = CreateFlatMaterial("Forest Room Surround Material", new Color(0.11f, 0.16f, 0.10f));
            var texture = Resources.Load<Texture2D>("Rooms/Forest/Art/ForestFloorBase_HD");
            if (texture) surroundMaterial.mainTexture = texture;
            return surroundMaterial;
        }

        public static Material GetInnerShadowMaterial()
        {
            if (innerShadowMaterial) return innerShadowMaterial;
            innerShadowMaterial = CreateFlatMaterial("Forest Room Inner Shadow Material", new Color(0.08f, 0.12f, 0.08f));
            var texture = Resources.Load<Texture2D>("Rooms/Forest/Art/ForestFloorBase_HD");
            if (texture) innerShadowMaterial.mainTexture = texture;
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

        private static Tile MakeTextureTile(string name, Texture2D texture, Color color)
        {
            var spriteKey = "texture:" + name + ":" + texture.GetHashCode();
            if (!sprites.TryGetValue(spriteKey, out var sprite))
            {
                sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), texture.width);
                sprite.name = name + " Sprite";
                sprites[spriteKey] = sprite;
            }
            var tile = ScriptableObject.CreateInstance<Tile>();
            tile.name = name + " Tile";
            tile.sprite = sprite;
            tile.color = color;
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
