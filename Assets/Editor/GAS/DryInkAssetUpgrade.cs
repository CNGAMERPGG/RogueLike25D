using System;
using UnityEditor;
using UnityEngine;
namespace RogueLike25D.Editor
{
    public static class DryInkAssetUpgrade
    {
        public static void Apply()
        {
            const string path="Assets/Art/VFX/DryInkA/brush-stroke.png";
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Default;
            importer.alphaSource=TextureImporterAlphaSource.FromInput;importer.alphaIsTransparency=true;importer.isReadable=true;
            importer.mipmapEnabled=true;importer.mipMapsPreserveCoverage=false;importer.filterMode=FilterMode.Trilinear;importer.anisoLevel=4;
            importer.wrapMode=TextureWrapMode.Clamp;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.maxTextureSize=2048;importer.SaveAndReimport();
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);var pixels=texture.GetPixels32();int minX=texture.width,minY=texture.height,maxX=0,maxY=0,clear=0,solid=0;
            for(int y=0;y<texture.height;y++)for(int x=0;x<texture.width;x++){var c=pixels[y*texture.width+x];if(c.a==0)clear++;if(c.a>200){solid++;minX=Mathf.Min(minX,x);maxX=Mathf.Max(maxX,x);minY=Mathf.Min(minY,y);maxY=Mathf.Max(maxY,y);}}
            if(clear<pixels.Length/4||solid<1000)throw new Exception("Dry brush requires real transparent gutters and a solid core.");
            minX=Mathf.Max(0,minX-3);minY=Mathf.Max(0,minY-3);maxX=Mathf.Min(texture.width-1,maxX+3);maxY=Mathf.Min(texture.height-1,maxY+3);
            var shader=Shader.Find("RogueLike25D/InkDryBrush");if(!shader||ShaderUtil.ShaderHasError(shader))throw new Exception("Dry ink shader invalid.");
            const string matPath="Assets/Resources/Gameplay/InkDryBrush.mat";var mat=AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if(!mat){mat=new Material(shader);AssetDatabase.CreateAsset(mat,matPath);}mat.shader=shader;mat.mainTexture=texture;
            mat.SetVector("_BrushUVRect",new Vector4((float)minX/texture.width,(float)minY/texture.height,(float)(maxX-minX)/texture.width,(float)(maxY-minY)/texture.height));EditorUtility.SetDirty(mat);AssetDatabase.SaveAssets();
            var shadowShader=Shader.Find("RogueLike25D/PaperGroundShadow");if(!shadowShader||ShaderUtil.ShaderHasError(shadowShader))throw new Exception("Ground shadow shader invalid.");
            const string shadowPath="Assets/Resources/Gameplay/PaperGroundShadow.mat";var shadow=AssetDatabase.LoadAssetAtPath<Material>(shadowPath);
            if(!shadow){shadow=new Material(shadowShader);AssetDatabase.CreateAsset(shadow,shadowPath);}var clean=new Material(shadowShader){name="PaperGroundShadow"};clean.SetColor("_ShadowColor",new Color(.10f,.095f,.08f,1));EditorUtility.CopySerialized(clean,shadow);UnityEngine.Object.DestroyImmediate(clean);EditorUtility.SetDirty(shadow);AssetDatabase.SaveAssets();
            Debug.Log("[DRY INK A] RGBA texture, occupied bounds, shader and material verified.");
        }
    }
}