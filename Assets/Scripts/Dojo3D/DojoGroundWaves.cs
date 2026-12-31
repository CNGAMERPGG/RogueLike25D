using UnityEngine;
using static UnityEngine.Mathf;

namespace Moonwell.Dojo3D
{
    internal static partial class DojoWavePath
    {
        // Paths are sampled in the plane of the original cut. No actor or
        // target state is consulted once the wave has left the sword.
        static void Ground(in DojoWaveSpec w, DojoWaveFrame f, float t, DojoWavePhase phase)
        {
            bool warning = phase == DojoWavePhase.Warning, trace = phase == DojoWavePhase.Trace;
            bool returning = phase != DojoWavePhase.Main;
            bool pinch = returning && w.rank == 6;
            float u = warning ? 0 : trace ? 1 : Clamp01(t);
            float width = warning ? .055f : trace ? Lerp(.14f,.045f,t) : .13f;
            switch (w.route)
            {
                case DojoWaveRoute.A4:
                {
                    // The inward rim meets an outgoing pressure front on a
                    // smaller ring. A normal return closes all the way in.
                    float radius = w.size * (returning ? Lerp(1,pinch ? .43f : 0,u) : u*(2-u));
                    GRing(f,w.center,w.dir,w.right,radius,width,warning,pinch ? 26 : 32);
                    if (pinch && !trace && u<1)
                        GRing(f,w.center,w.dir,w.right,.43f*w.size*u,width,warning,20);
                    break;
                }
                case DojoWaveRoute.A5:
                {
                    // On a sword ride the point has already travelled this
                    // distance. Illuminate the actual path up to the last hit.
                    Vector3 start = w.riding ? w.origin : w.ground + .65f*w.dir;
                    Vector3 end = w.riding ? w.ground : start+w.distance*w.dir;
                    if (!returning) GSpine(f,start,end,u,w.size*.63f);
                    else
                    {
                        // Cut back across the point, or close onto the centre
                        // from both sides. Never extend a ride past its stop.
                        Vector3 along=end-start;
                        float reach=Min(along.magnitude,1.15f*w.scale);
                        Vector3 pull=along.normalized*reach;
                        Vector3 bar=Vector3.Cross(Vector3.up,reach>.01f ? along.normalized : w.dir)*w.size*1.76f;
                        Vector3 c=end-pull*u+Vector3.up*.9f;
                        float side=pinch ? 1-u : 1-2*u;
                        for (int sign=1; sign>=(pinch && !trace ? -1 : 1); sign-=2)
                        {
                            Vector3 mid=c+bar*(sign*side);
                            f.Line(mid-.28f*bar,mid+.28f*bar,width,true,warning);
                        }
                    }
                    break;
                }
                case DojoWaveRoute.B4:
                {
                    // A single continuous path. A travelling segment spanning
                    // the bend is split there instead of cutting the corner.
                    float head = returning ? Lerp(1,pinch ? GBend : 0,u) : u;
                    GHook(w,f,head,returning ? -1 : 1,width,warning,trace);
                    if (pinch && !trace) GHook(w,f,u*GBend,1,width,warning,false);
                    break;
                }
                case DojoWaveRoute.B5:
                    GFork(w,f,u,width,warning,returning,pinch,trace);
                    break;
                default:
                {
                    float side = w.paired && w.part==0 ? -1 : 1;
                    // The two original cuts cross in motion. A later pinch
                    // converges at one station and leaves just one scar.
                    float progress = returning ? Lerp(1,pinch ? .54f : 0,u) : u;
                    float offset = returning ? (pinch ? 1-u : .48f) : (w.paired ? 1-2*u : 0);
                    GFan(w,f,progress,side,offset,width,returning,warning);
                    if (pinch && !trace)
                        GFan(w,f,progress,-side,offset,width,true,warning);
                    break;
                }
            }
        }

        static void GRing(DojoWaveFrame f, Vector3 center, Vector3 dir, Vector3 right,
            float radius, float width, bool warning, int count)
        {
            center += Vector3.up*.065f;
            Vector3 prev = center + dir*radius;
            if (radius<.015f) { f.Line(center,center,width,false,warning); return; }
            for (int i=1; i<=count; i++)
            {
                float a = i*(2*PI/count);
                Vector3 p = center + (dir*Cos(a)+right*Sin(a))*radius;
                f.Line(prev,p,width,false,warning);
                prev = p;
            }
        }

        // The rail moves as one pointed segment and sweeps back along its
        // own axis. A point marks the turn even when the wall stops a ride.
        static void GSpine(DojoWaveFrame f, Vector3 start, Vector3 end, float head, float radius)
        {
            Vector3 rise = Vector3.up*.9f;
            float length = Max(.01f,Vector3.Distance(start,end));
            float tail = head-Min(.32f,(1.4f+radius)/length);
            Vector3 p = Vector3.Lerp(start,end,head)+rise;
            f.Line(Vector3.Lerp(start,end,tail)+rise,p,radius,true);
            f.Line(p,p,radius*.7f,false,true);
        }

        const float GBend = .61f;

        static Vector3 GHookPoint(in DojoWaveSpec w, float t)
        {
            t = Clamp01(t);
            return w.ground + w.dir*(.76f+Min(t,GBend)*w.distance)
                + w.right*(Max(0,t-GBend)*w.distance*Sqrt(w.scale))
                + Vector3.up*Lerp(.86f,.53f,t);
        }

        static void GHook(in DojoWaveSpec w, DojoWaveFrame f, float head, int sign,
            float width, bool warning, bool trace)
        {
            float a = trace ? GBend-.085f : head-sign*.165f;
            float b = trace ? GBend+.085f : head;
            float r = width + (warning ? 0 : w.size*.31f);
            Vector3 prev=GHookPoint(w,a);
            if ((a-GBend)*(b-GBend)<0)
            {
                Vector3 corner=GHookPoint(w,GBend);
                f.Line(prev,corner,r,true,warning);
                prev=corner;
            }
            f.Line(prev,GHookPoint(w,b),r,true,warning);
        }

        // Propagate a fissure from the pin to a T junction, then split in
        // both directions. The sixth rank seals all three arms at the join.
        static void GFork(in DojoWaveSpec w, DojoWaveFrame f, float u, float width,
            bool warning, bool returning, bool pinch, bool trace)
        {
            Vector3 start=w.center+.065f*Vector3.up;
            Vector3 fork=start+w.dir*(w.distance*.39f);
            float reach=w.size*1.13f;
            float p=trace ? .55f : returning ? (pinch ? Lerp(1,.55f,u) : 1-u) : u;
            float stem=Clamp01(p/.55f);
            if (!returning || p<.55f || pinch)
            {
                float a=trace ? .84f : pinch ? Max(0,u-.36f) : returning ? stem : 0;
                float b=returning ? (pinch ? u : Min(1,stem+.36f)) : stem;
                f.Line(Vector3.Lerp(start,fork,a),Vector3.Lerp(start,fork,b),width,false,warning);
            }
            if (p<.55f) return;
            float branch=Clamp01((p-.55f)/.45f);
            float inside=returning ? branch : 0;
            float outside=trace ? .21f : returning ? Min(1,branch+.44f) : branch;
            Vector3 bar=w.right*reach;
            f.Line(fork+bar*inside,fork+bar*outside,width,false,warning);
            f.Line(fork-bar*inside,fork-bar*outside,width,false,warning);
        }

        // u is distance along the lane. v runs along the edge of the blade.
        // The same vertices provide the visible stroke and the contact line.
        static void GFan(in DojoWaveSpec w, DojoWaveFrame f, float u, float side,
            float offset, float width, bool returning, bool warning)
        {
            float r=w.size;
            // Widen on the floor without towering above the camera at six stacks.
            float vertical=r/Sqrt(w.expansion);
            if (w.route==DojoWaveRoute.A3 && !warning) width*=w.scale*2;
            float depth=.74f+u*w.distance;
            float shift=side*offset*r;
            float cross=returning ? side*offset : side*(1-2*u);
            float roll=w.route==DojoWaveRoute.B3 ? SmoothStep(0,PI*.5f,InverseLerp(.48f,.90f,u)) : 0;
            float flat=Cos(roll),lift=Sin(roll);
            Vector3 prev=default;
            const int count=16;
            for (int i=0; i<=count; i++)
            {
                float v=2f*i/count-1;
                float x=0, y=0, z=depth;
                float arc=1-v*v;
                switch (w.route)
                {
                    case DojoWaveRoute.A1:
                        x=r*v+.76f*shift;
                        y=1.04f+v*cross*.12f;
                        z-=r*.62f*v*v;
                        break;
                    case DojoWaveRoute.A2:
                        x=r*(.82f*v+.94f*cross);
                        y=.88f+v*.54f*(returning && w.rank==6 ? cross : side);
                        z-=r*(.45f*v*v+.44f*v*(returning && w.rank==6 ? cross : side));
                        break;
                    case DojoWaveRoute.A3:
                        x=.62f*shift;
                        y=.11f+vertical*(1+v);
                        z+=r*(.54f*arc-.28f*v*(1+u));
                        break;
                    case DojoWaveRoute.B1:
                        float slide=SmoothStep(0,1,InverseLerp(.08f,.80f,u));
                        x=r*(.89f*v+.67f-1.43f*slide)+.55f*shift;
                        y=.11f+(1-slide)*(1.36f+.83f*v)+.09f*arc;
                        z-=r*(.46f*v*v+.14f*v);
                        break;
                    case DojoWaveRoute.B2:
                        // Right-hand edge opens out. Leave the inside flank clear.
                        x=r*(.12f+.72f*(v+1)+.69f*u)+.35f*shift;
                        y=.12f+.36f*(1-v);
                        z+=r*(.55f*arc-.38f*v);
                        break;
                    case DojoWaveRoute.B3:
                        x=r*flat*v+.59f*shift;
                        y=.12f+vertical*lift*(1+v);
                        z+=r*(.52f*arc-.41f*v*lift);
                        break;
                }
                Vector3 p=w.ground+x*w.right+z*w.dir+y*Vector3.up;
                if (i>0) f.Line(prev,p,width,true,warning);
                prev=p;
            }
        }
    }
}
