using System;
using UnityEngine;

namespace RogueLike25D.Rooms
{
    // One character per grid cell. A..S pin the 19 floor variants, lowercase also pins debris.
    public static class EclipseDressing
    {
        public static char Zone(EclipsePlan p,int x,int y)=>p.区域==null || p.区域.Length==0 ? '.' : p.区域[y][x];
        public static bool Locked(char c)=>c>='A' && c<='S' || c>='a' && c<='s';
        public static bool Valid(EclipsePlan p)
        {
            if(p.区域==null || p.区域.Length==0) return true;
            if(p.区域.Length!=p.Height) return false;
            for(int y=0;y<p.Height;y++)
            {
                if(p.区域[y]?.Length!=p.Width) return false;
                for(int x=0;x<p.Width;x++)
                {
                    char c=p.区域[y][x];
                    if(c!='.' && (!p.Has(x,y) || (!Locked(c) && c!='清' && c!='饰' && c!='纹'))) return false;
                }
            }
            return true;
        }

        public static int Tile(EclipsePlan p,int x,int y,int seed,int accents)
        {
            char zone=Zone(p,x,y);
            if(Locked(zone)) return char.ToUpperInvariant(zone)-'A';
            int dx=Math.Abs(2*x+1-p.Width),dy=Math.Abs(2*y+1-p.Height);
            // Only automatic cells participate. Explicit paint and locked variants survive edits.
            bool motif=p.房间类型 switch
            {
                "商店" or "宝箱"=>Math.Max(dx,dy)==7,
                "首领" or "精英"=>dx+dy==12 || dx+dy==16,
                "事件" or "钥匙"=>dx==dy && dx<10,
                "起点"=>Math.Max(dx,dy)==9 && Math.Min(dx,dy)<4,
                _=>false
            };
            int weight=zone=='纹' || (zone=='.' && motif) ? 100 : zone=='清' ? 0 : accents;
            return EclipseMasonry.Variant(x-p.Width/2,y-p.Height/2,seed,weight);
        }

        static bool Free(EclipseLayout l,Vector2[] posts,int x,int y)
        {
            var p=l.plan;
            var v=p.Center(new Vector2Int(x,y));
            foreach(var post in posts) if((post-v).sqrMagnitude<88*88) return false;
            for(int i=0;i<l.PlayerCount;i++) if((l.StartAt(i)-v).sqrMagnitude<74*74) return false;
            foreach(var z in l.reserves) if(Vector2.Distance(v,z.center)<z.radius+26) return false;
            foreach(var m in p.标记)
                if(m.类型!="追兵")
                for(int i=0;i<(m.类型=="门" ? m.门宽 : 1);i++)
                    if((p.Center(m.Part(i))-v).sqrMagnitude<95*95) return false;
            return true;
        }

        public static bool Debris(EclipseLayout l,Vector2[] posts,int x,int y)
        {
            var p=l.plan;
            char c=Zone(p,x,y);
            if(Locked(c)) return c>='a';
            if(c=='清' || c=='纹' || !p.Has(x,y)) return false;
            if(c!='饰')
            {
                if(p.Has(x-1,y) && p.Has(x+1,y) && p.Has(x,y-1) && p.Has(x,y+1)) return false;
                uint h=unchecked((uint)(l.decorSeed+x*73856093+y*19349663));
                h=unchecked((h^(h>>16))*2246822519u);
                if((h^(h>>13))%100>=l.litter) return false;
            }
            return Free(l,posts,x,y);
        }

        public static string CheckLocks(EclipseLayout l,Vector2[] posts)
        {
            var p=l.plan;
            if(p.区域==null || p.区域.Length==0) return null;
            for(int y=0;y<p.Height;y++)
            for(int x=0;x<p.Width;x++)
            {
                char c=Zone(p,x,y);
                if(c>='a' && c<='s' && !Free(l,posts,x,y))
                    return $"列 {x} 行 {y} 的锁定装饰与放置范围冲突，请先解锁或移动物件";
            }
            return null;
        }

        public static bool Paint(EclipseLayout l,int x,int y,char action)
        {
            var p=l.plan;
            if(!p.Has(x,y)) return false;
            char old=Zone(p,x,y);
            if(Locked(old) && action!='解' || action=='解' && !Locked(old)) return false;
            if(action=='锁')
                action=(char)((Debris(l,l.Positions(l.pattern),x,y) ? 'a' : 'A')+Tile(p,x,y,l.pavingSeed,l.accents));
            if(action=='解') action='.';
            if(old==action) return false;
            if(p.区域==null || p.区域.Length==0)
                p.区域=Array.ConvertAll(p.地形,row=>new string('.',row.Length));
            var row=p.区域[y].ToCharArray();
            row[x]=action;
            p.区域[y]=new string(row);
            return true;
        }
    }
}
