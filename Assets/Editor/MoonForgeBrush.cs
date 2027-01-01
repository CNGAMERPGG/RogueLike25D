using System;
using RogueLike25D.Rooms;
using UnityEditor;
using UnityEngine;

namespace RogueLike25D.Editor
{
    internal sealed class MoonForgeBrush
    {
        static readonly string[] Directions={"左上","右上","右下","左下"};
        public static readonly string[] Tools={"选择","铺地","挖空","门","灯柱","出生点","开关","事件","禁放区","橡皮"};
        public int Tool;
        public string Action=>Tools[Tool];
        public bool Active=>Tool!=0;
        public Vector2Int LastCell;
        public bool Blocked;

        internal static bool Resize(EclipsePlan p,int w,int h)
        {
            if(p.区域!=null && p.区域.Length>0)
                for(int y=0;y<p.Height;y++)
                    for(int x=y>=h ? 0 : w;x<p.Width;x++)
                        if(EclipseDressing.Locked(p.区域[y][x])) return false;
            var rows=new string[h];
            for(int y=0;y<h;y++)
                rows[y]=y<p.Height ? p.地形[y].PadRight(w,'.').Substring(0,w) : new string('.',w);
            if(p.区域!=null && p.区域.Length>0)
            {
                var zones=new string[h];
                for(int y=0;y<h;y++)
                    zones[y]=y<p.Height ? p.区域[y].PadRight(w,'.').Substring(0,w) : new string('.',w);
                p.区域=zones;
            }
            p.地形=rows;
            return true;
        }

        internal static bool SnapDoor(EclipsePlan p,ref EclipsePoint door,Vector2Int cursor)
        {
            int distance=int.MaxValue;
            var best=door;
            for(int y=cursor.y-2;y<=cursor.y+2;y++)
            for(int x=cursor.x-2;x<=cursor.x+2;x++)
            foreach(var dir in Directions)
            {
                var m=door;
                m.列=x; m.行=y; m.朝向=dir;
                int d=(cursor-m.Cell).sqrMagnitude;
                if(d>=distance || d>4) continue;
                bool fits=true;
                for(int i=0;i<m.门宽;i++)
                {
                    var c=m.Part(i);
                    if(!p.Has(c) || p.Has(c+m.Normal)) { fits=false; break; }
                }
                if(!fits) continue;
                best=m;
                distance=d;
            }
            if(distance==int.MaxValue) return false;
            door=best;
            return true;
        }

        public bool Stroke(EclipsePlan p,Vector2Int cell,bool drag)
        {
            var start=drag ? LastCell : cell;
            LastCell=cell;
            int steps=Math.Max(1,Math.Max(Math.Abs(start.x-cell.x),Math.Abs(start.y-cell.y)));
            if(steps>96) return false;
            bool changed=false;
            for(int i=1;i<=steps;i++)
            {
                var c=Vector2Int.RoundToInt(Vector2.Lerp(start,cell,(float)i/steps));
                changed|=Paint(p,c,Action);
            }
            return changed;
        }

        public static void RemoveMark(EclipsePlan p,int i)
        {
            var m=p.标记[i];
            if(m.类型=="开关")
                for(int k=0;k<p.标记.Length;k++)
                    if(p.标记[k].开关==m.名称)
                    {
                        p.标记[k].开关="";
                        p.标记[k].封门=false;
                    }
            ArrayUtility.RemoveAt(ref p.标记,i);
        }

        internal static bool Paint(EclipsePlan p,Vector2Int c,string action)
        {
            int x=c.x,y=c.y;
            if(x<0 || y<0 || x>=p.Width || y>=p.Height) return false;
            if(action=="挖空" || action=="铺地")
            {
                char ch=action=="挖空" ? '#' : '.';
                if(p.地形[y][x]==ch) return false;
                if(EclipseDressing.Locked(EclipseDressing.Zone(p,x,y))) return false;
                if(p.区域!=null && p.区域.Length>0)
                {
                    var zones=p.区域[y].ToCharArray();
                    zones[x]='.';
                    p.区域[y]=new string(zones);
                }
                var row=p.地形[y].ToCharArray();
                row[x]=ch;
                p.地形[y]=new string(row);
                return true;
            }
            for(int i=0;i<p.标记.Length;i++)
            {
                var m=p.标记[i];
                if(m.类型=="追兵") continue;
                for(int k=0;k<(m.类型=="门" ? m.门宽 : 1);k++)
                {
                    if(m.Part(k)!=c) continue;
                    if(action!="擦标记") return false;
                    RemoveMark(p,i);
                    return true;
                }
            }
            if(action=="擦标记" || (action!="门" && !p.Has(c)) || p.标记.Length>=64) return false;
            int id=1;
            while(Array.Exists(p.标记,m=>m.名称==action+id)) id++;
            var mark=new EclipsePoint{类型=action,名称=action+id,列=x,行=y};
            if(action=="门")
            {
                mark.门宽=1;
                if(!SnapDoor(p,ref mark,c) || Array.Exists(p.标记,v=>v.Cell==mark.Cell && v.类型!="追兵")) return false;
            }
            ArrayUtility.Add(ref p.标记,mark);
            return true;
        }
    }
}
