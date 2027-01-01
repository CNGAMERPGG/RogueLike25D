using System.IO;
using System.Linq;
using RogueLike25D.Rooms;
using UnityEngine;

namespace RogueLike25D.Editor
{
    public static partial class EclipseRoomCheck
    {
        static void CheckDesign(EclipseRoom room)
        {
            var layout=EclipseLayoutFile.Read(File.ReadAllText("Design/MapEditor/Rooms/06-MoonSeal.json"));
            var json=EclipseLayoutFile.Export(layout);
            var copy=EclipseLayoutFile.Read(json);
            Require(copy.Custom && EclipseLayoutFile.Export(copy)==json,"Plan JSON");
            Object.DestroyImmediate(copy);
            string root=Path.GetFullPath("Build/Brush-"+System.Guid.NewGuid().ToString("N"));
            using(var drafts=new MoonForgeDrafts(root))
            {
                drafts.Add("轮廓",layout);
                var mask=drafts.Layout.plan;
                var c=new Vector2Int(4,4);
                Require(MoonForgeBrush.Paint(mask,c,"挖空") && !mask.Has(c),"Cut");
                drafts.Record();
                drafts.History(false);
                Require(drafts.Layout.plan.Has(c),"Undo cut");
                drafts.History(true);
                mask=drafts.Layout.plan;
                Require(!mask.Has(c) && MoonForgeBrush.Paint(mask,c,"铺地"),"Redo and fill");
                MoonForgeBrush.Resize(mask,25,24);
                c=new Vector2Int(24,8);
                Require(MoonForgeBrush.Paint(mask,c,"门") && mask.标记[4].朝向=="右下" &&
                    MoonForgeBrush.Paint(mask,c,"擦标记"),"Brush gate");
                MoonForgeBrush.Resize(mask,24,24);
                Require(MoonForgeBrush.Paint(mask,new Vector2Int(4,4),"事件"),"Add event");
                drafts.Record();
                drafts.Flush();
            }
            using(var reopened=new MoonForgeDrafts(root))
                Require(reopened.Layout.plan.标记.Length==5 && reopened.Layout.Validate(out _),"Reopen brush");
            var p=layout.plan;
            var nav=new EclipseWalk(p,layout.posts);
            int exits=0,events=0;
            void Exit(string name) { if(name=="月门") exits++; }
            void Trigger(string name) { if(name=="祈愿") events++; }
            room.ExitRequested+=Exit;
            room.EventTriggered+=Trigger;
            void Go(Vector2Int cell)
            {
                var dest=p.Center(cell);
                foreach(var point in nav.Path(room.Feet,dest))
                {
                    var delta=point-room.Feet;
                    room.Advance(delta.normalized,delta.magnitude,0);
                }
                Require(Vector2.Distance(room.Feet,dest)<.1f,"Walk to "+cell);
            }
            for(int i=0;i<4;i++)
            {
                Require(room.TryLayout(layout,i) && !room.TryExit(),"Spawn "+i);
                if(i==0)
                {
                    Require(Camera.main.orthographicSize==670,"Fixed camera");
                    Require(Capture(Camera.main,"P07-MoonSeal").Count(c=>c.g>35)>80000,"Floor pixels");
                    Go(p.标记[0].Cell);
                    Require(!room.TryExit(),"Sealed");
                    room.ResetRunner();
                }
                Go(p.标记[1].Cell);
                Go(p.标记[2].Cell);
                Go(p.标记[0].Part(i%2));
                Require(room.TryExit() && !room.TryExit() && exits==i+1 && events==i+1,"Door "+i);
            }
            room.ExitRequested-=Exit;
            room.EventTriggered-=Trigger;
            room.ResetRunner();
            Go(new Vector2Int(5,12));
            var guard=p.Center(p.标记[3].Cell);
            nav.Flood(room.Feet);
            Require(!nav.Clear(guard,room.Feet,true) && room.Fire(guard-room.Feet),"Across pit");
            for(int i=0;i<350;i++)
            {
                room.Advance(Vector2.zero,0,.05f);
                var next=Vector2.MoveTowards(guard,nav.Next(guard,room.Feet),5.6f);
                Require(nav.Clear(guard,next),"Guard clipped");
                guard=next;
                if(i==7) Require(!room.Shooting,"Shot crossed pit");
            }
            Require(Vector2.Distance(guard,room.Feet)<50,"Detour "+guard+" to "+room.Feet);
            var original=p.标记[0];
            p.标记[0].朝向="左上";
            Require(!layout.Validate(out string gateError) && gateError.Contains("外侧"),"Door direction");
            p.标记[0]=original;
            p.标记[0].开关="missing";
            Require(!layout.Validate(out gateError) && gateError.Contains("缺少开关"),"Door link");
            p.标记[0]=original;
            p.地形[7]=new string('#',24);
            Require(!layout.Validate(out string reason) && reason.Contains("无法到达") &&
                !room.TryLayout(layout),"Disconnected "+reason);
            layout.teammates=System.Array.Empty<Vector2>();
            string times="";
            foreach(int n in new[]{16,20,32,40,48,56,80,96})
            {
                p=layout.plan=EclipsePlan.Rectangle(n,n);
                layout.spawn=p.Center(new Vector2Int(1,n/2));
                var to=p.Center(new Vector2Int(n-2,n/2));
                Require(room.TryLayout(layout),"Size "+n);
                float time=0;
                while(Vector2.Distance(room.Feet,to)>.05f && time<20)
                {
                    var d=to-room.Feet;
                    float step=Mathf.Min(15,d.magnitude);
                    room.Advance(d.normalized,step,step/300);
                    time+=step/300;
                }
                Require(time<20 && Mathf.Abs(Camera.main.transform.position.x-to.x)<.1f,"Follow "+n);
                times+=$" {n}={time:F2}";
                room.Advance((to-layout.spawn).normalized,200,0);
                Require(p.Contains(room.Feet),"Boundary "+n);
            }
            layout.posts=new[]{Vector2.zero};
            layout.spawn=Vector2.left*160;
            Require(room.TryLayout(layout) && room.Fire(Vector2.right),"Post shot");
            room.Advance(Vector2.right,300,.2f);
            Require(!room.Shooting && room.Feet.x<=-60,"Solid post");
            Require(room.Preview(null) && Camera.main.orthographicSize==470,"Legacy restore");
            Object.DestroyImmediate(layout);
            Debug.Log("ECLIPSE P07 OK exits="+exits+" events="+events+" seconds"+times);
        }
    }
}
