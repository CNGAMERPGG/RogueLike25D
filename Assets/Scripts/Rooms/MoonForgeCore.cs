using System;
using System.Linq;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;

namespace MoonForge
{
    [Serializable, DataContract]
    public sealed class Recipe
    {
        [DataMember(IsRequired=true)] public int 版本=1;
        [DataMember(IsRequired=true)] public string 模式="网格地牢";
        [DataMember(IsRequired=true)] public int 种子=48109;
        [DataMember(IsRequired=true)] public int 房间数=12;
        [DataMember(IsRequired=true)] public int 分支率=45;
        [DataMember] public int 算法版本=1;
        public Recipe Copy() => (Recipe)MemberwiseClone();
    }

    [DataContract]
    public sealed class Node
    {
        [DataMember(IsRequired=true)] public int x;
        [DataMember(IsRequired=true)] public int y;
        [DataMember(IsRequired=true)] public string 类型;
        [DataMember(IsRequired=true)] public int[] 出口;
        public Node(int x,int y) { this.x=x; this.y=y; }
    }

    [DataContract]
    public sealed class Route
    {
        [DataMember(IsRequired=true)] public Recipe 配置;
        [DataMember(IsRequired=true)] public Node[] 房间;
        public string Signature() => string.Join(";",房间.Select(n=>n.x+","+n.y+","+n.类型+":"+string.Join(",",n.出口)));
    }

    public sealed class Picks
    {
        uint state;
        public Picks(int seed) { state=(uint)seed; }
        public int Next(int count)
        {
            state=unchecked(1664525u*state+1013904223u);
            return (int)(((ulong)state*(uint)count)>>32);
        }
    }

    public static class Geometry
    {
        public static int Distance(Node a,Node b) => Math.Abs(a.x-b.x)+Math.Abs(a.y-b.y);
        public static void Project(float u,float v,out float x,out float y)
        {
            x=(u-v)*45f; y=(u+v)*18.75f;
        }
    }

    public static class RouteCheck
    {
        public static void Validate(Node[] rooms,bool grid)
        {
            if(rooms.Any(n=>n==null || n.出口==null) || rooms[0].类型!="起点" ||
                rooms.Count(n=>n.类型=="首领")!=1 || rooms.Count(n=>n.类型=="起点")!=1)
                throw new InvalidDataException("起点、首领或出口无效");
            var back=rooms.Select(r=>new List<int>()).ToArray();
            var used=new HashSet<(int,int)>();
            for(int i=0;i<rooms.Length;i++)
            {
                var n=rooms[i];
                if(!used.Add((n.x,n.y))) throw new InvalidDataException("房间重叠");
                foreach(int j in n.出口)
                {
                    if(j<0 || j>=rooms.Length || j==i || back[j].Contains(i))
                        throw new InvalidDataException("房间 "+i+" 出口无效");
                    if(grid ? Geometry.Distance(n,rooms[j])!=1 || !rooms[j].出口.Contains(i) : rooms[j].x<=n.x)
                        throw new InvalidDataException("房间 "+i+" 通道方向错误");
                    back[j].Add(i);
                }
            }
            void Walk(int first,bool reverse)
            {
                var queue=new Queue<int>();
                var seen=new HashSet<int>{first};
                queue.Enqueue(first);
                while(queue.Count>0)
                {
                    int i=queue.Dequeue();
                    IEnumerable<int> links=reverse ? (IEnumerable<int>)back[i] : rooms[i].出口;
                    foreach(int j in links) if(seen.Add(j)) queue.Enqueue(j);
                }
                if(seen.Count!=rooms.Length) throw new InvalidDataException("有房间无法到达或无法走到首领");
            }
            Walk(0,false);
            Walk(Array.FindIndex(rooms,n=>n.类型=="首领"),true);
        }
    }

    public sealed class Modules
    {
        public delegate Node[] Builder(Recipe recipe,Picks random);
        sealed class Entry
        {
            public int version;
            public string[] needs;
            public Builder build;
            public bool grid;
            public bool enabled=true;
        }
        readonly Dictionary<string,Entry> entries=new Dictionary<string,Entry>();
        public IEnumerable<string> Modes => entries.Keys.Where(k=>entries[k].build!=null).OrderBy(k=>k,StringComparer.Ordinal);
        public int Version(string id) => entries[id].version;
        public bool Enabled(string id) => entries[id].enabled;
        public void Register(string id,int version,Builder build,bool grid,params string[] needs)
        {
            if(string.IsNullOrWhiteSpace(id) || entries.ContainsKey(id) || version<1 || needs==null)
                throw new InvalidDataException("重复或无效模块 "+id);
            entries.Add(id,new Entry{version=version,build=build,needs=needs,grid=grid});
        }
        public void Require(string id)
        {
            var visiting=new HashSet<string>();
            void Visit(string name)
            {
                if(name==null || !entries.TryGetValue(name,out var e)) throw new InvalidDataException("缺少模块 "+name);
                if(!visiting.Add(name)) throw new InvalidDataException("循环依赖 "+name);
                if(!e.enabled) throw new InvalidDataException("请恢复模块 "+name);
                foreach(var dep in e.needs) Visit(dep);
                visiting.Remove(name);
            }
            Visit(id);
        }
        public string[] Dependents(string id)
        {
            var result=new HashSet<string>{id};
            int count;
            do
            {
                count=result.Count;
                foreach(var p in entries) if(p.Value.needs.Any(result.Contains)) result.Add(p.Key);
            } while(count!=result.Count);
            result.Remove(id);
            return result.ToArray();
        }
        public void Enable(string id,bool on)
        {
            var e=entries[id];
            bool old=e.enabled;
            e.enabled=on;
            try { if(on) Require(id); }
            catch { e.enabled=old; throw; }
        }
        public Route Generate(Recipe input)
        {
            if(input==null || input.版本!=1 || input.种子<0 || input.种子>999999 ||
                input.房间数<8 || input.房间数>36 || input.分支率<0 || input.分支率>100)
                throw new InvalidDataException("请检查版本、种子、房间数或分支率");
            Require(input.模式);
            var e=entries[input.模式];
            if(e.build==null || e.version!=input.算法版本) throw new InvalidDataException("算法版本不兼容");
            var rooms=e.build(input.Copy(),new Picks(input.种子));
            if(rooms==null || rooms.Length!=input.房间数) throw new InvalidDataException("房间数量不符");
            RouteCheck.Validate(rooms,e.grid);
            return new Route{配置=input.Copy(),房间=rooms};
        }
        static readonly DataContractJsonSerializer Codec=new DataContractJsonSerializer(typeof(Route));
        static string Encode(Route route)
        {
            using(var stream=new MemoryStream())
            {
                Codec.WriteObject(stream,route);
                return Encoding.UTF8.GetString(stream.ToArray());
            }
        }
        public string Export(Route route)
        {
            string data=Encode(route);
            if(data!=Encode(Generate(route.配置))) throw new InvalidDataException("路线与配置不一致");
            return data;
        }
        public Route Import(string text)
        {
            if(string.IsNullOrWhiteSpace(text) || text.Length>65536) throw new InvalidDataException("路线文件大小无效");
            Route data;
            using(var stream=new MemoryStream(Encoding.UTF8.GetBytes(text)))
                data=(Route)Codec.ReadObject(stream);
            if(data?.配置==null) throw new InvalidDataException("缺少路线配置");
            // v0 predates the independent algorithm version. Only migrate verified snapshots.
            if(data.配置.版本==0 && data.配置.算法版本==0)
            {
                data.配置.版本=1;
                data.配置.算法版本=1;
            }
            var result=Generate(data.配置);
            if(Encode(result)!=Encode(data)) throw new InvalidDataException("路线与配置不一致");
            return result;
        }
    }
}
