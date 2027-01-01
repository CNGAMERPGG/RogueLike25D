#if DEBUG || UNITY_EDITOR || MOONWELL_DOJO_STANDALONE
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using E = Moonwell.Dojo3D.DojoElement;

namespace Moonwell.Dojo3D
{
    internal sealed partial class DojoSmoke
    {
        IEnumerable CheckVisualTiers()
        {
            var fire=new DojoInfusion(0).With(E.Fire);
            var elements=new[]{"fire","frost","thunder","wind"};
            Check(fire.VisualTier(2)==1 && fire.VisualTier(3)==2 && fire.VisualTier(5)==2 &&
                  fire.VisualTier(6)==3, "action thresholds");
            var stack=fire.With(E.Wind,6).With(E.Thunder,6);
            Check(stack.Dominant==E.Wind && stack.At(0)==E.Fire && stack.VisualTier(1)==3,
                "strongest first tie preserves reaction order");
            var probe=new DojoSpellCast{lead=true,tier=3,fused=true};
            Check(!probe.Manifest,"uninfused fusion has no spirit");
            probe.mods.infusion=fire;
            probe.fused=false;
            Check(!probe.Manifest,"single element needs fusion or reaction");
            probe.mods.infusion=stack;
            Check(probe.Manifest,"high mixed infusion qualifies");
            probe.repeat=true;
            Check(!probe.Manifest,"repeats cannot manifest");

            var loadout=dojo.Loadout;
            foreach(string id in elements)
            foreach(int rank in new[]{1,3,6})
            {
                foreach(var t in ResetPlayer())yield return t;
                loadout.left=new(){new DojoSlot("slash",rank).Add(id).Add("wave")};
                Press(button:MouseButton.Left); yield return null; Press();
                float limit=Time.time+2.4f;
                while(dojo.WavesCast==0 && Time.time<limit) yield return null;
                Check(dojo.WavesCast>0 && dojo.SpiritCount==0, $"warrior {id} x{rank} blade only");
                CheckEffect($"Katana-{id}-{rank}");
            }
            foreach(var t in Tap(Key.Escape)) yield return t;
            var swap=DojoPanel.PauseButton(2).center;
            foreach(var t in Gesture(swap,swap)) yield return t;
            foreach(var t in Tap(Key.Escape)) yield return t;
            var mage=dojo.Loadout;
            Check(mage.Profile.Wand,"wand equipped");
            foreach(string id in elements)
            foreach(int rank in new[]{1,3,6})
            {
                foreach(var t in ResetPlayer())yield return t;
                Check(dojo.SpiritCount==0,"reset clears spirits");
                var slot=new DojoSlot("cleave",rank).Add(id);
                if(rank==6) slot=slot.Add("thrust").Add("echo").Add("multi",3);
                mage.left=new(){slot.WithProfile(mage.Profile)};
                Press(button:MouseButton.Left); yield return null; Press();
                float limit=Time.time+2;
                while(dojo.SpellCount==0 && Time.time<limit) yield return null;
                Check(dojo.SpellCount>0 && dojo.SpiritCount==(rank==6?1:0),$"mage {id} x{rank} release");
                float end=Time.time+.264f;
                while(Time.time<end) yield return null;
                CheckEffect($"Wand-{id}-{rank}");
                if(rank!=6) continue;
                Check(dojo.LatestSpirit==DojoTerms.ElementOf(id),"correct elemental form");
                end=Time.time+.34f;
                while(Time.time<end) yield return null;
                Check(dojo.SpiritCount==1,"satellites and delayed echo cannot duplicate a spirit");
                end=Time.time+.25f;
                while(Time.time<end) yield return null;
                Check(dojo.SpiritCount==0,"spirit lifetime is independent of echo");
            }
            foreach(var t in ResetPlayer())yield return t;
            mage.left=new(){new DojoSlot("cleave").Add("frost").Add("thunder",6).WithProfile(mage.Profile)};
            Press(button:MouseButton.Left);yield return null;Press();
            float until=Time.time+1.5f;
            while(dojo.Convergences==0 && Time.time<until)yield return null;
            Check(dojo.LatestSpirit==E.Thunder && dojo.SpiritCount==1 && dojo.Convergences==1,
                "mixed element cast keeps one spirit and one convergence");
        }
    }
}
#endif
