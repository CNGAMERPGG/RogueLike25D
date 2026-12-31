using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using E = Moonwell.Dojo3D.DojoElement;

namespace Moonwell.Dojo3D
{
    internal sealed partial class DojoFX
    {
        // Snapshot each beat, including whiffs and delayed hits. Unlike a wave
        // the pressure edge fades in place and never deals a second hit.
        readonly List<(DojoStrike strike,CragBounds bounds,float start)> cuts = new(10);
        readonly DojoWaveFrame edgeFrame = new();
        internal int VisibleCuts => cuts.Count;

        internal void CutEdge(in DojoStrike strike,CragBounds bounds)
        {
            if(cuts.Count==12) cuts.RemoveAt(0);
            cuts.Add((strike,bounds,time));
            dirty=true;
        }

        void DrawCuts()
        {
            for(int i=cuts.Count-1;i>=0;i--)
            {
                var (s,bounds,start)=cuts[i];
                float age=(time-start)/(s.Heavy?.31f:.235f);
                if(age>=1) { cuts.RemoveAt(i); continue; }
                if(points.Count>46000) continue;
                var payload=s.mods.infusion;
                float k=payload.BladeScale;
                float fade=1-age*age;
                Vector3 z=s.facing,x=Vector3.Cross(Y,z);
                var lane=s.Lane();
                edgeFrame.Reset(DojoWavePhase.Main);
                float thickness=(.085f+.045f*(k-1))*fade;
                if(lane.width>0)
                {
                    Vector3 end=s.ground+z*(lane.front-.4f)+Y*.27f;
                    Vector3 rear=s.ground-z*Max(0,lane.rear-.4f)+Y*.27f;
                    for(int sign=-1;sign<=1;sign+=2)
                    {
                        Vector3 side=x*(sign*Max(.12f,lane.width-.36f));
                        Vector3 prev=rear+side*.26f;
                        for(int j=1;j<=8;j++)
                        {
                            float t=j/8f;
                            var p=Vector3.Lerp(rear,end,t)+side*Sin(PI*(.10f+.90f*t));
                            edgeFrame.Line(prev,p,thickness);
                            prev=p;
                        }
                    }
                }
                if(s.FanAngle>0)
                {
                    float span=s.FanAngle;
                    int n=Clamp(CeilToInt(span*s.Reach/32),10,54);
                    bool invert=s.move.key is "reverse" or "b2" or "iaiWide" or "iaiReturn";
                    Vector3 prev=default;
                    for(int j=0;j<=n;j++)
                    {
                        float t=(float)j/n;
                        float a=(s.FanOffset+(t-.5f)*span*(invert?-1:1))*Deg2Rad;
                        float height=s.move.LandingSlam(s.index) ? .09f :
                            s.Upper ? .18f+1.03f*t : s.move.key is "cleave" or "b1" ? .98f-.86f*t : .54f+.19f*Sin(t*PI);
                        var p=s.ground+(z*Cos(a)+x*Sin(a))*s.Reach+Y*height;
                        if(j>0) edgeFrame.Line(prev,p,thickness*(.52f+.48f*Sin(t*PI)));
                        prev=p;
                    }
                }
                int jolt=0;
                foreach(var line in edgeFrame.VisibleFrom(bounds,s.ground))
                {
                    if(points.Count>46500) break;
                    int j=jolt++;
                    E e=Pick(payload.Mask,j/2);
                    var hue=Pigment(e);
                    Vector3 a=line.a,b=line.b;
                    float light=fade*(.66f+.34f*Sin(3.4f*j-age*10));
                    SegmentBand(a,b,line.width*1.58f,Tint(hue.dark,fade*.63f));
                    SegmentBand(a,b,line.width,Tint(hue.mid,fade));
                    SegmentBand(a,b,Max(cell*.54f,line.width*.46f),Tint(hue.hot,light));
                    if(e==E.None || j%2!=0) continue;
                    Vector3 dir=(b-a).normalized;
                    Vector3 q=(a+b)*.5f;
                    float h=(.35f+.24f*(j%3))*fade*Sqrt(k);
                    switch(e)
                    {
                        case E.Fire:
                            var ember=q+Y*h*(.82f+.24f*Sin(21*age+j))-dir*.17f;
                            Shard(q,ember,.125f*fade,hue.mid,hue.light);
                            Tile(ember+Y*age*.47f,hue.hot,2);
                            break;
                        case E.Frost:
                            var tip=q+Y*h+dir*h*.4f;
                            Splinter(q,tip,.21f*fade,hue);
                            Tile(tip,hue.hot,2);
                            break;
                        case E.Thunder:
                            var fork=q+Y*(h*.74f)+dir*.15f*Sin(j+Floor(age*10));
                            SegmentBand(a,fork,.047f,Tint(hue.light,fade));
                            SegmentBand(fork,b,.036f,Tint(hue.hot,fade));
                            break;
                        case E.Wind:
                            for(int sign=-1;sign<=1;sign+=2)
                            {
                                Vector3 gust=q+dir*age*.62f+Y*(sign*h*.42f);
                                SegmentBand(gust-dir*.35f,gust+dir*.32f+Y*.08f,.033f,Tint(hue.light,fade));
                            }
                            break;
                    }
                }
            }
        }
    }
}
