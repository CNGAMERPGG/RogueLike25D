using System.Linq;
using MoonForge;
using RogueLike25D.Rooms;
using UnityEngine;

namespace RogueLike25D.Editor
{
    public static partial class EclipseRoomCheck
    {
        static void CheckPixelArt(EclipseRoom room)
        {
            foreach(var r in room.GetComponentsInChildren<MeshRenderer>().Where(r=>r.enabled))
            {
                if(!r.sharedMaterial.HasProperty("_MainTex")) continue;
                var tex=r.sharedMaterial.mainTexture;
                Require(!tex || tex==Texture2D.whiteTexture ||
                    tex.name.StartsWith("Luna/") && tex.filterMode==FilterMode.Point,"Old surface "+r.name+" "+tex?.name);
            }
        }

        static void CheckJourney(EclipseRoom room)
        {
            var modules=Routes.Playable();
            for(int i=0;i<256;i++)
            {
                var recipe=EclipseRoom.FirstRun();
                recipe.种子=i;
                recipe.房间数=8+i%29;
                recipe.分支率=i%101;
                var data=modules.Generate(recipe);
                var nodes=data.房间;
                Require(nodes.Sum(n=>n.出口.Length)==2*nodes.Length &&
                    nodes.Count(n=>n.类型=="钥匙")==1 &&
                    nodes.Where(n=>n.类型=="首领" || n.类型=="密室").All(n=>n.出口.Length==1),"Circuit "+i);
                Require(modules.Generate(recipe).Signature()==data.Signature(),"Repeat "+i);
                if(i<5) Require(modules.Import(modules.Export(data)).Signature()==data.Signature(),"Circuit JSON");
            }
            foreach(string mode in modules.Modes)
            {
                var test=modules.Generate(new Recipe{模式=mode,房间数=36,分支率=100});
                for(int i=0;i<test.房间.Length;i++)
                {
                    var chamber=EclipseRoom.Chamber(test,i);
                    Require(chamber.Validate(out var reason),mode+" "+i+" "+reason);
                    Object.DestroyImmediate(chamber);
                }
            }
            var route=modules.Generate(EclipseRoom.FirstRun());
            Require(room.StartJourney(route),"Start journey");
            var renderers=room.GetComponentsInChildren<MeshRenderer>();
            CheckPixelArt(room);
            var image=Capture(Camera.main,"P09-Compass");
            Require(image.Count(c=>c.b>65)>100000,"Compass render");
            var gates=renderers.Where(r=>r.enabled && r.name=="Room marker").ToArray();
            Require(gates.Length==4,"Four exits");
            var initial=EclipseRoom.Chamber(route,0);
            for(int i=0;i<4;i++)
            {
                var m=initial.plan.标记[i];
                Vector2 edge=EclipseBorder.DoorCenter(initial.plan,m);
                Vector3 anchor=gates[i].transform.localPosition;
                var v=gates[i].GetComponent<MeshFilter>().sharedMesh.vertices;
                Vector2 span=new Vector2(v[2].x-v[3].x,v[3].y-v[2].y);
                Require(new Vector2(anchor.x,-anchor.y)==edge &&
                    span==new Vector2(45,m.Normal.x!=0 ? -18.75f : 18.75f)*m.门宽,"Threshold "+m.朝向);
            }
            Object.DestroyImmediate(initial);
            void Walk(EclipseLayout l,EclipsePoint goal)
            {
                var nav=new EclipseWalk(l.plan,l.posts);
                var dest=l.plan.Center(goal.Cell);
                foreach(var point in nav.Path(room.Feet,dest))
                {
                    var d=point-room.Feet;
                    room.Advance(d.normalized,d.magnitude,0);
                }
                Require(Vector2.Distance(room.Feet,dest)<.1f,"Reach "+goal.名称);
            }
            void Cross(int to,bool allowed=true)
            {
                int from=room.RoomIndex;
                var l=EclipseRoom.Chamber(route,from,-1,room.HasKey);
                Walk(l,l.plan.标记.First(m=>m.名称=="通道"+to));
                Require(room.TryExit()==allowed && room.RoomIndex==(allowed ? to : from),"Travel "+from+" to "+to);
                Object.DestroyImmediate(l);
                if(!allowed) return;
                var other=EclipseRoom.Chamber(route,to,from,room.HasKey);
                var back=other.plan.标记.First(m=>m.名称=="通道"+from);
                Require(other.plan.Cell(room.Feet)==back.Part(1)-back.Normal*2 && !room.TryExit(),"Entry side");
                Object.DestroyImmediate(other);
            }
            foreach(int next in route.房间[0].出口) { Cross(next); Cross(0); }
            int key=System.Array.FindIndex(route.房间,n=>n.类型=="钥匙");
            int boss=System.Array.FindIndex(route.房间,n=>n.类型=="首领");
            int before=route.房间[boss].出口.Single();
            Require(room.StartJourney(route,before),"Locked approach");
            Cross(boss,false);
            Require(room.StartJourney(route,key),"Key chamber");
            var keyRoom=EclipseRoom.Chamber(route,key);
            Walk(keyRoom,keyRoom.plan.标记.First(m=>m.名称=="月钥"));
            Object.DestroyImmediate(keyRoom);
            Require(room.HasKey,"Collect");
            // Walk the actual graph from the key through the previously locked gate.
            var parent=Enumerable.Repeat(-1,route.房间.Length).ToArray();
            var q=new System.Collections.Generic.Queue<int>();
            q.Enqueue(key); parent[key]=key;
            while(q.Count>0)
            {
                int at=q.Dequeue();
                foreach(int n in route.房间[at].出口)
                    if(parent[n]<0) { parent[n]=at; q.Enqueue(n); }
            }
            var path=new System.Collections.Generic.Stack<int>();
            for(int n=boss;n!=key;n=parent[n]) path.Push(n);
            foreach(int n in path) Cross(n);
            Require(room.HasKey && room.RoomIndex==boss,"Key persisted");
            Capture(Camera.main,"P09-Vault");
            Require(room.Preview(null),"Reset journey");
            Debug.Log("ECLIPSE P09 OK seeds=256 compass=4 returns=4 locked key boss pixels");
        }
    }
}
