using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using RogueLike25D.GAS;
namespace RogueLike25D.Editor
{
    public static class WoodlandAssetBuilder
    {
        public const string Root="Assets/Resources/Environments/Pine";
        public const string Source="Assets/Art/Environments/Pine";
        private const string Prefabs="Assets/Prefabs/Environments/Pine";
        public static void Build()
        {
            Directory.CreateDirectory(Root+"/Sprites");Directory.CreateDirectory(Prefabs);AssetDatabase.Refresh();
            var trees=Import("pine-trees.png",true);var props=Import("pine-props.png",true);var soil=Import("pine-ground.png",false);
            ValidateAlpha(trees);ValidateAlpha(props);
            var library=AssetDatabase.LoadAssetAtPath<WoodlandLibrary>(Root+"/WoodlandLibrary.asset");
            if(!library){library=ScriptableObject.CreateInstance<WoodlandLibrary>();AssetDatabase.CreateAsset(library,Root+"/WoodlandLibrary.asset");}
            library.obstacleLayer=EnsureLayer();
            var treeMaterial=Material("Trees","RogueLike25D/WoodlandPaper",trees);
            var propMaterial=Material("Props","RogueLike25D/WoodlandPaper",props);
            library.ground=Material("Ground","RogueLike25D/WoodlandGround",soil);library.ground.SetFloat("_TileSize",18);EditorUtility.SetDirty(library.ground);
            library.shadow=Material("ContactShadow","RogueLike25D/WoodlandShadow",null);
            library.shadowMesh=AssetDatabase.LoadAssetAtPath<Mesh>(Root+"/ShadowQuad.asset");
            if(!library.shadowMesh)
            {
                var mesh=new Mesh{name="Ground contact shadow"};
                mesh.vertices=new[]{new Vector3(-0.5f,0,-0.5f),new Vector3(0.5f,0,-0.5f),new Vector3(-0.5f,0,0.5f),new Vector3(0.5f,0,0.5f)};
                mesh.uv=new[]{Vector2.zero,Vector2.right,Vector2.up,Vector2.one};mesh.triangles=new[]{0,2,1,1,2,3};mesh.RecalculateNormals();mesh.RecalculateBounds();
                AssetDatabase.CreateAsset(mesh,Root+"/ShadowQuad.asset");library.shadowMesh=mesh;
            }
            string[] names={"PineTall","PineBent","Birch","MossBoulder","MossStones","OldStump","ThornBush","TwigShrub","GrassTuft"};
            float[] heights={4.3f,3.6f,3.9f,1.15f,0.65f,1.0f,0.65f,0.7f,0.32f};
            float[] radii={0.33f,0.30f,0.28f,0.58f,0.36f,0.48f,0,0,0};
            float[] blockers={2.4f,2.4f,2.2f,2,1.8f,1.9f,0,0,0};
            library.props=new WoodlandDefinition[9];var treePixels=trees.GetPixels32();var propPixels=props.GetPixels32();
            for(int i=0;i<9;i++)
            {
                var texture=i<3?trees:props;var pixels=i<3?treePixels:propPixels;
                var rect=Bounds(pixels,texture.width,texture.height,i<3?i:i-3,i<3?1:2);
                string path=Root+"/Sprites/"+names[i]+".asset";var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if(!sprite){sprite=Sprite.Create(texture,rect,GroundPivot(pixels,texture.width,rect),rect.height/heights[i],0,SpriteMeshType.FullRect);sprite.name=names[i];AssetDatabase.CreateAsset(sprite,path);}
                library.props[i]=new WoodlandDefinition{id=names[i],sprite=sprite,material=i<3?treeMaterial:propMaterial,height=heights[i],radius=radii[i],blockerHeight=blockers[i],solid=i<6,canopy=i<3};
            }
            EditorUtility.SetDirty(library);AssetDatabase.SaveAssets();
            for(int i=0;i<9;i++)
            {
                var item=new GameObject(names[i]);item.AddComponent<WoodlandProp>().Configure(library,i);
                library.props[i].prefab=PrefabUtility.SaveAsPrefabAsset(item,Prefabs+"/"+names[i]+".prefab");UnityEngine.Object.DestroyImmediate(item);
            }
            EditorUtility.SetDirty(library);AssetDatabase.SaveAssets();if(!library.IsReady)throw new Exception("Woodland library incomplete.");
            foreach(var material in new[]{treeMaterial,propMaterial,library.ground,library.shadow})if(ShaderUtil.ShaderHasError(material.shader))throw new Exception("Woodland shader error.");
        }
        private static Texture2D Import(string name,bool transparent)
        {
            string path=Source+"/"+name;var importer=AssetImporter.GetAtPath(path) as TextureImporter;
            if(!importer)throw new Exception("Missing woodland source "+name);
            importer.textureType=TextureImporterType.Default;importer.isReadable=true;importer.alphaIsTransparency=transparent;importer.mipmapEnabled=!transparent;
            importer.npotScale=TextureImporterNPOTScale.None;importer.textureCompression=TextureImporterCompression.Uncompressed;
            importer.wrapMode=transparent?TextureWrapMode.Clamp:TextureWrapMode.Repeat;importer.filterMode=FilterMode.Bilinear;importer.maxTextureSize=4096;importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
        private static void ValidateAlpha(Texture2D texture)
        {
            var pixels=texture.GetPixels32();int transparent=0;foreach(var pixel in pixels)if(pixel.a<8)transparent++;
            if(transparent<pixels.Length/5)throw new Exception("Woodland atlas needs genuine transparency.");
        }
        private static Rect Bounds(Color32[] pixels,int width,int height,int cell,int rows)
        {
            int x0=cell%3*width/3,x1=(cell%3+1)*width/3;
            int y0=height-(cell/3+1)*height/rows,y1=height-cell/3*height/rows;
            int left=x1,right=x0,bottom=y1,top=y0,count=0;
            for(int y=y0;y<y1;y++)for(int x=x0;x<x1;x++)if(pixels[y*width+x].a>=128)
            {left=Mathf.Min(left,x);right=Mathf.Max(right,x);bottom=Mathf.Min(bottom,y);top=Mathf.Max(top,y);count++;}
            if(count<100)throw new Exception("Missing woodland atlas cell "+cell);
            left=Mathf.Max(x0,left-2);right=Mathf.Min(x1-1,right+2);bottom=Mathf.Max(y0,bottom-2);top=Mathf.Min(y1-1,top+2);
            return new Rect(left,bottom,right-left+1,top-bottom+1);
        }
        private static Vector2 GroundPivot(Color32[] pixels,int width,Rect rect)
        {
            double total=0,count=0;
            for(int y=(int)rect.y;y<rect.y+rect.height*0.1f;y++)for(int x=(int)rect.x;x<rect.xMax;x++)if(pixels[y*width+x].a>=128){total+=x+0.5;count++;}
            return new Vector2(count>0?((float)(total/count)-rect.x)/rect.width:0.5f,2/rect.height);
        }        private static Material Material(string name,string shaderName,Texture texture)
        {
            string path=Root+"/"+name+".mat";var material=AssetDatabase.LoadAssetAtPath<Material>(path);
            var shader=Shader.Find(shaderName);if(!shader)throw new Exception("Missing "+shaderName);
            if(!material){material=new Material(shader);AssetDatabase.CreateAsset(material,path);}else material.shader=shader;
            if(texture)material.SetTexture("_BaseMap",texture);EditorUtility.SetDirty(material);return material;
        }
        private static int EnsureLayer()
        {
            int existing=LayerMask.NameToLayer("Woodland");if(existing>=0)return existing;
            var manager=new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);var layers=manager.FindProperty("layers");
            for(int i=8;i<32;i++)if(string.IsNullOrEmpty(layers.GetArrayElementAtIndex(i).stringValue))
            {layers.GetArrayElementAtIndex(i).stringValue="Woodland";manager.ApplyModifiedProperties();return i;}
            throw new Exception("No free layer for woodland obstacles.");
        }
        public static void UpgradeScenes()
        {
            foreach(string path in new[]{"Assets/Scenes/RogueLike25D.unity",GASAssetBuilder.ScenePath})
            {
                var scene=EditorSceneManager.OpenScene(path,OpenSceneMode.Single);var movement=UnityEngine.Object.FindAnyObjectByType<PlayerController25D>();
                if(!movement)throw new Exception("Scene player missing.");
                var environment=UnityEngine.Object.FindAnyObjectByType<WoodlandEnvironment>();
                if(!environment)environment=new GameObject("Pine woodland").AddComponent<WoodlandEnvironment>();
                environment.library=AssetDatabase.LoadAssetAtPath<WoodlandLibrary>(Root+"/WoodlandLibrary.asset");environment.Initialize(movement.transform);
                if(!movement.GetComponent<WoodlandActorSorting>())movement.gameObject.AddComponent<WoodlandActorSorting>();
                var paper=movement.GetComponentInChildren<SootPaperAnimator>();
                if(paper&&!paper.GetComponent<SortingGroup>())paper.gameObject.AddComponent<SortingGroup>();
                EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            }
            AssetDatabase.SaveAssets();Debug.Log("[Woodland] A pine clearing installed in both gameplay scenes; other concepts preserved.");
        }
    }
}
