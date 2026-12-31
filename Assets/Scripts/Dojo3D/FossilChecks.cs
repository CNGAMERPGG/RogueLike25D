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
        IEnumerable CheckRim()
        {
            Check(dojo.OnCrag && !dojo.Fighting && dojo.Count==3, "cold start on Fossil Rim");
            CheckModel();
            var bounds=dojo.Boundary;
            const float size=FossilRim.BodyRadius;
            var cam=dojo.GetComponent<Camera>();
            spawn=dojo.Position;
            Check(Vector3.Distance(spawn,FossilRim.Spawn)<.001f && bounds.Contains(spawn,size),
                "hero starts on safe floor");
            for(int i=0;i<12;i++)
                Check(bounds.Contains(FossilRim.Post(i),size),"post "+i+" clears rim and rock footprints");
            for(int i=0;i<3;i++)
                Check(bounds.Contains(FossilRim.Enemy(i),size),"foe "+i+" clears rim and rock footprints");

            Vector3 rock=FossilRim.Floor(828,426);
            Vector3 north=FossilRim.Enemy(2);
            Check(!bounds.Clear(spawn,north,0) && bounds.Clear(spawn,dojo.FirstTarget,0),
                "central outcrop blocks sight but clear lane remains");
            var crossed=bounds.Move(spawn,north,size);
            Check(crossed.z<rock.z && bounds.Contains(crossed,size),"sweep cannot tunnel through rock");
            var edge=bounds.Move(spawn,spawn+Vector3.back*100,size);
            Check(bounds.Contains(edge,size) && edge.z> -12 && edge.z<spawn.z,"southern cliff blocks travel");

            var picture=Pixels("rim-posts");
            int tan=0, missing=0;
            foreach(var c in picture)
            {
                if(c.r>112 && c.g>95 && c.b>55 && c.r>c.g && c.g>c.b) tan++;
                if(c.r>210 && c.b>210 && c.g<40) missing++;
            }
            Check(tan>picture.Length*.23f && missing<10,"painted floor pixels="+tan+", magenta="+missing);
            var point=cam.WorldToViewportPoint(rock);
            Check(Mathf.Abs(point.x-.5f)<.03f && Mathf.Abs(point.y-.547f)<.03f,
                "registered rock and ground align in the camera");

            dojo.Loadout.left=new List<DojoSlot>{new DojoSlot("slash").Add("fire").Add("wind")};
            dojo.Loadout.shift=new List<DojoSlot>{new DojoSlot("dash",6)};
            var saved=dojo.Loadout.left;
            Press(button:MouseButton.Left);
            yield return null;
            Press();
            while(dojo.Active=="slash1" && dojo.Hits==0) yield return null;
            Check(dojo.Reactions>0 && dojo.TotalDamageDealt>0,"new post layout accepts woven attacks");
            CheckEffect("rim-reaction");
            foreach(var wait in ResetPlayer()) yield return wait;
            Press(Key.LeftShift,aimAt:rock);
            yield return null;
            Press();
            while(dojo.Active=="dash")
            {
                if(!bounds.Contains(dojo.Position,size)) throw new System.Exception("dash escaped rim");
                yield return null;
            }
            Check(dojo.Position.z>spawn.z+3 && dojo.Position.z<rock.z,"real x6 dash stops against rock");

            foreach(var wait in Tap(Key.G)) yield return wait;
            foreach(var wait in Tap(Key.T)) yield return wait;
            foreach(var wait in Tap(Key.T)) yield return wait;
            Check(dojo.OnCrag && dojo.Fighting && dojo.Count==3,"M-independent fighter count");
            while(dojo.Opponent.Phase!=SentinelPhase.Windup || dojo.Opponent.Progress<.6f) yield return null;
            CheckEffect("rim-sparring");
            bool arrived=false;
            float end=Time.time+8;
            while(Time.time<end && dojo.Health>0)
            {
                for(int i=0;i<3;i++)
                    if(!bounds.Contains(dojo.OpponentAt(i).Position,size))
                        throw new System.Exception("opponent outside the arena "+i);
                var third=dojo.OpponentAt(2);
                if(third.Attacking && bounds.Clear(third.Position,dojo.Position,0)) { arrived=true; break; }
                yield return null;
            }
            Check(arrived && dojo.Health<SentinelRules.HeroMax,"far fighter routes around rock and enters the attack rotation");
            Pixels("rim-flank");
            foreach(var wait in Tap(Key.Tab)) yield return wait;
            var arena=DojoPanel.ArenaRect.center;
            foreach(var wait in Gesture(arena,arena)) yield return wait;
            Check(dojo.Editing && !dojo.OnCrag && dojo.Fighting && dojo.Count==3 &&
                dojo.Health==SentinelRules.HeroMax && dojo.Loadout.left==saved,
                "arena button keeps weave, opponent mode, count and editor");
            foreach(var wait in Tap(Key.Tab)) yield return wait;
            var moon=Pixels("rim-moonwell");
            int diff=0;
            for(int i=0;i<moon.Length;i+=5) if(!picture[i].Equals(moon[i])) diff++;
            Check(diff>moon.Length/9 && dojo.Boundary==null,"Moonwell rendering and original movement bounds restored");
            foreach(var wait in Tap(Key.G)) yield return wait;
            foreach(var wait in Tap(Key.M)) yield return wait;
            Check(dojo.OnCrag && !dojo.Fighting && dojo.Boundary==bounds && dojo.Hits==0 &&
                (dojo.Position-spawn).sqrMagnitude<.001f && dojo.Loadout.left==saved, "M restores the painted arena");
            foreach(var wait in Tap(Key.Escape)) yield return wait;
            foreach(var wait in Tap(Key.M)) yield return wait;
            Check(dojo.OnCrag && dojo.Paused,"pause blocks accidental switches");
        }
    }
}
#endif
