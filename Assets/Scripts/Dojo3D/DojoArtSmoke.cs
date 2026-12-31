#if DEBUG || UNITY_EDITOR || MOONWELL_DOJO_STANDALONE
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using A = Moonwell.Dojo3D.DojoArt;
using E = Moonwell.Dojo3D.DojoElement;

namespace Moonwell.Dojo3D
{
    public sealed partial class MoonDojo
    {
        internal int TestFusions => combat.Fusions;
        internal int TestAreas => combat.FormAreas;
        internal DojoArtSpec TestArt => art;
    }

    internal sealed partial class DojoSmoke
    {
        static string ArtClip(DojoPanel.ArtSample sample) => sample.art switch
        {
            A.Flash=>"iaiWide3", A.Wedge=>"iaiUp3", _=>sample.bar[^1].Clip
        };

        void CheckArtMatrix()
        {
            var root=new GameObject("Element pose checks");
            root.SetActive(false);
            var frame=new DojoWaveFrame();
            var rules=DojoWeaponRules.Default;
            var seen=new HashSet<A>();
            var mixed=new HashSet<A>();
            int frames=0;
            try
            {
                using var rig=new DojoActor(root.transform);
                foreach(var page in DojoPanel.samples)
                foreach(var sample in page)
                {
                    var m=rig[ArtClip(sample)];
                    var slot=sample.bar[^1];
                    var mods=DojoAffixes.Read(slot);
                    var spec=rules.ArtFor(m,mods);
                    if (spec.art!=sample.art || spec.fused!=sample.fusion)
                        throw new System.Exception("incorrect art binding "+sample.label+" "+m.id);
                    if (sample.fusion) mixed.Add(spec.art);
                    else seen.Add(spec.art);
                    var single=mods;
                    single.infusion=new DojoInfusion().With(spec.element);
                    if(rules.ArtFor(m,single).art!=A.None) throw new System.Exception("rank one "+sample.label);
                    float displacement=0;
                    for(int i=0;i<=32;i++)
                    {
                        float time=m.join*i/32;
                        var travel=rig.Sample(m,time,1);
                        var tip=rig.Tip;
                        var moved=rig.Sample(m,time,1,spec.art);
                        float dist=Vector3.Distance(tip,rig.Tip);
                        if(travel!=moved || !float.IsFinite(dist) || ((i==0 || i==32) && dist>.001f))
                            throw new System.Exception("root or join displacement "+sample.label+" "+i+" "+dist);
                        displacement=Mathf.Max(dist,displacement);
                    }
                    if(displacement<.12f) throw new System.Exception("missing blade gesture "+sample.label);
                    if(sample.fusion)
                    {
                        var follow=rig["slash1"];
                        rig.Sample(m,m.join-.018f,1,spec.art);
                        var exit=rig.Tip;
                        rig.Capture();
                        rig.Sample(follow,.05f,0,A.Ember);
                        if(Vector3.Distance(exit,rig.Tip)>.001f) throw new System.Exception("splice "+sample.label);
                    }
                    foreach(int rank in new[]{1,3,6})
                    {
                        var fwd=Vector3.forward;
                        var cast=new DojoWaveCast(Vector3.zero,fwd);
                        cast.Finish(fwd*3);
                        var payload=mods;
                        if(sample.fusion) payload.wave=rank;
                        var strike=new DojoStrike(m,m.rank,m.cuts.Length-1,50,Vector3.zero,cast.end,fwd,payload,cast);
                        var w=new DojoWaveSpec(strike,rules.RouteFor(m.key,m.motion),rules.WaveFor(m.key),!sample.fusion);
                        int end=w.Trace ? 3 : w.Echo ? 2 : 0;
                        for(int phase=0;phase<=end;phase++)
                        for(int j=0;j<=48;j++)
                        {
                            DojoWavePath.Sample(w,frame,j/48f,(DojoWavePhase)phase);
                            bool active=false;
                            foreach(var line in frame.segments)
                            {
                                if(!float.IsFinite(line.a.sqrMagnitude+line.b.sqrMagnitude) || !(line.width>0))
                                    throw new System.Exception("invalid segment "+sample.label);
                                if(!line.visualOnly) active=true;
                            }
                            if(frame.segments.Count==0 || active==(phase==1))
                                throw new System.Exception($"missing path {sample.label} {phase} {j}");
                            frames++;
                        }
                    }
                }
                Check(seen.Count==16 && mixed.Count==8,$"16 skeleton gestures, 8 replacements, {frames} area and wave samples");
                using var targets=new DojoTargets(root.transform);
                using var effects=new DojoFX(root.transform);
                targets.SetCount(1);
                var sim=new DojoCombat(targets,effects);
                var post=targets.Position(0);
                foreach(bool fused in new[]{false,true})
                {
                    sim.Reset(); targets.Reset(); effects.Clear();
                    var slot=new DojoSlot("JD",6).Add("frost",3).Add("thunder",2);
                    if(fused) slot=slot.Add("wave",6);
                    var m=rig[slot.Clip];
                    var mods=DojoAffixes.Read(slot);
                    var cast=new DojoWaveCast(post,Vector3.forward);
                    cast.Finish(post);
                    var strike=new DojoStrike(m,6,1,100,post,post,Vector3.forward,mods,cast,0,post);
                    sim.Strike(strike);
                    for(int i=0;i<230;i++) { effects.Step(.01f); sim.Step(.01f); }
                    Check(strike.art.art==A.Cross && sim.Reactions==1 && sim.LastReaction==(E.Thunder|E.Frost)
                        && sim.Fusions==(fused?1:0) && sim.FormAreas==(fused?0:1) && sim.ActiveWaves==0,
                        "ice first, thunder gesture, one shatter, no recursive field, fused="+fused);
                }
            }
            finally { Destroy(root); }
        }

        IEnumerable CheckArts()
        {
            var d=dojo.Loadout;
            original=new DojoLoadout { left=d.left,right=d.right,space=d.space,shift=d.shift };
            if(dojo.Editing) foreach(var wait in Tap(Key.Tab)) yield return wait;
            CheckArtMatrix();
            dojo.Trace=new();
            for(int page=0;page<4;page++)
            for(int i=0;i<6;i++)
            {
                foreach(var wait in ResetPlayer()) yield return wait;
                foreach(var wait in Tap(Key.Tab)) yield return wait;
                var sample=DojoPanel.samples[page][i];
                foreach(var rect in new[]{DojoPanel.TabRect(0),DojoPanel.Presets,DojoPanel.ArtTab(page),DojoPanel.RecipeRect(i)})
                    foreach(var wait in Gesture(rect.center,rect.center)) yield return wait;
                foreach(var wait in Tap(Key.Tab)) yield return wait;
                var m=dojo.TestMotion(ArtClip(sample));
                string next=m.key switch
                {
                    "slash" or "iaiWide"=>"reverse", "rise" or "iaiUp" or "b3"=>"cleave",
                    "cleave" or "b1"=>"charge", _=>"slash"
                };
                var follow=new DojoSlot(next);
                d.left.Add(follow);
                dojo.Trace.Clear();
                Press(button:MouseButton.Left);
                yield return null;
                float deadline=Time.time+4;
                if (sample.bar.Length==2) while(dojo.Active=="charge" && Time.time<deadline) yield return null;
                Check(dojo.Active==m.id && dojo.TestArt.art==sample.art && dojo.TestArt.fused==sample.fusion,
                    sample.label+" preset, "+m.id);
                bool pixels=false, edge=false;
                while((dojo.Active==m.id || dojo.Active=="idle") && Time.time<deadline)
                {
                    edge |= dojo.TestEdges>0;
                    if(!pixels && dojo.TestAreas+dojo.TestFusions>0)
                    {
                        CheckEffect("art-"+page+"-"+i);
                        pixels=true;
                    }
                    yield return null;
                }
                Press();
                if(!pixels) { yield return null; CheckEffect("art-"+page+"-"+i); }
                Check(edge && dojo.Active==follow.Clip && dojo.Trace.Count==m.cuts.Length &&
                    dojo.TestAreas==(sample.fusion?0:1) && dojo.TestFusions==(sample.fusion?1:0)
                    && dojo.WavesCast==dojo.TestFusions,
                    $"{sample.art} finishes {dojo.Trace.Count}/{m.cuts.Length} beats, edge={edge}, areas={dojo.TestAreas}, waves={dojo.WavesCast}, joins {follow.Clip}");
            }
            dojo.Trace=null;
            foreach(var wait in ResetPlayer()) yield return wait;
        }
    }
}
#endif
