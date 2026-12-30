#if DEBUG || UNITY_EDITOR || MOONWELL_DOJO_STANDALONE
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Moonwell.Dojo3D
{
    internal sealed partial class DojoSmoke
    {
        IEnumerable DuelChecks()
        {
            var zero = Vector3.zero;
            var fwd = Vector3.forward;
            Check(SentinelRules.Contains(SentinelSkill.Sweep,zero,fwd,fwd*2) &&
                !SentinelRules.Contains(SentinelSkill.Sweep,zero,fwd,-fwd) &&
                !SentinelRules.Contains(SentinelSkill.Thrust,zero,fwd,new Vector3(.8f,0,3)) &&
                !SentinelRules.Contains(SentinelSkill.Slam,zero,fwd,Vector3.up+fwd), "sector, lane and jump clearance");

            int posts = dojo.Count;
            dojo.Loadout.right = new List<DojoSlot>{new DojoSlot("guard",3)};
            dojo.Loadout.left = new List<DojoSlot>{new DojoSlot("slash").Add("fire").Add("wind")};
            var saved = dojo.Loadout.left;
            foreach (var wait in Tap(Key.Tab)) yield return wait;
            var mode = DojoPanel.ModeRect.center;
            foreach (var wait in Gesture(mode,mode)) yield return wait;
            Check(dojo.Editing && dojo.Fighting && dojo.Count == 1, "panel switches to single sparring AI");
            foreach (var wait in Gesture(DojoPanel.More.center,DojoPanel.More.center)) yield return wait;
            Check(dojo.Count == 2 && dojo.Opponent.Progress == 0, "add fighter without advancing the editor clock");
            foreach (var wait in Tap(Key.Tab)) yield return wait;
            for(int i=0;i<2;i++)
                foreach(var wait in Tap(Key.T)) yield return wait;
            Check(dojo.Count == 3, "T caps fighters at three");
            foreach(var wait in Tap(Key.G)) yield return wait;
            Check(!dojo.Fighting && dojo.Count == posts && !GameObject.Find("月卫"), "G restores dummies and hides all fighters");
            foreach(var wait in Tap(Key.G)) yield return wait;
            Check(dojo.Count == 3 && dojo.Loadout.left == saved, "per-mode count and weave survive G");
            int mask = 0;
            float end = Time.time + 5.5f;
            while (Time.time < end && mask != 7)
            {
                int concurrent = 0;
                for (int i=0; i<dojo.Count; i++)
                {
                    if (!dojo.OpponentAt(i).Attacking) continue;
                    mask |= 1 << i;
                    concurrent++;
                }
                if (concurrent > 1) throw new System.InvalidOperationException("overlapping attack tells");
                yield return null;
            }
            Check(mask == 7 && dojo.Health > 0,"three live fighters take turns without overlapping attacks");
            Pixels("sentinel-trio");
            foreach(var wait in ResetPlayer()) yield return wait;
            var chain = new DojoInfusion(1).With(DojoElement.Thunder).With(DojoElement.Wind);
            int hp = dojo.OpponentAt(2).HP;
            dojo.ProjectileHit(0,fwd,5000,chain);
            Check(!dojo.Opponent.Targetable && dojo.OpponentAt(2).HP < hp,"lethal elemental hit still chains to neighbours");

            foreach(var wait in Tap(Key.Tab)) yield return wait;
            for (int i=0;i<2;i++)
                foreach(var wait in Gesture(DojoPanel.Fewer.center,DojoPanel.Fewer.center)) yield return wait;
            foreach(var wait in Tap(Key.Tab)) yield return wait;
            Check(dojo.Count == 1, "return to duel");
            foreach(var wait in ResetPlayer()) yield return wait;
            var foe = dojo.Opponent;
            var frost = new DojoInfusion(1).With(DojoElement.Frost);
            dojo.ProjectileHit(0,fwd,20,frost);
            dojo.ProjectileHit(0,fwd,20,frost);
            float frozen = foe.AnimationTime;
            float thaw = Time.time + .22f;
            while(Time.time < thaw) yield return null;
            Check(foe.AnimationTime==frozen && !foe.Attacking, "frost actually stops fighter motion and attack clock");
            foreach(var wait in ResetPlayer()) yield return wait;
            var model = GameObject.Find("月卫").GetComponent<SkinnedMeshRenderer>();
            Check(model.enabled && model.sharedMesh.vertexCount > 300 && model.sharedMaterial.shader.isSupported,
                $"sentinel skin {model.sharedMesh.vertexCount} vertices");
            var rig = Pixels("sentinel-ready");
            model.enabled = false;
            var empty = Pixels();
            model.enabled = true;
            int pixels = 0;
            for (int i=0; i<rig.Length; i++) if (!rig[i].Equals(empty[i])) pixels++;
            Check(pixels > 120, $"sentinel renders {pixels} model pixels");

            while (foe.Phase != SentinelPhase.Windup || foe.Progress < .55f) yield return null;
            Check(foe.Skill == SentinelSkill.Thrust && dojo.Health == SentinelRules.HeroMax, "locked thrust telegraphs before impact");
            CheckEffect("sentinel-thrust");
            foreach(var wait in Tap(Key.Escape)) yield return wait;
            float stamp = foe.Progress;
            yield return null;
            Check(dojo.Paused && stamp==foe.Progress,"pause freezes telegraph");
            foreach(var wait in Tap(Key.Escape)) yield return wait;
            while (dojo.Health == SentinelRules.HeroMax) yield return null;
            Check(dojo.Active == "miss" && dojo.Health == 102,"thrust hits the player once with stagger");
            while (foe.Phase != SentinelPhase.Windup || foe.Progress < .58f) yield return null;
            Check(foe.Skill == SentinelSkill.Sweep && dojo.Health == 102, "melee sweep follows recovery");
            CheckEffect("sentinel-sweep");
            while (foe.Phase != SentinelPhase.Strike) yield return null;
            Press(button:MouseButton.Right);
            yield return null;
            while (foe.Phase == SentinelPhase.Strike) yield return null;
            Press();
            Check(foe.Vulnerable && dojo.Active=="perfect" && dojo.Health == 102, "live timed guard breaks attacker");
            yield return null;
            while (dojo.Active == "perfect") yield return null;
            Press(button:MouseButton.Left);
            yield return null;
            Press();
            while(dojo.Active == "slash1" && dojo.Hits==0) yield return null;
            Check(dojo.Hits > 0 && dojo.Reactions > 0 && foe.HP < SentinelRules.Health,
                $"woven melee reacts on fighter, dealt {dojo.TotalDamageDealt}");
            CheckEffect("sentinel-reaction");
            dojo.ProjectileHit(0,fwd,5000,default);
            int total = dojo.TotalDamageDealt;
            dojo.ProjectileHit(0,fwd,100,new DojoInfusion(1).With(DojoElement.Fire));
            Check(foe.Phase==SentinelPhase.Down && total==SentinelRules.Health && dojo.TotalDamageDealt==total,
                "incapacitated fighter ignores damage and overkill");
            while(!foe.Targetable) yield return null;
            Check(foe.HP==SentinelRules.Health && dojo.TotalDamageDealt==total,"fresh fighter revives without old effects");

            foreach(var wait in ResetPlayer()) yield return wait;
            while (foe.Phase != SentinelPhase.Windup) yield return null;
            var locked = foe.Facing;
            Press(Key.D);
            while (foe.Phase != SentinelPhase.Recover) yield return null;
            Press();
            Check(foe.Facing==locked && dojo.Health==120, "side step evades the committed lunge");
            foreach(var wait in ResetPlayer()) yield return wait;
            Press(button:MouseButton.Right);
            while (foe.Phase != SentinelPhase.Recover) yield return null;
            Check(dojo.GuardImpact && !foe.Vulnerable && dojo.Health==120,"raised guard blocks without repeated perfect");
            Press();
            yield return null;

            foreach(var wait in ResetPlayer()) yield return wait;
            while (foe.Phase != SentinelPhase.Windup || foe.Skill != SentinelSkill.Slam || foe.Progress<.56f)
                yield return null;
            CheckEffect("sentinel-slam");
            while (dojo.Health > 0) yield return null;
            Check(dojo.Active=="miss","unattended player can be defeated");
            while (dojo.Health == 0) yield return null;
            Check(dojo.Health==120 && dojo.Fighting && dojo.Loadout.left==saved && dojo.Hits==0,
                "defeat auto-resets duel without changing build");
            foreach(var wait in Tap(Key.G)) yield return wait;
            Check(!dojo.Fighting && dojo.Count == posts && dojo.TotalDamageDealt==0,"clean return to practice");
        }
    }
}
#endif
