using System.IO;
using System.Linq;
using RogueLike25D.Rooms;
using UnityEngine;

namespace RogueLike25D.Editor
{
    public static partial class EclipseRoomCheck
    {
        static void CheckBorder(EclipseRoom room)
        {
            var layout=EclipseLayoutFile.Read(File.ReadAllText("Design/MapEditor/Rooms/07-MoonCourt.json"));
            var p=layout.plan;
            var border=new EclipseBorder(p);
            var nav=new EclipseWalk(p,layout.posts);
            var doors=p.标记.Where(m=>m.类型=="门").ToArray();
            Require(doors.Length==4 && border.Edges.Count(e=>e.Opening)==doors.Sum(m=>m.门宽),"Door cuts");
            Require(border.Joints.Values.Count(j=>j==EclipseBorder.Joint.Jamb)==8 &&
                border.Joints.ContainsValue(EclipseBorder.Joint.Inside) &&
                border.Joints.ContainsValue(EclipseBorder.Joint.Outside),"Returns and jambs");
            int perimeter=0,faces=0,leaves=0;
            for(int y=0;y<p.Height;y++)
            for(int x=0;x<p.Width;x++)
            {
                if(!p.Has(x,y)) continue;
                if(!p.Has(x-1,y)) perimeter++;
                if(!p.Has(x,y-1)) perimeter++;
                if(!p.Has(x+1,y)) faces++;
                if(!p.Has(x,y+1)) faces++;
                if(!EclipseDressing.Debris(layout,layout.posts,x,y)) continue;
                leaves++;
                Require(EclipseDressing.Zone(p,x,y)!='清' && p.Contains(p.Center(new Vector2Int(x,y)),.44f),"Decal bounds");
            }
            perimeter+=faces;
            Require(border.Edges.Count==perimeter && border.Edges.Select(e=>(e.A,e.B)).Distinct().Count()==perimeter,"Seams");
            foreach(var m in doors)
            {
                var center=EclipseBorder.DoorCenter(p,m);
                var cuts=border.Edges.Where(e=>e.Opening &&
                    (p.Grid.Corner(e.A.x,e.A.y)+p.Grid.Corner(e.B.x,e.B.y)-2*center).magnitude<=49*(m.门宽-1)+.01f);
                Require(cuts.Count()==m.门宽,"Opening "+m.名称);
                for(int i=0;i<layout.PlayerCount;i++)
                    Require(nav.Path(layout.StartAt(i),p.Center(m.Cell)).Count>0,"Route "+m.名称);
            }
            Require(room.TryLayout(layout),"Moon court");
            CheckPixelArt(room);
            var meshes=room.GetComponentsInChildren<MeshFilter>();
            int Quads(string name)=>meshes.Where(f=>f.name==name).Sum(f=>f.sharedMesh.vertexCount/4);
            int cells=p.地形.Sum(row=>row.Count(c=>c=='.'));
            int walls=Quads("rail")+Quads("gate")+Quads("moon");
            Require(Quads("floor")==cells && Quads("Foundation")==faces && walls==perimeter-9,"Surface count "+walls);
            Require(Quads("Wall coping")==walls && Quads("Corner and door posts")==3*border.Joints.Count,"Edge mesh");
            Require(leaves>0 && Quads("Debris")==leaves,"Debris count");
            var pixels=Capture(Camera.main,"P08-MoonCourt");
            Require(pixels.Count(c=>c.g>35)>80000,"Court rendering");
            int tile=EclipseDressing.Tile(p,17,17,layout.pavingSeed,layout.accents);
            Require(EclipseDressing.Paint(layout,9,18,'锁') && !MoonForgeBrush.Paint(p,new Vector2Int(9,18),"挖空"),"Lock");
            Require(!MoonForgeBrush.Resize(p,16,16) && p.Width==24 && p.Height==24,"Locked crop");
            var json=EclipseLayoutFile.Export(layout);
            var copy=EclipseLayoutFile.Read(json);
            Require(EclipseLayoutFile.Export(copy)==json,"Area JSON");
            Object.DestroyImmediate(copy);
            layout.pavingSeed++;
            layout.decorSeed++;
            layout.litter=0;
            Require(EclipseDressing.Tile(p,17,17,layout.pavingSeed,layout.accents)==tile &&
                EclipseDressing.Debris(layout,layout.posts,17,17) &&
                EclipseDressing.Tile(p,9,18,layout.pavingSeed,layout.accents)>=15,"Pinned tiles");
            Require(room.TryLayout(layout) && Quads("Debris")<leaves,"Reroll");
            layout.reserves=new[]{new EclipseReserve{center=p.Center(new Vector2Int(17,17)),radius=26}};
            Require(!layout.Validate(out var why) && why.Contains("锁定装饰"),"Lock conflict "+why);
            Require(EclipseDressing.Paint(layout,17,17,'解') && layout.Validate(out _) &&
                !EclipseDressing.Debris(layout,layout.posts,17,17),"Unlock reserve");
            Require(room.Preview(null) && !room.transform.Find("Wall coping").GetComponent<MeshRenderer>().enabled,"Legacy");
            Object.DestroyImmediate(layout);
            Debug.Log($"ECLIPSE P08 OK cells={cells} perimeter={perimeter} walls={walls} cuts=9 joints={border.Joints.Count} faces={faces} debris={leaves} routes=16");
        }
    }
}
