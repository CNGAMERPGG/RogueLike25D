using System;
using System.Collections.Generic;
using System.Runtime.Serialization;
using UnityEngine;

namespace RogueLike25D.Rooms
{
    [Serializable,DataContract]
    public struct EclipsePoint
    {
        [DataMember(IsRequired=true)] public string 类型;
        [DataMember(IsRequired=true)] public int 列;
        [DataMember(IsRequired=true)] public int 行;
        [DataMember] public string 名称;
        [DataMember] public string 朝向;
        [DataMember] public int 门宽;
        [DataMember] public bool 封门;
        [DataMember] public string 开关;
        public Vector2Int Cell=>new(列,行);
        public Vector2Int Normal=>朝向 switch {
            "左上"=>Vector2Int.left,"右下"=>Vector2Int.right,
            "右上"=>Vector2Int.down,"左下"=>Vector2Int.up,_=>Vector2Int.zero
        };
        public Vector2Int Part(int index)=>Cell+(Normal.x==0 ? Vector2Int.right : Vector2Int.up)*index;
    }

    [Serializable,DataContract]
    public struct EclipsePostRule
    {
        [DataMember] public bool 允许通行;
        [DataMember] public bool 弹道穿透;
        [DataMember] public bool 锁定;
    }

    [Serializable,DataContract]
    public sealed class EclipsePlan
    {
        [DataMember] public bool 启用;
        [DataMember] public string[] 地形=Array.Empty<string>();
        [DataMember] public EclipsePoint[] 标记=Array.Empty<EclipsePoint>();
        [DataMember] public float 镜头半高=470;
        [DataMember] public bool 固定镜头;
        [DataMember] public string[] 区域=Array.Empty<string>();
        [DataMember] public string 房间名="";
        [DataMember] public string 房间类型="战斗";
        [DataMember] public EclipsePostRule[] 物件规则=Array.Empty<EclipsePostRule>();
        public EclipsePostRule Rule(int i)=>i>=0 && i<(物件规则?.Length ?? 0) ? 物件规则[i] : default;
        [NonSerialized] internal EclipseDistrict district;
        internal int Owner(Vector2Int cell)=>district!=null && district.owners.TryGetValue(cell,out int id) ? id : 0;
        [NonSerialized] HashSet<Vector2Int> _rails;
        internal HashSet<Vector2Int> rails=>_rails??=new();
        [NonSerialized] HashSet<Vector2Int> _barriers;
        internal HashSet<Vector2Int> barriers=>_barriers??=new();
        internal bool Walkable(int x,int y)=>Has(x,y) && (barriers.Count==0 || !barriers.Contains(new Vector2Int(x,y)));
        public int Width=>Height>0 ? 地形[0]?.Length ?? 0 : 0;
        public int Height=>地形?.Length ?? 0;
        public EclipseGrid Grid=>new(Width,Height);
        public bool Has(int x,int y)=>y>=0 && y<Height && 地形[y]!=null &&
            x>=0 && x<地形[y].Length && 地形[y][x]=='.';
        public bool Has(Vector2Int cell)=>Has(cell.x,cell.y);

        public static EclipsePlan Rectangle(int width,int height)
        {
            var p=new EclipsePlan{启用=true,地形=new string[height]};
            for(int i=0;i<height;i++) p.地形[i]=new string('.',width);
            return p;
        }

        public Vector2 Coordinates(Vector2 p)=>new Vector2((p.y/EclipseGrid.Dy+p.x/EclipseGrid.Dx+Width)*.5f,
            (p.y/EclipseGrid.Dy-p.x/EclipseGrid.Dx+Height)*.5f);
        public Vector2Int Cell(Vector2 p)=>Vector2Int.FloorToInt(Coordinates(p));
        public Vector2 Center(Vector2Int c)=>Grid.Corner(c.x,c.y)+new Vector2(0,EclipseGrid.Dy);
        public bool Contains(Vector2 point,float padding=.21f)
        {
            Vector2 a=Coordinates(point);
            if(!(a.x>=padding && a.y>=padding && a.x<Width-padding && a.y<Height-padding)) return false;
            for(int y=(int)(a.y-padding);y<=(int)(a.y+padding);y++)
            for(int x=(int)(a.x-padding);x<=(int)(a.x+padding);x++)
                if(!Has(x,y)) return false;
            return true;
        }

        public string Check(EclipseLayout layout,Vector2[] posts)
        {
            if(Width<16 || Height<16 || Width>96 || Height>96 ||
                !(镜头半高>=220 && 镜头半高<=1250)) return "轮廓宽高应为 16～96 格，镜头半高 220～1250";
            foreach(string row in 地形)
                if(row==null || row.Length!=Width || row.Trim('.','#').Length!=0) return "地形每行应等宽，只能使用 . 和 #";
            if(!EclipseDressing.Valid(this)) return "区域图需与地形等宽等高，仅可在地板上绘制区域";
            if(物件规则!=null && 物件规则.Length>posts.Length) return "物件规则数量超过柱位";
            if(标记==null || 标记.Length>64) return "标记上限为 64 个";
            for(int i=0;i<posts.Length;i++)
                if(!Contains(posts[i],.65f)) return $"柱位 {i+1} 超出地面";
            for(int i=0;i<layout.PlayerCount;i++)
                if(!Contains(layout.StartAt(i))) return $"P{i+1} 出生点超出地面";
            var occupied=new HashSet<Vector2Int>();
            var names=new HashSet<string>();
            var nav=new EclipseWalk(this,posts);
            int enemies=0;
            foreach(var mark in 标记)
            {
                bool door=mark.类型=="门";
                if(!door && mark.类型!="追兵" && mark.类型!="开关" && mark.类型!="事件") return "无法识别标记类型";
                if(string.IsNullOrWhiteSpace(mark.名称) || mark.名称.Length>48 || !names.Add(mark.名称)) return "标记名称须唯一且不超过 48 字";
                if(door && (mark.Normal==Vector2Int.zero || mark.门宽<1 || mark.门宽>8)) return mark.名称+" 的朝向或门宽无效";
                if(mark.类型=="追兵" && ++enemies>16) return "追兵最多 16 个";
                if(mark.类型=="追兵") continue;
                for(int k=0;k<(door ? mark.门宽 : 1);k++)
                {
                    var c=mark.Part(k);
                    if(!Has(c) || !occupied.Add(c)) return mark.名称+" 不在地面上或与其他标记重叠";
                    if(door && Has(c+mark.Normal)) return mark.名称+" 必须朝向地面外侧";
                    Vector2 p=Center(c);
                    if(!nav.Clear(p,p)) return mark.名称+" 与柱位冲突";
                    if(!door)
                        foreach(var z in layout.reserves)
                            if(Vector2.Distance(z.center,p)<=z.radius) return mark.名称+" 落入禁放区";
                    for(int i=0;i<layout.PlayerCount;i++)
                        if(Cell(layout.StartAt(i))==c)
                            return mark.名称+" 与出生点冲突";
                }
            }
            foreach(var m in 标记)
                if(m.类型=="门" && !string.IsNullOrEmpty(m.开关) &&
                    !Array.Exists(标记,s=>s.类型=="开关" && s.名称==m.开关))
                    return m.名称+" 缺少开关 "+m.开关;
            return EclipseDressing.CheckLocks(layout,posts) ?? nav.CheckReachable(layout);
        }
    }
}
