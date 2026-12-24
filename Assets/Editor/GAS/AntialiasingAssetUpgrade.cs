using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using RogueLike25D.GAS;
namespace RogueLike25D.Editor
{
    public static class AntialiasingAssetUpgrade
    {
        public static void Apply()
        {
            var pc=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");
            pc.msaaSampleCount=4;pc.renderScale=1.25f;EditorUtility.SetDirty(pc);
            foreach(string root in new[]{"Assets/Art"})foreach(string guid in AssetDatabase.FindAssets("t:Texture2D",new[]{root}))
            {
                string path=AssetDatabase.GUIDToAssetPath(guid);
                bool forest=path.StartsWith("Assets/Art/Environments/Pine/")&&!path.Contains("soil");
                bool actor=path.Contains("/SourceSheetsClean/")||path.Contains("/Enemies/SourceSheets/")||path.Contains("/Weapons/");
                if(!forest&&!actor)continue;var t=AssetImporter.GetAtPath(path) as TextureImporter;if(!t||!t.alphaIsTransparency)continue;
                t.mipmapEnabled=true;t.mipMapsPreserveCoverage=true;t.alphaTestReferenceValue=forest?.5f:.12f;t.filterMode=FilterMode.Trilinear;t.anisoLevel=2;t.SaveAndReimport();
            }
            foreach(string guid in AssetDatabase.FindAssets("t:Material",new[]{"Assets/Resources"}))
            {
                var m=AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));if(!m||!m.shader)continue;
                if(m.shader.name=="RogueLike25D/PaperCutout"||m.shader.name=="RogueLike25D/EnemyPaper"){m.renderQueue=(int)RenderQueue.Transparent;EditorUtility.SetDirty(m);}
            }
            foreach(string path in new[]{"Assets/Scenes/GASDemo.unity","Assets/Scenes/RogueLike25D.unity"})
            {var scene=EditorSceneManager.OpenScene(path,OpenSceneMode.Single);RenderQuality.Configure(Camera.main);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);}
            AssetDatabase.SaveAssets();
        }
    }
}
