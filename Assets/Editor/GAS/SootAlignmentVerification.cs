using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
namespace RogueLike25D.Editor
{
    public static class SootAlignmentVerification
    {
        public static void Verify()
        {
            var pixels=new Color32[90*90];
            for(int y=65;y<85;y++)for(int x=48;x<58;x++)pixels[y*90+x]=new Color32(255,255,255,255);
            pixels[75*90+30]=new Color32(255,255,255,255);
            if(SootBodyBounds.Find(pixels,90,90).x!=46)throw new Exception("Neighbour ink must not shift body crop.");
            pixels[75*90+45]=new Color32(255,255,255,255);
            if(SootBodyBounds.Find(pixels,90,90).x!=43)throw new Exception("Nearby body detail must be retained.");
            bool emptyRejected=false;try{SootBodyBounds.Find(new Color32[8100],90,90);}catch(InvalidOperationException){emptyRejected=true;}
            if(!emptyRejected)throw new Exception("Empty torso must be rejected.");
            var library=Resources.Load<SootAnimationLibrary>("Characters/Soot/Clean/SootLibrary");
            var body=library.directions[1].parts[1];
            if(body.bounds.size.x>0.5f)throw new Exception("Front-right torso still contains neighbouring whiskers.");
            string guid=AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(body));
            if(guid!="18351c0ee827d3f4ca68b6954ff995ef")throw new Exception("Existing torso GUID changed.");
            Directory.CreateDirectory("Verification");
            Capture(library,body);
            File.WriteAllText("Verification/soot-alignment-result.json","{\"passed\":true,\"checks\":5,\"torsoWidth\":"+body.bounds.size.x.ToString(System.Globalization.CultureInfo.InvariantCulture)+",\"preservedGuid\":\""+guid+"\"}");
        }
        private static void Capture(SootAnimationLibrary library,Sprite body)
        {
            var oldLibrary=ScriptableObject.CreateInstance<SootAnimationLibrary>();
            oldLibrary.directions=(SootDirectionParts[])library.directions.Clone();
            var original=library.directions[1];
            var direction=new SootDirectionParts{direction=original.direction,parts=(Sprite[])original.parts.Clone(),material=original.material};
            oldLibrary.directions[1]=direction;
            var texture=body.texture;var pixels=texture.GetPixels32();int w=texture.width,h=texture.height;
            int left=2*w/3,right=w/3,bottom=h,top=h-h/3;
            for(int y=h-h/3;y<h;y++)for(int x=w/3;x<2*w/3;x++)if(pixels[y*w+x].a>=20)
            {left=Mathf.Min(left,x);right=Mathf.Max(right,x);bottom=Mathf.Min(bottom,y);top=Mathf.Max(top,y);}
            var rect=new Rect(Mathf.Max(w/3,left-2),Mathf.Max(h-h/3,bottom-2),Mathf.Min(2*w/3-1,right+2)-Mathf.Max(w/3,left-2)+1,Mathf.Min(h-1,top+2)-Mathf.Max(h-h/3,bottom-2)+1);
            var oldBody=Sprite.Create(texture,rect,new Vector2(0.5f,0),rect.height/0.74f,0,SpriteMeshType.FullRect);direction.parts[1]=oldBody;
            var scene=EditorSceneManager.NewPreviewScene();RenderTexture rt=null;Texture2D image=null;
            try
            {
                var cameraObject=new GameObject("Alignment camera",typeof(Camera));SceneManager.MoveGameObjectToScene(cameraObject,scene);
                var camera=cameraObject.GetComponent<Camera>();camera.scene=scene;camera.enabled=false;camera.orthographic=true;
                camera.orthographicSize=1.55f;camera.aspect=4f/3;camera.transform.position=new Vector3(0,1.05f,-10);
                camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(0.36f,0.46f,0.41f);
                camera.allowHDR=false;camera.allowMSAA=false;camera.nearClipPlane=0.1f;camera.farClipPlane=30;
                camera.GetUniversalAdditionalCameraData().renderPostProcessing=false;
                var actors=new SootPaperAnimator[2];
                for(int i=0;i<2;i++)
                {
                    var root=new GameObject("Body comparison "+i);SceneManager.MoveGameObjectToScene(root,scene);root.transform.position=new Vector3(i==0?-0.95f:0.95f,0,0);
                    actors[i]=root.AddComponent<SootPaperAnimator>();actors[i].animateAutomatically=false;actors[i].Configure(i==0?oldLibrary:library);actors[i].SetDirection(1,false);
                    var labelObject=new GameObject("Label",typeof(TextMesh));SceneManager.MoveGameObjectToScene(labelObject,scene);labelObject.transform.position=new Vector3(i==0?-0.95f:0.95f,-0.18f,-0.3f);
                    var label=labelObject.GetComponent<TextMesh>();label.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");label.GetComponent<MeshRenderer>().sharedMaterial=label.font.material;
                    label.anchor=TextAnchor.MiddleCenter;label.fontSize=44;label.characterSize=0.06f;label.text=i==0?"BEFORE":"AFTER";label.color=new Color(0.97f,0.92f,0.82f);
                }
                rt=new RenderTexture(1024,768,24);rt.Create();image=new Texture2D(1024,768,TextureFormat.RGB24,false);
                for(int mode=0;mode<2;mode++)
                {
                    foreach(var actor in actors)actor.SamplePose(0.2f,mode==1);
                    RenderPipeline.SubmitRenderRequest(camera,new UniversalRenderPipeline.SingleCameraRequest{destination=rt});
                    var previous=RenderTexture.active;RenderTexture.active=rt;image.ReadPixels(new Rect(0,0,1024,768),0,0);image.Apply();RenderTexture.active=previous;
                    File.WriteAllBytes("Verification/soot-alignment-"+(mode==0?"idle":"walk")+".png",image.EncodeToPNG());
                }
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);if(rt){rt.Release();UnityEngine.Object.DestroyImmediate(rt);}if(image)UnityEngine.Object.DestroyImmediate(image);
                UnityEngine.Object.DestroyImmediate(oldBody);UnityEngine.Object.DestroyImmediate(oldLibrary);
            }
        }
    }
}
