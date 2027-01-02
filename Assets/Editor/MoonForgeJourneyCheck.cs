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
                    (tex.name.StartsWith("Luna/") || tex.name is "VesperRelics" or "VesperKeep" or "VesperGate" or "Nocturne" or "VesperStone" or "Architecture" or "Chambers") && tex.filterMode==FilterMode.Point,"Old surface "+r.name+" "+tex?.name);
            }
        }

        static void CheckWallSeams(EclipseRoom room,EclipseDistrict d)
        {
            // Pair the actual inner/outer vertices of the mesh, not just the logical grid cells.
            var meshes=room.GetComponentsInChildren<MeshFilter>();
            foreach(var name in new[]{"Vault returns","Shared gate arch","Vesper portcullis"})
                Require(meshes.Count(f=>f.name==name)==d.bridges.Count,"One per bridge "+name);
            var piers=meshes.Where(f=>f.name=="Gate pier").ToArray();
            Require(piers.Length==2*d.bridges.Count && piers.All(f=>{
                var v=f.sharedMesh.vertices;
                return Mathf.Abs(v[0].y-v[3].y-288)<.01f;
            }),"Gate pier depth");
            var coping=meshes.Single(f=>f.name=="Wall coping").sharedMesh;
            var ends=new System.Collections.Generic.Dictionary<(int,Vector3,Vector3),int>();
            void Record(int owner,Vector3 a,Vector3 b)
            {
                var key=(owner,a,b);
                ends.TryGetValue(key,out int n);
                ends[key]=n+1;
            }
            var roof=coping.vertices;
            var ids=coping.uv3;
            for(int i=0;i<roof.Length;i+=4)
            {
                var along=roof[i+2]-roof[i];
                var first=Vector3.Cross(roof[i+1]-roof[i],along).z;
                var second=Vector3.Cross(along,roof[i+3]-roof[i]).z;
                Require(roof[i+1].x>roof[i].x && roof[i+2].x>roof[i+3].x && first*second>0,"Folded coping");
                Record((int)ids[i].x,roof[i],roof[i+3]);
                Record((int)ids[i].x,roof[i+1],roof[i+2]);
            }
            var returns=meshes.Single(f=>f.name=="Corner and door posts").sharedMesh;
            var verts=returns.vertices;
            var tags=returns.uv3;
            var shade=returns.uv4;
            Require(shade.Length==verts.Length,"Missing corner contact shadows");
            for(int i=0;i<verts.Length;i+=4)
            {
                float drop=verts[i].y-verts[i+3].y;
                Require(shade[i+3].y==-1 && shade[i].y==-1 && shade[i+3].x>shade[i].x,"Corner shadow orientation");
                if(i%12!=0)
                {
                    float tread=Mathf.Abs(verts[i].x-verts[i-4].x);
                    Require(tread>=.35f*EclipseGrid.Dx,"Compressed corner near gate");
                }
                Require(drop>=49.99f && drop<=51.01f && Mathf.Abs(Mathf.Abs(verts[i].x-verts[i+1].x)-
                    EclipseGrid.Dx*EclipseBorder.Thickness)<.01f,"Corner step geometry");
                Record((int)tags[i].x,verts[i],verts[i+1]);
                Record((int)tags[i].x,verts[i+3],verts[i+2]);
            }
            var border=new EclipseBorder(d.plan);
            int changes=border.Edges.SelectMany(e=>new[]{(vertex:e.A,edge:e),(vertex:e.B,edge:e)})
                .GroupBy(x=>x.vertex).Count(g=>g.All(p=>p.edge.Owner>0) && g.Any(p=>p.edge.Side<2) && g.Any(p=>p.edge.Side>=2));
            Require(changes>0 && returns.vertexCount==changes*12,"Missing corner steps");
            var capUV=coping.uv;
            var facades=meshes.Where(f=>f.name is "gate" or "moon" or "rail")
                .Select(f=>f.sharedMesh).ToArray();
            var contacts=new System.Collections.Generic.Dictionary<(int,Vector3,bool),System.Collections.Generic.List<(Vector2,Vector2)>>();
            void IndexEdges(int owner,Vector3 point,bool top,Vector2 first,Vector2 last)
            {
                var key=(owner,point,top);
                if(!contacts.TryGetValue(key,out var list)) contacts[key]=list=new();
                list.Add((first,last));
            }
            for(int i=0;i<roof.Length;i+=4)
            {
                IndexEdges((int)ids[i].x,roof[i],true,capUV[i],capUV[i+3]);
                IndexEdges((int)ids[i].x,roof[i+1],true,capUV[i+1],capUV[i+2]);
            }
            foreach(var facade in facades)
            {
                var v=facade.vertices;
                var uv=facade.uv;
                var tags3=facade.uv3;
                for(int i=0;i<v.Length;i+=4)
                {
                    IndexEdges((int)tags3[i].x,v[i+3],false,uv[i],uv[i+3]);
                    IndexEdges((int)tags3[i].x,v[i+2],false,uv[i+1],uv[i+2]);
                }
            }
            int shoulders=0;
            foreach(var bridge in d.bridges)
            {
                var start=d.Corner(bridge.start);
                var end=d.Corner(bridge.start+bridge.step*bridge.length);
                var mid=(start+end)*.5f;
                var axis=d.Corner(bridge.start+bridge.Across)-start;
                foreach(int sign in new[]{-1,1})
                foreach(int owner in new[]{bridge.a+1,bridge.b+1})
                {
                    var step=mid-(owner==bridge.a+1 ? start : end);
                    float level=step.y>0 ? EclipseBorder.ParapetHeight+10 : EclipseBorder.WallHeight+6;
                    var root=mid+axis*(sign*EclipseBorder.TowerInset)-Vector2.up*level;
                    var flank=root+axis*(sign*EclipseBorder.Thickness);
                    var key=(owner,new Vector3(root.x,-root.y),new Vector3(flank.x,-flank.y));
                    Require(ends.TryGetValue(key,out int n) && n==1,"Missing tower return "+key);
                    ends[key]=2;
                    var joint=(owner==bridge.a+1 ? start : end)+axis*(sign*EclipseBorder.TowerInset);
                    foreach(bool top in new[]{true,false})
                    {
                        var point=new Vector3(joint.x,-joint.y+(top ? level : 0));
                        Require(contacts.TryGetValue((owner,point,top),out var pair) && pair.Count==2 &&
                            pair[0].Equals(pair[1]),$"Tower seam UV owner={owner} point={point} cap={top}");
                    }
                    shoulders++;
                }
            }
            foreach(var end in ends)
                if(end.Key.Item1>0) Require(end.Value==2,"Unpaired wall seam "+end.Key+" count="+end.Value);
            int fullWalls=0,parapets=0;
            double covered=shoulders*(double)(EclipseBorder.TowerInset-EclipseDistrict.Lane*.5f)
                -2*d.bridges.Sum(b=>b.length);
            foreach(var layer in room.GetComponentsInChildren<MeshFilter>().Where(f=>f.name is "gate" or "moon" or "rail"))
            {
                var mesh=layer.sharedMesh;
                var vertices=mesh.vertices;
                var owners=mesh.uv3;
                for(int k=0;k<vertices.Length;k+=4)
                {
                    if(owners[k].x<0) continue;
                    bool low=owners[k].y>.5f;
                    if(low) parapets++;
                    float height=vertices[k].y-vertices[k+3].y;
                    bool Near(float target)=>Mathf.Abs(height-target)<.01f;
                    Require(owners[k].x>0 && (Near(EclipseBorder.ParapetHeight) ||
                        !low && (Near(EclipseBorder.WallHeight) || Near(109) || Near(159))),
                        $"Inconsistent wall height {height:R} low={low} at {vertices[k]}");
                    covered+=(vertices[k+1].x-vertices[k].x)/EclipseGrid.Dx;
                    fullWalls++;
                }
            }
            int expected=0;
            foreach(var hall in d.halls)
            for(int x=0;x<hall.w;x++)
            for(int y=0;y<hall.h;y++)
            {
                var c=hall.Corner+new Vector2Int(x,y);
                if(!d.plan.Has(c)) continue;
                if(!d.plan.Has(c+Vector2Int.up)) expected++;
                if(!d.plan.Has(c+Vector2Int.down)) expected++;
                if(!d.plan.Has(c+Vector2Int.left)) expected++;
                if(!d.plan.Has(c+Vector2Int.right)) expected++;
            }
            Require(parapets>0 && parapets<fullWalls && fullWalls<expected && System.Math.Abs(covered-expected)<.01,$"Incomplete enclosure {covered}/{expected}");
            Debug.Log($"ECLIPSE_ENCLOSURE wallFaces={fullWalls} covered={covered:F3} expected={expected} paired={ends.Count(e=>e.Key.Item1>0)} shoulders={shoulders} corners={changes} parapets={parapets}");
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
            int checkedHalls=0;
            var footprints=new System.Collections.Generic.HashSet<string>();
            var families=new System.Collections.Generic.HashSet<int>();
            foreach(string mode in modules.Modes)
            foreach(int seed in new[]{0,1,48109,65921,999999})
            {
                var test=modules.Generate(new Recipe{模式=mode,种子=seed,房间数=seed==48109 ? 36 : 12,分支率=100});
                var styles=test.房间.Select((_,i)=>EclipseDistrict.Shape(test,i).style).ToArray();
                for(int i=0;i<test.房间.Length;i++)
                {
                    var chamber=EclipseRoom.Chamber(test,i);
                    Require(chamber.PlayerCount==4,"Party seats");
                    Require(test.房间[i].出口.All(j=>styles[i]!=styles[j]),"Adjacent shape "+mode+" "+seed+" "+i);
                    families.Add(styles[i]);
                    checkedHalls++;
                    var plan=chamber.plan;
                    var signature=string.Join("/",plan.地形);
                    footprints.Add(signature);
                    if(i==0)
                    {
                        var repeat=EclipseRoom.Chamber(test,i);
                        Require(signature==string.Join("/",repeat.plan.地形),"Layout repeat");
                        Object.DestroyImmediate(repeat);
                    }
                    foreach(var door in plan.标记.Where(m=>m.类型=="门"))
                    {
                        int reach=Mathf.CeilToInt(EclipseBorder.GateReach+EclipseBorder.Thickness);
                        var across=door.Normal.x==0 ? Vector2Int.right : Vector2Int.up;
                        for(int offset=-reach;offset<reach;offset++)
                        {
                            var cell=door.Cell+across*(offset+door.门宽/2);
                            Require(plan.Has(cell) && !plan.Has(cell+door.Normal),"Short gate shoulder");
                        }
                    }
                    Require(chamber.Validate(out var reason),mode+" "+i+" "+reason);
                    var outline=new EclipseBorder(chamber.plan);
                    Require(outline.Edges.Count(e=>e.Opening)==chamber.plan.标记.Count(m=>m.类型=="门")*EclipseDistrict.Lane,"Gate width");
                    var corners=outline.Joints.Keys.ToHashSet();
                    Require(!outline.Edges.Any(e=>corners.Contains(e.A) && corners.Contains(e.B)),"Single-cell teeth");
                    Object.DestroyImmediate(chamber);
                }
            }
            Require(families.Count==8 && footprints.Count>=40,"Diversity "+families.Count+"/"+footprints.Count);
            Debug.Log($"ECLIPSE_LAYOUT halls={checkedHalls} styles={families.Count} unique={footprints.Count}");
            var route=modules.Generate(EclipseRoom.FirstRun());
            Require(room.StartJourney(route),"Start journey");
            CheckPixelArt(room);
            var d=room.District;
            var textures=room.GetComponentsInChildren<MeshRenderer>().Where(r=>r.enabled && r.sharedMaterial.HasProperty("_MainTex"))
                .Select(r=>r.sharedMaterial.mainTexture?.name).ToArray();
            foreach(var tex in new[]{"VesperRelics","VesperKeep","VesperGate","VesperStone"})
                Require(textures.Contains(tex),"Missing "+tex);
            Require(d.halls.Select(h=>h.style).Distinct().Count()>=7,"Shape variations");
            Require(d.posts.Length==0 && d.bridges.All(b=>b.length>=4 && b.length<=6),"Short empty halls");
            var floor=room.GetComponentsInChildren<MeshRenderer>().First(r=>r.name=="floor");
            Require(floor.sharedMaterial.GetVector("_Rooms")==new Vector4(1,0,0,0),"Cold fog");
            Require(!UnityEditor.ShaderUtil.ShaderHasError(floor.sharedMaterial.shader),"Layer shader");
            var art=room.GetComponentsInChildren<MeshRenderer>().Where(r=>r.sharedMaterial.mainTexture?.name=="VesperRelics").ToArray();
            Require(art.All(r=>!r.enabled || r.sharedMaterial.GetVector("_Portal").z==1),"Art visible behind fog");
            foreach(string label in new[]{"Cathedral glass","Outer ruins","Lunar inlay"})
            {
                var parts=art.Where(r=>r.name==label).ToArray();
                Require(parts.Length>0,"Missing "+label);
                Debug.Log($"ECLIPSE_RELIEFS {label} count={parts.Length}");
            }
            var emblems=art.Where(r=>r.name=="Lunar inlay").ToDictionary(
                r=>(int)r.sharedMaterial.GetVector("_Portal").z-1,r=>r.sharedMaterial.mainTextureOffset);
            foreach(var span in d.bridges)
                Require(!emblems.TryGetValue(span.a,out var leftMark) || !emblems.TryGetValue(span.b,out var rightMark) ||
                    leftMark!=rightMark,"Repeated adjacent inlay");
            Require(d.halls.Select((h,id)=>h.role!="钥匙" || !emblems.ContainsKey(id)).All(v=>v),"Key covered by inlay");
            Require(art.Where(r=>r.name=="Cathedral glass" || r.name=="Outer ruins")
                .GroupBy(r=>(r.name,r.sharedMaterial.GetVector("_Portal").z,r.sharedMaterial.mainTextureOffset))
                .All(g=>g.Count()==1),"Repeated architecture");
            void Detail(string label,string file,float shift)
            {
                var piece=art.First(r=>r.name==label && r.enabled);
                var camera=Camera.main;
                var original=camera.transform.position;
                try
                {
                    var center=piece.bounds.center;
                    camera.transform.position=new Vector3(center.x,center.y+shift,original.z);
                    Capture(camera,file);
                }
                finally { camera.transform.position=original; }
            }
            Detail("Cathedral glass","P09L-Glass",-144);
            Detail("Outer ruins","P09L-Ruins",116);
            var sanctuary=Capture(Camera.main,"P09H-Sanctuary");
            // Sample both sides of the spawn, avoiding the player, walls and screen edges.
            int samples=0,litStone=0;
            for(int y=300;y<640;y+=4)
            for(int x=352;x<=1308;x+=4)
            {
                if(x>680 && x<990) continue;
                var pixel=sanctuary[(939-y)*1672+x];
                if(pixel.r+2*pixel.g+pixel.b>128) litStone++;
                samples++;
            }
            Debug.Log($"ECLIPSE_FLOOR lit={litStone}/{samples}");
            Require(litStone>samples*.75f,"Sanctuary floor lost its stone texture");
            void Walk(Vector2 target)
            {
                for(int i=0;i<350;i++)
                {
                    var diff=target-room.Feet;
                    if(diff.magnitude<.05f && !room.Crossing) return;
                    var camera=Camera.main.transform.position;
                    var pos=room.Feet;
                    if(room.Crossing) room.Advance(Vector2.zero,0,.02f);
                    else room.Advance(diff.normalized,Mathf.Min(12,diff.magnitude),.04f);
                    Require((room.Feet-pos).magnitude<=12.1f && Vector3.Distance(camera,Camera.main.transform.position)<=12.1f,$"Jump {pos} to {room.Feet} at {room.GateOpening}");
                }
                throw new System.Exception("Blocked "+room.Feet+" towards "+target);
            }
            Walk(d.Center(0));
            var corner=Camera.main.transform.position;
            var zoom=Camera.main.orthographicSize;
            Camera.main.orthographicSize=760;
            Camera.main.transform.position=corner+Vector3.up*225;
            Capture(Camera.main,"P09H-Gallery");
            Camera.main.orthographicSize=zoom;
            Camera.main.transform.position=corner+Vector3.up*446;
            Capture(Camera.main,"P09H-RearWall");
            Camera.main.transform.position=corner;
            var edges=new EclipseBorder(d.plan).Edges;
            int lamps=room.GetComponentsInChildren<MeshRenderer>().Count(r=>r.enabled && r.name=="Vesper lamp");
            Require(room.GetComponentsInChildren<MeshRenderer>().Any(r=>r.name=="Lower arcade" && r.enabled),"Missing arcade");
            Require(lamps>0,"Missing parapet lamps");
            CheckWallSeams(room,d);
            var frames=room.GetComponentsInChildren<MeshFilter>().Where(f=>f.name=="Vault returns").ToArray();
            Require(frames.Length==d.bridges.Count && frames.All(f=>f.sharedMesh.vertexCount==172),"Arch profile");
            var grate=room.GetComponentsInChildren<MeshRenderer>().First(r=>r.enabled && r.name=="Vesper portcullis");
            Require(grate.sharedMaterial.GetVector("_Grille").y==0,"Closed grate");
            var startHall=d.halls[0];
            // Capture the lateral junction and its neighbouring wall from the game camera.
            var leftEdge=edges.Where(e=>e.Owner==1).OrderBy(e=>d.Corner(e.A).x).First();
            var lateral=d.Corner(leftEdge.A)-d.Center(0);
            Camera.main.transform.position=corner+new Vector3(lateral.x+410,-lateral.y,0);
            Capture(Camera.main,"P09I-Left");
            foreach(int sign in new[]{-1,1})
            {
                var at=edges.Where(e=>e.Owner==1 && e.Side<2)
                    .SelectMany(e=>new[]{e.A,e.B}).OrderByDescending(v=>sign*d.Corner(v).x).First();
                var focus=d.Corner(at)-d.Center(0);
                Camera.main.transform.position=corner+new Vector3(focus.x-sign*335,-focus.y+65,0);
                Capture(Camera.main,sign<0 ? "P09K-Left" : "P09K-Right");
            }
            Camera.main.transform.position=corner;
            var front=startHall.center+new Vector2Int(startHall.w/2-1,7);
            Walk(d.plan.Center(front));
            Capture(Camera.main,"P09H-FrontWall");
            Walk(d.Center(0));
            foreach(var span in d.bridges)
            {
                var rails=edges.Where(e=>e.Owner==-1-d.bridges.IndexOf(span)).ToArray();
                Require(rails.Count(e=>e.Outward==span.Across)==span.length &&
                    rails.Count(e=>e.Outward==-span.Across)==span.length,"Rail return direction");
                foreach(int sign in new[]{-1,1})
                {
                    var start=span.start+sign*span.Across*(EclipseDistrict.Lane/2);
                    var end=start+span.step*span.length;
                    bool Meets(Vector2Int v,int owner)=>edges.Any(e=>e.Owner==owner && (e.A==v || e.B==v));
                    Require(Meets(start,span.a+1) && Meets(end,span.b+1) &&
                        rails.Any(e=>e.A==start || e.B==start) && rails.Any(e=>e.A==end || e.B==end),"Jamb seam");
                }
            }
            int crossed=0;
            foreach(var b in d.bridges.Where(v=>v.a==0 && !v.seal))
            {
                var near=d.Corner(b.start-b.step*2);
                Walk(near);
                var midpoint=(d.Corner(b.start)+d.Corner(b.start+b.step*b.length))*.5f;
                var grilles=room.GetComponentsInChildren<MeshFilter>().Where(f=>f.name=="Vesper portcullis").ToArray();
                bool Centered(MeshFilter f)
                {
                    var v=f.sharedMesh.vertices;
                    var m=(v[2]+v[3])*.5f;
                    return (new Vector2(m.x,-m.y)-midpoint).sqrMagnitude<.01f;
                }
                var shared=grilles.Single(Centered);
                var gate=shared.GetComponent<MeshRenderer>();
                var runner=room.GetComponentsInChildren<MeshRenderer>().Single(r=>r.name=="Moonwell runner");
                bool depthSeen=false;
                void Tick()
                {
                    room.Advance(Vector2.zero,0,.02f);
                    Require(gate.enabled && Centered(shared),"Shared gate lost");
                    depthSeen|=runner.sortingOrder==-146;
                }
                Capture(Camera.main,"P09H-Gate"+crossed);
                var camera=Camera.main;
                var saved=camera.transform.position;
                float originalSize=camera.orthographicSize;
                try
                {
                    camera.transform.position=new Vector3(midpoint.x,-midpoint.y+108,saved.z);
                    camera.orthographicSize=325;
                    Capture(camera,"P09N-Gate"+crossed);
                }
                finally { camera.transform.position=saved; camera.orthographicSize=originalSize; }
                var dir=(d.Center(b.b)-near).normalized;
                for(int j=0;j<12 && !room.Crossing;j++) room.Advance(dir,10,.02f);
                Require(room.Crossing && room.RoomIndex==0,"Trigger");
                for(int j=0;j<10;j++) Tick();
                Require(room.GateOpening>0 && room.GateOpening<1 && floor.sharedMaterial.GetVector("_Rooms").y==0,"Opening fog");
                Capture(Camera.main,"P09H-Opening"+crossed);
                for(int j=0;j<30;j++) Tick();
                Require(floor.sharedMaterial.GetVector("_Rooms").y==b.b+1 && room.GateOpening>.99f,"Reveal");
                Require(grilles.Count(f=>{
                    var r=f.GetComponent<MeshRenderer>();
                    return r.enabled && r.sharedMaterial.GetVector("_Grille").y>.8f;
                })==1 && gate.sharedMaterial.GetVector("_Grille").y>.8f,"One moving grille");
                Capture(Camera.main,"P09H-Crossing"+crossed);
                for(int j=0;j<42;j++)
                {
                    Tick();
                    if(j==1) Capture(Camera.main,"P09M-Mid"+crossed);
                    if(j==13) Capture(Camera.main,"P09H-Threshold"+crossed);
                    if(j==32) Capture(Camera.main,"P09H-Closing"+crossed);
                }
                Require(depthSeen && runner.sortingOrder!=-146,"Arch occlusion");
                crossed++;
                Require(!room.Crossing && room.RoomIndex==b.b && floor.sharedMaterial.GetVector("_Rooms").y==0,"Auto arrival");
                Walk(d.Center(b.b));
                Require(room.RoomIndex==b.b && !room.TryExit() && room.District==d,"No reload");
                if(crossed==1) Capture(Camera.main,"P09H-Annex");
                Walk(d.Center(0));
                Require(room.RoomIndex==0,"Return");
            }
            Require(crossed>=2,"Multiple paths");
            foreach(int style in new[]{1,6})
            {
                int id=System.Array.FindIndex(d.halls,h=>h.style==style);
                Require(id>=0 && room.StartJourney(route,id),"Sample hall "+style);
                var sample=room.District;
                var hall=sample.halls[id];
                var perimeter=new EclipseBorder(sample.plan).Edges.Where(e=>e.Owner==id+1).ToArray();
                var focus=style==1 ? perimeter.OrderBy(e=>sample.Corner(e.A).x).First().A :
                    perimeter.First(e=>hall.Contains(e.A) && hall.Contains(e.B) && e.Outward.x<0).A;
                var offset=sample.Corner(focus)-room.Feet;
                var camera=Camera.main;
                var saved=camera.transform.position;
                camera.transform.position=saved+new Vector3(offset.x+(style==1 ? 420 : 0),-offset.y,0);
                Capture(camera,style==1 ? "P09I-Cross" : "P09I-Cloister");
                camera.transform.position=saved;
                foreach(var e in perimeter)
                {
                    if(e.Outward.x+e.Outward.y>=0) continue;
                    var outside=Vector2Int.Min(e.A,e.B)+e.Outward;
                    if(hall.Contains(outside) && (style==6 || (e.Outward.x<0 ? outside.y>=hall.center.y : outside.x>=hall.center.x)))
                        Require(e.Side>=2,"Tall wall across lateral bay");
                }
            }
            var boss=System.Array.FindIndex(route.房间,n=>n.类型=="首领");
            Require(room.StartJourney(route,boss),"Boss composition");
            void VerifyDirectStart(string file)
            {
                var center=room.District.Center(room.RoomIndex);
                var source=floor.sharedMaterial.GetVector("_Source");
                Require(source.x==center.x && source.y==center.y,"Stale reveal origin");
                var pixels=Capture(Camera.main,file);
                int visible=pixels.Count(p=>p.g>43);
                Debug.Log($"ECLIPSE_DIRECT {file} visible={visible}");
                Require(visible>pixels.Length*.35f,"Cold start fog "+file);
            }
            VerifyDirectStart("P09L-Boss");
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
            CheckWallSeams(room,forkMap);
            Walk(forkMap.Center(0));
            Walk(forkMap.Center(1));
            var back=forkMap.bridges.First(b=>b.a==0 && b.b==1);
            Require(room.RoomIndex==1 && !new EclipseWalk(forkMap.plan,forkMap.posts).Clear(
                forkMap.plan.Center(back.At(back.length-2,0)),forkMap.plan.Center(back.At(back.length,0))),"One way");
            Walk(forkMap.Center(fork.房间[1].出口[0]));
            Require(room.RoomIndex==fork.房间[1].出口[0],"Merge");
            var gridRoute=modules.Generate(new Recipe{模式="网格地牢",种子=65921,房间数=16});
            Require(room.StartJourney(gridRoute),"Grid seams");
            CheckWallSeams(room,room.District);
            VerifyDirectStart("P09L-Grid");
            Debug.Log($"ECLIPSE_DISTRICT halls={d.halls.Length} bridges={d.bridges.Count} roundTrips={crossed} props={d.posts.Length}");
        }
    }
}
