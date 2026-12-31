#if DEBUG || UNITY_EDITOR || MOONWELL_DOJO_STANDALONE
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using R = Moonwell.Dojo3D.DojoWaveRoute;

namespace Moonwell.Dojo3D
{
    public sealed partial class MoonDojo
    {
        internal R TestWave => combat.LastRoute;
    }

    internal sealed partial class DojoSmoke
    {
        // -dojo3dWavesOnly. Exercise all 36 real animation families independently
        // of render frame rate, then replay representative presets via input.
        void WaveMatrix()
        {
            var rules = DojoWeaponRules.Default;
            var frame = new DojoWaveFrame();
            var seen = new HashSet<R>();
            int fallback = 0, samples = 0;
            void Sample(string clip, R route)
            {
                var m = dojo.TestMotion(clip);
                var key = rules.RouteFor(m.key,m.motion);
                if (key != route) throw new System.Exception(clip+" wave "+key+" expected "+route);
                if (route==R.Generic) fallback++;
                else seen.Add(key);
                var dir = Vector3.forward;
                for (int rank=1; rank<=6; rank++)
                {
                    var mods = DojoAffixes.Read(new DojoSlot("slash").Add("wave",rank));
                    var cast = new DojoWaveCast(Vector3.zero,dir);
                    var end = dir*m.TravelAt(m.join);
                    cast.Finish(end);
                    var s = new DojoStrike(m,6,m.cuts.Length-1,100,Vector3.zero,end,dir,mods,cast,2,end+dir);
                    var w = new DojoWaveSpec(s,key,rules.WaveFor(m.key));
                    if (w.Echo!=(rank>=3) || (w.Trace && rank!=6)) throw new System.Exception("tier "+clip);
                    int maxPhase = w.Trace ? 3 : w.Echo ? 2 : 0;
                    for (int phase=0; phase<=maxPhase; phase++)
                    for (int step=0; step<=20; step++)
                    {
                        DojoWavePath.Sample(w,frame,step*.05f,(DojoWavePhase)phase);
                        bool live=false;
                        foreach (var line in frame.segments)
                        {
                            if (!float.IsFinite(line.a.sqrMagnitude+line.b.sqrMagnitude) || !(line.width>0))
                                throw new System.Exception("invalid edge "+clip);
                            if (!line.visualOnly) live=true;
                        }
                        if (frame.segments.Count==0 || live==(phase==1))
                            throw new System.Exception($"wave {clip} x{rank}, phase {phase}, t {step}, active {live}");
                        samples++;
                    }
                }
            }
            string[] keys={"slash6","reverse6","rise6","cleave6","thrust6",
                "b1Slash6","b2Reverse6","b3Slash6","b4Thrust6","b5Cleave6"};
            string[] mobile={"H6","R6","U6","D6","P6"};
            R[] slide={R.F1,R.F2,R.Generic,R.Generic,R.F5};
            R[] jump={R.J1,R.Generic,R.Generic,R.J4,R.J5};
            for(int i=0;i<keys.Length;i++)
            {
                Sample(keys[i],R.A1+i);
                Sample("F"+(i<5 ? mobile[i] : keys[i]),i<5 ? slide[i] : R.Generic);
                Sample("J"+(i<5 ? mobile[i] : keys[i]),i<5 ? jump[i] : R.Generic);
            }
            Sample("iaiWide6",R.I1); Sample("iaiUp6",R.I2); Sample("iaiReturn6",R.I3);
            Sample("iaiTurn6",R.Generic); Sample("iaiAir6",R.Generic); Sample("iaiDive6",R.I6);
            Check(seen.Count==20 && fallback==16,$"20 unique + 16 fallback routes, six ranks, {samples} phase samples");
        }

        void WaveContacts()
        {
            var fixture=new GameObject("Wave checks");
            fixture.SetActive(false);
            try
            {
                using var targets=new DojoTargets(fixture.transform);
                using var fx=new DojoFX(fixture.transform);
                targets.SetCount(1);
                var sim=new DojoCombat(targets,fx);
                void Clear() { sim.Reset(); fx.Clear(); targets.Reset(); }
                void Advance(int ticks)
                {
                    for(int i=0;i<ticks;i++)
                    {
                        fx.Step(.01f);
                        sim.Step(.01f);
                    }
                }
                var fwd=Vector3.forward;
                foreach(var id in new[]{"slash6","reverse6","thrust3","cleave6","FR6","JD6","iaiUp6"})
                {
                    Clear();
                    var m=dojo.TestMotion(id);
                    var start=targets.Position(0)-fwd*(id=="cleave6" ? 5 : 4.5f);
                    bool travel=id=="FR6" || id=="iaiUp6";
                    var cast=new DojoWaveCast(start,fwd);
                    var mods=DojoAffixes.Read(new DojoSlot("slash").Add("wave",6));
                    for(int i=0;i<m.cuts.Length;i++)
                    {
                        sim.Strike(new DojoStrike(m,m.rank,i,100,start,start,fwd,mods,cast));
                        int count=travel ? 0 : i==m.cuts.Length-1 || id=="slash6" || id=="reverse6" ? 1 : 0;
                        if(sim.WavesCast!=count) throw new System.Exception("wrong emission beat "+id);
                    }
                    cast.Finish(travel ? start+fwd*(id=="FR6"?9:4.5f) : start);
                    int melee=targets.Hits;
                    Advance(260);
                    Check(sim.WavesCast==1 && targets.Hits==melee+1 && sim.ActiveWaves==0,
                        $"{id} releases one wave, one damage through return and convergence, hits={targets.Hits} melee={melee}");
                }

                Clear();
                var from=targets.Position(0)-fwd*5;
                var slot=new DojoSlot("thrust",3).Add("wave",3).Add("multi",2).Add("delay");
                var thrust=dojo.TestMotion(slot.Clip);
                var snap=new DojoWaveCast(from,fwd);
                for(int i=0;i<thrust.cuts.Length;i++)
                    sim.Strike(new DojoStrike(thrust,3,i,100,from,from,fwd,DojoAffixes.Read(slot),snap));
                Advance(10);
                Check(sim.WavesCast==0 && targets.Hits==0,"delayed point retains the original strike snapshot");
                Advance(230);
                Check(sim.WavesCast==1 && targets.Hits==3,"one late piercing blade with two secondary taps");
                Clear();
                Vector3 p=FossilRim.Post(0);
                targets.Boundary=new CragBounds(new[]{new Vector3(-40,0,-40),new Vector3(40,0,-40),
                    new Vector3(40,0,40),new Vector3(-40,0,40)},new[]{p-2*fwd},new[]{.7f});
                from=p-fwd*5;
                var chord=new DojoWaveFrame();
                chord.Reset(DojoWavePhase.Main);
                chord.Line(p-3*Vector3.right,p+3*Vector3.right);
                var spans=chord.VisibleFrom(targets.Boundary,from);
                Check(spans.Count==2 && !spans[0].Touches(p) && !spans[1].Touches(p),
                    "occluded centre of one long visible chord leaves two disjoint edges");
                sim.Strike(new DojoStrike(dojo.TestMotion("slash1"),1,0,100,from,from,fwd,
                    DojoAffixes.Read(new DojoSlot("slash").Add("wave",6).Add("expand",6))));
                Advance(245);
                Check(sim.WavesCast==1 && targets.Hits==0,"rock occludes main, return and trace");
            }
            finally { Destroy(fixture); }
        }

        IEnumerable CheckWaves()
        {
            var d=dojo.Loadout;
            original=new DojoLoadout {left=d.left,right=d.right,space=d.space,shift=d.shift};
            if (dojo.Editing) foreach(var wait in Tap(Key.Tab)) yield return wait;
            WaveMatrix();
            WaveContacts();
            int page=0;
            foreach (var (index,turns,tier,clip,route) in new[] {
                (0,0,2,"FR6",R.F2),(1,0,1,"JD6",R.J4),(2,0,2,"iaiUp3",R.I2),
                (4,1,0,"thrust3",R.A5),(3,1,1,"b4Thrust3",R.B4),
                (1,1,2,"iaiReturn3",R.I3),(2,0,0,"iaiDive3",R.I6) })
            {
                foreach(var wait in ResetPlayer()) yield return wait;
                foreach(var wait in Tap(Key.Tab)) yield return wait;
                foreach(var rect in new[]{DojoPanel.TabRect(0),DojoPanel.Presets,DojoPanel.GroupRect(1)})
                    foreach(var wait in Gesture(rect.center,rect.center)) yield return wait;
                for(int j=0;j<turns;j++)
                {
                    page++;
                    var next=DojoPanel.WavePageRect(true).center;
                    foreach(var wait in Gesture(next,next)) yield return wait;
                }
                foreach(var rect in new[]{DojoPanel.WaveRankRect(tier),DojoPanel.RecipeRect(index)})
                    foreach(var wait in Gesture(rect.center,rect.center)) yield return wait;
                foreach(var wait in Tap(Key.Tab)) yield return wait;
                int rank=new[]{1,3,6}[tier];
                Check(DojoAffixes.Read(d.left[^1]).wave==rank,$"wave preset page {page+1} sample {index+1} x{rank}");
                Press(route==R.I3?Key.D:Key.None,MouseButton.Left);
                yield return null;
                Press(button:MouseButton.Left);
                if (d.left.Count>1) while(dojo.Active==d.left[0].Clip) yield return null;
                Check(dojo.Active==clip,"live clip "+clip);
                Press();
                float deadline=Time.time+4;
                while((dojo.Active==clip || dojo.WavesCast==0) && Time.time<deadline) yield return null;
                Check(dojo.WavesCast==1 && dojo.TestWave==route,"live wave "+route);
                if (route is R.F2 or R.J4 or R.I2) CheckEffect("wave-"+route);
            }
            foreach(var wait in ResetPlayer()) yield return wait;
            d.left=new List<DojoSlot>{new DojoSlot("thrust").Add("wave",6).Add("frost")};
            foreach(var wait in Tap(Key.G)) yield return wait;
            float hp=dojo.Opponent.HP;
            float dist=Vector3.Distance(dojo.Position,dojo.FirstTarget);
            Press(button:MouseButton.Left);
            yield return null;
            Press();
            float until=Time.time+1.6f;
            while(dojo.Hits==0 && Time.time<until) yield return null;
            Check(dojo.Fighting && dojo.Opponent.HP<hp && dist>3 && dojo.WavesCast==1,
                $"sentry takes frost wave, distance={dist:F2}, hp={hp}->{dojo.Opponent.HP}");
            foreach(var wait in Tap(Key.G)) yield return wait;
            foreach(var wait in ResetPlayer()) yield return wait;
        }
    }
}
#endif
