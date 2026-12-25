using System;using System.IO;using UnityEditor;using UnityEngine;using RogueLike25D.GAS;
namespace RogueLike25D.Editor
{
    public static class StumpArtBuilder
    {
        public static void Build()
        {
            const string folder="Assets/Resources/Enemies/HollowStump";const string atlasPath=folder+"/M3-atlas.png";
            AssetDatabase.ImportAsset(atlasPath,ImportAssetOptions.ForceSynchronousImport);
            var importer=(TextureImporter)AssetImporter.GetAtPath(atlasPath);importer.textureType=TextureImporterType.Default;importer.alphaIsTransparency=true;importer.isReadable=true;importer.mipmapEnabled=false;importer.npotScale=TextureImporterNPOTScale.None;importer.wrapMode=TextureWrapMode.Clamp;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.maxTextureSize=4096;importer.filterMode=FilterMode.Bilinear;importer.SaveAndReimport();
            var atlas=AssetDatabase.LoadAssetAtPath<Texture2D>(atlasPath);var material=AssetDatabase.LoadAssetAtPath<Material>(folder+"/Paper.mat");if(!material){material=new Material(Shader.Find("RogueLike25D/EnemyPaper"));AssetDatabase.CreateAsset(material,folder+"/Paper.mat");}material.SetTexture("_BaseMap",atlas);material.SetFloat("_Cutoff",.12f);
            var library=AssetDatabase.LoadAssetAtPath<WardenArtLibrary>(folder+"/ArtLibrary.asset");if(!library){library=ScriptableObject.CreateInstance<WardenArtLibrary>();AssetDatabase.CreateAsset(library,folder+"/ArtLibrary.asset");}library.idle=new Sprite[5];library.walk=new Sprite[5];library.material=material;
            for(int row=0;row<2;row++)for(int column=0;column<5;column++)
            {
                int x0=column*atlas.width/5,x1=(column+1)*atlas.width/5,y0=(1-row)*atlas.height/2,y1=(2-row)*atlas.height/2;
                int minX=x1,minY=y1,maxX=x0,maxY=y0;for(int y=y0;y<y1;y++)for(int x=x0;x<x1;x++)if(atlas.GetPixel(x,y).a>.25f){minX=Math.Min(minX,x);maxX=Math.Max(maxX,x);minY=Math.Min(minY,y);maxY=Math.Max(maxY,y);}
                if(maxX<=minX||maxY<=minY)throw new Exception("Empty M3 atlas cell");
                // Sprite rects reference the untouched original alpha atlas; no raster editing.
                var rect=new Rect(Math.Max(x0,minX-2),Math.Max(y0,minY-2),Math.Min(x1,maxX+3)-Math.Max(x0,minX-2),Math.Min(y1,maxY+3)-Math.Max(y0,minY-2));
                string path=folder+"/"+(row==0?"idle":"walk")+column+".asset";var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(path);if(!sprite){sprite=Sprite.Create(atlas,rect,new Vector2(.5f,.015f),110,0,SpriteMeshType.FullRect);sprite.name=(row==0?"idle":"walk")+column;AssetDatabase.CreateAsset(sprite,path);}if(row==0)library.idle[column]=sprite;else library.walk[column]=sprite;
            }
            EditorUtility.SetDirty(material);EditorUtility.SetDirty(library);AssetDatabase.SaveAssets();if(!library.IsReady)throw new Exception("M3 art library incomplete");
        }
    }
}