using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Moonwell.Dojo3D
{
    internal enum DojoWaveRoute
    {
        Generic, A1, A2, A3, A4, A5, B1, B2, B3, B4, B5,
        F1, F2, F5, J1, J4, J5, I1, I2, I3, I6
    }

    internal enum DojoWavePhase { Main, Warning, Return, Trace }

    // Shared only by cuts of one button press. Freeze the actual endpoint at
    // recovery, before another action or a delayed hit can move the emitter.
    internal sealed class DojoWaveCast
    {
        public readonly Vector3 origin, dir;
        public Vector3 end { get; private set; }
        public bool finished { get; private set; }
        public bool launched;
        public int touched, melee;
        public List<Vector3> marks { get; private set; }
        public void Mark(Vector3 tip) => (marks ??= new List<Vector3>(5)).Add(tip);

        public DojoWaveCast(Vector3 start, Vector3 direction)
        {
            origin = end = start;
            dir = direction;
        }

        public void Finish(Vector3 point)
        {
            if (finished) return;
            end = point;
            finished = true;
        }
    }

    internal readonly struct DojoWaveSpec
    {
        public readonly DojoWaveRoute route;
        public readonly Vector3 origin, ground, dir, right, center;
        public readonly float height, distance, size, scale, expansion;
        public readonly int rank, part;
        public readonly bool paired, riding, area;
        public readonly DojoArtSpec art;
        public readonly List<Vector3> marks;

        public DojoWaveSpec(in DojoStrike strike, DojoWaveRoute route, (DojoWave shape, float size) wave, bool area=false)
        {
            this.area=area;
            art=strike.art;
            marks=strike.cast.marks;
            // A mobile pair without a bespoke path keeps the last cut's
            // generic geometry, but not its ground-only staging or timing.
            this.route = route != DojoWaveRoute.Generic ? route : wave.shape switch
            {
                DojoWave.Thrust => DojoWaveRoute.A5,
                DojoWave.Ground => DojoWaveRoute.A4,
                DojoWave.Rise => DojoWaveRoute.A3,
                _ => DojoWaveRoute.A1
            };
            rank = area ? 1 : strike.mods.wave;
            expansion = strike.mods.infusion.Scale;
            scale = (1 + .11f*(rank-1))*expansion;
            size = wave.size*scale;
            distance = 8.6f + 1.28f*(rank-1);
            paired = (route is DojoWaveRoute.A1 or DojoWaveRoute.A2) && strike.move.cuts?.Length > 1;
            part = paired && strike.index > 0 ? 1 : 0;
            riding = route == DojoWaveRoute.A5 && strike.actionRank == 6;
            origin = strike.cast.origin;
            dir = route == DojoWaveRoute.Generic ? strike.facing : strike.cast.dir;
            right = Vector3.Cross(Vector3.up,dir);
            height = strike.height;
            ground = FollowsTravel(route, riding) ? strike.cast.end : strike.ground;
            center = area && art.art==DojoArt.Fan ? strike.cast.end : strike.projection;
        }

        public static bool FollowsTravel(DojoWaveRoute route, bool riding) =>
            route is DojoWaveRoute.F1 or DojoWaveRoute.F2 or DojoWaveRoute.F5 or DojoWaveRoute.I2
            || route == DojoWaveRoute.A5 && riding;

        public bool Echo => rank >= 3 && (!paired || part == 1);
        public bool Trace => rank == 6 && Echo &&
            (route <= DojoWaveRoute.B5 || route is DojoWaveRoute.F2 or DojoWaveRoute.I2);
    }

    internal readonly struct DojoBladeSegment
    {
        public readonly Vector3 a, b;
        public readonly float width;
        public readonly bool shadow, visualOnly;
        public readonly DojoWavePhase phase;

        public DojoBladeSegment(Vector3 a, Vector3 b, float width, bool shadow,
            bool visualOnly, DojoWavePhase phase)
        {
            this.a = a;
            this.b = b;
            this.width = width;
            this.shadow = shadow;
            this.visualOnly = visualOnly || phase == DojoWavePhase.Warning;
            this.phase = phase;
        }

        public DojoBladeSegment Span(Vector3 from, Vector3 to) =>
            new(from,to,width,shadow,visualOnly,phase);

        public bool Touches(Vector3 point)
        {
            Vector3 along = b-a, delta = point-a;
            along.y = delta.y = 0;
            float t = Clamp01(Vector3.Dot(delta,along)/Max(.000001f,along.sqrMagnitude));
            float radius = width+.44f;
            return (delta-along*t).sqrMagnitude <= radius*radius;
        }
    }

    internal sealed class DojoWaveFrame
    {
        public readonly List<DojoBladeSegment> segments = new(48);
        readonly List<DojoBladeSegment> visible = new(48);
        DojoWavePhase phase;

        // A long chord may have two visible tips with a boulder in between.
        // Test below the smallest rock radius, refine each visibility change,
        // then submit the exact same unbroken spans to the mesh and hit tests.
        public List<DojoBladeSegment> VisibleFrom(CragBounds bounds,Vector3 source)
        {
            if (bounds==null) return segments;
            visible.Clear();
            foreach (var edge in segments)
            {
                Vector3 delta=edge.b-edge.a;
                delta.y=0;
                int steps=Max(1,CeilToInt(delta.magnitude/.45f));
                Vector3 prev=edge.a, start=prev;
                bool open=bounds.Clear(source,prev,0);
                for (int i=1;i<=steps;i++)
                {
                    Vector3 p=Vector3.Lerp(edge.a,edge.b,(float)i/steps);
                    bool clear=bounds.Clear(source,p,0);
                    if (clear!=open)
                    {
                        Vector3 near=open ? prev : p, far=open ? p : prev;
                        for(int j=0;j<6;j++)
                        {
                            Vector3 mid=(near+far)*.5f;
                            if (bounds.Clear(source,mid,0)) near=mid;
                            else far=mid;
                        }
                        if (open) visible.Add(edge.Span(start,near));
                        else start=near;
                        open=clear;
                    }
                    prev=p;
                }
                if (open) visible.Add(edge.Span(start,edge.b));
            }
            return visible;
        }

        float extraWidth;
        public void Reset(DojoWavePhase next,float expansion=1f)
        {
            extraWidth = expansion-1;
            segments.Clear();
            phase = next;
        }

        public void Line(Vector3 a, Vector3 b, float width=.13f, bool shadow=false, bool visualOnly=false) =>
            segments.Add(new DojoBladeSegment(a,b,width+Mathf.Min(width,.12f)*extraWidth,shadow,visualOnly,phase));
    }

    internal static partial class DojoWavePath
    {
        internal static void Sample(in DojoWaveSpec w, DojoWaveFrame f, float t, DojoWavePhase phase)
        {
            f.Reset(phase,w.expansion);
            t = Clamp01(t);
            if (w.area) ElementArea(w,f,t);
            else if (w.art.fused) ElementWave(w,f,t,phase);
            else if (w.route <= DojoWaveRoute.B5) Ground(w,f,t,phase);
            else Moving(w,f,t,phase);
        }
    }
}
