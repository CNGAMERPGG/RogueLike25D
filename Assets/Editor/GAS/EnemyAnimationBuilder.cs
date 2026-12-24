using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using RogueLike25D.GAS;
namespace RogueLike25D.Editor
{
    [InitializeOnLoad]
    public static class EnemyAnimationBuilder
    {
        private static readonly string[] Facings={"front","front_right","right","back_right","back"};
        static EnemyAnimationBuilder(){EditorApplication.delayCall+=Ready;}
        private static void Ready()
        {
            if(EditorApplication.isCompiling||EditorApplication.isUpdating){EditorApplication.delayCall+=Ready;return;}
            if(EditorApplication.isPlayingOrWillChangePlaymode)return;
            if(!File.Exists("Assets/Art/Enemies/SourceSheets/M1/front-parts.png")||!File.Exists("Assets/Art/Enemies/SourceSheets/R1/back-parts.png"))return;
            if(!File.Exists("Assets/Resources/Enemies/ThornHound/AnimationLibrary.asset")||!File.Exists("Assets/Resources/Enemies/EmberCrow/AnimationLibrary.asset"))Build();
        }
        [MenuItem("Tools/RogueLike25D/Build selected enemy paper animations")]
        public static void Build()
        {
            BuildOne("M1","ThornHound",false);BuildOne("R1","EmberCrow",true);
            AssetDatabase.SaveAssets();
        }
        private static void BuildOne(string id,string name,bool ranged)
        {
            string root="Assets/Resources/Enemies/"+name;
            Directory.CreateDirectory(root+"/Parts");Directory.CreateDirectory(root+"/Materials");AssetDatabase.Refresh();
            var library=AssetDatabase.LoadAssetAtPath<EnemyAnimationLibrary>(root+"/AnimationLibrary.asset");
            if(!library){library=ScriptableObject.CreateInstance<EnemyAnimationLibrary>();AssetDatabase.CreateAsset(library,root+"/AnimationLibrary.asset");}
            library.ranged=ranged;library.directions=new EnemyDirectionArt[5];
            float[] heights=ranged?new[]{1.02f,0.99f,1.5f,0.73f,0.73f,0.28f,0.70f,0.70f,0.30f}:new[]{0.90f,0.82f,0.40f,0.85f,0.85f,0.18f,0.78f,0.78f,0.88f};
            Vector2[] pivots={new Vector2(0.5f,0.07f),new Vector2(0.5f,0),ranged?new Vector2(0.5f,0.25f):new Vector2(0.90f,0.50f),new Vector2(0.5f,0.94f),new Vector2(0.5f,0.94f),new Vector2(0.5f,0.5f),new Vector2(0.5f,0.95f),new Vector2(0.5f,0.95f),ranged?new Vector2(0.5f,0.5f):new Vector2(0.5f,0.06f)};
            for(int f=0;f<5;f++)
            {
                string path="Assets/Art/Enemies/SourceSheets/"+id+"/"+Facings[f]+"-parts.png";
                var importer=AssetImporter.GetAtPath(path) as TextureImporter;if(importer==null)throw new InvalidDataException("Missing enemy source "+path);
                importer.textureType=TextureImporterType.Default;importer.isReadable=true;importer.alphaIsTransparency=true;
                importer.mipmapEnabled=false;importer.npotScale=TextureImporterNPOTScale.None;importer.textureCompression=TextureImporterCompression.Uncompressed;
                importer.filterMode=FilterMode.Bilinear;importer.wrapMode=TextureWrapMode.Clamp;importer.maxTextureSize=2048;importer.SaveAndReimport();
                var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);var pixels=texture.GetPixels32();int clear=0;
                foreach(var p in pixels)if(p.a<8)clear++;
                if(clear<pixels.Length/10)throw new InvalidDataException("Enemy atlas lacks real transparency: "+path);
                var direction=new EnemyDirectionArt{direction=Facings[f],parts=new Sprite[9]};
                for(int i=0;i<9;i++)
                {
                    var rect=Bounds(pixels,texture.width,texture.height,i);
                    string spritePath=root+"/Parts/"+Facings[f]+"_"+i+".asset";
                    var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
                    if(sprite&&Mathf.Abs(sprite.pixelsPerUnit-rect.height/heights[i])>0.001f){AssetDatabase.DeleteAsset(spritePath);sprite=null;}
                    if(!sprite){sprite=Sprite.Create(texture,rect,pivots[i],rect.height/heights[i],0,SpriteMeshType.FullRect);sprite.name=name+"_"+Facings[f]+"_"+i;AssetDatabase.CreateAsset(sprite,spritePath);}
                    direction.parts[i]=sprite;
                }
                string materialPath=root+"/Materials/"+Facings[f]+".mat";
                var material=AssetDatabase.LoadAssetAtPath<Material>(materialPath);
                if(!material){material=new Material(Resources.Load<Shader>("Gameplay/EnemyPaper"));AssetDatabase.CreateAsset(material,materialPath);}
                material.SetTexture("_BaseMap",texture);material.SetColor("_BaseColor",Color.white);material.SetFloat("_Cutoff",0.12f);
                material.SetFloat("_HitFlash",0);material.SetFloat("_Dissolve",0);EditorUtility.SetDirty(material);
                if(ShaderUtil.ShaderHasError(material.shader))throw new InvalidDataException("Enemy paper shader failed.");
                direction.material=material;library.directions[f]=direction;
            }
            EditorUtility.SetDirty(library);
            if(!library.IsReady)throw new InvalidDataException("Enemy library incomplete "+id);
            Debug.Log("[EnemyAnimation] "+id+" validated: 5 views / 45 pieces / alpha / shader.");
        }
        private static Rect Bounds(Color32[] pixels,int width,int height,int part)
        {
            int col=part%3,row=part/3,x0=col*width/3,x1=(col+1)*width/3,y0=height-(row+1)*height/3,y1=height-row*height/3;
            int left=x1,right=x0,bottom=y1,top=y0,count=0;
            for(int y=y0;y<y1;y++)for(int x=x0;x<x1;x++)if(pixels[y*width+x].a>=20){left=Mathf.Min(left,x);right=Mathf.Max(right,x);bottom=Mathf.Min(bottom,y);top=Mathf.Max(top,y);count++;}
            if(count<64)throw new InvalidDataException("Empty enemy part "+part);
            return new Rect(Mathf.Max(x0,left-2),Mathf.Max(y0,bottom-2),Mathf.Min(x1-1,right+2)-Mathf.Max(x0,left-2)+1,Mathf.Min(y1-1,top+2)-Mathf.Max(y0,bottom-2)+1);
        }
    }
}
