using System.Collections.Generic;
using UnityEngine;

namespace RogueLike25D.Rooms
{
    // One obstacle model for walking, projectile sweeps and the four-neighbour flow field.
    public sealed class EclipseWalk
    {
        readonly EclipsePlan plan;
        readonly Vector2[] posts;
        readonly int[] parent,queue;
        readonly byte[] links;
        static readonly Vector2Int[] Steps={Vector2Int.right,Vector2Int.up,Vector2Int.left,Vector2Int.down};
        public EclipseWalk(EclipsePlan plan,Vector2[] posts)
        {
            this.plan=plan;
            this.posts=posts;
            parent=new int[plan.Width*plan.Height];
            queue=new int[parent.Length];
            links=new byte[parent.Length];
        }

        static bool Axis(float a,float delta,float min,float max,ref float lo,ref float hi)
        {
            if(Mathf.Abs(delta)<.000001f) return a>=min && a<=max;
            float u=(min-a)/delta,v=(max-a)/delta;
            lo=Mathf.Max(lo,Mathf.Min(u,v));
            hi=Mathf.Min(hi,Mathf.Max(u,v));
            return lo<=hi;
        }

        public bool Clear(Vector2 from,Vector2 to,bool projectile=false)
        {
            float pad=projectile ? 0 : .21f;
            if(!plan.Contains(from,pad) || !plan.Contains(to,pad)) return false;
            Vector2 delta=to-from;
            float length=delta.sqrMagnitude;
            for(int i=0;i<posts.Length;i++)
            {
                var rule=plan.Rule(i);
                if(projectile ? rule.弹道穿透 : rule.允许通行) continue;
                var p=posts[i];
                float u=length==0 ? 0 : Mathf.Clamp01(Vector2.Dot(p-from,delta)/length);
                if((from+u*delta-p).sqrMagnitude<EclipseLayout.Clearance*EclipseLayout.Clearance) return false;
            }
            Vector2 a=plan.Coordinates(from);
            var b=plan.Coordinates(to);
            for(int y=(int)(Mathf.Min(a.y,b.y)-pad);y<=(int)(Mathf.Max(a.y,b.y)+pad);y++)
            for(int x=(int)(Mathf.Min(a.x,b.x)-pad);x<=(int)(Mathf.Max(a.x,b.x)+pad);x++)
            {
                if(plan.Walkable(x,y)) continue;
                float lo=0,hi=1;
                if(Axis(a.x,b.x-a.x,x-pad,x+1+pad,ref lo,ref hi) &&
                    Axis(a.y,b.y-a.y,y-pad,y+1+pad,ref lo,ref hi)) return false;
            }
            return true;
        }

        int Id(Vector2Int c)=>c.y*plan.Width+c.x;
        Vector2Int Cell(int i)=>new(i%plan.Width,i/plan.Width);
        int Anchor(Vector2 p,bool reachable)
        {
            var origin=plan.Cell(p);
            int best=-1;
            float distance=float.PositiveInfinity;
            for(int y=-1;y<=1;y++)
            for(int x=-1;x<=1;x++)
            {
                var c=origin+new Vector2Int(x,y);
                if(!plan.Has(c) || (reachable && parent[Id(c)]<0)) continue;
                var q=plan.Center(c);
                float d=(q-p).sqrMagnitude;
                if(d<distance && Clear(p,q)) { distance=d; best=Id(c); }
            }
            return best;
        }

        public void Flood(Vector2 goal)
        {
            System.Array.Fill(parent,-1);
            int seed=Anchor(goal,false);
            if(seed<0) return;
            queue[0]=parent[seed]=seed;
            int end=1;
            for(int h=0;h<end;h++)
            {
                int i=queue[h];
                var c=Cell(i);
                // Geometry stays fixed during a preview. Reuse swept links when the player moves.
                if(links[i]==0)
                {
                    links[i]=16;
                    var from=plan.Center(c);
                    for(int k=0;k<4;k++)
                    {
                        var n=c+Steps[k];
                        if(plan.Has(n) && Clear(from,plan.Center(n))) links[i]|=(byte)(1<<k);
                    }
                }
                for(int k=0;k<4;k++)
                {
                    if((links[i] & (1<<k))==0) continue;
                    int next=Id(c+Steps[k]);
                    if(parent[next]!=-1) continue;
                    parent[next]=i;
                    queue[end++]=next;
                }
            }
        }

        public Vector2 Next(Vector2 p,Vector2 goal)
        {
            if(Clear(p,goal)) return goal;
            int id=Anchor(p,true);
            if(id<0) return p;
            var next=plan.Center(Cell(parent[id]));
            return Clear(p,next) ? next : plan.Center(Cell(id));
        }

        public List<Vector2> Path(Vector2 from,Vector2 goal)
        {
            Flood(goal);
            var path=new List<Vector2>();
            int i=Anchor(from,true);
            if(i<0) return path;
            while(true)
            {
                path.Add(plan.Center(Cell(i)));
                if(parent[i]==i) break;
                i=parent[i];
            }
            path.Add(goal);
            return path;
        }

        public string CheckReachable(EclipseLayout layout)
        {
            Flood(layout.spawn);
            for(int i=0;i<layout.PlayerCount;i++)
                if(Anchor(layout.StartAt(i),true)<0) return $"P{i+1} 无法到达主区域";
            foreach(var m in plan.标记)
                if(m.类型!="追兵")
                for(int k=0;k<(m.类型=="门" ? m.门宽 : 1);k++)
                    if(parent[Id(m.Part(k))]<0) return m.名称+" 无法到达";
            for(int i=0;i<parent.Length;i++)
            {
                var c=Cell(i);
                if(parent[i]>=0 || !plan.Has(c)) continue;
                var p=plan.Center(c);
                if(Clear(p,p)) return $"存在孤立地面，列 {c.x} 行 {c.y}";
            }
            return null;
        }
    }
}
