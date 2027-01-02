using System.Collections.Generic;
using UnityEngine;

namespace RogueLike25D.Rooms
{
    // Integer lattice endpoints keep the two neighbouring wall segments on the same seam.
    public sealed partial class EclipseBorder
    {
        public const float Thickness=1.08f, GateReach=8.4f;
        // Keep the wider planning clearance for nearby decorations and room cuts.
        public const float TowerInset=6.15f;
        public const float WallHeight=210, ParapetHeight=54, FoundationDepth=106;
        public readonly List<(Vector2 point,int owner)> Lamps=new();
        public readonly List<(Vector2 a,Vector2 b,int owner)> Arcades=new();
        public readonly List<(Vector2 point,int owner)> Niches=new();
        public readonly struct Edge
        {
            public readonly Vector2Int A,B;
            public readonly int Side,Owner;
            public readonly Vector2Int Outward;
            public readonly bool Opening;
            public Edge(Vector2Int a,Vector2Int b,int side,bool opening,int owner,Vector2Int outward)
            {
                A=a; B=b; Side=side; Opening=opening; Owner=owner; Outward=outward;
            }
        }
        public enum Joint { Outside, Inside, Saddle, Jamb }
        public readonly List<Edge> Edges=new();
        public readonly Dictionary<Vector2Int,Joint> Joints=new();
        readonly EclipsePlan shape;
        readonly int[] counts=new int[4];
        static readonly Vector2Int X=Vector2Int.right,Y=Vector2Int.up;
        static readonly Vector2Int[] Normals={-X,-Y,Y,X};

        public EclipseBorder(EclipsePlan plan)
        {
            shape=plan;
            var holes=new Dictionary<(Vector2Int,Vector2Int),string>();
            foreach(var door in plan.标记)
                if(door.类型=="门")
                    for(int i=0;i<door.门宽 && i<8;i++) holes[(door.Part(i),door.Normal)]=door.名称;
            void Add(Vector2Int cell,int side,Vector2Int a,Vector2Int b)
            {
                var normal=Normals[side];
                if(plan.Has(cell+normal)) return;
                // A return inside a cut bay faces the camera like a rear wall, but a
                // full-height panel here would project across the parapet in front.
                int owner=plan.Owner(cell);
                if(side<2)
                {
                    var h=owner>0 ? plan.district.halls[owner-1] : null;
                    var outside=cell+normal;
                    bool lateral=h!=null && h.Contains(outside) &&
                        (h.InWell(outside) || (normal.x<0 ? cell.y>=h.center.y : cell.x>=h.center.x));
                    if(plan.rails.Contains(cell) || lateral) side=3-side;
                }
                bool gap=holes.TryGetValue((cell,normal),out var door);
                Edges.Add(new Edge(a,b,side,gap,owner,normal));
                if(!gap) counts[side]++;
                else
                {
                    var tangent=b-a;
                    if(!holes.TryGetValue((cell-tangent,normal),out var before) || before!=door) Joints[a]=Joint.Jamb;
                    if(!holes.TryGetValue((cell+tangent,normal),out var after) || after!=door) Joints[b]=Joint.Jamb;
                }
            }
            for(int y=0;y<=plan.Height;++y)
            for(int x=0;x<=plan.Width;x++)
            {
                var c=new Vector2Int(x,y);
                bool a=plan.Has(c),b=plan.Has(c-X),d=plan.Has(c-Y),e=plan.Has(c-X-Y);
                if(!a && !b && !d && !e) continue;
                int n=(a?1:0)+(b?1:0)+(d?1:0)+(e?1:0);
                if(!Joints.ContainsKey(c))
                {
                    if(n==1) Joints[c]=Joint.Outside;
                    if(n==3) Joints[c]=Joint.Inside;
                    if(n==2 && a==e) Joints[c]=Joint.Saddle;
                }
                if(!a) continue;
                Add(c,0,c+Y,c);
                Add(c,1,c,c+X);
                Add(c,2,c+Y,c+X+Y);
                Add(c,3,c+X+Y,c+X);
            }
        }

        public static Vector2 DoorCenter(EclipsePlan p,EclipsePoint door)
        {
            var last=door.Part(door.门宽-1);
            return (p.Center(door.Cell)+p.Center(last+door.Normal))*.5f;
        }

        internal void Build(EclipseGrid grid,Mesh[] shell,Mesh coping,Mesh joints,Mesh relief)
        {
            var runs=new List<Run>();
            Vector2 World(Vector2Int v)=>grid.Corner(v.x,v.y);
            var heights=new Dictionary<Vector2Int,float>();
            var footings=new HashSet<Vector2Int>();
            // Partition continuous edges into complete bays. Never cut a banner at a corner.
            var spans=new Dictionary<(int,int,Vector2Int),(int offset,int length)>();
            var starts=new HashSet<(int,int,Vector2Int)>();
            foreach(var e in Edges) if(!e.Opening) starts.Add((e.Owner,e.Side,e.A));
            var jambs=new HashSet<Vector2Int>();
            foreach(var e in Edges)
                if(e.Owner<0) { jambs.Add(e.A); jambs.Add(e.B); }
            foreach(var e in Edges)
            {
                var step=e.B-e.A;
                if(e.Opening || starts.Contains((e.Owner,e.Side,e.A-step))) continue;
                int n=1;
                while(starts.Contains((e.Owner,e.Side,e.A+n*step))) n++;
                if(shape.district==null)
                {
                    int bays=Mathf.Max(1,Mathf.RoundToInt(n/7f));
                    for(int i=0;i<n;i++)
                    {
                        int bay=i*bays/n;
                        int first=(bay*n+bays-1)/bays,last=((bay+1)*n+bays-1)/bays;
                        spans[(e.Owner,e.Side,e.A+i*step)]=(i-first,last-first);
                    }
                    continue;
                }
                runs.Add(new Run(e,n));
                if(e.Owner<=0) continue;
                if(e.Side<2)
                {
                    if(n>=11) Niches.Add((World(e.A+step*(n/2))+(World(Vector2Int.zero)-World(e.Outward))*.7f,e.Owner));
                    continue;
                }
                // Only the exposed forward perimeter carries arcades and lamps.
                var hall=shape.district.halls[e.Owner-1];
                if(e.Outward.x+e.Outward.y<0 || hall.InWell(Vector2Int.Min(e.A,e.B))) continue;
                if(n>=4 && !hall.Contains(Vector2Int.Min(e.A,e.B)))
                {
                    int reserve=Mathf.CeilToInt(GateReach-EclipseDistrict.Lane*.5f);
                    int begin=jambs.Contains(e.A) ? reserve : 0;
                    int last=n-(jambs.Contains(e.A+step*n) ? reserve : 0);
                    int length=last-begin;
                    int arches=length<2 ? 0 : Mathf.Max(1,Mathf.RoundToInt(length/7f));
                    for(int k=0;k<arches;k++)
                        Arcades.Add((World(e.A+step*(begin+k*length/arches)),
                            World(e.A+step*(begin+(k+1)*length/arches)),e.Owner));
                }
                if(n<10 || hall.Contains(Vector2Int.Min(e.A,e.B))) continue;
                int count=1+(n-10)/11;
                for(int k=1;k<=count;k++)
                {
                    int jitter=EclipseMasonry.Variant(e.A.x+k,e.A.y,shape.district.seed,0)%3-1;
                    int slot=Mathf.Clamp(Mathf.RoundToInt(k*n/(float)(count+1))+jitter,4,n-4);
                    Lamps.Add((World(e.A+step*slot),e.Owner));
                }
            }
            if(shape.district!=null)
            {
                BuildCourses(grid,runs,shell,coping,joints,relief);
                return;
            }
            // Authored maps retain their original per-tile openings and post counts.
            var walls=new EclipseMasonry.Strip[4];
            int size=0;
            foreach(var e in Edges) if(!e.Opening) size+=e.Side>=2 ? 2 : 5;
            var trim=new EclipseMasonry.Strip(size);
            for(int i=0;i<4;i++) walls[i]=new EclipseMasonry.Strip(counts[i]);
            var rim=new EclipseMasonry.Strip(counts[0]+counts[1]+counts[2]+counts[3]);
            var caps=new EclipseMasonry.Strip(Joints.Count*3);
            foreach(var edge in Edges)
            {
                if(edge.Opening) continue;
                int side=edge.Side;
                walls[side].Owner=rim.Owner=trim.Owner=edge.Owner;
                bool rail=side>=2;
                walls[side].Foreground=rim.Foreground=trim.Foreground=side>=2 && edge.Owner>0;
                if(side>=2 && edge.Owner>0) { footings.Add(edge.A); footings.Add(edge.B); }
                var a=World(edge.A);
                var b=World(edge.B);
                // Texture columns follow the projected tangent. The bottom edge is the exact seam.
                var (index,period)=spans[(edge.Owner,side,edge.A)];
                if(b.x<a.x) { (a,b)=(b,a); index=period-1-index; }
                int bayStart=Mathf.RoundToInt(a.x/EclipseGrid.Dx)-index;
                bool banner=period>=5 && Mathf.Abs(bayStart+edge.Owner+side)%3==1;
                float x=banner ? .503f : .003f;
                float y=.503f;
                float l=x+.494f*index/period,r=x+.494f*(index+1)/period;
                if(rail || period<4) { l=.506f; r=.592f; }
                var rise=new Vector2(0,rail ? ParapetHeight : WallHeight);
                var drop=new Vector2(0,edge.Owner<0 ? FoundationDepth : 0);
                foreach(var end in new[]{edge.A,edge.B})
                    heights[end]=Mathf.Max(heights.TryGetValue(end,out float prior) ? prior : 0,rise.y);
                walls[side].Add(a-rise,b-rise,b+drop,a+drop,new(l,rail ? .735f : .996f),new(r,rail ? .735f : .996f),new(r,y),new(l,y));
                Vector2 outward=World(edge.Outward)-World(Vector2Int.zero);
                var depth=outward*Thickness;
                var lift=new Vector2(0,rail ? 10 : 6);
                var p=a-rise-lift;
                var q=b-rise-lift;
                rim.Add(p,q,q+depth,p+depth,new(.005f,.992f),new(.12f,.992f),new(.12f,.964f),new(.005f,.964f));
                void Band(Vector2 s,Vector2 t,Vector2 offset,float left,float right,float top,float bottom)
                    =>trim.Add(s,t,t+offset,s+offset,new(left,top),new(right,top),new(right,bottom),new(left,bottom));
                Band(p,q,lift*2,l,r,y+.493f,y+.464f);
                Band(p+depth,q+depth,lift,l,r,y+.493f,y+.466f);
                if(!rail)
                {
                    Vector2 inset=-outward*.24f;
                    Band(a-Vector2.up*26,b-Vector2.up*26,inset,.005f,.12f,.992f,.964f);
                    Band(a-Vector2.up*26+inset,b-Vector2.up*26+inset,Vector2.up*30,l,r,y+.079f,y+.002f);
                    bool pier=index%period==0;
                    var ledge=p+(pier ? inset : Vector2.up*43);
                    Band(ledge,ledge+b-a,Vector2.up*(pier ? 218 : 8),pier ? .506f : l,pier ? .568f : r,
                        pier ? .996f : y+.47f,pier ? .504f : y+.45f);
                }
            }
            foreach(var pair in Joints)
            {
                var at=World(pair.Key);
                caps.Owner=0;
                foreach(var delta in new[]{Vector2Int.zero,X,Y,X+Y})
                {
                    int owner=shape.Owner(pair.Key-delta);
                    if(owner>0) { caps.Owner=owner; break; }
                }
                // A solid pier closes the intersection of both extruded wall caps.
                float height=heights.TryGetValue(pair.Key,out var z) ? z : 0;
                bool low=height==ParapetHeight;
                float w=low ? 32 : 40;
                var dx=new Vector2(w,0);
                var dy=new Vector2(0,w*EclipseGrid.Dy/EclipseGrid.Dx);
                var top=at-Vector2.up*(height+(low ? 10 : 16));
                bool footing=footings.Contains(pair.Key);
                caps.Foreground=footing && low;
                var basePoint=at+Vector2.up*(footing ? FoundationDepth : 0);
                caps.Add(top-dx,top+dy,basePoint+dy,basePoint-dx,
                    new(.503f,.998f),new(.579f,.998f),new(.579f,.503f),new(.503f,.503f));
                caps.Add(top+dy,top+dx,basePoint+dx,basePoint+dy,
                    new(.92f,.998f),new(.998f,.998f),new(.998f,.503f),new(.92f,.503f));
                caps.Add(top-dy,top+dx,top+dy,top-dx,
                    new(.005f,.992f),new(.12f,.992f),new(.12f,.964f),new(.005f,.964f));
            }
            for(int i=0;i<4;i++) walls[i].Write(shell[i+1]);
            trim.Write(relief);
            rim.Write(coping);
            caps.Write(joints);
        }

    }
}
