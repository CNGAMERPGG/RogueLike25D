using System;
using System.Collections.Generic;
using System.Linq;

namespace MoonForge
{
    public static class Routes
    {
        public static Modules Create()
        {
            var m=new Modules();
            m.Register("坐标",1,null,false);
            m.Register("随机数",1,null,false);
            m.Register("网格地牢",1,Grid,true,"坐标","随机数");
            m.Register("冒险路线",1,Forks,false,"坐标","随机数");
            return m;
        }

        public static Modules Playable()
        {
            var m=Create();
            m.Register("回环地牢",1,Circuit,true,"坐标","随机数");
            return m;
        }

        // A cycle plus two terminal leaves. The key is always outside the locked leaves.
        static Node[] Circuit(Recipe c,Picks pick)
        {
            var g=new Graph();
            var axes=new[]{(1,0),(0,1),(-1,0),(0,-1)};
            foreach(var (x,y) in axes) g.Add(new Node(x,y),new[]{0},true);
            int sx=pick.Next(2)==0 ? 1 : -1,sy=pick.Next(2)==0 ? 1 : -1;
            g.Add(new Node(sx,sy),new[]{sx>0 ? 1 : 3,sy>0 ? 2 : 4},true);
            int main=c.房间数-2;
            while(g.nodes.Count<c.房间数)
            {
                var open=new List<(int parent,Node next)>();
                for(int i=0;i<Math.Min(main,g.nodes.Count);i++)
                foreach(var (dx,dy) in axes)
                {
                    var n=g.nodes[i];
                    int x=n.x+dx,y=n.y+dy;
                    if(!g.nodes.Any(v=>v.x==x && v.y==y)) open.Add((i,new Node(x,y)));
                }
                if(open.Count==0) throw new System.IO.InvalidDataException("没有可连接的空位");
                if(g.nodes.Count==main || pick.Next(100)>=c.分支率)
                {
                    int far=open.Max(e=>Math.Abs(e.next.x)+Math.Abs(e.next.y));
                    open.RemoveAll(e=>Math.Abs(e.next.x)+Math.Abs(e.next.y)!=far);
                }
                var link=open[pick.Next(open.Count)];
                g.Add(link.next,new[]{link.parent},true);
            }
            var result=g.Finish(c.种子,main);
            result[main+1].类型="密室";
            int key=1+pick.Next(main-1);
            if(result[key].类型=="商店") key=key%(main-1)+1;
            result[key].类型="钥匙";
            return result;
        }

        sealed class Graph
        {
            public readonly List<Node> nodes=new List<Node>{new Node(0,0)};
            readonly List<List<int>> edges=new List<List<int>>{new List<int>()};
            public int Add(Node n,int[] parents,bool back)
            {
                int id=nodes.Count;
                nodes.Add(n);
                edges.Add(new List<int>());
                foreach(int p in parents)
                {
                    edges[p].Add(id);
                    if(back) edges[id].Add(p);
                }
                return id;
            }
            public Node[] Finish(int seed,int boss)
            {
                var pick=new Picks(seed^0xa56c);
                string[] pool={"战斗","战斗","战斗","事件","精英","宝箱"};
                int shop=nodes.Count/2;
                if(shop==boss) shop--;
                for(int i=0;i<nodes.Count;i++)
                {
                    nodes[i].类型=i==0 ? "起点" : i==boss ? "首领" : i==shop ? "商店" : pool[pick.Next(pool.Length)];
                    nodes[i].出口=edges[i].ToArray();
                }
                return nodes.ToArray();
            }
        }

        static Node[] Grid(Recipe c,Picks pick)
        {
            var g=new Graph();
            var depth=new int[c.房间数];
            int boss=0;
            while(g.nodes.Count<c.房间数)
            {
                var frontier=new List<(int from,Node[] options)>();
                for(int i=0;i<g.nodes.Count;i++)
                {
                    int x=g.nodes[i].x,y=g.nodes[i].y;
                    var options=new[]{new Node(x+1,y),new Node(x,y+1),new Node(x-1,y),new Node(x,y-1)}
                        .Where(p=>!g.nodes.Any(n=>n.x==p.x && n.y==p.y)).ToArray();
                    if(options.Length>0) frontier.Add((i,options));
                }
                var entry=frontier[pick.Next(100)<c.分支率 ? pick.Next(frontier.Count) : frontier.Count-1];
                int id=g.Add(entry.options[pick.Next(entry.options.Length)],new[]{entry.from},true);
                depth[id]=depth[entry.from]+1;
                if(depth[id]>=depth[boss]) boss=id;
            }
            return g.Finish(c.种子,boss);
        }

        static Node[] Forks(Recipe c,Picks pick)
        {
            var g=new Graph();
            var last=new[]{0};
            int x=0;
            while(g.nodes.Count<c.房间数)
            {
                x++;
                bool split=last.Length==1 && c.房间数-g.nodes.Count>=3 && pick.Next(100)<c.分支率;
                last=split ? new[]{g.Add(new Node(x,-1),last,false),g.Add(new Node(x,1),last,false)}
                           : new[]{g.Add(new Node(x,0),last,false)};
            }
            return g.Finish(c.种子,last[0]);
        }
    }
}
