using UnityEditor;
using UnityEngine;
namespace RogueLike25D.Editor
{
    public static class HudAssetUpgrade
    {
        public static void Apply()
        {
            if(SortingLayer.NameToID("HUD")==0)throw new System.Exception("HUD sorting layer is missing; check TagManager.asset before building.");
            const string path="Assets/Resources/HUD/warrior-ui-atlas.png";
            var importer=AssetImporter.GetAtPath(path) as TextureImporter;
            if(!importer)throw new System.Exception("HUD icon atlas missing");
            importer.textureType=TextureImporterType.Default;importer.alphaIsTransparency=true;
            importer.mipmapEnabled=true;importer.npotScale=TextureImporterNPOTScale.None;importer.maxTextureSize=2048;
            importer.textureCompression=TextureImporterCompression.Uncompressed;importer.filterMode=FilterMode.Trilinear;importer.wrapMode=TextureWrapMode.Clamp;
            importer.SaveAndReimport();
        }
    }
}
