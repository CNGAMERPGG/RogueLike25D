using System.Collections.Generic;
using UnityEngine;

namespace RogueLike25D.Rooms
{
    // Integer lattice endpoints keep the two neighbouring wall segments on the same seam.
    public sealed class EclipseBorder
    {
        public const float WallHeight=210, CopingHeight=WallHeight+6, FoundationDepth=115;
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
                if(side<2 && plan.rails.Contains(cell)) side=3-side;
                bool gap=holes.TryGetValue((cell,normal),out var door);
                Edges.Add(new Edge(a,b,side,gap,plan.Owner(cell),normal));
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
            var walls=new EclipseMasonry.Strip[4];
            int size=0;
            foreach(var e in Edges) if(!e.Opening) size+=e.Owner<0 ? 2 : 5;
            var trim=new EclipseMasonry.Strip(size);
            for(int i=0;i<4;i++) walls[i]=new EclipseMasonry.Strip(counts[i]);
            var rim=new EclipseMasonry.Strip(counts[0]+counts[1]+counts[2]+counts[3]);
            var caps=new EclipseMasonry.Strip(Joints.Count*3);
            Vector2 World(Vector2Int v)=>grid.Corner(v.x,v.y);
            var heights=new Dictionary<Vector2Int,float>();
            var footings=new HashSet<Vector2Int>();
            foreach(var edge in Edges)
            {
                if(edge.Opening) continue;
                int side=edge.Side;
                walls[side].Owner=rim.Owner=trim.Owner=edge.Owner;
                // Only the short connecting span uses a parapet. All hall faces share one profile.
                bool rail=edge.Owner<0;
                walls[side].Foreground=rim.Foreground=trim.Foreground=side>=2 && !rail;
                if(side>=2 && !rail) { footings.Add(edge.A); footings.Add(edge.B); }
                var a=World(edge.A);
                var b=World(edge.B);
                // Texture columns follow the projected tangent. The bottom edge is the exact seam.
                int index=edge.A.y!=edge.B.y ? Mathf.Min(edge.A.y,edge.B.y) : Mathf.Min(edge.A.x,edge.B.x);
                if(b.x<a.x) (a,b)=(b,a);
                int period=rail ? 4 : 6;
                float u=(index%period)/(float)period,v=u+1f/period;
                bool rose=!rail && (index/period+side)%3==1;
                float x=rose ? .002f : .502f, y=rose ? .002f : .502f;
                float l=x+.496f*u,r=x+.496f*v;
                var rise=new Vector2(0,rail ? 62 : WallHeight);
                var drop=new Vector2(0,rail ? FoundationDepth : 0);
                foreach(var end in new[]{edge.A,edge.B})
                    heights[end]=Mathf.Max(heights.TryGetValue(end,out float prior) ? prior : 0,rise.y);
                walls[side].Add(a-rise,b-rise,b+drop,a+drop,new(l,y+.496f),new(r,y+.496f),new(r,y),new(l,y));
                Vector2 outward=World(edge.Outward)-World(Vector2Int.zero);
                var depth=outward*1.08f;
                var lift=new Vector2(0,rail ? 10 : 6);
                var p=a-rise-lift;
                var q=b-rise-lift;
                rim.Add(p,q,q+depth,p+depth,new(.504f,.496f),new(.626f,.496f),new(.626f,.435f),new(.504f,.435f));
                void Band(Vector2 s,Vector2 t,Vector2 offset,float left,float right,float top,float bottom)
                    =>trim.Add(s,t,t+offset,s+offset,new(left,top),new(right,top),new(right,bottom),new(left,bottom));
                Band(p,q,lift*2,l,r,y+.493f,y+.464f);
                Band(p+depth,q+depth,lift,l,r,y+.493f,y+.466f);
                if(!rail)
                {
                    Vector2 inset=-outward*.24f;
                    Band(a-Vector2.up*26,b-Vector2.up*26,inset,.51f,.65f,.493f,.44f);
                    Band(a-Vector2.up*26+inset,b-Vector2.up*26+inset,Vector2.up*30,l,r,y+.079f,y+.002f);
                    bool pier=index%period==0;
                    var ledge=p+(pier ? inset : Vector2.up*43);
                    Band(ledge,ledge+b-a,Vector2.up*(pier ? 218 : 8),pier ? .506f : l,pier ? .578f : r,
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
                float w=48;
                float height=heights.TryGetValue(pair.Key,out var z) ? z : 0;
                var dx=new Vector2(w,0);
                var dy=new Vector2(0,w*EclipseGrid.Dy/EclipseGrid.Dx);
                var top=at-Vector2.up*(height+16);
                caps.Foreground=footings.Contains(pair.Key);
                var basePoint=at+Vector2.up*(caps.Foreground ? FoundationDepth : 0);
                caps.Add(top-dx,top+dy,basePoint+dy,basePoint-dx,
                    new(.503f,.998f),new(.579f,.998f),new(.579f,.503f),new(.503f,.503f));
                caps.Add(top+dy,top+dx,basePoint+dx,basePoint+dy,
                    new(.92f,.998f),new(.998f,.998f),new(.998f,.503f),new(.92f,.503f));
                caps.Add(top-dy,top+dx,top+dy,top-dx,
                    new(.504f,.496f),new(.63f,.496f),new(.63f,.435f),new(.504f,.435f));
            }
            for(int i=0;i<4;i++) walls[i].Write(shell[i+1]);
            trim.Write(relief);
            rim.Write(coping);
            caps.Write(joints);
        }

    }
}
