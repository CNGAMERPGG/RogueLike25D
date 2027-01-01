using UnityEngine;
using static UnityEngine.Mathf;

namespace Moonwell.Dojo3D
{
    internal sealed partial class DojoCombat
    {
        struct Wave
        {
            public DojoStrike strike;
            public DojoWaveRoute route;
            public DojoWaveSpec spec;
            public float time, duration;
            public DojoWavePhase phase;
            public bool area;
        }

        readonly DojoWaveFrame frame = new();
        internal int FormAreas { get; private set; }
        internal int Fusions { get; private set; }
        internal int ActiveWaves => waves.Count;
        internal DojoWaveRoute LastRoute { get; private set; }

        void Launch(DojoStrike strike, int melee)
        {
            var rules = strike.mods.profile ?? DojoWeaponRules.Default;
            var cast = strike.cast;
            cast.melee |= melee;
            var route = rules.RouteFor(strike.move.key,strike.move.motion);
            int last = (strike.move.cuts?.Length ?? 1)-1;
            if (strike.index==last && strike.art.art!=DojoArt.None && !strike.art.fused)
            {
                var area=new Wave { strike=strike, route=route, area=true };
                Prepare(ref area);
                waves.Add(area);
            }
            if (strike.mods.wave==0) return;
            bool both = route is DojoWaveRoute.A1 or DojoWaveRoute.A2;
            if (strike.index < last && !(both && strike.index == 0)) return;

            var wave = new Wave { strike = strike, route = route };
            Prepare(ref wave);
            waves.Add(wave);
        }

        bool Prepare(ref Wave wave)
        {
            var s = wave.strike;
            if (!s.cast.finished && (DojoWaveSpec.FollowsTravel(wave.route,s.actionRank==6) ||
                wave.area && s.art.art==DojoArt.Fan)) return false;
            var profile = s.mods.profile ?? DojoWeaponRules.Default;
            wave.spec = new DojoWaveSpec(s,wave.route,profile.WaveFor(s.move.key),wave.area);
            if (wave.area)
            {
                wave.duration=s.art.art switch
                {
                    DojoArt.Wire or DojoArt.Flash or DojoArt.Bolt => .26f,
                    DojoArt.Wake or DojoArt.Seam or DojoArt.Wedge => .55f,
                    _ => .41f
                };
                FormAreas++;
                return true;
            }
            wave.duration = wave.spec.route switch
            {
                DojoWaveRoute.A4 or DojoWaveRoute.B5 => .39f,
                DojoWaveRoute.F2 or DojoWaveRoute.I2 or DojoWaveRoute.I3 => Max(.32f,(wave.spec.ground-wave.spec.origin).magnitude/22),
                DojoWaveRoute.I1 or DojoWaveRoute.I6 => .38f,
                DojoWaveRoute.F5 => Max(.34f,(wave.spec.ground-wave.spec.origin).magnitude/21),
                DojoWaveRoute.A5 => wave.spec.riding ? .34f : wave.spec.distance/21,
                _ => wave.spec.distance/15
            };
            if (!s.cast.launched)
            {
                s.cast.launched = true;
                if (s.art.fused) Fusions++;
                LastRoute = wave.route;
                WavesCast++;
            }
            return true;
        }

        static bool NextPhase(ref Wave w)
        {
            w.time = 0;
            switch (w.phase)
            {
                case DojoWavePhase.Main when w.spec.Echo:
                    w.phase = DojoWavePhase.Warning;
                    w.duration = .155f;
                    return true;
                case DojoWavePhase.Warning:
                    w.phase = DojoWavePhase.Return;
                    w.duration = Max(.34f,w.spec.distance/22);
                    return true;
                case DojoWavePhase.Return when w.spec.Trace:
                    w.phase = DojoWavePhase.Trace;
                    w.duration = .24f;
                    return true;
                default: return false;
            }
        }

        void StepWaves(float dt)
        {
            for (int i=waves.Count-1; i>=0; --i)
            {
                var wave = waves[i];
                if (wave.duration == 0 && !Prepare(ref wave)) continue;
                // Evaluate both ends of every phase. The narrowest fast-moving
                // edge is sampled between ticks too, without drawing a second blade.
                float left = dt;
                bool done = false;
                while (left > 0)
                {
                    float delta = Min(left,wave.duration-wave.time);
                    float t = wave.time/wave.duration;
                    wave.time += delta;
                    left -= delta;
                    if (t == 0 && wave.phase!=DojoWavePhase.Warning) SampleWave(wave,0,false);
                    if (delta > .006f && wave.phase is DojoWavePhase.Main or DojoWavePhase.Return)
                        SampleWave(wave,t+.5f*delta/wave.duration,false);
                    SampleWave(wave,wave.time/wave.duration,true);
                    if (wave.time < wave.duration) break;
                    if (!NextPhase(ref wave)) { done = true; break; }
                }
                if (done) waves.RemoveAt(i);
                else waves[i] = wave;
            }
        }

        void SampleWave(in Wave wave, float t, bool draw)
        {
            DojoWavePath.Sample(wave.spec,frame,t,wave.phase);
            var s = wave.strike;
            Vector3 source = wave.spec.ground;
            int tier=s.mods.infusion.VisualTier(wave.area ? s.actionRank : Max(s.actionRank,s.mods.wave));
            foreach (var line in frame.VisibleFrom(targets.Boundary,source))
            {
                if (draw) fx.WaveSegment(line,wave.area ? s.art.element : s.mods.infusion.Mask,t,tier);
                if (line.visualOnly) continue;
                for (int i=0; i<targets.Count; i++)
                {
                    int bit = 1<<i;
                    if ((s.cast.touched & bit)!=0 || !targets.CanHit(i)) continue;
                    // A local extension reaches missed targets, never a second
                    // damage instance on top of the same physical cut.
                    if (wave.area && (s.cast.melee & bit)!=0) continue;
                    Vector3 pos = targets.Position(i);
                    if (!line.Touches(pos) || !targets.Clear(source,pos)) continue;
                    s.cast.touched |= bit;
                    int damage = Max(1,RoundToInt(s.damage*(.46f+.12f*(wave.area ? 1 : s.mods.wave))));
                    // Melee and wave can both hurt a close target. One crossing,
                    // return, trace or follow-up can never proc the wave twice.
                    if ((s.cast.melee & bit)==0) Contact(i,s,damage,true);
                    else targets.Hit(i,damage,s.facing,0,0,false,s.mods.infusion.Mask,secondary:true);
                    Impact = true;
                }
            }
        }
    }
}
