using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RogueLike25D.Editor
{
    // Do not replace the scene being edited or discard its unsaved changes.
    [InitializeOnLoad]
    public static class MoonwellPlay
    {
        public const string Path = "Assets/Scenes/Moonwell.unity";

        static MoonwellPlay()
        {
            if (Application.isBatchMode) return;
            EditorApplication.delayCall += Configure;
            EditorSceneManager.activeSceneChangedInEditMode += (_, _) => Configure();
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.EnteredEditMode) Configure();
                if (state == PlayModeStateChange.EnteredPlayMode && SceneManager.GetActiveScene().path == Path)
                    EditorApplication.ExecuteMenuItem("Window/General/Game");
            };
        }

        internal static void Configure()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            string current = SceneManager.GetActiveScene().path;
            var target = AssetDatabase.LoadAssetAtPath<SceneAsset>(Path);
            if (!target) return;
            var previous = EditorSceneManager.playModeStartScene;
            if (previous && previous != target) return;
            bool legacy = current == GASAssetBuilder.ScenePath || current == "Assets/Scenes/RogueLike25D.unity";
            EditorSceneManager.playModeStartScene = legacy ? target : null;
        }
    }
}