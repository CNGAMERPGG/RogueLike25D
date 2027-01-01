using System;
using System.IO;
using System.Linq;
using RogueLike25D.Rooms;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

namespace RogueLike25D.Editor
{
    public static partial class EclipseRoomCheck
    {
        const string WorkspaceKey="MoonForge.WorkspaceCheck";
        public static void RunWorkspace()
        {
            if(!Application.isBatchMode) throw new InvalidOperationException("Batch only");
            SessionState.SetBool(WorkspaceKey,true);
            Run();
        }

        static void CheckWorkspace(EclipseRoom room)
        {
            CheckPlacement(room);
            CheckDesign(room);
            CheckBorder(room);
            CheckJourney(room);
            string root=Path.GetFullPath("Build/Workspace-"+Guid.NewGuid().ToString("N"));
            var saved=Resources.Load<EclipseLayout>("EclipseRoom/Layout");
            string snapshot=JsonUtility.ToJson(saved);
            string expected;
            using(var drafts=new MoonForgeDrafts(root))
            {
                var layout=drafts.Layout;
                layout.rows=layout.columns=EclipseLayout.Span.Grand;
                layout.posts=Enumerable.Range(0,16).Select(i=>new Vector2(-300+200*(i%4),-210+140*(i/4))).ToArray();
                drafts.Record();
                string start=EclipseLayoutFile.Export(layout);
                var points=(Vector2[])layout.posts.Clone();
                MoonForgeCanvas.Move(layout,Enumerable.Range(0,16),points,layout.spawn,0,new Vector2(44,19),true);
                Vector2 shift=layout.posts[0]-points[0];
                Require(shift!=Vector2.zero && MoonForgeCanvas.Snap(layout.posts[0])==layout.posts[0] &&
                    layout.posts.Zip(points,(p,q)=>p-q==shift).All(s=>s),"Snap and group");
                Vector2 cursor=new(127,-53),pan=new(10,20);
                Require((cursor-MoonForgeCanvas.ZoomPan(pan,cursor,6))/6==cursor-pan,"Zoom pivot");
                drafts.Record();
                drafts.Flush();
                expected=EclipseLayoutFile.Export(layout);
                Require(expected!=start && room.TryLayout(layout),"Playable group");
                drafts.History(false);
                Require(EclipseLayoutFile.Export(layout)==start,"Group undo");
                drafts.History(true);
                Require(EclipseLayoutFile.Export(layout)==expected,"Group redo");
                var file=drafts.Publish(Path.Combine(root,"Rooms"));
                var copy=EclipseLayoutFile.Read(File.ReadAllText(file));
                try { Require(EclipseLayoutFile.Export(copy)==expected,"Published layout"); }
                finally { Object.DestroyImmediate(copy); }
                drafts.Add("游戏布局",saved);
                Require(drafts.Index==1 && JsonUtility.ToJson(layout)==snapshot,"Isolated copy");
                drafts.Switch(0);
                Require(EclipseLayoutFile.Export(layout)==expected,"Switch");
                layout.spawn=layout.posts[0];
                drafts.Record();
                drafts.Flush();
                bool rejected=false;
                try { drafts.Publish(Path.Combine(root,"Rooms")); }
                catch(InvalidDataException) { rejected=true; }
                Require(rejected && !room.TryLayout(layout) && Directory.GetFiles(Path.Combine(root,"Rooms")).Length==1,
                    "Invalid draft must not publish or preview");
            }
            using(var reopened=new MoonForgeDrafts(root))
            {
                Require(reopened.Names.Length==2 && !reopened.Layout.Validate(out _),"Reopen invalid draft");
                reopened.RestoreBackup();
                Require(EclipseLayoutFile.Export(reopened.Layout)==expected,"Recover previous");
                reopened.Switch(1);
            }
            // Damage only the unique test fixture, after preserving a known good backup.
            File.WriteAllText(Path.Combine(root,"drafts.json"),"{");
            using(var recovered=new MoonForgeDrafts(root))
            using(var other=new MoonForgeDrafts(Path.Combine(root,"Other")))
            {
                Require(recovered.Recovered && EclipseLayoutFile.Export(recovered.Layout)==expected &&
                    other.Names.Length==1 && !other.HasBackup,"Interrupted write and isolation");
                recovered.Add("另一个草稿");
                Require(Directory.GetFiles(root,"*.damaged").Length==1,"Preserve corrupt file");
            }
            Require(JsonUtility.ToJson(saved)==snapshot && room.Preview(null),"Game layout unchanged");
            Debug.Log("ECLIPSE WORKSPACE OK 32x32 posts=16 snap zoom undo redo publish switch reopen backup corrupt isolate preview");
        }

        static void CheckPlacement(EclipseRoom room)
        {
            var layout=EclipseLayoutFile.Read(File.ReadAllText("Design/MapEditor/Rooms/05-FourStarts.json"));
            Require(layout.PlayerCount==4 && layout.reserves.Length==2,"Party template");
            string json=EclipseLayoutFile.Export(layout);
            var clone=EclipseLayoutFile.Read(json);
            Require(EclipseLayoutFile.Export(clone)==json,"Party JSON");
            Object.Destroy(clone);
            for(int i=0;i<4;i++)
            {
                var expected=layout.StartAt(i);
                Require(room.TryLayout(layout,i) && room.Feet==expected,"Seat "+i);
                room.Advance(Vector2.right,18);
                Require(room.Feet==expected+Vector2.right*18,"Move "+i);
                room.ResetRunner();
                Require(room.Feet==expected,"Reset "+i);
            }
            var toZone=layout.reserves[0].center-room.Feet;
            room.Advance(toZone.normalized,toZone.magnitude);
            Require(Vector2.Distance(room.Feet,layout.reserves[0].center)<.1f,"Reserved zone became solid");
            room.Advance(layout.Grid.Threshold.normalized,220);
            Require(room.Feet!=room.DisplayFeet,"Stair access");
            Vector2 previous=room.Feet;
            Require(!room.TryLayout(layout,4) && room.Feet==previous,"Bad seat");
            var team=(Vector2[])layout.teammates.Clone();
            var zones=(EclipseReserve[])layout.reserves.Clone();
            MoonForgeCanvas.Move(layout,new[]{-2,-5},layout.posts,layout.spawn,-2,Vector2.right*20,false,team,zones);
            Require(layout.teammates[0]==team[0]+Vector2.right*20 &&
                layout.reserves[0].center==zones[0].center+Vector2.right*20,"Group placement");
            layout.reserves=zones;
            foreach(var bad in new[]{layout.spawn,layout.posts[0],zones[0].center,new Vector2(3000,0)})
            {
                layout.teammates[0]=bad;
                Require(!room.TryLayout(layout) && room.Feet==previous,"Seat conflict or room changed");
            }
            layout.teammates=team;
            layout.posts[0]=zones[0].center+Vector2.left*(zones[0].radius+10);
            Require(!layout.Validate(out string error) && error.Contains("禁放区"),"Intersecting pillar");
            layout.pattern=EclipseLayout.Pattern.Open;
            layout.spawn=Vector2.zero;
            layout.teammates=Array.Empty<Vector2>();
            layout.reserves=Array.Empty<EclipseReserve>();
            int cases=0;
            foreach(EclipseLayout.Span cols in Enum.GetValues(typeof(EclipseLayout.Span)))
            foreach(EclipseLayout.Span rows in Enum.GetValues(typeof(EclipseLayout.Span)))
            foreach(var mode in new[]{EclipseLayout.Pattern.Open,EclipseLayout.Pattern.Aisle,EclipseLayout.Pattern.Ring})
            {
                layout.columns=cols; layout.rows=rows; layout.pattern=mode;
                layout.teammates=Array.Empty<Vector2>();
                Require(EclipsePlacement.Complete(layout,out error) && layout.PlayerCount==4 &&
                    layout.Validate(out error),"Find seats "+error);
                cases++;
            }
            layout.pattern=EclipseLayout.Pattern.Open;
            layout.teammates=Array.Empty<Vector2>();
            Require(EclipsePlacement.AddReserve(layout,out _) && EclipsePlacement.AddReserve(layout,out _) &&
                layout.reserves[0].center==layout.Grid.OnSteps(-3,0) &&
                layout.reserves[1].center==-layout.reserves[0].center,"Reserve both entrances");
            // Cover the diagonal candidates at radius 480 too, leaving P1 untouched.
            layout.reserves=new[]{new EclipseReserve{center=Vector2.right*400,radius=399},
                new EclipseReserve{center=Vector2.left*400,radius=399},
                new EclipseReserve{center=Vector2.up*400,radius=399},
                new EclipseReserve{center=Vector2.down*400,radius=399}};
            Require(layout.Validate(out _) && !EclipsePlacement.Complete(layout,out _) &&
                layout.PlayerCount==1,"Keep original if no seats fit");
            Require(room.Preview(null),"Return from seat preview");
            Object.Destroy(layout);
            Debug.Log($"ECLIPSE PLACEMENT OK seats=4 presets={cases} walk stairs group reject rollback JSON");
        }
    }
}
