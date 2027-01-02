using System;
using System.Collections.Generic;
using UnityEngine;

namespace RogueLike25D.Rooms
{
    public sealed partial class EclipseBorder
    {
        // All edges in a run point towards screen right. The grid vertex is
        // the identity of a join, independent of the two projected slopes.
        sealed class Run
        {
            public readonly Edge edge;
            public readonly Vector2Int end;
            public bool Low=>edge.Side>=2;
            public bool Front=>edge.Outward.x+edge.Outward.y>0;
            public float Level=>Low ? ParapetHeight+10 : WallHeight+6;
            public Run(Edge first,int length)
            {
                edge=first;
                end=first.A+(first.B-first.A)*length;
            }
        }

        // Each door shoulder consumes the same two endpoints as the final wall slab.
        internal readonly Dictionary<Vector2Int,(Vector2 inner,Vector2 outer)> Sockets=new();

        void BuildCourses(EclipseGrid grid,List<Run> runs,Mesh[] shell,Mesh coping,Mesh joints,Mesh relief)
        {
            Vector2 World(Vector2Int c)=>grid.Corner(c.x,c.y);
            Vector2 Offset(Run r)=>(World(r.edge.Outward)-World(Vector2Int.zero))*Thickness;
            var first=new Dictionary<Vector2Int,Run>();
            var next=new Dictionary<Vector2Int,Run>();
            void Register(Vector2Int v,Run run)
            {
                if(!first.TryAdd(v,run) && !next.TryAdd(v,run))
                    throw new InvalidOperationException("多个墙角重叠 "+v);
            }
            foreach(var run in runs)
            {
                Register(run.edge.A,run);
                Register(run.end,run);
            }
            var transitions=new List<(Vector2 a,Vector2 b,Run high,Run low)>();
            foreach(var pair in first)
            {
                var v=pair.Key;
                var a=pair.Value;
                if(!next.TryGetValue(v,out var b)) throw new InvalidOperationException("未闭合墙体 "+v);
                var inner=World(v);
                if(a.edge.Owner!=b.edge.Owner)
                {
                    var room=a.edge.Owner>0 ? a : b;
                    var toward=room.edge.B-room.edge.A;
                    if(room.end==v) toward=-toward;
                    inner+=(World(v+toward)-World(v))*(GateReach-EclipseDistrict.Lane*.5f);
                    Sockets.Add(v,(inner,inner+Offset(room)));
                    continue;
                }
                // For both convex and re-entrant right angles the offset lines
                // intersect at the sum of the two outward normal offsets.
                var outer=inner+(Offset(a)+Offset(b));
                if(a.Low!=b.Low || a.Front!=b.Front)
                    transitions.Add((inner,outer,a.Low ? b : a,a.Low ? a : b));
            }

            (Vector2 inner,Vector2 outer) End(Run r,Vector2Int v)
            {
                if(Sockets.TryGetValue(v,out var socket))
                    return r.edge.Owner>0 ? socket : (World(v),World(v)+Offset(r));
                var p=World(v);
                return (p,p+(Offset(first[v])+Offset(next[v])));
            }
            var counts=new int[4];
            int cornices=0,slabs=0;
            var courses=new List<(Run run,Vector2 a,Vector2 b,Vector2 backA,Vector2 backB,int bays,int blocks)>();
            foreach(var r in runs)
            {
                var (a,backA)=End(r,r.edge.A);
                var (b,backB)=End(r,r.end);
                float length=(b.x-a.x)/EclipseGrid.Dx;
                if(length<=0 || backB.x<=backA.x) throw new InvalidOperationException("墙段过短 "+r.edge.A);
                int bays=Mathf.Max(1,Mathf.RoundToInt(length/(r.Low ? 2.5f : 7)));
                int blocks=Mathf.Max(1,Mathf.RoundToInt(length/2.5f));
                counts[r.edge.Side]+=bays;
                cornices+=bays*(r.Front ? 3 : r.Low ? 1 : 4);
                if(!r.Low) cornices+=bays-1;
                slabs+=blocks;
                courses.Add((r,a,b,backA,backB,bays,blocks));
            }
            var walls=Array.ConvertAll(counts,n=>new EclipseMasonry.Strip(n));
            var trim=new EclipseMasonry.Strip(cornices);
            var rim=new EclipseMasonry.Strip(slabs);
            int closures=0;
            foreach(var t in transitions)
            {
                if(t.high.Level!=t.low.Level) closures++;
                if(t.high.Front!=t.low.Front) closures++;
            }
            var caps=new EclipseMasonry.Strip(closures);
            static Vector2 Point(Vector2 a,Vector2 b,int i,int n)=>i==n ? b : Vector2.Lerp(a,b,i/(float)n);
            static void Stone(EclipseMasonry.Strip mesh,Vector2 a,Vector2 b,Vector2 c,Vector2 d,
                float l,float r,float top,float bottom)
                =>mesh.Add(a,b,c,d,new(l,top),new(r,top),new(r,bottom),new(l,bottom));

            foreach(var (run,a,b,backA,backB,bays,blocks) in courses)
            {
                int side=run.edge.Side,owner=run.edge.Owner;
                var wall=walls[side];
                wall.Owner=trim.Owner=rim.Owner=owner;
                wall.Foreground=trim.Foreground=rim.Foreground=run.Low;
                var up=Vector2.up;
                var level=up*run.Level;
                var height=up*(run.Low ? ParapetHeight : WallHeight);
                for(int i=0;i<blocks;i++)
                {
                    // Mirror alternating cap samples so neighbouring blocks share the boundary texel.
                    var l=i%2==0 ? .005f : .12f;
                    Stone(rim,Point(a,b,i,blocks)-level,Point(a,b,i+1,blocks)-level,
                        Point(backA,backB,i+1,blocks)-level,Point(backA,backB,i,blocks)-level,
                        l,.125f-l,.992f,.964f);
                }
                for(int i=0;i<bays;i++)
                {
                    var p=Point(a,b,i,bays);
                    var q=Point(a,b,i+1,bays);
                    bool plain=run.Low || q.x-p.x<4*EclipseGrid.Dx;
                    bool flag=!plain && Mathf.Abs(Mathf.RoundToInt(p.x/EclipseGrid.Dx)+owner+side)%3==1;
                    float l=plain ? .506f : flag ? .503f : .003f;
                    float right=plain ? .592f : l+.494f;
                    if(plain && i%2!=0) (l,right)=(right,l);
                    Stone(wall,p-height,q-height,q,p,l,right,run.Low ? .735f : .996f,.503f);
                    Stone(trim,p-level,q-level,q+level-2*height,p+level-2*height,l,right,.996f,.967f);
                    if(run.Front)
                    {
                        var x=Point(backA,backB,i,bays);
                        var y=Point(backA,backB,i+1,bays);
                        var down=up*FoundationDepth;
                        Stone(trim,x-level,y-level,y-height,x-height,l,right,.996f,.967f);
                        Stone(trim,x-height,y-height,y+down,x+down,l,right,.844f,.503f);
                    }
                    else if(!run.Low)
                    {
                        // Keep the plinth and string course on the wall plane right up to each joint.
                        Stone(trim,p-up*30,q-up*30,q-up*22,p-up*22,l,right,.582f,.555f);
                        Stone(trim,p-up*22,q-up*22,q,p,l,right,.555f,.503f);
                        if(i>0)
                        {
                            // Flush pilaster at a bay boundary, never an isolated freestanding post.
                            var offset=(q-p)*(18/(q.x-p.x));
                            Stone(trim,p-offset-height,p+offset-height,p+offset-up*30,p-offset-up*30,
                                .506f,.568f,.996f,.582f);
                        }
                        Stone(trim,p-up*174,q-up*174,q-up*166,p-up*166,l,right,.956f,.942f);
                    }
                }
            }
            foreach(var (a,b,high,low) in transitions)
            {
                caps.Owner=high.edge.Owner;
                caps.Foreground=high.Low;
                var top=Vector2.up*high.Level;
                var step=Vector2.up*low.Level;
                if(high.Level!=low.Level)
                    Stone(caps,a-top,b-top,b-step,a-step,.506f,.592f,.996f,.503f);
                if(high.Front!=low.Front)
                {
                    caps.Foreground=true;
                    var down=Vector2.up*FoundationDepth;
                    Stone(caps,a-step,b-step,b+down,a+down,.506f,.592f,.844f,.503f);
                }
            }
            for(int i=0;i<4;i++) walls[i].Write(shell[i+1]);
            trim.Write(relief);
            rim.Write(coping);
            caps.Write(joints);
        }
    }
}
