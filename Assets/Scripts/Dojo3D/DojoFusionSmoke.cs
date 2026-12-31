#if DEBUG || UNITY_EDITOR || MOONWELL_DOJO_STANDALONE
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Moonwell.Dojo3D
{
    public sealed partial class MoonDojo
    {
        internal DojoActor.Move TestMotion(string id) => actor[id];
        internal Vector3 TestFacing => facing;
    }

    internal sealed partial class DojoSmoke
    {
        // A separate real-time pass keeps the original smoke suite within its 55 s limit.
        IEnumerable CheckFusions()
        {
            var d = dojo.Loadout;
            original = new DojoLoadout { left=d.left, right=d.right, space=d.space, shift=d.shift };
            if (dojo.Editing)
                foreach (var wait in Tap(Key.Tab)) yield return wait;

            foreach (var (pair, a, b) in new[] {
                ("b1","slash","cleave"), ("b2","reverse","cleave"), ("b3","slash","rise"),
                ("b4","reverse","thrust"), ("b5","thrust","cleave") })
            {
                foreach (string main in new[] {a,b})
                for (int r=1; r<=6; ++r)
                {
                    var x = dojo.TestMotion(pair+char.ToUpperInvariant(main[0])+main.Substring(1)+r);
                    var single = dojo.TestMotion(main+r);
                    Check(x.key==pair && x.dominant==main && x.cuts.Length==single.cuts.Length &&
                        x.cuts[^1].hit<=x.join && x.join<=x.duration &&
                        System.Array.TrueForAll(x.cuts,c=>c.hit>=c.a && c.hit<=c.b && c.damage>0),
                        x.id+" inherits its dominant rhythm and finishes before the join");
                }
                var ab = new DojoSlot(a).Add(b);
                Check(ab.Clip==new DojoSlot(b).Add(a).Clip && !DojoPanel.Summary(ab).Contains("缺失"),
                    pair+" commutes and names both source rows");
                foreach (var wait in ResetPlayer()) yield return wait;
                d.left=new List<DojoSlot>{ab};
                foreach (var wait in Combo(MouseButton.Left,ab.Clip)) yield return wait;
                Check(dojo.Hits==1,pair+" one input, one path, one contact");
            }

            // The corner of an L-shaped slide is the start of the cut.
            var turn = new DojoStrike(dojo.TestMotion("iaiTurn3"),3,0,1,new Vector3(3,0,0),
                new Vector3(3,0,4),Vector3.forward,default);
            Check(turn.InArc(new Vector3(3,0,2)) && !turn.InArc(new Vector3(1,0,2)) &&
                !turn.InArc(Vector3.zero),"turn hits only the release lane");
            var hook = dojo.TestMotion("b4Thrust6");
            bool Hook(int i) => new DojoStrike(hook,6,i,1,Vector3.zero,Vector3.zero,Vector3.forward,default)
                .InArc(new Vector3(1.3f,0,1.2f));
            Check(!Hook(0) && Hook(4),"hook opens outward on its final beat");
            foreach (var wait in ResetPlayer()) yield return wait;
            d.left=new List<DojoSlot>{new DojoSlot("slash"),new DojoSlot("cleave")};
            foreach (var wait in Combo(MouseButton.Left,"slash1","cleave1")) yield return wait;
            Check(dojo.Hits==2,"split actions retain two separate contacts");

            // Exercise the actual preset buttons and complete the first fused chain.
            foreach (var wait in SelectRecipe(3,0)) yield return wait;
            foreach (var wait in ResetPlayer()) yield return wait;
            foreach (var wait in Combo(MouseButton.Left,"b1Slash1","charge","iaiWide1")) yield return wait;
            foreach (var wait in ResetPlayer()) yield return wait;
            d.left=new List<DojoSlot>{new DojoSlot("cleave").Add("slash"),new DojoSlot("charge"),new DojoSlot("rise",3)};
            foreach (var wait in Combo(MouseButton.Left,"b1Slash1","charge","iaiUp3")) yield return wait;
            foreach (var wait in ResetPlayer()) yield return wait;
            d.left=new List<DojoSlot>{new DojoSlot("charge"),new DojoSlot("reverse").Add("cleave"),new DojoSlot("rise")};
            foreach (var wait in Combo(MouseButton.Left,"charge","b2Reverse1","rise1")) yield return wait;
            foreach (var wait in ResetPlayer()) yield return wait;
            d.left=new List<DojoSlot>{new DojoSlot("slash").Add("charge"),new DojoSlot("reverse"),new DojoSlot("slash")};
            foreach (var wait in Combo(MouseButton.Left,"slash1","reverse1","slash1")) yield return wait;

            // A fully seated charge must be discarded if the incoming hit interrupts it.
            foreach (var wait in ResetPlayer()) yield return wait;
            d.left=new List<DojoSlot>{new DojoSlot("charge",6)};
            d.right=new List<DojoSlot>{new DojoSlot("reverse")};
            Press(Key.F,MouseButton.Left);
            yield return null;
            Press();
            while(dojo.Active=="charge") yield return null;
            Check(dojo.Active=="miss","interruption cancels the completed sheath");
            while(dojo.Active=="miss") yield return null;
            foreach(var wait in Combo(MouseButton.Right,"reverse1")) yield return wait;

            string[] draws={"iaiWide1","iaiReturn3","iaiAir1","iaiUp1","iaiTurn6","iaiDive3"};
            for (int i=0;i<draws.Length;i++)
            {
                foreach (var wait in SelectRecipe(4,i)) yield return wait;
                foreach (var wait in ResetPlayer()) yield return wait;
                bool slide=i==1 || i==4;
                Vector3 target=spawn+Vector3.forward*4;
                Press(slide?Key.D:Key.None,MouseButton.Left,target);
                yield return null;
                Press(button:MouseButton.Left,aimAt:target);
                string prep=d.left[0].Clip;
                Check(dojo.Active==prep,draws[i]+" needs explicit preparation "+prep);
                while(dojo.Active==prep) yield return null;
                Check(dojo.Active==draws[i],"release "+draws[i]);
                var start=dojo.Position;
                if(i==1) Check(dojo.TestFacing.x<-.95f,"cut faces back along the slide");
                if(i==4) Check(dojo.TestFacing.z>.7f,"slide can turn into a new aim");
                if(i==2 || i==5) Check(start.y>.25f,"release starts off the ground");
                while(dojo.Active==draws[i]) yield return null;
                Press();
                Check(dojo.Active==(i<2?"slash1":"cleave1"),"joins the next configured cut from "+draws[i]);
                if(i==1) Check(Vector3.Distance(start,dojo.Position)<.15f,"return does not slide twice");
                if(i==2) Check(dojo.Position.y>.1f,"air slice hands height directly to cleave");
                if(i==5) Check(dojo.Position.y<.01f && dojo.AirJumps==0,"diving release plants before cleave");
            }
            foreach (var wait in ResetPlayer()) yield return wait;
            d.left=new List<DojoSlot>{new DojoSlot("JC"),new DojoSlot("rise")};
            Press(button:MouseButton.Left);
            yield return null;
            Press();
            while(dojo.Active=="JC" && dojo.Position.y<.15f) yield return null;
            while(dojo.Active=="JC" && dojo.Position.y>.001f) yield return null;
            Press(button:MouseButton.Left);
            yield return null;
            Press();
            Check(dojo.Active=="iaiUp1","landed sheath falls back to standing draw");
            foreach (var wait in ResetPlayer()) yield return wait;
            d.left=new List<DojoSlot>{new DojoSlot("charge")};
            d.right=new List<DojoSlot>{new DojoSlot("reverse")};
            Press(button:MouseButton.Left);
            yield return null;
            Press();
            while(dojo.Active=="charge") yield return null;
            foreach(var wait in Combo(MouseButton.Right,"reverse1")) yield return wait;
        }

        IEnumerable SelectRecipe(int group, int index, int count=3)
        {
            foreach (var wait in Tap(Key.Tab)) yield return wait;
            foreach (var rect in new[] { DojoPanel.TabRect(0), DojoPanel.Presets,
                DojoPanel.GroupRect(group), DojoPanel.RecipeRect(index) })
                foreach (var wait in Gesture(rect.center,rect.center)) yield return wait;
            foreach (var wait in Tap(Key.Tab)) yield return wait;
            Check(!dojo.Editing && dojo.Loadout.left.Count==count,"preset "+group+"/"+index+" on left mouse");
        }
    }
}
#endif
