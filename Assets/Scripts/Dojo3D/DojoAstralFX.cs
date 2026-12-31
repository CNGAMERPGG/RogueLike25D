using UnityEngine;
using static UnityEngine.Mathf;

namespace Moonwell.Dojo3D
{
    internal sealed partial class DojoFX
    {
        internal void Astral(Vector3 pos,Vector3 source,Vector3 tip,Vector3 face,DojoActor.Move motion,
            float clock,float height,int shields,float flash,bool charged,DojoElement elements)
        {
            if(disposed) return;
            if(motion.id=="blink")
            {
                // Two isolated flashes. Drawing a trail here would read like a dash.
                Portal(source,(clock-.03f)/.33f);
                if(clock>=.2f) Portal(pos,(clock-.2f)/.26f);
            }
            else if(motion.id=="dash")
            {
                float width=Sin(PI*Clamp01((clock-.06f)/.47f));
                var side=Vector3.Cross(Y,face);
                for(int i=-1;i<=1;i++)
                {
                    var end=pos+Y*(1.26f+.25f*i)+side*(i*.49f);
                    Shard(end-face*(width*(i==0?3.45f:2.6f)),end,.092f*width,Tint(Sea,.12f),i==0?White:Mint);
                }
            }
            if(height>.02f)
            {
                var floor=pos+Y*(.037f-height);
                Arc(floor,face,.81f,.057f,time*2,Tau,Mint,Teal,.64f,6);
                for(int i=0;i<7;i++)
                {
                    float p=i*2.4f+time*2,t=Repeat(time+i*.376f,1);
                    var at=pos+new Vector3(Cos(p)*.59f,.19f-t*Min(1,height),Sin(p)*.59f);
                    Tile(at,Tint(i%2==0?Gold:Sea,1-t));
                }
            }
            if(shields>0 || flash>0)
            {
                var center=pos+Y*1.54f;
                float f=flash/.24f,r=1.74f+f*.23f;
                for(int i=0;i<24;i++)
                {
                    float a=Tau*i/24, b=Tau*(i+1)/24;
                    Vector3 Edge(float p)=>across*Cos(p)+up*Sin(p);
                    var ca=Edge(a);var cb=Edge(b);
                    Quad(center+ca*r,center+cb*r,center+cb*r*.80f,center+ca*r*.80f,Tint(Mint,.38f+f*.5f),Tint(Sea,0));
                    Line(center+ca*r,center+cb*r,i%4==0?Gold:Mint);
                    if(i%6==0)Star(center+Edge(a+time)*r,.125f+f*.21f,Lemon);
                }
            }
            if(motion.id=="blink" && clock is >=.15f and <.24f)return;
            float windup=motion.cuts.Length==0 ? 0 : Clamp01(clock/Max(.01f,motion.contact));
            float size=motion.key=="charge" ? Clamp01(clock/motion.duration) : charged?1 : windup<1?windup*.77f:0;
            for(int i=0;i<3;i++)
            {
                float angle=i*Tau/3+time*(size>0?10:4);
                var c=Pigment(Pick(elements,i));
                var at=tip+(up*Sin(angle)+across*Cos(angle))*(.23f+size*.31f);
                if(size>.04f) Shard(at,Vector3.Lerp(at,tip,.67f),.056f,c.light,c.mid);
                Tile(at,c.light);
            }
            if(size>0) Star(tip,.16f+.31f*size,Lemon);
        }

        void Portal(Vector3 at,float t)
        {
            if(t<0 || t>=1) return;
            float f=Sin(PI*t);
            Star(at+Y*1.54f,2*f,Mint);
            Arc(at+Y*.04f,Vector3.forward,.54f+.75f*t,.122f,0,Tau,Sea,White,f,6);
            Burst(at+Y*1.32f,t,1.34f,12,Sea);
        }
    }
}
