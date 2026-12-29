using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RogueLike25D.Rooms
{
    public sealed class ForestRoomsTestBootstrap : MonoBehaviour
    {
        public int seed = 48109;
        public bool autoActivateFirstRoom = true;
        public int RoomCount => rooms.Count;
        public IReadOnlyList<ForestRoomInstance> Rooms => rooms;

        private readonly List<ForestRoomInstance> rooms = new List<ForestRoomInstance>();
        private ForestRoomTestPlayer player;
        private Transform generatedRoot;
        private Camera view;
        private int currentRoom = -1;
        private float cameraSize = 5.0f;
        private readonly Vector3 cameraOffset = new Vector3(0f, 16f, 0f);
        private string status = "准备进入森林";

        private void Start()
        {
            TryBuildRun();
        }

        private void Update()
        {
            if (!player) return;
            if (!view || !view.enabled || !view.gameObject.activeInHierarchy) EnsureLightingAndCamera();
            int roomIndex = FindRoom(player.transform.position);
            if (roomIndex >= 0)
            {
                bool roomChanged = currentRoom != roomIndex;
                currentRoom = roomIndex;
                var room = rooms[roomIndex];
                if (!room.Gate.IsActive) room.Gate.Activate();
                UpdateRoomCamera(room, roomChanged);
                status = $"{room.Definition.displayName}  |  {RoomStateText(room.Gate.State)}";
            }
            if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame) TryBuildRun();
            if (view && currentRoom >= 0 && currentRoom < rooms.Count)
                UpdateRoomCamera(rooms[currentRoom], false);
        }

        private void BuildRun()
        {
            if (generatedRoot) Destroy(generatedRoot.gameObject);
            rooms.Clear();
            currentRoom = -1;
            generatedRoot = new GameObject("Forest Rooms Generated").transform;
            generatedRoot.SetParent(transform, false);
            EnsureLightingAndCamera();
            CreatePlayer();

            var definitions = CreateDefaultDefinitions();
            float cursor = 0f;
            for (int i = 0; i < definitions.Length; i++)
            {
                var definition = definitions[i];
                float centerX = cursor + definition.width * 0.5f;
                var roomObject = new GameObject($"Forest Room {i + 1:00}");
                roomObject.transform.SetParent(generatedRoot, false);
                var instance = roomObject.AddComponent<ForestRoomInstance>();
                instance.Build(definition, i, new Vector3(centerX, 0f, 0f), seed, i == 0, i == 0);
                instance.Gate.SpawnWaveRequested += SpawnWave;
                instance.Gate.WaveCleared += OnWaveCleared;
                instance.Gate.RoomCleared += OnRoomCleared;
                rooms.Add(instance);
                cursor += definition.width;
            }

            player.transform.position = new Vector3(rooms[0].WorldBounds.center.x, 0.55f, rooms[0].WorldBounds.center.z);
            if (autoActivateFirstRoom) rooms[0].Gate.Activate();
            SnapRoomCamera(rooms[0]);
        }

        private void TryBuildRun()
        {
            try
            {
                status = "正在生成森林";
                BuildRun();
            }
            catch (Exception exception)
            {
                status = "生成失败：" + exception.GetType().Name;
                Debug.LogException(exception, this);
            }
        }

        private ForestRoomDefinition[] CreateDefaultDefinitions()
        {
            var authoredRun = Resources.Load<ForestRunDefinition>("Rooms/Forest/ForestRunDefinition");
            if (authoredRun && authoredRun.rooms != null && authoredRun.rooms.Length == 5)
            {
                seed = authoredRun.seed;
                return authoredRun.rooms;
            }
            return new[]
            {
                Definition("moss_gate", "苔影入口", ForestRoomSize.Small, 12, 8, 3, 8, new ForestRoomWaveDefinition(4, 0), new ForestRoomWaveDefinition(3, 1)),
                Definition("fern_crossing", "蕨叶渡口", ForestRoomSize.Small, 12, 8, 3, 9, new ForestRoomWaveDefinition(5, 0), new ForestRoomWaveDefinition(3, 2)),
                Definition("root_hollow", "根巢空地", ForestRoomSize.Large, 20, 12, 5, 12, new ForestRoomWaveDefinition(5, 1), new ForestRoomWaveDefinition(4, 2)),
                Definition("thorn_bend", "荆棘回廊", ForestRoomSize.Small, 12, 8, 4, 9, new ForestRoomWaveDefinition(6, 0), new ForestRoomWaveDefinition(4, 2)),
                Definition("old_grove", "古树祭坛", ForestRoomSize.Large, 20, 12, 6, 14, new ForestRoomWaveDefinition(6, 2), new ForestRoomWaveDefinition(5, 2))
            };
        }

        private static ForestRoomDefinition Definition(string id, string name, ForestRoomSize size, int width, int height, int blockers, int decorations, ForestRoomWaveDefinition first, ForestRoomWaveDefinition second)
        {
            var definition = ScriptableObject.CreateInstance<ForestRoomDefinition>();
            definition.roomId = id;
            definition.displayName = name;
            definition.size = size;
            definition.width = width;
            definition.height = height;
            definition.blockingPropCount = blockers;
            definition.decorationCount = decorations;
            definition.waveOne = first;
            definition.waveTwo = second;
            return definition;
        }

        private void SpawnWave(ForestRoomGate gate, ForestRoomWaveDefinition wave, int waveNumber)
        {
            var room = gate.GetComponent<ForestRoomInstance>();
            int total = Mathf.Max(0, wave.Total);
            for (int i = 0; i < total; i++)
            {
                bool ranged = i >= wave.meleeCount;
                var enemyObject = GameObject.CreatePrimitive(ranged ? PrimitiveType.Cylinder : PrimitiveType.Capsule);
                enemyObject.name = $"{room.Definition.roomId} Wave {waveNumber} Enemy {i + 1:00}";
                enemyObject.transform.position = room.GetSpawnPosition(i, total, seed + waveNumber * 97);
                enemyObject.transform.SetParent(generatedRoot, true);
                var enemy = enemyObject.AddComponent<ForestRoomTestEnemy>();
                enemy.Initialize(player.transform, gate, ranged, seed + i);
                gate.NotifyEnemySpawned();
            }
        }

        private void OnWaveCleared(ForestRoomGate gate, int wave)
        {
            status = $"{gate.GetComponent<ForestRoomInstance>().Definition.displayName}  |  第 {wave} 波已清除";
        }

        private void OnRoomCleared(ForestRoomGate gate)
        {
            var room = gate.GetComponent<ForestRoomInstance>();
            int next = room.Index + 1;
            if (next < rooms.Count)
            {
                rooms[next].SetEntryOpen(true);
                status = $"{room.Definition.displayName} 已完成，前往 {rooms[next].Definition.displayName}";
            }
            else status = "五个森林房间全部完成";
        }

        private void EnsureLightingAndCamera()
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.60f, 0.66f, 0.58f);
            var sun = GameObject.Find("Forest Test Sun");
            if (!sun) sun = new GameObject("Forest Test Sun");
            var light = sun.GetComponent<Light>();
            if (!light) light = sun.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.4f;
            light.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
            view = Camera.main;
            if (!view) view = UnityEngine.Object.FindAnyObjectByType<Camera>(FindObjectsInactive.Include);
            GameObject cameraObject;
            if (view) cameraObject = view.gameObject;
            else
            {
                cameraObject = GameObject.Find("Forest Test Camera");
                if (!cameraObject) cameraObject = new GameObject("Forest Test Camera");
                view = cameraObject.GetComponent<Camera>();
                if (!view) view = cameraObject.AddComponent<Camera>();
            }
            cameraObject.SetActive(true);
            cameraObject.tag = "MainCamera";
            view.enabled = true;
            view.targetDisplay = 0;
            view.cullingMask = ~0;
            view.orthographic = true;
            view.clearFlags = CameraClearFlags.SolidColor;
            view.backgroundColor = new Color(0.11f, 0.16f, 0.10f);
            view.nearClipPlane = 0.1f;
            view.farClipPlane = 100f;
            view.transform.rotation = Quaternion.Euler(55f, 0f, 0f);
        }

        private void UpdateRoomCamera(ForestRoomInstance room, bool snap)
        {
            if (!view || !room) return;
            float aspect = Mathf.Max(0.1f, view.aspect);
            // The camera is locked to the active room, like a single-screen roguelike room.
            // Use the larger fit so the whole room stays visible at a 16:9 aspect ratio.
            float widthFit = room.Definition.width / (2f * aspect) * 1.04f;
            float heightFit = room.Definition.height * 0.54f;
            float targetSize = Mathf.Clamp(Mathf.Max(widthFit, heightFit), 3.6f, 8.0f);
            Vector3 target = room.WorldBounds.center;
            Vector3 desiredPosition = target + cameraOffset;
            Quaternion desiredRotation = Quaternion.Euler(90f, 0f, 0f);

            if (snap)
            {
                view.transform.position = desiredPosition;
                view.transform.rotation = desiredRotation;
                cameraSize = targetSize;
            }
            else
            {
                float blend = 1f - Mathf.Exp(-8f * Time.deltaTime);
                view.transform.position = Vector3.Lerp(view.transform.position, desiredPosition, blend);
                view.transform.rotation = Quaternion.Slerp(view.transform.rotation, desiredRotation, blend);
                cameraSize = Mathf.MoveTowards(cameraSize, targetSize, Time.deltaTime * 4f);
            }
            view.orthographicSize = cameraSize;
        }

        private void SnapRoomCamera(ForestRoomInstance room)
        {
            currentRoom = room ? room.Index : -1;
            UpdateRoomCamera(room, true);
        }

        private void CreatePlayer()
        {
            var old = GameObject.Find("Forest Test Player");
            if (old) Destroy(old);
            var playerObject = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            playerObject.name = "Forest Test Player";
            playerObject.transform.position = Vector3.up * 0.55f;
            playerObject.transform.localScale = new Vector3(0.72f, 1.1f, 0.72f);
            var capsule = playerObject.GetComponent<CapsuleCollider>();
            if (capsule) Destroy(capsule);
            var controller = playerObject.AddComponent<CharacterController>();
            controller.height = 1.6f;
            controller.radius = 0.35f;
            controller.center = new Vector3(0f, 0.8f, 0f);
            player = playerObject.AddComponent<ForestRoomTestPlayer>();
        }

        private int FindRoom(Vector3 position)
        {
            for (int i = 0; i < rooms.Count; i++) if (rooms[i].Contains(position)) return i;
            return -1;
        }

        private static string RoomStateText(ForestRoomState state)
        {
            switch (state)
            {
                case ForestRoomState.WaveOne: return "第 1 波";
                case ForestRoomState.Intermission: return "波次间隔";
                case ForestRoomState.WaveTwo: return "第 2 波";
                case ForestRoomState.Complete: return "已完成";
                default: return "未进入";
            }
        }

        public bool RunEditorSmokeTest(out string message)
        {
            var smokeCamera = Camera.main;
            if (!smokeCamera || !smokeCamera.enabled || !smokeCamera.gameObject.activeInHierarchy || smokeCamera.targetDisplay != 0)
            {
                message = "an active MainCamera targeting Display 1 is required";
                return false;
            }
            if (rooms.Count != 5) { message = "room count != 5"; return false; }
            for (int i = 0; i < rooms.Count; i++)
            {
                var room = rooms[i];
                if (room.Gate == null || room.Definition.WaveCount != 2) { message = $"room {i + 1} wave definition invalid"; return false; }
                if (i > 0 && room.WorldBounds.min.x < rooms[i - 1].WorldBounds.max.x - 0.001f) { message = $"room {i + 1} overlaps previous room"; return false; }
                if (!room.transform.Find("High Resolution Floor Surface") || !room.transform.Find("Forest Room Surround"))
                {
                    message = $"room {i + 1} visual floor layers are missing";
                    return false;
                }
                if (room.PropsRoot == null || room.PropsRoot.childCount < 10)
                {
                    message = $"room {i + 1} has fewer than 10 visual decorations";
                    return false;
                }
            }
            foreach (var room in rooms)
            {
                if (!room.Gate.IsActive) room.Gate.Activate();
                room.Gate.ForceCompleteCurrentWaveForVerification();
                room.Gate.ForceCompleteCurrentWaveForVerification();
                if (room.Gate.State != ForestRoomState.Complete) { message = $"room {room.Index + 1} did not complete two waves"; return false; }
            }
            message = "five rooms, two waves each, deterministic bounds and gate flow verified";
            return true;
        }

        private void OnGUI()
        {
            GUI.Box(new Rect(16f, 16f, 410f, 105f), "森林房间测试");
            GUI.Label(new Rect(30f, 47f, 380f, 24f), status);
            GUI.Label(new Rect(30f, 72f, 380f, 24f), "WASD / 方向键移动，Space 或鼠标左键攻击，R 重置");
            if (player) GUI.Label(new Rect(30f, 95f, 380f, 24f), $"生命 {player.Health}/{player.MaxHealth}   房间 {Mathf.Max(0, currentRoom + 1)}/{rooms.Count}");
        }
    }
}
