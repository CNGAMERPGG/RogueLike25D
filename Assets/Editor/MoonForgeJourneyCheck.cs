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
                    (tex.name.StartsWith("Luna/") || tex.name is "Nocturne" or "Transept" or "Architecture" or "Chambers") && tex.filterMode==FilterMode.Point,"Old surface "+r.name+" "+tex?.name);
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
            CheckPixelArt(room);
            var d=room.District;
            var textures=room.GetComponentsInChildren<MeshRenderer>().Where(r=>r.enabled && r.sharedMaterial.HasProperty("_MainTex"))
                .Select(r=>r.sharedMaterial.mainTexture?.name).ToArray();
            foreach(var tex in new[]{"Nocturne","Transept","Architecture","Chambers"})
                Require(textures.Contains(tex),"Missing "+tex);
            Require(d.halls.Select(h=>h.style).Distinct().Count()==9,"Shape variations");
            Capture(Camera.main,"P09F-Sanctuary");
            void Walk(Vector2 target)
            {
                for(int i=0;i<350;i++)
                {
                    var diff=target-room.Feet;
                    if(diff.magnitude<.05f) return;
                    var camera=Camera.main.transform.position;
                    var pos=room.Feet;
                    room.Advance(diff.normalized,Mathf.Min(12,diff.magnitude),.04f);
                    Require((room.Feet-pos).magnitude<=12.1f && Vector3.Distance(camera,Camera.main.transform.position)<=12.1f,"Jump");
                }
                throw new System.Exception("Blocked "+room.Feet+" towards "+target);
            }
            Walk(d.Center(0));
            int crossed=0;
            foreach(var b in d.bridges.Where(v=>v.a==0 && !v.seal))
            {
                Walk(d.Corner(b.start)+.5f*(d.Corner(b.start+b.step*b.length)-d.Corner(b.start)));
                if(crossed++==0) Capture(Camera.main,"P09F-Bridge");
                Walk(d.Center(b.b));
                Require(room.RoomIndex==b.b && !room.TryExit() && room.District==d,"No reload");
                if(crossed==1) Capture(Camera.main,"P09F-Annex");
                Walk(d.Center(0));
                Require(room.RoomIndex==0,"Return");
            }
            Require(crossed>=2,"Multiple paths");
            var key=System.Array.FindIndex(route.房间,n=>n.类型=="钥匙");
            Require(room.StartJourney(route,key),"Key start");
            d=room.District;
            var walk=new EclipseWalk(d.plan,d.posts);
            var seal=d.bridges.First(b=>b.seal);
            bool Open()=>walk.Clear(d.plan.Center(seal.At(-1,0)),d.plan.Center(seal.At(1,0)));
            Require(!Open(),"Closed");
            Walk(d.plan.Center(d.halls[key].center));
            Require(room.HasKey && Open(),"Key opens passage");
            var fork=modules.Generate(new Recipe{模式="冒险路线",房间数=8,分支率=100});
            Require(room.StartJourney(fork),"Fork start");
            var forkMap=room.District;
            Walk(forkMap.Center(0));
            Walk(forkMap.Center(1));
            var back=forkMap.bridges.First(b=>b.a==0 && b.b==1);
            Require(room.RoomIndex==1 && !new EclipseWalk(forkMap.plan,forkMap.posts).Clear(
                forkMap.plan.Center(back.At(back.length-2,0)),forkMap.plan.Center(back.At(back.length,0))),"One way");
            Walk(forkMap.Center(fork.房间[1].出口[0]));
            Require(room.RoomIndex==fork.房间[1].出口[0],"Merge");
            Debug.Log($"ECLIPSE_DISTRICT halls={d.halls.Length} bridges={d.bridges.Count} roundTrips={crossed} props={d.posts.Length}");
        }
    }
}
