using System;
using System.IO;
using System.Linq;
using RogueLike25D.Rooms;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

namespace RogueLike25D.Editor
{
    // A snapshot is made only on demand. Keep its camera and collision markers
    // together even if the player moves after the capture.
    internal sealed class MoonForgeCompare : IDisposable
    {
        Texture2D goal,shot;
        Vector2[] centers;
        float radius;
        float split=.5f;
        bool outlines,expanded;
        internal int Count=>centers.Length;
        internal Vector2 Center(int i)=>centers[i];

        internal void Sample(EclipseRoom room,Camera camera)
        {
            if(!goal)
            {
                var bytes=File.ReadAllBytes("Design/MapEditor/Targets/A-Eclipse.png");
                goal=new Texture2D(2,2,TextureFormat.RGBA32,false);
                if(!goal.LoadImage(bytes,true)) throw new InvalidDataException("无法读取 A 图");
            }
            if(!shot) shot=new Texture2D(1672,940,TextureFormat.RGB24,false);
            var previous=RenderTexture.active;
            var target=camera.targetTexture;
            var rt=RenderTexture.GetTemporary(shot.width,shot.height,24);
            try
            {
                camera.targetTexture=rt;
                camera.Render();
                RenderTexture.active=rt;
                shot.ReadPixels(new Rect(0,0,shot.width,shot.height),0,0);
                shot.Apply();
                Vector2 Point(Transform t)
                {
                    var p=camera.WorldToViewportPoint(t.position);
                    return new Vector2(p.x,1-p.y);
                }
                centers=room.GetComponentsInChildren<MeshRenderer>()
                    .Where(r=>r.enabled && r.name=="Moon pedestal").Select(r=>Point(r.transform))
                    .Prepend(Point(room.transform.Find("Moonwell runner"))).ToArray();
                radius=EclipseLayout.Clearance/(2*camera.orthographicSize);
            }
            finally
            {
                RenderTexture.active=previous;
                camera.targetTexture=target;
                RenderTexture.ReleaseTemporary(rt);
            }
        }

        internal void Draw(EclipseRoom room)
        {
            expanded=EditorGUILayout.Foldout(expanded,"A 图与实机对照",true);
            if(!expanded) return;
            using(new EditorGUI.DisabledScope(!room || !Camera.main))
                if(GUILayout.Button("采集当前游戏相机")) Sample(room,Camera.main);
            if(!shot || !goal) return;
            split=EditorGUILayout.Slider("左侧原画比例",split,0,1);
            outlines=EditorGUILayout.ToggleLeft("显示角色脚点和柱位碰撞圈",outlines);
            Rect rect=GUILayoutUtility.GetAspectRect(1672f/940);
            GUI.DrawTexture(rect,shot);
            Rect left=rect;
            left.width*=split;
            if(split>0) GUI.DrawTextureWithTexCoords(left,goal,new Rect(0,0,split,1));
            EditorGUI.DrawRect(new Rect(left.xMax,rect.y,1,rect.height),Color.white);
            if(!outlines) return;
            GUI.BeginGroup(rect);
            Handles.BeginGUI();
            var prev=Handles.color;
            for(int i=0;i<centers.Length;i++)
            {
                Vector2 point=Vector2.Scale(centers[i],rect.size);
                Handles.color=i==0 ? Color.green : new Color(1,.72f,.18f);
                if(i==0) Handles.DrawSolidDisc(point,Vector3.forward,3);
                else Handles.DrawWireDisc(point,Vector3.forward,radius*rect.height);
            }
            Handles.color=prev;
            Handles.EndGUI();
            GUI.EndGroup();
        }

        public void Dispose()
        {
            if(goal) Object.DestroyImmediate(goal);
            if(shot) Object.DestroyImmediate(shot);
        }
    }
}
