using System;
using System.Collections.Generic;
using System.Linq;
using MoonForge;
using UnityEngine;

namespace RogueLike25D.Rooms
{
    // Plan in room-local cells. Only unconnected axes may shrink, so both ends
    // of every bridge retain the same centre line and 4–6 cell separation.
    internal static class EclipseHallPlanner
    {
        enum Kind { Court, Cross, Gallery, Bevel, Chapel, Transept, Cloister, Boss }
        static readonly int Shoulder=Mathf.CeilToInt(EclipseBorder.GateReach+EclipseBorder.Thickness);
        static readonly int[] Adjacent={1,3,0,2};

        public static EclipseDistrict.Hall[] Plan(Route route,Vector2Int[] cells)
        {
            var nodes=route.房间;
            var halls=new EclipseDistrict.Hall[nodes.Length];
            var outlines=new HashSet<string>();
            var counts=new int[(int)Kind.Boss+1];
            for(int i=0;i<nodes.Length;i++)
            {
                var rng=new Picks(unchecked(route.配置.种子*7919+i*104729+71));
                var occupied=new HashSet<int>();
                bool axisX=false,axisY=false;
                for(int j=0;j<nodes.Length;j++)
                {
                    if(!nodes[i].出口.Contains(j) && !nodes[j].出口.Contains(i)) continue;
                    axisX|=cells[j].x!=cells[i].x;
                    axisY|=cells[j].y!=cells[i].y;
                    if(j<i) occupied.Add(halls[j].style);
                }
                // Room purpose resolves ties between equally common, available footprints.
                var preferred=nodes[i].类型 switch
                {
                    "起点"=>Kind.Court,
                    "商店" or "宝箱"=>Kind.Chapel,
                    "密室"=>Kind.Cloister,
                    "钥匙"=>Kind.Transept,
                    "精英"=>Kind.Bevel,
                    "事件"=>Kind.Gallery,
                    _=>nodes[i].出口.Length>=3 ? Kind.Cross : (Kind)(-1)
                };
                // Prefer unused shapes. Do not depend on dictionary iteration order.
                var options=Enumerable.Range(0,(int)Kind.Boss)
                    .Where(k=>!occupied.Contains(k) && !(k==(int)Kind.Gallery && axisX && axisY))
                    .OrderBy(k=>counts[k]).ThenBy(k=>k==(int)preferred ? 0 : 1).ThenBy(k=>rng.Next(100000));
                var kind=nodes[i].类型=="首领" ? Kind.Boss : (Kind)options.First();
                counts[(int)kind]++;
                // Keep a validated fallback when the family runs out of unique variants.
                for(int attempt=0;attempt<12;attempt++)
                {
                    int w=38+2*rng.Next(2),height=38+2*rng.Next(2);
                    var candidate=new EclipseDistrict.Hall{style=(int)kind,role=nodes[i].类型,w=w,h=height};
                    if(kind is Kind.Chapel or Kind.Transept or Kind.Court)
                    {
                        if(!axisX) candidate.w=32+2*rng.Next(5);
                        if(!axisY) candidate.h=32+2*rng.Next(5);
                    }
                    if(kind==Kind.Gallery)
                    {
                        int breadth=24+2*rng.Next(4);
                        if(axisX) candidate.h=breadth; else candidate.w=breadth;
                    }
                    if(kind is Kind.Boss or Kind.Bevel or Kind.Cloister) candidate.w=candidate.h=40;
                    var cuts=Candidate(candidate,kind,rng);
                    if(!Fits(candidate,cuts)) continue;
                    halls[i]=candidate;
                    candidate.cuts=cuts.ToArray();
                    var signature=candidate.w+"x"+candidate.h+":"+string.Join(";",cuts
                        .OrderBy(c=>c.x).ThenBy(c=>c.y).Select(c=>$"{c.x},{c.y},{c.width},{c.height}"));
                    if(outlines.Add(signature)) break;
                }
                if(halls[i]==null) throw new InvalidOperationException("没有可用房型 "+i);
            }
            return halls;
        }

        static List<RectInt> Candidate(EclipseDistrict.Hall h,Kind kind,Picks rng)
        {
            var cuts=new List<RectInt>();
            void Cut(int corner,int x,int y)
            {
                cuts.Add(new RectInt((corner&1)==0 ? 0 : h.w-x,(corner&2)==0 ? 0 : h.h-y,x,y));
            }
            int q=rng.Next(4);
            int width=h.w/2-Shoulder,height=h.h/2-Shoulder;
            switch(kind)
            {
                case Kind.Cross:
                    for(int k=0;k<4;k++) Cut(k,width-rng.Next(2),height-rng.Next(2));
                    break;
                case Kind.Bevel:
                    // Two broad steps per bevel, never a staircase of single tiles.
                    for(int k=0;k<4;k++)
                    {
                        int split=4+rng.Next(3);
                        Cut(k,10,split);
                        Cut(k,split,10);
                    }
                    break;
                case Kind.Chapel:
                    Cut(q,width-rng.Next(3),height-rng.Next(3));
                    break;
                case Kind.Transept:
                    Cut(q,width,6+rng.Next(height-5));
                    Cut(Adjacent[q],6+rng.Next(width-5),height);
                    break;
                case Kind.Cloister:
                    // Offset light well leaves both gate axes and the four spawn points clear.
                    int size=7+rng.Next(2);
                    cuts.Add(new RectInt((q&1)==0 ? 16-size : 24,(q&2)==0 ? 16-size : 24,size,size));
                    break;
                case Kind.Boss:
                    Cut(0,5,5); Cut(3,5,5);
                    break;
            }
            return cuts;
        }

        static bool Fits(EclipseDistrict.Hall h,List<RectInt> cuts)
        {
            // Rectangular corner cuts preserve an uninterrupted central cross.
            foreach(var r in cuts)
            {
                int dx=Math.Max(r.xMin-h.w/2,h.w/2-r.xMax);
                int dy=Math.Max(r.yMin-h.h/2,h.h/2-r.yMax);
                if(h.style==(int)Kind.Cloister)
                {
                    if(Math.Min(dx,dy)<4 || Math.Min(Math.Min(r.xMin,h.w-r.xMax),Math.Min(r.yMin,h.h-r.yMax))<8) return false;
                    continue;
                }
                if(Math.Min(dx,dy)<Shoulder) return false;
            }
            if(cuts.Count==0) return true;

            // Intersections of the cut boundaries include all actual turns, even
            // for two overlapping rectangles forming a stepped corner.
            bool Floor(int x,int y)
            {
                if(x<0 || y<0 || x>=h.w || y>=h.h) return false;
                foreach(var r in cuts)
                    if(r.Contains(new Vector2Int(x,y))) return false;
                return true;
            }
            var xs=new HashSet<int>{0,h.w};
            var ys=new HashSet<int>{0,h.h};
            foreach(var r in cuts)
            {
                xs.Add(r.xMin); xs.Add(r.xMax);
                ys.Add(r.yMin); ys.Add(r.yMax);
            }
            var turns=new List<Vector2Int>();
            var grid=new EclipseGrid(h.w,h.h);
            foreach(int x in xs)
            foreach(int y in ys)
            {
                bool a=Floor(x,y),b=Floor(x-1,y),c=Floor(x,y-1),d=Floor(x-1,y-1);
                if(a==d && b==c && a!=b) return false;
                if(!(a^b^c^d)) continue;
                foreach(var v in turns)
                {
                    if((x==v.x && Math.Abs(y-v.y)<4) || (y==v.y && Math.Abs(x-v.x)<4)) return false;
                    var delta=grid.Corner(x,y)-grid.Corner(v.x,v.y);
                    if(Mathf.Abs(delta.x)<80 && Mathf.Abs(delta.y)<2*(EclipseBorder.ParapetHeight+10)) return false;
                }
                turns.Add(new Vector2Int(x,y));
            }
            return true;
        }
    }
}
