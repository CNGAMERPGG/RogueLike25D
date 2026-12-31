#if DEBUG || UNITY_EDITOR || MOONWELL_DOJO_STANDALONE
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Moonwell.Dojo3D
{
    public sealed partial class MoonDojo
    {
        internal List<(DojoStrike hit,float time,float y)> Trace;
        partial void ObserveStrike(DojoStrike strike) => Trace?.Add((strike,clock,Position.y));
    }

    internal sealed partial class DojoSmoke
    {
        void CheckMobileClips()
        {
            int count=0;
            void Validate(string id, string moveKey, string dominant, int rank)
            {
                var m=dojo.TestMotion(id);
                var source=dojo.TestMotion(dominant+rank);
                bool jump=id[0]=='J';
                bool valid=m.key==moveKey && m.dominant==dominant && m.rank==rank &&
                    m.motion==(jump?"jump":"dash") && m.cuts.Length==source.cuts.Length &&
                    m.join>=m.cuts[^1].b-.0001f && m.join<=m.duration;
                float last=-1;
                for(int i=0;i<m.cuts.Length;i++)
                {
                    var c=m.cuts[i];
                    valid &= c.hit>last && c.a<=c.hit && c.hit<=c.b && c.damage==source.cuts[i].damage;
                    last=c.hit;
                }
                int stride=m.samples.Length/m.frames, ascents=0;
                float distance=0, peak=0;
                bool flying=false;
                for(int j=0;j<m.frames;j++)
                {
                    float x=m.samples[j*stride], y=m.samples[j*stride+1];
                    if(y>.001f && !flying)ascents++;
                    flying=y>.001f;
                    peak=Mathf.Max(peak,y);
                    valid &= y>=-.001f && x>=distance-.001f;
                    distance=x;
                }
                if(jump)
                {
                    valid &= ascents==1 && !flying && peak<1.126f && m.landing>0 && m.landing<=m.join;
                    if(moveKey is "cleave" or "b5")valid &= Mathf.Abs(last-m.landing)<.001f;
                }
                else valid &= distance>0 && distance<2.76f && peak<.001f && m.Evading(.08f) && !m.Evading(.10f);
                if(!valid) throw new InvalidOperationException("Mobility trace invalid: "+id);
                count++;
            }

            foreach(string prefix in new[]{"J","F"})
            for(int rank=1;rank<=6;rank++)
            {
                foreach(var (code,key) in new[]{("H","slash"),("R","reverse"),("U","rise"),("D","cleave"),("P","thrust")})
                    Validate(prefix+code+rank,key,key,rank);
                foreach(var (pair,a,b) in new[]{("b1","slash","cleave"),("b2","reverse","cleave"),
                    ("b3","slash","rise"),("b4","reverse","thrust"),("b5","thrust","cleave")})
                    foreach(var main in new[]{a,b})
                        Validate(prefix+pair+char.ToUpperInvariant(main[0])+main.Substring(1)+rank,pair,main,rank);
            }
            Check(count==180,"all mobile clips preserve each hit, one trajectory, height/distance limits and planted joins");
        }

        // Observe damage events rather than post totals. A moving edge can
        // legitimately leave one post behind or contact several on a beat.
        IEnumerable MobileFollow(DojoSlot first, DojoSlot next, string expected, bool wall=false)
        {
            foreach(var wait in ResetPlayer())yield return wait;
            dojo.Loadout.left=new List<DojoSlot>{first,next};
            dojo.Trace.Clear();
            var m=dojo.TestMotion(expected);
            Press(button:MouseButton.Left,aimAt:wall?spawn+Quaternion.Euler(0,-45,0)*Vector3.forward*5:dojo.FirstTarget);
            yield return null;
            Check(dojo.Active==expected,expected+" starts on one press");
            float t=0,peak=0;
            while(dojo.Active==expected)
            {
                t=dojo.ActionTime;
                peak=Mathf.Max(peak,dojo.Position.y);
                yield return null;
            }
            // Waiting through a full recovery may expose a single idle frame.
            while(dojo.Active=="idle")yield return null;
            Press();
            float gate=DojoChain.Lead(m.key,dojo.TestMotion(next.Clip).key,next.rank)<0 ? m.duration : m.join;
            Check(dojo.Active==next.Clip && t>=gate-.11f && t<=gate+.01f && dojo.AirJumps==0,
                expected+" -> "+next.Clip+" at "+t.ToString("F3")+" (gate "+gate.ToString("F3")+")");
            var source=dojo.TestMotion(m.dominant+m.rank);
            var log=dojo.Trace;
            Check(log.Count==source.cuts.Length,expected+" preserves "+source.cuts.Length+" distinct cuts");
            for(int i=0;i<log.Count;i++)
            {
                var e=log[i];
                Check(e.hit.move==m && e.hit.index==i && e.hit.damage==source.cuts[i].damage &&
                    Mathf.Abs(e.time-m.cuts[i].hit)<.018f &&
                    (i==0 || e.time>log[i-1].time && Vector3.Distance(e.hit.origin,log[i-1].hit.ground)<.002f),
                    expected+" hit "+(i+1)+" uses its own timing, sweep and damage");
            }
            if(expected=="FR6")
                Check(Vector3.Dot(log[0].hit.facing,log[^1].hit.facing)<-.99f,
                    "the returning cut turns independently of the slide");
            if(expected=="JD6")
                Check(log[0].y>.05f && log[1].y<.01f && !log[0].hit.move.LandingSlam(0) &&
                    log[1].hit.move.LandingSlam(1),"airborne cut then exactly one slam");
            if(m.motion=="jump")Check(peak>.4f && peak<1.36f*first.JumpRank,expected+" leaves the floor");
            if(wall)Check((dojo.Position-spawn).magnitude<m.TravelAt(m.duration)*1.2f*first.DashRank-.5f,
                "wall clips travel without cancelling later beats");
            yield return null;
        }

        IEnumerable CheckMobility()
        {
            var d=dojo.Loadout;
            original=new DojoLoadout {left=d.left,right=d.right,space=d.space,shift=d.shift};
            if(dojo.Editing)foreach(var wait in Tap(Key.Tab))yield return wait;
            CheckMobileClips();
            dojo.Trace=new();
            foreach(var wait in SelectRecipe(5,0,2))yield return wait;
            foreach(var wait in MobileFollow(d.left[0],d.left[1],"FR6"))yield return wait;
            foreach(var wait in MobileFollow(new DojoSlot("FR",6),new DojoSlot("reverse"),"FR6"))yield return wait;
            foreach(var wait in SelectRecipe(5,1,2))yield return wait;
            foreach(var wait in MobileFollow(d.left[0],d.left[1],"JD6"))yield return wait;
            foreach(var wait in MobileFollow(new DojoSlot("FP",6,6),new DojoSlot("slash"),"FP6",true))yield return wait;
            foreach(var wait in MobileFollow(new DojoSlot("JP",6),new DojoSlot("rise"),"JP6"))yield return wait;
            foreach(var wait in MobileFollow(new DojoSlot("JR",6),new DojoSlot("slash"),"JR6"))yield return wait;
            foreach(var wait in SelectRecipe(6,2,2))yield return wait;
            foreach(var wait in MobileFollow(d.left[0],d.left[1],"Fb4Thrust3"))yield return wait;
            foreach(var wait in SelectRecipe(6,4,2))yield return wait;
            foreach(var wait in MobileFollow(d.left[0],d.left[1],"Jb2Cleave6"))yield return wait;
            foreach(var wait in SelectRecipe(6,5,2))yield return wait;
            foreach(var wait in MobileFollow(d.left[0],d.left[1],"Jb5Thrust6"))yield return wait;
            foreach(var wait in ResetPlayer())yield return wait;
            foreach(var wait in SelectRecipe(6,0))yield return wait;
            foreach(var wait in Combo(MouseButton.Left,"Fb1Slash6","charge","iaiWide1"))yield return wait;

            // Enter a flying combo from the opposite edge, preserving the
            // ascent and all four beats even though the windup is shorter.
            foreach(var wait in ResetPlayer())yield return wait;
            d.left=new List<DojoSlot>{new DojoSlot("slash"),new DojoSlot("JR",6),new DojoSlot("slash")};
            dojo.Trace.Clear();
            foreach(var wait in Combo(MouseButton.Left,"slash1","JR6","slash1"))yield return wait;
            Check(dojo.Trace.Count==6 && dojo.Trace[0].y==0 && dojo.Trace[1].y>.05f &&
                dojo.Trace[4].y>.05f && dojo.Trace[5].y==0,"ground to jump to ground preserves four airborne beats");

            d.space=new List<DojoSlot>{new DojoSlot("jump"),new DojoSlot("JR",6).Add("cleave")};
            foreach(var wait in KeyPair(Key.Space,"jump","b2Reverse6",.28f))yield return wait;
            Check(d.space[1].Clip=="Jb2Reverse6","airborne fallback leaves authored movement intact");
            dojo.Trace=null;
        }
    }
}
#endif
