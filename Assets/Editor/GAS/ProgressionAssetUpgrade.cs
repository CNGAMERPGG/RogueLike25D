using System.IO;
using UnityEditor;
using UnityEngine;
namespace RogueLike25D.Editor
{
    [InitializeOnLoad]
    public static class ProgressionAssetUpgrade
    {
        static ProgressionAssetUpgrade(){EditorApplication.delayCall+=Ready;}
        private static void Ready()
        {
            if(EditorApplication.isCompiling||EditorApplication.isUpdating){EditorApplication.delayCall+=Ready;return;}
            if(EditorApplication.isPlayingOrWillChangePlaymode||!File.Exists(GASAssetBuilder.CatalogPath))return;
            Apply();
        }
        public static void Apply()
        {
            const string path="Assets/Resources/Gameplay/ExperienceOrb.mat";
            if(File.Exists(path))return;
            var material=new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            material.SetColor("_BaseColor",new Color(0.28f,1,0.63f));
            AssetDatabase.CreateAsset(material,path);AssetDatabase.SaveAssets();
        }
    }
}
