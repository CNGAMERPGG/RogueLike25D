using System;
using RogueLike25D.Rooms;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace RogueLike25D.Editor
{
    // A separate camera renders the same room meshes in edit mode and during Play.
    internal sealed class MoonForgePreview : IDisposable
    {
        Scene scene;
        Camera camera;
        EclipseRoom room;
        RenderTexture target;
        bool dirty=true;
        Vector2 offset;
        float zoom;

        public void Invalidate()=>dirty=true;
        void Open()
        {
            scene=EditorSceneManager.NewPreviewScene();
            var root=new GameObject("MoonForge Preview"){hideFlags=HideFlags.HideAndDontSave};
            root.SetActive(false);
            SceneManager.MoveGameObjectToScene(root,scene);
            var lens=new GameObject("Canvas camera"){hideFlags=HideFlags.HideAndDontSave};
            lens.transform.SetParent(root.transform,false);
            camera=lens.AddComponent<Camera>();
            camera.enabled=false;
            camera.cameraType=CameraType.Preview;
            camera.scene=scene;
            camera.orthographic=true;
            camera.clearFlags=CameraClearFlags.SolidColor;
            camera.backgroundColor=new Color(.065f,.056f,.098f);
            var host=new GameObject("Room"){hideFlags=HideFlags.HideAndDontSave};
            host.transform.SetParent(root.transform,false);
            room=host.AddComponent<EclipseRoom>();
            room.InitializePreview(camera);
            root.SetActive(true);
        }

        public RenderTexture Render(EclipseLayout data,int w,int h,Vector2 pan,float scale)
        {
            if(!scene.IsValid() || !room) { Dispose(); Open(); }
            if(!target || target.width!=w || target.height!=h)
            {
                Release();
                target=new RenderTexture(w,h,24){name="MoonForge Canvas",hideFlags=HideFlags.HideAndDontSave,filterMode=FilterMode.Point};
                camera.targetTexture=target;
                dirty=true;
            }
            if(!dirty && target.IsCreated() && offset==pan && Mathf.Approximately(zoom,scale)) return target;
            if(dirty && !room.TryLayout(data)) return null;
            camera.aspect=(float)w/h;
            camera.orthographicSize=h/(2*scale);
            camera.transform.position=new Vector3(-pan.x/scale,pan.y/scale,-10);
            var previous=RenderTexture.active;
            try { camera.Render(); }
            finally { RenderTexture.active=previous; }
            zoom=scale;
            offset=pan;
            dirty=false;
            return target;
        }

        void Release()
        {
            if(camera) camera.targetTexture=null;
            if(!target) return;
            target.Release();
            Object.DestroyImmediate(target);
        }

        public void Dispose()
        {
            Release();
            if(scene.IsValid()) EditorSceneManager.ClosePreviewScene(scene);
            scene=default;
            dirty=true;
        }
    }
}
