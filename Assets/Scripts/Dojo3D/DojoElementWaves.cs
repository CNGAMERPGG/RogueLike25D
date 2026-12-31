using UnityEngine;
using static UnityEngine.Mathf;
using A = Moonwell.Dojo3D.DojoArt;

namespace Moonwell.Dojo3D
{
    internal static partial class DojoWavePath
    {
        // Replaces the normal wave at every phase, including the forecast.
        // All strokes share the cast's touched set with their returning edge.
        static void ElementWave(in DojoWaveSpec w,DojoWaveFrame f,float t,DojoWavePhase phase)
        {
            bool back=phase!=DojoWavePhase.Main;
            bool trace=phase==DojoWavePhase.Trace;
            bool pinch=back && w.rank==6;
            if(phase==DojoWavePhase.Warning) t=0;
            if(trace) t=1;
            float u=back ? Lerp(1,pinch?.5f:0,t) : t;
            float width=phase==DojoWavePhase.Warning?.052f:.11f;
            Vector3 x=w.right,z=w.dir,p=w.ground,foot=p+Up*.08f;
            float side=w.paired && w.part==1 ? -1 : 1;
            float r=w.size;
            switch(w.art.art)
            {
                case A.Ember:
                {
                    for(int k=1;k>=(pinch && !trace?-1:1);k-=2)
                    {
                        Vector3 prev=default;
                        for(int i=0;i<=16;i++)
                        {
                            float v=i/8f-1, s=side*k;
                            float roll=Sin(11*u+v*s*2.4f);
                            var q=foot+z*(.71f+u*w.distance-r*.57f*v*v)
                                +x*r*(v+s*(pinch?1-t:.34f*(1-2*u)))+Up*(.52f+.36f*roll);
                            if(i>0) f.Line(prev,q,width,true);
                            float fire=Sin(8*u-3*v*s);
                            if(i%2==0 && fire>-.32f)
                                Flame(f,q-z*.2f,x*s,(fire+.36f)*.64f);
                            prev=q;
                        }
                    }
                    break;
                }
                case A.Curl:
                {
                    float spread=pinch ? 1-t : 1-2*u;
                    var c=foot+z*(.55f+w.distance*u);
                    for(int i=-1;i<=1;i+=2)
                        Whorl(f,c+x*(i*spread*1.12f*r),x*i,z,t,.78f*r,.86f);
                    if(Abs(spread)<.51f) f.Line(c+Up*.45f-z*.6f,c+Up*.6f+z*1.5f,width,true);
                    break;
                }
                case A.Spire:
                {
                    for(int i=0;i<=12;i++)
                    {
                        float v=i/12f;
                        float age=back ? v-u : u-v;
                        if(age<0 || age>.24f) continue;
                        float h=(i==12 ? 2.36f:1.18f+.22f*(i%3))*r/Sqrt(w.expansion)*(1-age*3);
                        var a=foot+z*(.72f+w.distance*v);
                        float wide=.31f*r;
                        f.Line(a-x*wide,a+x*wide,width);
                        Tooth(f,a,z*.28f,x,h);
                        if(pinch) Tooth(f,a,-z*.28f,x,h);
                    }
                    break;
                }
                case A.Bolt:
                {
                    Vector3 origin=w.center+Up*.09f;
                    for(int k=1;k>=(pinch && !trace?-1:1);k-=2)
                    {
                        float size=r*(k>0 ? u : .5f*t);
                        for(int sign=-1;sign<=1;sign+=2)
                        {
                            Vector3 prev=origin;
                            for(int i=0;i<=18;i++)
                            {
                                float angle=Lerp(.35f,PI,i/18f);
                                float tooth=1+.05f*Sin(i*4+Floor(t*11));
                                var q=origin+(sign*x*Sin(angle)+z*Cos(angle))*size*tooth;
                                if(i>0) f.Line(prev,q,width);
                                if(i==1+FloorToInt(16*t)) Spark(f,q,q+Up*.72f,x,t);
                                prev=q;
                            }
                        }
                    }
                    break;
                }
                case A.Cross:
                    for(int i=-1;i<=1;i++)
                    {
                        Vector3 span=(z*(i==0?2.12f:1.53f)+x*(i*.98f))*r;
                        var a=foot+span*(back ? Max(pinch?.5f:0,u-.36f) : 0);
                        var b=foot+span*u;
                        Spark(f,a,b,x,t,width);
                        if(pinch) Spark(f,foot+span*Max(0,t*.5f-.36f),foot+span*(t*.5f),x,t,width);
                        if(i!=0) Spark(f,b,b+z*.4f+x*(.43f*i),x,t,width*.62f);
                    }
                    break;
                case A.Shatter:
                case A.Wedge:
                {
                    Vector3 path=p-w.origin, seam=w.art.art==A.Shatter ? (p+w.origin)*.5f : p;
                    bool ice=w.art.art==A.Shatter;
                    if(back)
                    {
                        MSeamCut(f,seam,x,z,r,width,t,w.rank);
                        if(trace) Tooth(f,seam,z*.26f,x,.5f);
                        break;
                    }
                    for(int i=-1;i<=1;i+=2)
                    {
                        if(ice)
                        {
                            var a=seam+path*(i*.5f*(1-t))+Up*.19f;
                            MArc(f,a,x*r*.91f,z*(i*.31f*r),width);
                            for(int j=-2;j<=2;j++)
                                Tooth(f,a+x*(j*.41f*r),z*(-i*.33f),x,(1-t)*(.96f+.24f*(j&1)));
                        }
                        else
                        {
                            float head=Clamp01(1.18f*t-(i>0?.14f:0));
                            Vector3 start=w.origin+x*(i*r*1.22f);
                            Vector3 q=Vector3.Lerp(start,p,head)+Up*.12f;
                            f.Line(Vector3.Lerp(start,p,head*head)+Up*.12f,q,width);
                            Flame(f,q,z,.65f+head);
                            f.Line(q,q-x*i*(1-head)*.37f,width);
                        }
                    }
                    if(ice && t>.76f)
                    {
                        float s=InverseLerp(.76f,1,t);
                        for(int i=-3;i<=3;i++)
                        {
                            var shard=seam+x*(i*.38f*s)+Up*(s*(1.72f-.28f*Abs(i)));
                            f.Line(shard,shard+Up*.24f+x*(i*.046f),.066f,false,true);
                        }
                    }
                    break;
                }
                case A.Tunnel:
                {
                    var end=p+z*1.05f;
                    Vector3 c=Vector3.Lerp(w.origin,end,u)+Up*.37f;
                    f.Line(c-z*.85f,c+z*.17f,width,true);
                    for(int i=-1;i<=1;i+=2)
                    {
                        var a=c+x*(i*Sin(u*PI)*r*1.92f);
                        f.Line(a-z*1.22f,a+z*.25f,width,true);
                        Whorl(f,a,i*x,z,t,r,.48f);
                    }
                    break;
                }
            }
        }
    }
}
