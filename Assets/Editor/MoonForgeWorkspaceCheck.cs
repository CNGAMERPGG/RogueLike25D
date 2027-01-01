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
    }
}
