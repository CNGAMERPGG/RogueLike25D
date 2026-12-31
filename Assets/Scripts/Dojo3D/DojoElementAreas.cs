using UnityEngine;
using static UnityEngine.Mathf;
using A = Moonwell.Dojo3D.DojoArt;

namespace Moonwell.Dojo3D
{
    internal static partial class DojoWavePath
    {
        static readonly Vector3 Up=Vector3.up;

        // Four inks, four profiles even in silhouette. Sparks and tips are
        // guides only; their bases are part of the actual cutting edge.
        static void Flame(DojoWaveFrame f,Vector3 p,Vector3 drift,float h)
        {
            Vector3 elbow=p+Up*h*.44f+drift*.25f;
            f.Line(p,elbow,.09f,false,true);
            f.Line(elbow,p+Up*h-drift*.15f,.044f,false,true);
        }

        static void Tooth(DojoWaveFrame f,Vector3 p,Vector3 lean,Vector3 side,float h)
        {
            var tip=p+lean*h+Up*h;
            f.Line(p-side*.105f,tip,.065f,false,true);
            f.Line(p+side*.105f,tip,.038f,false,true);
        }

        static void Spark(DojoWaveFrame f,Vector3 a,Vector3 b,Vector3 side,float t,float width=.075f)
        {
            int frame=FloorToInt(t*12);
            Vector3 prev=a;
            for(int i=1;i<=7;i++)
            {
                var p=Vector3.Lerp(a,b,i/7f);
                if(i<7) p+=side*(.15f*Sin(frame*2+i*2.45f))+Up*(.16f*Abs(Cos(i+frame)));
                f.Line(prev,p,width);
                prev=p;
            }
        }

        static void Whorl(DojoWaveFrame f,Vector3 center,Vector3 x,Vector3 z,float t,float radius,float lift)
        {
            Vector3 prev=default;
            for(int i=0;i<=16;i++)
            {
                float u=i/16f, a=4.8f*u+7*t;
                Vector3 p=center+(x*Cos(a)+z*Sin(a))*(radius*(1-.55f*u))+Up*(.12f+lift*u);
                if(i>0) f.Line(prev,p,.12f-.085f*u,true);
                prev=p;
            }
        }

        static void ElementArea(in DojoWaveSpec w,DojoWaveFrame f,float t)
        {
            Vector3 p=w.ground, x=w.right, z=w.dir, feet=p+Up*.09f;
            float r=w.scale, u=t*(2-t), pulse=Sin(PI*t);
            switch(w.art.art)
            {
                case A.Ember:
                case A.Seam:
                {
                    bool diagonal=w.art.art==A.Seam;
                    Vector3 prev=default;
                    for(int i=0;i<=16;i++)
                    {
                        float v=i/16f;
                        if(v>Min(1,.08f+t*2)) break;
                        float angle=(.5f-v)*2.48f;
                        var q=diagonal ? feet+(x*(1.7f-3.15f*v)+z*(1.6f+1.18f*v))*r+Up*(1-v)*1.45f
                            : feet+(x*Sin(angle)+z*Cos(angle))*(r*(2.15f+.72f*u));
                        if(i>0) f.Line(prev,q,.14f-.08f*t);
                        if(i%2==0) Flame(f,q,x,(.35f+.52f*Abs(Sin(i+9*t)))*(1-t));
                        prev=q;
                    }
                    break;
                }
                case A.Curl:
                    Whorl(f,feet+z*1.55f+x*((1-u)*1.45f),-x,z,t,1.72f*r,.84f);
                    break;
                case A.Spire:
                case A.Comb:
                case A.Fan:
                {
                    bool arc=w.art.art==A.Comb, spread=w.art.art==A.Fan;
                    for(int i=0;i<7;i++)
                    {
                        float v=i/6f, s=2*v-1;
                        float age=t-.46f*(arc||spread ? Abs(s) : v);
                        if(age<0) continue;
                        Vector3 q=arc ? feet+(z*(2.76f-.8f*s*s)+x*2.07f*s)*r
                            : spread ? w.center+Up*.09f+(x*1.28f*s+z*(1.5f-.38f*s*s))*r*u
                            : feet+z*r*(.65f+2.78f*v);
                        float h=(arc?1.18f:spread?.84f:.5f+v)*SmoothStep(0,1,age*6)*(1-t*t);
                        f.Line(q-x*.18f,q+x*.18f,.13f);
                        Tooth(f,q,z*.32f+x*(s*.15f),x,h);
                    }
                    break;
                }
                case A.Bolt:
                    Spark(f,feet,feet+z*(3.48f*r*u),x,t);
                    if(t<.58f) Spark(f,w.center+Up*(3.42f*(1-t)),w.center,x,t);
                    break;
                case A.Wire:
                {
                    Vector3 prev=w.origin+Up*.82f;
                    if (w.marks==null || w.marks.Count==0) Spark(f,prev,p+Up+z*2.35f,x,t);
                    else foreach (var tip in w.marks)
                    {
                        Spark(f,prev,tip,x,t);
                        prev=tip;
                    }
                    break;
                }
                case A.Hook:
                    Whorl(f,feet+z*2.16f+x*(1.48f*u),x,z,t,1.06f*r,.55f);
                    break;
                case A.Vortex:
                    Whorl(f,feet,x,z,t,r*(1.48f+.51f*pulse),1.96f);
                    Whorl(f,feet,-x,-z,t,r*1.05f,1.24f);
                    break;
                case A.Cross:
                    for(int i=0;i<4;i++)
                    {
                        Vector3 d=(i%2==0?x:z)*(i<2?1:-1);
                        Spark(f,feet,feet+d*(2.93f*r*u),Vector3.Cross(Up,d),t);
                    }
                    break;
                case A.Wake:
                case A.Wedge:
                {
                    bool forward=w.art.art==A.Wedge;
                    Vector3 a=(forward?w.origin:p)+Up*.08f, b=(forward?p:w.origin)+Up*.08f;
                    Vector3 head=Vector3.Lerp(a,b,Min(1,t*1.4f));
                    f.Line(Vector3.Lerp(a,b,Max(0,t*1.4f-.64f)),head,.21f*r);
                    for(int i=-2;i<=2;i++)
                    {
                        Vector3 foot=head+x*(.22f*i*r*pulse);
                        f.Line(head,foot,.08f);
                        Flame(f,foot,z,(forward?1.5f:.87f)*pulse/(1+.3f*Abs(i)));
                    }
                    break;
                }
                case A.Shatter:
                    for(int i=0;i<2;i++)
                    {
                        Vector3 a=Vector3.Lerp(i==0?w.origin:p,(w.origin+p)*.5f,u)+Up*.16f;
                        f.Line(a-x*r,a+x*r,.12f);
                        Tooth(f,a,x*(i==0?.5f:-.5f),x,1.2f*pulse);
                    }
                    break;
                case A.Tunnel:
                    for(int i=-1;i<=1;i+=2)
                    {
                        Vector3 q=Vector3.Lerp(w.origin,p,t)+x*(i*pulse*1.1f*r)+Up*.26f;
                        f.Line(q-z*.65f,q+z*.54f,.1f,true);
                        Whorl(f,q,i*x,z,t,r*.46f,.48f);
                    }
                    break;
                case A.Flash:
                {
                    Vector3 hub=feet+z*1.45f+Up*.86f;
                    float reach=Min(1,t*3)*3.18f*r;
                    Spark(f,hub-x*reach,hub+x*reach,z,t,t>.45f?.16f:.055f);
                    if(t>.46f) Spark(f,hub+Up*.65f,hub-Up*.61f,x,t);
                    break;
                }
            }
        }
    }
}
