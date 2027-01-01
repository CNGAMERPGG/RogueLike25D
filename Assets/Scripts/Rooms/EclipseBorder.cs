using System.Collections.Generic;
using UnityEngine;

namespace RogueLike25D.Rooms
{
    // Integer lattice endpoints keep the two neighbouring wall segments on the same seam.
    public sealed class EclipseBorder
    {
        public readonly struct Edge
        {
            public readonly Vector2Int A,B;
            public readonly int Side;
            public readonly bool Opening;
            public Edge(Vector2Int a,Vector2Int b,int side,bool opening)
            {
                A=a; B=b; Side=side; Opening=opening;
            }
        }
        public enum Joint { Outside, Inside, Saddle, Jamb }
        public readonly List<Edge> Edges=new();
        public readonly Dictionary<Vector2Int,Joint> Joints=new();
        readonly int[] counts=new int[4];
        static readonly Vector2Int X=Vector2Int.right,Y=Vector2Int.up;
        static readonly Vector2Int[] Normals={-X,-Y,Y,X};

        public EclipseBorder(EclipsePlan plan)
        {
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
                Edges.Add(new Edge(a,b,side,gap));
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

        internal void Build(EclipseGrid grid,Mesh[] shell,Mesh coping,Mesh joints)
        {
            var walls=new EclipseMasonry.Strip[4];
            for(int i=0;i<4;i++) walls[i]=new EclipseMasonry.Strip(counts[i]);
            var rim=new EclipseMasonry.Strip(counts[0]+counts[1]+counts[2]+counts[3]);
            var caps=new EclipseMasonry.Strip(Joints.Count*3);
            Vector2 World(Vector2Int v)=>grid.Corner(v.x,v.y);
            foreach(var edge in Edges)
            {
                if(edge.Opening) continue;
                int side=edge.Side;
                bool rail=side>=2;
                var a=World(edge.A);
                var b=World(edge.B);
                // Texture columns follow the projected tangent. The bottom edge is the exact seam.
                int period=rail ? 2 : 6;
                int index=(side==0 || side==3 ? grid.Rows-edge.A.y : edge.A.x)%period;
                float u=index/(float)period,v=(index+1f)/period;
                if(!rail) { u=.502f+.496f*u; v=.502f+.496f*v; }
                var rise=new Vector2(0,rail ? 0 : 210);
                var drop=new Vector2(0,rail ? 105 : 0);
                float bottom=rail ? 0 : .502f;
                walls[side].Add(a-rise,b-rise,b+drop,a+drop,new(u,1),new(v,1),new(v,bottom),new(u,bottom));
                var lift=new Vector2(0,rail ? 9 : 5);
                Block(rim,a-lift,b-lift,b,a);
            }
            foreach(var pair in Joints)
            {
                var at=World(pair.Key);
                float w=pair.Value==Joint.Jamb ? 15 : pair.Value==Joint.Inside ? 9 : 12;
                float h=pair.Value==Joint.Jamb ? 32 : pair.Value==Joint.Inside ? 12 : 19;
                var dx=new Vector2(w,0);
                var dy=new Vector2(0,w*EclipseGrid.Dy/EclipseGrid.Dx);
                var up=new Vector2(0,h);
                var top=at-up;
                Block(caps,top-dx,top+dy,at+dy,at-dx);
                Block(caps,top+dy,top+dx,at+dx,at+dy);
                Block(caps,top-dy,top+dx,top+dy,top-dx);
            }
            for(int i=0;i<4;i++) walls[i].Write(shell[i+1]);
            rim.Write(coping);
            caps.Write(joints);
        }

        static void Block(EclipseMasonry.Strip strip,Vector2 a,Vector2 b,Vector2 c,Vector2 d)
        {
            strip.Add(a,b,c,d,new(0,1),new(1,1),new(1,0),new(0,0));
        }
    }
}
