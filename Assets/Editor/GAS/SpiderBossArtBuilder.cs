using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using RogueLike25D.GAS;
namespace RogueLike25D.Editor
{
    [InitializeOnLoad]
    public static class SpiderBossArtBuilder
    {
        private const string Atlas="Assets/Art/Bosses/MoonSpider/moon-spider-atlas.png",Root="Assets/Resources/Bosses/MoonSpider";
        static SpiderBossArtBuilder(){EditorApplication.delayCall+=Ready;}
        private static void Ready(){if(EditorApplication.isCompiling||EditorApplication.isUpdating){EditorApplication.delayCall+=Ready;return;}if(EditorApplication.isPlayingOrWillChangePlaymode)return;if(File.Exists(Atlas)&&!File.Exists(Root+"/ArtLibrary.asset"))Build();}
        public static void Build()
        {
            Directory.CreateDirectory(Root+"/Sprites");AssetDatabase.Refresh();var importer=AssetImporter.GetAtPath(Atlas) as TextureImporter;if(!importer)throw new InvalidDataException("Spider boss atlas missing");importer.textureType=TextureImporterType.Default;importer.isReadable=true;importer.alphaIsTransparency=true;importer.mipmapEnabled=false;importer.npotScale=TextureImporterNPOTScale.None;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.maxTextureSize=4096;importer.filterMode=FilterMode.Bilinear;importer.wrapMode=TextureWrapMode.Clamp;importer.SaveAndReimport();var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(Atlas);var pixels=texture.GetPixels32();int transparent=0;foreach(var p in pixels)if(p.a<8)transparent++;if(transparent<pixels.Length/4)throw new InvalidDataException("Spider boss requires real transparency");
            var rects=new Rect[6];int maxHeight=0;for(int row=0;row<2;row++)for(int col=0;col<3;col++){int x0=col*texture.width/3,x1=(col+1)*texture.width/3,y0=texture.height-(row+1)*texture.height/2,y1=texture.height-row*texture.height/2,l=x1,r=x0,b=y1,t=y0,n=0;for(int y=y0;y<y1;y++)for(int x=x0;x<x1;x++)if(pixels[y*texture.width+x].a>=32){l=Math.Min(l,x);r=Math.Max(r,x);b=Math.Min(b,y);t=Math.Max(t,y);n++;}if(n<1000)throw new InvalidDataException("Empty spider pose");rects[row*3+col]=new Rect(l,b,r-l+1,t-b+1);maxHeight=Math.Max(maxHeight,t-b+1);}
            var art=AssetDatabase.LoadAssetAtPath<SpiderBossArt>(Root+"/ArtLibrary.asset");if(!art){art=ScriptableObject.CreateInstance<SpiderBossArt>();AssetDatabase.CreateAsset(art,Root+"/ArtLibrary.asset");}art.poses=new Sprite[6];for(int i=0;i<6;i++){var rect=rects[i];float center=(i%3+.5f)*texture.width/3;string path=Root+"/Sprites/pose_"+i+".asset";var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(path);if(!sprite){sprite=Sprite.Create(texture,rect,new Vector2(Mathf.Clamp01((center-rect.x)/rect.width),0),maxHeight/4.8f,0,SpriteMeshType.FullRect);sprite.name="MoonSpider_"+(SpiderBossPose)i;AssetDatabase.CreateAsset(sprite,path);}art.poses[i]=sprite;}
            var material=AssetDatabase.LoadAssetAtPath<Material>(Root+"/Paper.mat");if(!material){material=new Material(Resources.Load<Shader>("Gameplay/EnemyPaper"));AssetDatabase.CreateAsset(material,Root+"/Paper.mat");}material.SetTexture("_BaseMap",texture);material.SetColor("_BaseColor",Color.white);material.SetFloat("_Cutoff",.12f);material.SetFloat("_HitFlash",0);material.SetFloat("_Dissolve",0);EditorUtility.SetDirty(material);art.material=material;EditorUtility.SetDirty(art);AssetDatabase.SaveAssets();if(!art.IsReady||ShaderUtil.ShaderHasError(material.shader))throw new InvalidDataException("Spider boss art invalid");Directory.CreateDirectory("Verification");File.WriteAllText("Verification/spider-art-result.json","{\"passed\":true,\"poses\":6,\"transparentPixels\":"+transparent+",\"totalPixels\":"+pixels.Length+"}");Debug.Log("[SPIDER ART] selected B / six poses / transparency / shader PASS");
        }
    }
}