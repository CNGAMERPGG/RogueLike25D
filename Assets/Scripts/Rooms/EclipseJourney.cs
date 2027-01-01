using System;
using System.Collections.Generic;
using MoonForge;
using UnityEngine;

namespace RogueLike25D.Rooms
{
    public sealed partial class EclipseRoom
    {
        public Route Journey { get; private set; }
        public int RoomIndex { get; private set; }
        public bool HasKey { get; private set; }
        public static Recipe FirstRun()=>new Recipe{模式="回环地牢",种子=48109,房间数=12,分支率=55};
        public static string Facing(Route data,int from,int to)
        {
            var a=data.房间[from]; var b=data.房间[to];
            if(data.配置.模式=="冒险路线") return b.y<a.y ? "右上" : "右下";
            return b.x>a.x ? "右下" : b.x<a.x ? "左上" : b.y>a.y ? "左下" : "右上";
        }

        static EclipsePoint Socket(int size,string dir,int to,bool closed)
        {
            int mid=size/2-2;
            return new EclipsePoint{类型="门",名称="通道"+to,朝向=dir,门宽=4,封门=closed,
                列=dir=="左上" ? 0 : dir=="右下" ? size-1 : mid,
                行=dir=="右上" ? 0 : dir=="左下" ? size-1 : mid};
        }

        public static EclipseLayout Chamber(Route route,int id,int previous=-1,bool key=false)
        {
            var node=route.房间[id];
            int seed=route.配置.种子+id*317;
            int size=node.类型 switch { "首领"=>32,"精英"=>28,"战斗"=>24,"宝箱" or "密室"=>16,_=>20 };
            var room=ScriptableObject.CreateInstance<EclipseLayout>();
            room.pavingSeed=seed;
            room.decorSeed=seed*3;
            room.accents=6;
            var map=room.plan=EclipsePlan.Rectangle(size,size);
            map.房间类型=node.类型;
            map.房间名=node.类型+" "+(id+1);
            int mid=size/2;
            map.镜头半高=id==0 ? 590 : 475;
            map.固定镜头=id==0;
            var exits=new List<EclipsePoint>();
            foreach(int to in node.出口)
            {
                bool gate=route.配置.模式=="回环地牢" && (route.房间[to].类型=="首领" || route.房间[to].类型=="密室");
                exits.Add(Socket(size,Facing(route,id,to),to,gate && !key));
            }
            if(node.类型=="钥匙" && !key)
                exits.Add(new EclipsePoint{类型="事件",名称="月钥",列=mid,行=mid});
            else if(node.类型 is "宝箱" or "事件" or "密室" or "商店")
                exits.Add(new EclipsePoint{类型="事件",名称=node.类型,列=mid,行=mid});
            map.标记=exits.ToArray();
            int cut=id==0 ? 0 : 1+seed%4;
            for(int y=0;y<cut;y++)
            {
                var pad=new string('#',cut-y);
                map.地形[y]=map.地形[size-1-y]=pad+new string('.',size-2*pad.Length)+pad;
            }
            Vector2 At(int x,int y)=>map.Center(new Vector2Int(x,y));
            room.spawn=At(mid-2,mid-2);
            int p=size/4,q=size-1-p;
            room.posts=size<20 ? Array.Empty<Vector2>() : new[]{At(p,p),At(q,p),At(p,q),At(q,q)};
            if(previous>=0)
            {
                string dir=Facing(route,previous,id);
                string opposite=dir switch {"右下"=>"左上","左上"=>"右下","左下"=>"右上",_=>"左下"};
                var entry=Socket(size,opposite,previous,false);
                room.spawn=map.Center(entry.Part(1)-entry.Normal*2);
            }
            return room;
        }

        public bool StartJourney(Route data,int id=0)
        {
            if(data?.房间==null || id<0 || id>=data.房间.Length) return false;
            return Enter(data,id,-1,false);
        }

        bool Enter(Route data,int id,int previous,bool key)
        {
            var candidate=Chamber(data,id,previous,key);
            try
            {
                if(!TryLayout(candidate)) return false;
                medallion.enabled=true;
                Journey=data;
                RoomIndex=id;
                HasKey=key;
                return true;
            }
            finally { Destroy(candidate); }
        }

        void CollectKey()
        {
            if(Journey==null) return;
            HasKey=true;
            foreach(var m in plan.标记)
                if(m.类型=="门" && m.封门) SetDoor(m.名称,false);
        }

        bool Travel(string door)
        {
            var data=Journey;
            int from=RoomIndex;
            foreach(int next in data.房间[from].出口)
                if(door=="通道"+next) return Enter(data,next,from,HasKey);
            return false;
        }
    }
}
