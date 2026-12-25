using System;using System.IO;using System.Collections.Generic;using UnityEditor;using UnityEngine;using RogueLike25D.GAS;
namespace RogueLike25D.Editor
{
    public static class GunnerArtBuilder
    {
        [Serializable]private class Anchor{public string variant;public int row,column;public float pivotX,pivotY,pixelsPerUnit;}
        [Serializable]private class Report{public bool passed=true;public int views=5,poses=4,variants=3;public Anchor[] anchors;}
        public static void Build()
        {
            var report=new List<Anchor>();BuildOne("MG","atlas.png",2.35f,report);BuildOne("SG","atlas.png",2.35f,report);BuildOne("Barrel","atlas.png",2.35f,report);BuildIcons();Directory.CreateDirectory("Verification");File.WriteAllText("Verification/gunner-art-result.json",JsonUtility.ToJson(new Report{anchors=report.ToArray()},true));
        }
        private static void BuildIcons()
        {
            string path="Assets/Resources/Characters/Gunner/icons.png";AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Default;importer.alphaIsTransparency=true;importer.isReadable=true;importer.mipmapEnabled=false;importer.npotScale=TextureImporterNPOTScale.None;importer.wrapMode=TextureWrapMode.Clamp;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.maxTextureSize=4096;importer.filterMode=FilterMode.Bilinear;importer.SaveAndReimport();
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);var art=AssetDatabase.LoadAssetAtPath<GunnerArtLibrary>("Assets/Resources/Characters/Gunner/MG/ArtLibrary.asset");art.icons=new Sprite[4];
            for(int i=0;i<4;i++){string file="Assets/Resources/Characters/Gunner/icon"+i+".asset";var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(file);if(!sprite){int x=i*texture.width/4,x1=(i+1)*texture.width/4;int left=x1,right=x,bottom=texture.height,top=0;for(int y=0;y<texture.height;y++)for(int a=x;a<x1;a++)if(texture.GetPixel(a,y).a>.5f){left=Math.Min(left,a);right=Math.Max(right,a);bottom=Math.Min(bottom,y);top=Math.Max(top,y);}if(right<=left||top<=bottom)throw new Exception("Empty gunner icon");sprite=Sprite.Create(texture,new Rect(left,bottom,right-left+1,top-bottom+1),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);AssetDatabase.CreateAsset(sprite,file);}art.icons[i]=sprite;}
            EditorUtility.SetDirty(art);AssetDatabase.SaveAssets();
        }
        private static void BuildOne(string variant,string filename,float height,List<Anchor> report)
        {
            string folder="Assets/Resources/Characters/Gunner/"+variant,path=folder+"/"+filename;AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Default;importer.alphaIsTransparency=true;importer.isReadable=true;importer.mipmapEnabled=false;importer.npotScale=TextureImporterNPOTScale.None;importer.wrapMode=TextureWrapMode.Clamp;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.maxTextureSize=4096;importer.filterMode=FilterMode.Bilinear;importer.SaveAndReimport();
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);foreach(var point in new[]{new Vector2Int(2,2),new Vector2Int(texture.width-3,2),new Vector2Int(2,texture.height-3),new Vector2Int(texture.width-3,texture.height-3)})if(texture.GetPixel(point.x,point.y).a>.08f)throw new Exception("Elite atlas has a visible corner background: "+variant);
            var material=AssetDatabase.LoadAssetAtPath<Material>(folder+"/Paper.mat");if(!material){material=new Material(Shader.Find("RogueLike25D/GunnerPaper"));AssetDatabase.CreateAsset(material,folder+"/Paper.mat");}material.SetTexture("_BaseMap",texture);material.SetFloat("_Cutoff",.15f);
            var library=AssetDatabase.LoadAssetAtPath<GunnerArtLibrary>(folder+"/ArtLibrary.asset");if(!library){library=ScriptableObject.CreateInstance<GunnerArtLibrary>();AssetDatabase.CreateAsset(library,folder+"/ArtLibrary.asset");}library.poses=new Sprite[20];library.material=material;library.height=height;float ppu=0;
            for(int row=0;row<4;row++)for(int column=0;column<5;column++)
            {
                int x0=column*texture.width/5,x1=(column+1)*texture.width/5,y0=(3-row)*texture.height/4,y1=(4-row)*texture.height/4,w=x1-x0,h=y1-y0,min=y1,max=y0;int dense=Math.Max(5,w/45);
                for(int y=y0;y<y1;y++){int count=0;for(int x=x0;x<x1;x++)if(texture.GetPixel(x,y).a>.65f)count++;if(count>=dense){min=Math.Min(min,y);max=Math.Max(max,y);}}
                if(max<=min)throw new Exception("Empty elite sprite "+variant+row+column);if(ppu==0)ppu=(max-min+1)/height;
                int band=Math.Max(12,(int)((max-min)*.18f)),left=x1,right=x0,run=-1;for(int x=x0;x<=x1;x++){int count=0;if(x<x1)for(int y=min;y<Math.Min(y1,min+band);y++)if(texture.GetPixel(x,y).a>.65f)count++;bool foot=count>=Math.Max(3,band/5);if(foot&&run<0)run=x;if((!foot||x==x1)&&run>=0){if(x-run>=Math.Max(6,w/45)){left=Math.Min(left,run);right=Math.Max(right,x-1);}run=-1;}}
                float anchorX=right>left?(left+right)*.5f:(x0+x1)*.5f;var pivot=new Vector2((anchorX-x0)/w,(float)(min-y0)/h);string pose=row==0?"idle":row==1?"walk":row==2?"fire":"reload",spritePath=folder+"/"+pose+column+".asset";var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);if(!sprite){sprite=Sprite.Create(texture,new Rect(x0,y0,w,h),pivot,ppu,0,SpriteMeshType.FullRect);sprite.name=pose+column;AssetDatabase.CreateAsset(sprite,spritePath);}library.poses[row*5+column]=sprite;report.Add(new Anchor{variant=variant,row=row,column=column,pivotX=pivot.x,pivotY=pivot.y,pixelsPerUnit=ppu});
            }
            var front=library.poses[0];string portraitPath=folder+"/portrait.asset";library.portrait=AssetDatabase.LoadAssetAtPath<Sprite>(portraitPath);if(!library.portrait){var rect=front.rect;rect.x+=rect.width*.18f;rect.width*=.76f;rect.y+=rect.height*.43f;rect.height*=.55f;library.portrait=Sprite.Create(texture,rect,new Vector2(.5f,.5f),ppu,0,SpriteMeshType.FullRect);AssetDatabase.CreateAsset(library.portrait,portraitPath);}EditorUtility.SetDirty(material);EditorUtility.SetDirty(library);AssetDatabase.SaveAssets();if(!library.IsReady)throw new Exception("Elite library incomplete: "+variant);
        }
    }
}