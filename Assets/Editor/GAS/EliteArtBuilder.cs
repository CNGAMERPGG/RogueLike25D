using System;using System.IO;using System.Collections.Generic;using UnityEditor;using UnityEngine;using RogueLike25D.GAS;
namespace RogueLike25D.Editor
{
    public static class EliteArtBuilder
    {
        [Serializable]private class Anchor{public string variant;public int row,column;public float pivotX,pivotY,pixelsPerUnit;}
        [Serializable]private class Report{public bool passed=true;public int views=5,poses=3,variants=3;public Anchor[] anchors;}
        public static void Build()
        {
            var report=new List<Anchor>();BuildOne("AshAntler","E1-atlas.png",3.1f,report);BuildOne("HollowBell","E2-atlas.png",2.7f,report);BuildOne("LanternMoth","E3-atlas.png",3f,report);Directory.CreateDirectory("Verification");File.WriteAllText("Verification/elite-art-result.json",JsonUtility.ToJson(new Report{anchors=report.ToArray()},true));
        }
        private static void BuildOne(string variant,string filename,float height,List<Anchor> report)
        {
            string folder="Assets/Resources/Enemies/Elites/"+variant,path=folder+"/"+filename;AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Default;importer.alphaIsTransparency=true;importer.isReadable=true;importer.mipmapEnabled=false;importer.npotScale=TextureImporterNPOTScale.None;importer.wrapMode=TextureWrapMode.Clamp;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.maxTextureSize=4096;importer.filterMode=FilterMode.Bilinear;importer.SaveAndReimport();
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);foreach(var point in new[]{new Vector2Int(2,2),new Vector2Int(texture.width-3,2),new Vector2Int(2,texture.height-3),new Vector2Int(texture.width-3,texture.height-3)})if(texture.GetPixel(point.x,point.y).a>.08f)throw new Exception("Elite atlas has a visible corner background: "+variant);
            var material=AssetDatabase.LoadAssetAtPath<Material>(folder+"/Paper.mat");if(!material){material=new Material(Shader.Find("RogueLike25D/EnemyPaper"));AssetDatabase.CreateAsset(material,folder+"/Paper.mat");}material.SetTexture("_BaseMap",texture);material.SetFloat("_Cutoff",.15f);
            var library=AssetDatabase.LoadAssetAtPath<EliteArtLibrary>(folder+"/ArtLibrary.asset");if(!library){library=ScriptableObject.CreateInstance<EliteArtLibrary>();AssetDatabase.CreateAsset(library,folder+"/ArtLibrary.asset");}library.idle=new Sprite[5];library.walk=new Sprite[5];library.cast=new Sprite[5];library.material=material;library.height=height;float ppu=0;
            for(int row=0;row<3;row++)for(int column=0;column<5;column++)
            {
                int x0=column*texture.width/5,x1=(column+1)*texture.width/5,y0=(2-row)*texture.height/3,y1=(3-row)*texture.height/3,w=x1-x0,h=y1-y0,min=y1,max=y0;int dense=Math.Max(5,w/45);
                for(int y=y0;y<y1;y++){int count=0;for(int x=x0;x<x1;x++)if(texture.GetPixel(x,y).a>.65f)count++;if(count>=dense){min=Math.Min(min,y);max=Math.Max(max,y);}}
                if(max<=min)throw new Exception("Empty elite sprite "+variant+row+column);if(ppu==0)ppu=(max-min+1)/height;
                int band=Math.Max(12,(int)((max-min)*.18f)),left=x1,right=x0,run=-1;for(int x=x0;x<=x1;x++){int count=0;if(x<x1)for(int y=min;y<Math.Min(y1,min+band);y++)if(texture.GetPixel(x,y).a>.65f)count++;bool foot=count>=Math.Max(3,band/5);if(foot&&run<0)run=x;if((!foot||x==x1)&&run>=0){if(x-run>=Math.Max(6,w/45)){left=Math.Min(left,run);right=Math.Max(right,x-1);}run=-1;}}
                float anchorX=right>left?(left+right)*.5f:(x0+x1)*.5f;var pivot=new Vector2((anchorX-x0)/w,(float)(min-y0)/h);string pose=row==0?"idle":row==1?"walk":"cast",spritePath=folder+"/"+pose+column+".asset";var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);if(!sprite){sprite=Sprite.Create(texture,new Rect(x0,y0,w,h),pivot,ppu,0,SpriteMeshType.FullRect);sprite.name=pose+column;AssetDatabase.CreateAsset(sprite,spritePath);}if(row==0)library.idle[column]=sprite;else if(row==1)library.walk[column]=sprite;else library.cast[column]=sprite;report.Add(new Anchor{variant=variant,row=row,column=column,pivotX=pivot.x,pivotY=pivot.y,pixelsPerUnit=ppu});
            }
            EditorUtility.SetDirty(material);EditorUtility.SetDirty(library);AssetDatabase.SaveAssets();if(!library.IsReady)throw new Exception("Elite library incomplete: "+variant);
        }
    }
}