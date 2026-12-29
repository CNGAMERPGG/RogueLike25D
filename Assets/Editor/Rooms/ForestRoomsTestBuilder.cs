using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RogueLike25D.Editor
{
    public static class ForestRoomsTestBuilder
    {
        public const string ScenePath = "Assets/Scenes/ForestRoomsTest.unity";

        [MenuItem("RogueLike25D/Build Forest Rooms Test Scene")]
        public static void Build()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject("Forest Rooms Test");
            root.AddComponent<RogueLike25D.Rooms.ForestRoomsTestBootstrap>();
            SceneManager.SetActiveScene(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("[ForestRooms] Test scene saved at " + ScenePath);
        }
    }
}
