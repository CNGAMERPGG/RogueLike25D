#if DEBUG || UNITY_EDITOR || MOONWELL_DOJO_STANDALONE
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem.LowLevel;

namespace Moonwell.Dojo3D
{
    public sealed partial class MoonDojo
    {
        internal int TestEdges => fx.VisibleCuts;
    }

    internal sealed partial class DojoSmoke
    {
        IEnumerable CheckRecovery()
        {
            dojo.Trace=new();
            var low=new DojoSlot("reverse").Add("cleave");
            var high=new DojoSlot("slash").Add("rise");
            foreach(var first in new[]{low,high})
            {
                var second=first==low ? high : low;
                foreach(var w in ResetPlayer()) yield return w;
                dojo.Loadout.left=new List<DojoSlot>{first,second};
                dojo.Trace.Clear();
                Press(button:MouseButton.Left);
                yield return null;
                var m=dojo.TestMotion(first.Clip);
                float elapsed=0,exit=0,last=-1;
                while(dojo.Active==m.id && elapsed<3)
                {
                    exit=dojo.ActionTime;
                    if(dojo.Trace.Count==m.cuts.Length && last<0) last=elapsed;
                    yield return null;
                    elapsed+=Time.deltaTime;
                }
                Press();
                Check(dojo.Active==second.Clip && last>=0 && exit<m.duration && exit<=m.join+.055f,
                    $"{m.id} joins {second.Clip} directly at {exit:F3}s, window {m.join:F3}s, end {m.duration:F3}s");
                while(dojo.Trace.Count<=m.cuts.Length && elapsed<3)
                {
                    yield return null;
                    elapsed+=Time.deltaTime;
                }
                Check(dojo.Trace.Count>m.cuts.Length && dojo.Trace[m.cuts.Length].hit.move.id==second.Clip,
                    $"{m.id} to {second.Clip} strike gap {elapsed-last:F3}s");
            }

            float normal=0;
            foreach(string action in new[]{"slash","reverse","rise"})
            {
                foreach(var w in ResetPlayer()) yield return w;
                dojo.Trace.Clear();
                dojo.Loadout.left=new List<DojoSlot>{new DojoSlot("charge"),new DojoSlot(action)};
                Press(button:MouseButton.Left);
                yield return null;
                float elapsed=0, neutral=0;
                while(dojo.Trace.Count==0 && elapsed<3)
                {
                    if(dojo.Active=="idle") neutral+=Time.deltaTime;
                    if(dojo.Active!="charge") Press(); // release during recovery, input must survive
                    yield return null;
                    elapsed+=Time.deltaTime;
                }
                Press();
                if(action=="slash") normal=elapsed;
                string expected=action=="slash" ? "slash1" : action=="reverse" ? "iaiWide1" : "iaiUp1";
                Check(dojo.Trace.Count==1 && dojo.Active==expected &&
                    (action=="slash" ? neutral>=.23f : neutral==0 && elapsed<normal),
                    $"charge to {expected} first strike {elapsed:F3}s, ready {neutral:F3}s, hits {dojo.Hits}");
            }
            dojo.Trace=null;
            var m1=dojo.TestMotion("slash1");
            var rules=DojoWeaponRules.Default;
            var frame=new DojoWaveFrame();
            float baseline=0;
            foreach(int rank in new[]{0,1,3,6})
            {
                var slot=new DojoSlot("slash").Add("wave");
                if(rank>0) slot=slot.Add("expand",rank);
                var hit=new DojoStrike(m1,1,0,100,Vector3.zero,Vector3.zero,Vector3.forward,DojoAffixes.Read(slot));
                var spec=new DojoWaveSpec(hit,rules.RouteFor(m1.key,m1.motion),rules.WaveFor(m1.key));
                DojoWavePath.Sample(spec,frame,.5f,DojoWavePhase.Main);
                float half=0;
                foreach(var seg in frame.segments)
                    if(!seg.visualOnly) half=Mathf.Max(half,Mathf.Abs(seg.a.x),Mathf.Abs(seg.b.x));
                if(rank==0) baseline=half;
                Check(half>0 && Mathf.Abs(half/baseline-hit.mods.infusion.Scale)<.02f &&
                    hit.InArc(Vector3.forward*(hit.Reach+.42f)) && !hit.InArc(Vector3.forward*(hit.Reach+.47f)),
                    $"expand x{rank} slash reach {hit.Reach:F2} wave span {half*2:F2}");
            }
        }
    }
}
#endif
