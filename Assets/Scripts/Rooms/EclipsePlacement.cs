using System;
using System.Collections.Generic;
using UnityEngine;

namespace RogueLike25D.Rooms
{
    [Serializable]
    public struct EclipseReserve
    {
        [InspectorName("中心")] public Vector2 center;
        [InspectorName("半径")] public float radius;
    }

    // Placement constraints do not change movement or consume map randomness.
    public static class EclipsePlacement
    {
        public const int MaxPlayers=4, MaxZones=16;
        public const float Separation=96;

        static string Conflict(EclipseLayout layout,Vector2[] posts,Vector2 point,int index,
            IReadOnlyList<Vector2> teammates)
        {
            if(!(layout.Custom ? layout.plan.Contains(point) : layout.Grid.Inside(point,EclipseLayout.Inset)))
                return $"P{index+1} 出生点越过行走边界";
            for(int i=0;i<index;i++)
                if(Vector2.Distance(point,i==0 ? layout.spawn : teammates[i-1])<Separation)
                    return $"P{index+1} 与 P{i+1} 出生点间距不足 {Separation}";
            for(int i=0;i<posts.Length;i++)
                if(Vector2.Distance(point,posts[i])<EclipseLayout.Clearance)
                    return $"第 {i+1} 根柱子挡住 P{index+1} 出生点";
            for(int i=0;i<layout.reserves.Length;i++)
                if(Vector2.Distance(point,layout.reserves[i].center)<=layout.reserves[i].radius)
                    return $"P{index+1} 出生点落入禁放区 {i+1}";
            return null;
        }

        public static string Check(EclipseLayout layout,Vector2[] posts)
        {
            if(layout.teammates==null || layout.teammates.Length>=MaxPlayers) return "最多配置三位队友";
            if(layout.reserves==null || layout.reserves.Length>MaxZones) return "禁放区最多 16 个";
            for(int i=0;i<layout.reserves.Length;i++)
            {
                var zone=layout.reserves[i];
                if(!(layout.Custom ? layout.plan.Contains(zone.center,0) : layout.Grid.Inside(zone.center,0)) || !(zone.radius>=10 && zone.radius<=600))
                    return $"禁放区 {i+1} 中心须在地面内，半径范围 10～600";
                for(int j=0;j<posts.Length;j++)
                    if(Vector2.Distance(posts[j],zone.center)<zone.radius+EclipseLayout.Clearance)
                        return $"第 {j+1} 根柱子侵入禁放区 {i+1}";
            }
            for(int i=0;i<layout.PlayerCount;i++)
            {
                string error=Conflict(layout,posts,layout.StartAt(i),i,layout.teammates);
                if(error!=null) return error;
            }
            return null;
        }

        // Prefer the two entrances, then try the remaining wall bays.
        public static bool AddReserve(EclipseLayout layout,out string error)
        {
            if(!layout.Validate(out error)) return false;
            if(layout.reserves.Length>=MaxZones) { error="禁放区最多 16 个"; return false; }
            var grid=layout.Grid;
            var posts=layout.Positions(layout.pattern);
            var old=layout.reserves;
            int[] offsets={0,4,-4,8,-8};
            foreach(int offset in offsets)
            for(int side=0;side<4;side++)
            {
                var center=side<2 ? grid.Corner(side==0 ? grid.Columns-3 : 3,grid.Rows/2+offset)
                    : grid.Corner(grid.Columns/2+offset,side==2 ? grid.Rows-3 : 3);
                if(layout.Custom && (!layout.plan.Contains(center) || Array.Exists(layout.plan.标记,
                    m=>m.类型!="门" && m.类型!="追兵" && Vector2.Distance(layout.plan.Center(m.Cell),center)<=64))) continue;
                if(Array.Exists(old,z=>Vector2.Distance(z.center,center)<z.radius+64) ||
                    Array.Exists(posts,p=>Vector2.Distance(p,center)<EclipseLayout.Clearance+64)) continue;
                bool occupied=false;
                for(int seat=0;seat<layout.PlayerCount;seat++)
                    occupied|=Vector2.Distance(layout.StartAt(seat),center)<=64;
                if(occupied) continue;
                Array.Resize(ref layout.reserves,old.Length+1);
                layout.reserves[old.Length]=new EclipseReserve{center=center,radius=64};
                return true;
            }
            error="墙边没有合适的空位，可在禁放区列表手工指定中心和半径";
            return false;
        }

        // Search rings around P1. Only commit the new array if every seat fits.
        public static bool Complete(EclipseLayout layout,out string error)
        {
            if(!layout.Validate(out error)) return false;
            var posts=layout.Positions(layout.pattern);
            var next=new List<Vector2>(layout.teammates);
            for(int ring=1;ring<=4 && next.Count<MaxPlayers-1;ring++)
            for(int i=0;i<ring*8 && next.Count<MaxPlayers-1;i++)
            {
                float angle=(ring==1 ? i*3 : i)*2*Mathf.PI/(ring*8);
                Vector2 candidate=layout.spawn+(Vector2)Vector2Int.RoundToInt(
                    new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*(ring*120));
                if(layout.Custom && Array.Exists(layout.plan.标记,m=>m.类型!="追兵" &&
                    Vector2.Distance(layout.plan.Center(m.Cell),candidate)<Separation)) continue;
                if(Conflict(layout,posts,candidate,next.Count+1,next)==null) next.Add(candidate);
            }
            if(next.Count!=MaxPlayers-1)
            {
                error="P1 周围 480 范围内未找到足够位置，已保留原配置";
                return false;
            }
            var previous=layout.teammates;
            layout.teammates=next.ToArray();
            if(!layout.Validate(out error)) { layout.teammates=previous; return false; }
            return true;
        }
    }
}
