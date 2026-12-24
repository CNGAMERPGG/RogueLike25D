using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using RogueLike25D.GAS;
namespace RogueLike25D.Editor
{
    [InitializeOnLoad] public static class PlayerWeaponBuilder
    {
        private const string Source="Assets/Art/Characters/Soot/Weapons/katana-parts.png";
        private const string Root="Assets/Resources/Characters/Soot/Weapons";
        static PlayerWeaponBuilder(){EditorApplication.delayCall+=Ready;}
        private static void Ready()
        {
            if(EditorApplication.isCompiling||EditorApplication.isUpdating){EditorApplication.delayCall+=Ready;return;}
            if(EditorApplication.isPlayingOrWillChangePlaymode||!File.Exists(Source)||File.Exists(Root+"/WeaponLibrary.asset"))return;
            Build();
        }
        public static void Build()
        {
            Directory.CreateDirectory(Root);AssetDatabase.Refresh();
            var importer=AssetImporter.GetAtPath(Source) as TextureImporter;if(importer==null)throw new Exception("Katana source missing.");
            importer.textureType=TextureImporterType.Default;importer.alphaIsTransparency=true;importer.isReadable=true;
            importer.textureCompression=TextureImporterCompression.Uncompressed;importer.mipmapEnabled=false;importer.npotScale=TextureImporterNPOTScale.None;
            importer.filterMode=FilterMode.Bilinear;importer.wrapMode=TextureWrapMode.Clamp;importer.maxTextureSize=2048;importer.SaveAndReimport();
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(Source);var pixels=texture.GetPixels32();int clear=0;foreach(var pixel in pixels)if(pixel.a<8)clear++;
            if(clear<pixels.Length/5)throw new Exception("Katana atlas must have real alpha.");
            var library=AssetDatabase.LoadAssetAtPath<PlayerWeaponLibrary>(Root+"/WeaponLibrary.asset");
            if(!library){library=ScriptableObject.CreateInstance<PlayerWeaponLibrary>();AssetDatabase.CreateAsset(library,Root+"/WeaponLibrary.asset");}
            var parts=new Sprite[3];string[] names={"Katana","Scabbard","Hilt"};float[] heights={1.45f,1.06f,0.30f};
            Vector2[] pivots={new Vector2(0.5f,0.12f),new Vector2(0.5f,0.97f),new Vector2(0.5f,0.04f)};
            for(int i=0;i<3;i++)
            {
                int x0=i*texture.width/3,x1=(i+1)*texture.width/3,left=x1,right=x0,bottom=texture.height,top=0,count=0;
                for(int y=0;y<texture.height;y++)for(int x=x0;x<x1;x++)if(pixels[y*texture.width+x].a>=20){left=Mathf.Min(left,x);right=Mathf.Max(right,x);bottom=Mathf.Min(bottom,y);top=Mathf.Max(top,y);count++;}
                if(count<100)throw new Exception("Missing weapon part "+i);
                var rect=new Rect(Mathf.Max(x0,left-2),Mathf.Max(0,bottom-2),Mathf.Min(x1-1,right+2)-Mathf.Max(x0,left-2)+1,Mathf.Min(texture.height-1,top+2)-Mathf.Max(0,bottom-2)+1);
                string path=Root+"/"+names[i]+".asset";var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if(!sprite){sprite=Sprite.Create(texture,rect,pivots[i],rect.height/heights[i],0,SpriteMeshType.FullRect);sprite.name="Soot "+names[i];AssetDatabase.CreateAsset(sprite,path);}
                parts[i]=sprite;
            }
            string materialPath=Root+"/WeaponPaper.mat";var material=AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if(!material){material=new Material(Shader.Find("RogueLike25D/PaperCutout"));AssetDatabase.CreateAsset(material,materialPath);}
            material.SetTexture("_BaseMap",texture);material.SetColor("_BaseColor",Color.white);material.SetFloat("_Cutoff",0.12f);EditorUtility.SetDirty(material);
            library.blade=parts[0];library.scabbard=parts[1];library.hilt=parts[2];library.material=material;EditorUtility.SetDirty(library);
            AssetDatabase.SaveAssets();if(!library.IsReady)throw new Exception("Player weapon library invalid.");
        }
    }
}
