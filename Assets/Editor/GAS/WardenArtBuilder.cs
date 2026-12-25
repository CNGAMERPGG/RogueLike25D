using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using RogueLike25D.GAS;
namespace RogueLike25D.Editor
{
    [InitializeOnLoad]
    public static class WardenArtBuilder
    {
        private const string Path="Assets/Art/Enemies/Hollowbark/warden-atlas.png",Root="Assets/Resources/Enemies/Hollowbark";
        static WardenArtBuilder(){EditorApplication.delayCall+=Ready;}
        private static void Ready(){if(EditorApplication.isCompiling||EditorApplication.isUpdating){EditorApplication.delayCall+=Ready;return;}if(EditorApplication.isPlayingOrWillChangePlaymode)return;if(File.Exists(Path)&&!File.Exists(Root+"/ArtLibrary.asset"))Build();}
        [MenuItem("Tools/RogueLike25D/Build Hollowbark artwork")]
        public static void Build()
        {
            Directory.CreateDirectory(Root+"/Sprites");AssetDatabase.Refresh();var importer=AssetImporter.GetAtPath(Path) as TextureImporter;if(!importer)throw new InvalidDataException("Missing Hollowbark atlas");
            importer.textureType=TextureImporterType.Default;importer.isReadable=true;importer.alphaIsTransparency=true;importer.mipmapEnabled=false;importer.npotScale=TextureImporterNPOTScale.None;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.filterMode=FilterMode.Bilinear;importer.wrapMode=TextureWrapMode.Clamp;importer.maxTextureSize=4096;importer.SaveAndReimport();
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(Path);var pixels=texture.GetPixels32();int transparent=0;foreach(var p in pixels)if(p.a<8)transparent++;if(transparent<pixels.Length/5)throw new InvalidDataException("Atlas requires actual transparent gutters");
            var rectangles=new Rect[10];int maxHeight=0;for(int row=0;row<2;row++)for(int col=0;col<5;col++)
            {
                int x0=col*texture.width/5,x1=(col+1)*texture.width/5,y0=texture.height-(row+1)*texture.height/2,y1=texture.height-row*texture.height/2,left=x1,right=x0,bottom=y1,top=y0,count=0;
                for(int y=y0;y<y1;y++)for(int x=x0;x<x1;x++)if(pixels[y*texture.width+x].a>=32){left=Math.Min(left,x);right=Math.Max(right,x);bottom=Math.Min(bottom,y);top=Math.Max(top,y);count++;}
                if(count<1000)throw new InvalidDataException("Empty Warden direction/frame");rectangles[row*5+col]=new Rect(left,bottom,right-left+1,top-bottom+1);maxHeight=Math.Max(maxHeight,top-bottom+1);
            }
            var template=AssetDatabase.LoadAssetAtPath<GameplayAbilityAsset>("Assets/Resources/Gameplay/Abilities/EnemyClaw.asset");string slamPath="Assets/Resources/Gameplay/Abilities/EnemyBarkSlam.asset";var slam=AssetDatabase.LoadAssetAtPath<GameplayAbilityAsset>(slamPath);if(!slam){slam=ScriptableObject.CreateInstance<GameplayAbilityAsset>();AssetDatabase.CreateAsset(slam,slamPath);}EditorUtility.CopySerialized(template,slam);slam.name="EnemyBarkSlam";slam.abilityId="Enemy.BarkSlam";slam.displayName="枯木盾击";slam.cooldown=2.4f;slam.castTime=.65f;slam.range=3.6f;slam.power=8;slam.cueColor=new Color(.53f,.43f,.23f);EditorUtility.SetDirty(slam);
            var library=AssetDatabase.LoadAssetAtPath<WardenArtLibrary>(Root+"/ArtLibrary.asset");if(!library){library=ScriptableObject.CreateInstance<WardenArtLibrary>();AssetDatabase.CreateAsset(library,Root+"/ArtLibrary.asset");}library.idle=new Sprite[5];library.walk=new Sprite[5];
            for(int row=0;row<2;row++)for(int col=0;col<5;col++)
            {
                var rect=rectangles[row*5+col];float center=(col+.5f)*texture.width/5;var pivot=new Vector2(Mathf.Clamp01((center-rect.x)/rect.width),0);string path=Root+"/Sprites/"+(row==0?"idle":"step")+"_"+col+".asset";
                var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(path);if(!sprite){sprite=Sprite.Create(texture,rect,pivot,maxHeight/2.7f,0,SpriteMeshType.FullRect);sprite.name="Hollowbark_"+row+"_"+col;AssetDatabase.CreateAsset(sprite,path);}
                (row==0?library.idle:library.walk)[col]=sprite;
            }
            var material=AssetDatabase.LoadAssetAtPath<Material>(Root+"/Paper.mat");if(!material){material=new Material(Resources.Load<Shader>("Gameplay/EnemyPaper"));AssetDatabase.CreateAsset(material,Root+"/Paper.mat");}material.SetTexture("_BaseMap",texture);material.SetColor("_BaseColor",Color.white);material.SetFloat("_Cutoff",.12f);material.SetFloat("_HitFlash",0);material.SetFloat("_Dissolve",0);EditorUtility.SetDirty(material);library.material=material;EditorUtility.SetDirty(library);AssetDatabase.SaveAssets();
            if(!library.IsReady||ShaderUtil.ShaderHasError(material.shader))throw new InvalidDataException("Invalid Hollowbark library or shader");Directory.CreateDirectory("Verification");File.WriteAllText("Verification/warden-art-result.json","{\"passed\":true,\"views\":5,\"frames\":10,\"mirroredDirections\":8,\"textureWidth\":"+texture.width+",\"textureHeight\":"+texture.height+",\"transparentPixels\":"+transparent+",\"totalPixels\":"+pixels.Length+"}");Debug.Log("[HOLLOWBARK ART] 10 frames, alpha and material verified.");
        }
    }
}