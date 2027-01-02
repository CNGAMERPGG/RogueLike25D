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

        internal readonly List<(Vector2 a,Vector2 b,int owner,int motif)> Windows=new();

        void BuildCourses(EclipseGrid grid,List<Run> runs,Mesh[] shell,Mesh coping,Mesh joints,Mesh relief)
        {
            Vector2 World(Vector2Int c)=>grid.Corner(c.x,c.y);
            Vector2 Offset(Run r)=>(World(r.edge.Outward)-World(Vector2Int.zero))*Thickness;
            var sockets=new Dictionary<Vector2Int,(Vector2 inner,Vector2 outer,Vector2 root,Vector2 flank)>();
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
            var steps=new HashSet<Vector2Int>(); // High wall abutting a parapet.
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
                    // Turn the wall into the tower. Both runs share a single mitred edge.
                    var rail=a.edge.Owner<0 ? a : b;
                    var axis=World(v+toward)-World(v);
                    inner+=axis*(TowerInset-EclipseDistrict.Lane*.5f);
                    var root=inner+(World(rail.end)-World(rail.edge.A))*(rail.end==v ? -.5f : .5f);
                    sockets.Add(v,(inner,inner+Offset(room)+axis*Thickness,root,root+axis*Thickness));
                    continue;
                }
                // The visible outer skin already wraps the corner. A vertical quad
                // on the mitre itself would float in front of that skin.
                if(a.Low!=b.Low) steps.Add(v);
            }

            (Vector2 inner,Vector2 outer) End(Run r,Vector2Int v)
            {
                if(sockets.TryGetValue(v,out var socket))
                    return r.edge.Owner>0 ? (socket.inner,socket.outer) : (World(v),World(v)+Offset(r));
                var p=World(v);
                return (p,p+(Offset(first[v])+Offset(next[v])));
            }
            var counts=new int[4];
            int cornices=0,slabs=0;
            var courses=new List<(Run run,Vector2 a,Vector2 b,Vector2 backA,Vector2 backB,int bays,int blocks,float level,bool towardEnd,bool terminal,bool turn)>();
            var risers=new List<(int owner,Vector2 inner,Vector2 outer,float top,float bottom)>();
            foreach(var r in runs)
            {
                var (a,backA)=End(r,r.edge.A);
                var (b,backB)=End(r,r.end);
                float length=(b.x-a.x)/EclipseGrid.Dx;
                if(length<=0 || backB.x<=backA.x) throw new InvalidOperationException("墙段过短 "+r.edge.A);
                var tangent=World(r.edge.B)-World(r.edge.A);
                var normal=Offset(r);
                // Distances are measured AFTER reserving the door shoulder. An
                // inside mitre consumes one wall thickness on the outer edge.
                float Allowance(Vector2Int vertex)
                {
                    if(sockets.ContainsKey(vertex)) return 0;
                    bool inside=Joints[vertex]==Joint.Inside;
                    float target=!r.Low && steps.Contains(vertex) ? 3.6f : Thickness;
                    var other=vertex==r.edge.A ? r.end : r.edge.A;
                    // A gate already owns the far end. Use the spare room for
                    // broader treads while keeping a half-cell straight landing.
                    float budget=sockets.ContainsKey(other) ? length-Thickness-.5f : length*.43f;
                    return Mathf.Min(budget,target+(inside ? Thickness : 0));
                }
                float left=Allowance(r.edge.A),right=Allowance(r.end);
                void Course(Vector2 p,Vector2 q,Vector2 x,Vector2 y,float level,bool terminal,bool towardEnd=false,bool turn=false)
                {
                    float span=(q.x-p.x)/EclipseGrid.Dx;
                    if(span<=0 || y.x<=x.x) throw new InvalidOperationException("转角反折 "+r.edge.A);
                    int bays=terminal ? 1 : Mathf.Max(1,Mathf.RoundToInt(span/(r.Low ? 2.5f : 7)));
                    int blocks=terminal ? 1 : Mathf.Max(1,Mathf.RoundToInt(span/2.5f));
                    counts[r.edge.Side]+=bays;
                    cornices+=bays*(r.Front ? 3 : r.Low ? 1 : 4);
                    if(!r.Low) cornices+=bays-1;
                    slabs+=blocks;
                    courses.Add((r,p,q,x,y,bays,blocks,level,towardEnd,terminal,turn));
                }
                void Corner(bool start,float width)
                {
                    if(width==0) return;
                    var v=start ? r.edge.A : r.end;
                    var origin=start ? a : b;
                    var dir=start ? tangent : -tangent;
                    var inner=origin;
                    var outer=start ? backA : backB;
                    bool stair=!r.Low && steps.Contains(v);
                    float inset=Joints[v]==Joint.Inside ? Thickness : 0;
                    int pieces=stair ? 3 : 1;
                    float LevelAt(int index)=>stair
                        ? ParapetHeight+10+Mathf.Round((r.Level-ParapetHeight-10)*index/pieces)
                        : r.Level;
                    for(int k=1;k<=pieces;k++)
                    {
                        float distance=k==pieces ? width : inset+(width-inset)*k/pieces;
                        var p=origin+dir*distance;
                        var q=p+normal;
                        float low=LevelAt(k-1);
                        if(start) Course(inner,p,outer,q,low,true);
                        else Course(p,inner,q,outer,low,true,true);
                        if(stair) risers.Add((r.edge.Owner,p,q,LevelAt(k),low));
                        inner=p;
                        outer=q;
                    }
                }
                Corner(true,left);
                var p=a+tangent*left;
                var q=b-tangent*right;
                // Keep a narrow block beside each tower so a whole window bay
                // never stretches a single brick sample across the approach.
                var x=left==0 ? backA : p+normal;
                var y=right==0 ? backB : q+normal;
                if(r.edge.Owner>0 && sockets.ContainsKey(r.edge.A) && q.x-p.x>4.5f*EclipseGrid.Dx)
                {
                    var cut=p+tangent*2.5f;
                    Course(p,cut,x,cut+normal,r.Level,false);
                    p=cut;
                    x=cut+normal;
                }
                if(r.edge.Owner>0 && sockets.ContainsKey(r.end) && q.x-p.x>4.5f*EclipseGrid.Dx)
                {
                    var cut=q-tangent*2.5f;
                    Course(cut,q,cut+normal,y,r.Level,false);
                    q=cut;
                    y=cut+normal;
                }
                Course(p,q,x,y,r.Level,false);
                Corner(false,right);
                if(r.edge.Owner<=0) continue;
                // Use the same wall, trim, shadow, fog and coping buffers right up to the arch.
                void ReturnAt(Vector2Int vertex)
                {
                    if(!sockets.TryGetValue(vertex,out var joint)) return;
                    if(joint.root.x<joint.inner.x)
                        Course(joint.root,joint.inner,joint.flank,joint.outer,r.Level,true,false,true);
                    else
                        Course(joint.inner,joint.root,joint.outer,joint.flank,r.Level,true,true,true);
                }
                ReturnAt(r.edge.A);
                ReturnAt(r.end);
            }
            var walls=Array.ConvertAll(counts,n=>new EclipseMasonry.Strip(n));
            var trim=new EclipseMasonry.Strip(cornices);
            var rim=new EclipseMasonry.Strip(slabs);
            var caps=new EclipseMasonry.Strip(risers.Count);
            static Vector2 Point(Vector2 a,Vector2 b,int i,int n)=>i==n ? b : Vector2.Lerp(a,b,i/(float)n);
            static void Stone(EclipseMasonry.Strip mesh,Vector2 a,Vector2 b,Vector2 c,Vector2 d,
                float l,float r,float top,float bottom)
                =>mesh.Add(a,b,c,d,new(l,top),new(r,top),new(r,bottom),new(l,bottom));

            var shoulders=new HashSet<Vector2>();
            foreach(var socket in sockets.Values) shoulders.Add(socket.inner);
            var capEnds=new Dictionary<Vector2,float>();
            var faceEnds=new Dictionary<Vector2,float>();
            var usedWindows=new HashSet<(int owner,int motif)>();
            foreach(var (run,a,b,backA,backB,bays,blocks,elevation,towardEnd,terminal,turn) in courses)
            {
                int side=run.edge.Side,owner=run.edge.Owner;
                var wall=walls[side];
                wall.Owner=trim.Owner=rim.Owner=owner;
                wall.Foreground=trim.Foreground=rim.Foreground=run.Low;
                wall.SoftCut=trim.SoftCut=rim.SoftCut=turn || shoulders.Contains(a) || shoulders.Contains(b);
                var up=Vector2.up;
                var level=up*elevation;
                float leftShade=turn && !towardEnd ? .23f : 0;
                float rightShade=turn && towardEnd ? .23f : 0;
                bool shortStone=elevation<run.Level;
                var height=level-up*(elevation==ParapetHeight+10 ? 10 : 6);
                for(int i=0;i<blocks;i++)
                {
                    // Mirror alternating cap samples so neighbouring blocks share the boundary texel.
                    var l=(i%2==0)!=towardEnd ? .005f : .12f;
                    if(turn)
                    {
                        float seam=capEnds[towardEnd ? a : b];
                        l=towardEnd ? seam : seam==.005f ? .12f : .005f;
                    }
                    if(i==0) capEnds[a]=l;
                    if(i==blocks-1) capEnds[b]=l==.005f ? .12f : .005f;
                    Stone(rim,Point(a,b,i,blocks)-level,Point(a,b,i+1,blocks)-level,
                        Point(backA,backB,i+1,blocks)-level,Point(backA,backB,i,blocks)-level,
                        l,l==.005f ? .12f : .005f,.992f,.964f);
                    if(turn) rim.ShadeLast(leftShade,rightShade,rightShade,leftShade);
                    else if(shortStone)
                    {
                        // Darken only the edge against the next riser, mirrored at the far end.
                        float left=towardEnd ? .28f : 0;
                        float right=towardEnd ? 0 : .28f;
                        rim.ShadeLast(left,right,right,left);
                    }
                }
                for(int i=0;i<bays;i++)
                {
                    var p=Point(a,b,i,bays);
                    var q=Point(a,b,i+1,bays);
                    bool jamb=turn || shoulders.Contains(p) || shoulders.Contains(q);
                    bool plain=jamb || shortStone || run.Low || q.x-p.x<4*EclipseGrid.Dx;
                    int variation=EclipseMasonry.Variant(owner,side*17+i,shape.district.seed,0);
                    bool flag=!plain && variation%4==1;
                    if(!plain && !terminal && owner>0 && (i==bays/2 || bays>=4 && i==0))
                    {
                        var hall=shape.district.halls[owner-1];
                        int motif=hall.role switch
                        {
                            "首领" or "精英"=>2,
                            "起点" or "钥匙"=>1,
                            _=>(variation+hall.style)%3
                        };
                        if(usedWindows.Add((owner,motif)))
                        {
                            Windows.Add((p,q,owner,motif));
                            plain=true;
                            flag=false;
                        }
                    }
                    float l=plain ? .506f : flag ? .503f : .003f;
                    float right=plain ? .592f : l+.494f;
                    if(plain && ((i%2!=0)!=towardEnd)) (l,right)=(right,l);
                    if(turn)
                    {
                        float seam=faceEnds[towardEnd ? a : b];
                        if((towardEnd ? l : right)!=seam) (l,right)=(right,l);
                    }
                    if(jamb && !turn) { faceEnds[p]=l; faceEnds[q]=right; }
                    // Crop from one datum so stone courses do not stretch as the wall descends.
                    float stoneTop=plain ? .503f+.493f*height.y/WallHeight : .996f;
                    Stone(wall,p-height,q-height,q,p,l,right,stoneTop,.503f);
                    if(turn) wall.ShadeLast(leftShade,rightShade,rightShade+.08f,leftShade+.08f);
                    else if(terminal) wall.ShadeLast(.08f,.08f,.19f,.19f);
                    Stone(trim,p-level,q-level,q+level-2*height,p+level-2*height,l,right,.996f,.967f);
                    if(run.Front)
                    {
                        var x=Point(backA,backB,i,bays);
                        var y=Point(backA,backB,i+1,bays);
                        var down=up*FoundationDepth;
                        Stone(trim,x-level,y-level,y-height,x-height,l,right,.996f,.967f);
                        Stone(trim,x-height,y-height,y+down,x+down,l,right,.844f,.503f);
                        trim.ShadeLast(.04f,.04f,.34f,.34f);
                    }
                    else if(!run.Low)
                    {
                        // Keep the plinth and string course on the wall plane right up to each joint.
                        Stone(trim,p-up*30,q-up*30,q-up*22,p-up*22,l,right,.582f,.555f);
                        Stone(trim,p-up*22,q-up*22,q,p,l,right,.555f,.503f);
                        trim.ShadeLast(0,0,.26f,.26f);
                        if(i>0)
                        {
                            // Flush pilaster at a bay boundary, never an isolated freestanding post.
                            var offset=(q-p)*(18/(q.x-p.x));
                            Stone(trim,p-offset-height,p+offset-height,p+offset-up*30,p-offset-up*30,
                                .506f,.568f,.996f,.582f);
                        }
                        float belt=shortStone ? height.y-9 : 174;
                        Stone(trim,p-up*belt,q-up*belt,q-up*(belt-8),p-up*(belt-8),l,right,.956f,.942f);
                    }
                }
            }
            foreach(var (owner,inner,outer,upper,lower) in risers)
            {
                caps.Owner=owner;
                var top=Vector2.up*upper;
                var step=Vector2.up*lower;
                Stone(caps,inner-top,outer-top,outer-step,inner-step,.506f,.592f,.996f,.855f);
                caps.ShadeLast(.04f,.1f,.29f,.24f);
            }
            for(int i=0;i<4;i++) walls[i].Write(shell[i+1]);
            trim.Write(relief);
            rim.Write(coping);
            caps.Write(joints);
        }
    }
}
