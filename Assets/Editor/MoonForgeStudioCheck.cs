using System;
using System.IO;
using System.Linq;
using RogueLike25D.Rooms;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

namespace RogueLike25D.Editor
{
    public static partial class EclipseRoomCheck
    {
        public static void RunStudio()
        {
            if(!Application.isBatchMode) throw new InvalidOperationException("Batch only");
            try
            {
                string root=Path.GetFullPath("Build/Studio-"+Guid.NewGuid().ToString("N"));
                var l=EclipseLayoutFile.Read(File.ReadAllText("Design/MapEditor/Rooms/07-MoonCourt.json"));
                int scenes=EditorSceneManager.previewSceneCount;
                using(var preview=new MoonForgePreview())
                {
                    var t=preview.Render(l,1280,720,Vector2.zero,.48f);
                    Require(t && t.IsCreated(),"Preview missing");
                    var old=RenderTexture.active;
                    var frame=new Texture2D(t.width,t.height,TextureFormat.RGB24,false);
                    try
                    {
                        RenderTexture.active=t;
                        frame.ReadPixels(new Rect(0,0,t.width,t.height),0,0);
                        frame.Apply();
                        int count=frame.GetPixels32().Count(c=>c.b>65);
                        Debug.Log("ECLIPSE CANVAS pixels="+count);
                        Require(count>40000,"Preview pixels "+count);
                        Directory.CreateDirectory("Build");
                        File.WriteAllBytes("Build/Studio-Court.png",frame.EncodeToPNG());
                        Require(preview.Render(l,1280,720,new Vector2(80,60),.55f)==t,"Pan render texture reuse");
                    }
                    finally { RenderTexture.active=old; Object.DestroyImmediate(frame); }
                }
                Require(EditorSceneManager.previewSceneCount==scenes,"Preview scene leak");
                Object.DestroyImmediate(l);
                using(var book=new MoonForgeDrafts(root))
                {
                    l=book.Layout;
                    l.plan=EclipsePlan.Rectangle(24,24);
                    l.plan.房间名="大厅"; l.plan.房间类型="商店";
                    Require(EclipseDressing.Tile(l.plan,8,8,1,0)>=15,"Shop floor motif");
                    l.spawn=new Vector2(-160,0);
                    l.posts=new[]{Vector2.zero};
                    l.plan.物件规则=new[]{new EclipsePostRule{锁定=true,弹道穿透=true}};
                    var nav=new EclipseWalk(l.plan,l.posts);
                    var goal=-l.spawn;
                    Require(!nav.Clear(l.spawn,goal) && nav.Clear(l.spawn,goal,true),"Separate projectile rules");
                    MoonForgeCanvas.Move(l,new[]{0},(Vector2[])l.posts.Clone(),l.spawn,0,new Vector2(100,0),false);
                    Require(l.posts[0]==Vector2.zero && !MoonForgeCanvas.RemovePost(l,0),"Locked post");
                    Require(MoonForgeBrush.Paint(l.plan,new Vector2Int(1,11),"门") && l.plan.标记[0].列==0,"Door snap");
                    Require(!MoonForgeBrush.Paint(l.plan,new Vector2Int(12,12),"门"),"Interior door");
                    book.Record();
                    book.Flush();
                    var file=book.Publish(root);
                    var clone=EclipseLayoutFile.Read(File.ReadAllText(file));
                    Require(clone.plan.房间类型=="商店" && clone.plan.Rule(0).锁定 && clone.plan.Rule(0).弹道穿透,"Room file");
                    Object.DestroyImmediate(clone);
                }
                using(var book=new MoonForgeDrafts(root))
                    Require(book.Title=="大厅" && book.Layout.plan.Rule(0).锁定,"Draft reopen");
                Debug.Log("ECLIPSE STUDIO OK preview cleanup doors props draft");
                EditorApplication.Exit(0);
            }
            catch(Exception ex) { Debug.LogException(ex); EditorApplication.Exit(1); }
        }
    }
}
