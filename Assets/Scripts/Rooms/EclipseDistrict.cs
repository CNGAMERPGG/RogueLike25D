using System;
using System.Collections.Generic;
using System.Linq;
using MoonForge;
using UnityEngine;

namespace RogueLike25D.Rooms
{
    // Graph nodes live on a coarse lattice. A room and its approaches share one fine grid.
    public sealed class EclipseDistrict
    {
        public const int Pitch=44, Lane=6;
        public sealed class Hall
        {
            public Vector2Int center;
            public int w,h,style;
            public string role;
            public Vector2Int Corner=>center-new Vector2Int(w/2,h/2);
            public int Half(Vector2Int d)=>d.x==0 ? h/2 : w/2;
            public bool Contains(Vector2Int c)=>c.x>=Corner.x && c.y>=Corner.y && c.x<Corner.x+w && c.y<Corner.y+h;
        }
        public sealed class Span
        {
            public int a,b,length;
            public Vector2Int start,step;
            public bool oneWay,seal;
            public Vector2Int Across=>step.x==0 ? Vector2Int.right : Vector2Int.up;
            // start is a lattice vertex at the middle of the first threshold.
            public Vector2Int At(int along,int side)=>start+step*along+Across*side+
                (step.x+step.y<0 ? step : Vector2Int.zero);
        }
        public readonly Hall[] halls;
        public readonly List<Span> bridges=new();
        public readonly Dictionary<Vector2Int,int> owners=new();
        public readonly EclipsePlan plan;
        public readonly Vector2[] posts;
        public readonly int seed;
        readonly HashSet<Vector2Int> locked=new();
        readonly HashSet<Vector2Int> returned=new();
        public Vector2 Corner(Vector2Int c)=>plan.Grid.Corner(c.x,c.y);
        public Vector2 Center(int i)=>Corner(halls[i].center);

        public static Vector2Int[] Coordinates(Route route)
        {
            var nodes=route.房间;
            if(route.配置.模式!="冒险路线") return nodes.Select(n=>new Vector2Int(n.x,n.y)).ToArray();
            // A fork is a diamond: the two forward paths approach the merge from distinct sides.
            var result=new Vector2Int[nodes.Length];
            for(int i=0;i<nodes.Length;i++)
            foreach(int next in nodes[i].出口)
                result[next]=result[i]+(nodes[next].y>nodes[i].y ? Vector2Int.up : Vector2Int.right);
            return result;
        }

        public static Hall Shape(Route r,int i)
        {
            int seed=r.配置.种子;
            var pick=new Picks(seed+15731*i);
            bool large=r.房间[i].类型=="首领";
            return new Hall{role=r.房间[i].类型,w=large ? 40 : 38+2*pick.Next(2),h=large ? 40 : 38+2*pick.Next(2),
                style=(seed+i*5)%9};
        }

        public static EclipseLayout MakeHall(Route route,int id)
        {
            Hall hall=Shape(route,id);
            int w=hall.w,h=hall.h,m=w/2,n=h/2;
            int seed=route.配置.种子+id*673;
            var rng=new Picks(seed^0x42ef);
            var room=ScriptableObject.CreateInstance<EclipseLayout>();
            room.pavingSeed=seed; room.decorSeed=seed^641; room.accents=0;
            var p=room.plan=EclipsePlan.Rectangle(w,h);
            p.房间类型=route.房间[id].类型;
            p.房间名=p.房间类型+" "+(id+1);
            p.镜头半高=410;
            // Cut entire bays, never a staircase of alternating one-cell wall faces.
            // Reserve at least ten cells either side of the axis for jambs, shoulder and corner.
            var bays=new Vector2Int[4];
            for(int q=0;q<4;q++)
            {
                int a=4+rng.Next(3),b=4+rng.Next(3);
                bays[q]=hall.style switch
                {
                    0=>new Vector2Int(a,10),
                    1=>q==1 ? new Vector2Int(12,11) : Vector2Int.zero,
                    2=>new Vector2Int(8,b+3),
                    3=>q<2 ? new Vector2Int(11,b) : Vector2Int.zero,
                    4=>q%3==0 ? new Vector2Int(10,10) : Vector2Int.zero,
                    5=>q%2==0 ? new Vector2Int(a,12) : new Vector2Int(10,b),
                    6=>new Vector2Int(a+4,b+4),
                    7=>q<2 ? new Vector2Int(11,11) : new Vector2Int(a,b),
                    _=>new Vector2Int(11,b)
                };
                bays[q]=Vector2Int.Min(bays[q],new Vector2Int(m-10,n-10));
            }
            for(int y=0;y<h;y++)
            {
                var row=p.地形[y].ToCharArray();
                for(int x=0;x<w;x++)
                {
                    int dx=Math.Min(x,w-1-x),dy=Math.Min(y,h-1-y);
                    int quadrant=(x>=m?1:0)+(y>=n?2:0);
                    var bay=bays[quadrant];
                    if(dx<bay.x && dy<bay.y) row[x]='#';
                }
                p.地形[y]=new string(row);
            }
            var centers=Coordinates(route);
            var marks=new List<EclipsePoint>();
            for(int j=0;j<centers.Length;j++)
            {
                if(!route.房间[id].出口.Contains(j) && !route.房间[j].出口.Contains(id)) continue;
                var d=centers[j]-centers[id];
                marks.Add(new EclipsePoint{类型="门",名称="廊"+j,朝向=Direction(d),门宽=Lane,
                    列=d.x<0 ? 0 : d.x>0 ? w-1 : m-Lane/2,行=d.y<0 ? 0 : d.y>0 ? h-1 : n-Lane/2});
            }
            if(p.房间类型=="钥匙") marks.Add(new EclipsePoint{类型="事件",名称="月钥",列=m,行=n});
            p.标记=marks.ToArray();
            room.posts=Array.Empty<Vector2>();
            room.spawn=p.Center(new Vector2Int(m-3,n-3));
            return room;
        }

        public static string Direction(Vector2Int d)=>d.x>0 ? "右下" : d.x<0 ? "左上" : d.y>0 ? "左下" : "右上";

        public EclipseDistrict(Route route)
        {
            seed=route.配置.种子;
            var cells=Coordinates(route);
            int minX=cells.Min(c=>c.x),minY=cells.Min(c=>c.y);
            int width=(cells.Max(c=>c.x)-minX+1)*Pitch,height=(cells.Max(c=>c.y)-minY+1)*Pitch;
            plan=EclipsePlan.Rectangle(width,height);
            plan.镜头半高=410;
            var rows=new char[height][];
            var zones=new char[height][];
            plan.district=this;
            var events=new List<EclipsePoint>();
            for(int y=0;y<height;y++)
            {
                rows[y]=new string('#',width).ToCharArray();
                zones[y]=new string('.',width).ToCharArray();
            }
            halls=new Hall[cells.Length];
            for(int i=0;i<halls.Length;i++)
            {
                var hall=halls[i]=Shape(route,i);
                hall.center=(cells[i]-new Vector2Int(minX,minY))*Pitch+Vector2Int.one*(Pitch/2);
                var l=MakeHall(route,i);
                try
                {
                    var offset=hall.Corner;
                    for(int y=0;y<hall.h;y++)
                    for(int x=0;x<hall.w;x++)
                    {
                        if(!l.plan.Has(x,y)) continue;
                        owners[offset+new Vector2Int(x,y)]=i+1;
                        rows[offset.y+y][offset.x+x]='.';
                        // Keep the stone field quiet between entrances.
                    }
                    foreach(var m in l.plan.标记)
                    {
                        if(m.类型=="门") continue;
                        var item=m;
                        item.列+=offset.x; item.行+=offset.y;
                        events.Add(item);
                    }
                }
                finally { if(Application.isPlaying) UnityEngine.Object.Destroy(l); else UnityEngine.Object.DestroyImmediate(l); }
            }
            for(int i=0;i<halls.Length;i++)
            foreach(int j in route.房间[i].出口)
            {
                if(j<i) continue;
                var d=cells[j]-cells[i];
                if(d.sqrMagnitude!=1) throw new InvalidOperationException("房间必须正交相邻");
                var bridge=new Span{a=i,b=j,step=d,start=halls[i].center+d*halls[i].Half(d),
                    length=Pitch-halls[i].Half(d)-halls[j].Half(d),
                    oneWay=!route.房间[j].出口.Contains(i),
                    seal=route.配置.模式=="回环地牢" && (route.房间[j].类型 is "首领" or "密室" || route.房间[i].类型 is "首领" or "密室")};
                bridges.Add(bridge);
                for(int t=0;t<bridge.length;t++)
                for(int side=-Lane/2;side<Lane/2;side++)
                {
                    var c=bridge.At(t,side);
                    rows[c.y][c.x]='.';
                    zones[c.y][c.x]='清';
                    plan.rails.Add(c);
                    owners[c]=-bridges.Count;
                    if(bridge.seal && t==0) locked.Add(c);
                }
            }
            plan.地形=Array.ConvertAll(rows,r=>new string(r));
            plan.区域=Array.ConvertAll(zones,r=>new string(r));
            plan.标记=events.ToArray();
            posts=Array.Empty<Vector2>();
            Reset(0,false);
        }

        public void Reset(int index,bool key)
        {
            plan.barriers.Clear();
            if(!key) plan.barriers.UnionWith(locked);
            plan.barriers.UnionWith(returned);
            CloseBehind(index);
        }
        public void CloseBehind(int index)
        {
            foreach(var b in bridges)
                if(b.oneWay && b.b==index)
                    for(int k=-Lane/2;k<Lane/2;k++)
                    {
                        var c=b.At(b.length-1,k);
                        returned.Add(c);
                        plan.barriers.Add(c);
                    }
        }
        public void Unlock()=>plan.barriers.ExceptWith(locked);
    }
}
