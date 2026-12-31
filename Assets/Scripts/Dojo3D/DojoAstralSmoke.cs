#if DEBUG || UNITY_EDITOR || MOONWELL_DOJO_STANDALONE
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Moonwell.Dojo3D
{
    internal sealed partial class DojoSmoke
    {
        IEnumerable CheckWandPatterns(DojoLoadout mage)
        {
            var profile=mage.Profile;
            string[] attacks={"slash","reverse","rise","cleave","thrust"};
            string[] keys={"bolt","sweep","lift","slam","crush"};
            int combinations=0;
            for(int a=0;a<5;a++)
            {
                bool valid=true;
                for(int rank=1;rank<=6;rank++)
                {
                    var slot=new DojoSlot(attacks[a],rank).WithProfile(profile);
                    string id=keys[a]+(rank==6?"3":rank>=3?"2":"");
                    valid&=slot.Clip==id && dojo.Model.Contains(DojoWeaponRules.AirClip(id)) &&
                        dojo.Model[id].key==keys[a] && slot.Plan.WandCast.Tier==dojo.Model[id].rank;
                }
                Check(valid,"six ranks and air clips for "+keys[a]);
                for(int b=a+1;b<5;b++)
                {
                    var slot=new DojoSlot(attacks[a],3).Add(attacks[b],6)
                        .Add("seeker",2).Add("multi").WithProfile(profile);
                    var swapped=slot.MoveRow(1,0);
                    var plan=slot.Plan.WandCast;
                    Check(plan.Fused && plan.Pattern==swapped.Plan.WandCast.Pattern && plan.Tier==3 &&
                        slot.Clip==keys[b]+"3" && swapped.Clip==slot.Clip &&
                        slot.Plan.Enabled(attacks[a]) && slot.Plan.Enabled(attacks[b]),"symmetric "+plan.Pattern);
                    foreach(var t in ResetPlayer()) yield return t;
                    mage.left=new(){slot};
                    Press(button:MouseButton.Left);yield return null;Press();
                    float until=Time.time+1.4f;
                    while(dojo.SpellCount==0 && Time.time<until)yield return null;
                    int peak=dojo.SpellCount;
                    while(Time.time<until && dojo.Hits<2)yield return null;
                    Check(peak>1 && dojo.Hits>=2,"cast "+plan.Pattern);
                    combinations++;
                }
            }
            Check(combinations==10,"all distinct double attacks");
            foreach(var t in ResetPlayer())yield return t;
            var nova=new DojoSlot("thrust").Add("cleave",6).Add("multi",6).Add("seeker",6)
                .Add("echo",6).Add("expand",2).Add("fire").Add("thunder").WithProfile(profile);
            mage.left=new(){nova};
            var loaded=DojoLoadout.Read(JsonUtility.ToJson(mage),false,null);
            loaded.Equip(profile);
            Check(loaded.left[0].Plan.WandCast.Pattern=="nova" && loaded.left[0].Plan.Affixes.echo==6,
                "saved fusion and ranged modifiers");
            foreach(var t in Tap(Key.Space))yield return t;
            float end=Time.time+1.1f;
            while(dojo.Position.y<1 && Time.time<end)yield return null;
            Press(button:MouseButton.Left);yield return null;Press();
            end=Time.time+1.1f;
            while(dojo.SpellCount==0 && Time.time<end)yield return null;
            Check(dojo.Active=="airSlam3" && dojo.SpellCount==34,"7 pulse nova + 3 echoes + 6 satellites");
            end=Time.time+.41f;
            while(Time.time<end)yield return null;
            Pixels("AstralNova");
            int early=dojo.Hits;
            end=Time.time+3.6f;
            while(dojo.SpellCount>0 && Time.time<end)yield return null;
            Check(dojo.SpellCount==0 && dojo.Hits>early && dojo.Convergences==1 && dojo.Reactions>0,
                "finite replay, one amplified reaction, no recursion");
            foreach(var t in ResetPlayer())yield return t;
        }

        IEnumerable CheckAstral()
        {
            var warrior=dojo.Loadout;
            foreach(var t in Tap(Key.Escape))yield return t;
            Vector2 swap=DojoPanel.PauseButton(2).center;
            foreach(var t in Gesture(swap,swap))yield return t;
            Check(dojo.Paused && dojo.Loadout.Profile.Wand && dojo.Model.Rig.edge=="Star_Wand","pause switches to wand");
            var mage=dojo.Loadout;
            var basic=mage.left;
            var profile=mage.Profile;
            Check(basic.Count==5 && mage.space.Count==2 && mage.shift[0].Clip=="blink","starter spells");
            var mixed=new DojoSlot("jump",2).Add("slash").WithProfile(profile);
            Check(mixed.Clip=="fly" && mixed.rank==2,"mixed slot keeps first action");
            var roundtrip=DojoLoadout.Read(JsonUtility.ToJson(mage),false,null);
            roundtrip.Equip(profile);
            Check(roundtrip.left[4].Clip=="crush" && roundtrip.right[0].Clip=="shield","round trip spell data");
            foreach(var t in Tap(Key.Escape))yield return t;
            foreach(var t in ResetPlayer())yield return t;
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-dojo3dAffixFrames")>=0)
            {
                var cam=dojo.GetComponent<Camera>();
                Vector3 old=cam.transform.position;
                Quaternion rot=cam.transform.rotation;
                float size=cam.orthographicSize;
                try
                {
                    cam.orthographicSize=2.4f;
                    cam.transform.rotation=Quaternion.Euler(13,154,0);
                    cam.transform.position=dojo.Position+Vector3.up*1.74f-cam.transform.forward*8;
                    Pixels("AstralModel");
                }
                finally
                {
                    cam.transform.SetPositionAndRotation(old,rot);
                    cam.orthographicSize=size;
                }
            }
            string[] spells={"bolt","sweep","lift","slam","crush"};
            int at=0;
            Press(button:MouseButton.Left);
            float end=Time.time+4;
            while(at<5 && Time.time<end)
            {
                yield return null;
                if(dojo.Active!=spells[at])continue;
                var clip=dojo.Model[spells[at]];
                if(dojo.ActionTime<clip.contact+.058f) continue;
                Check(dojo.SpellCount>0 || dojo.Hits>at,"released "+spells[at]);
                Pixels("Astral"+spells[at]);
                at++;
            }
            Press();yield return null;
            end=Time.time+1;
            while(Time.time<end && dojo.Active!="idle")yield return null;
            Check(at==5 && dojo.Hits>=5 && dojo.TotalDamageDealt>150,"five chained spell impacts");
            Check(dojo.StarRainCount==1,"three links call down exactly one shower");
            foreach(var t in ResetPlayer())yield return t;
            Check(dojo.StarRainCount==0,"reset clears star meter");
            var strideStart=dojo.Position;
            Press(Key.D);
            end=Time.time+.31f;
            while(Time.time<end)yield return null;
            Check(dojo.Active=="run" && dojo.Position.x>strideStart.x+.84f,"WASD uses full stride");
            Pixels("AstralStride");
            Press();yield return null; yield return null;
            var stop=dojo.Position;
            end=Time.time+.20f;
            while(Time.time<end)yield return null;
            Check(dojo.Active=="idle" && Vector3.Distance(stop,dojo.Position)<.002f
                && Vector3.Dot(dojo.Model.Body.forward,Vector3.right)>.97f,"stop in place without reversing toward cursor");
            foreach(var t in ResetPlayer())yield return t;
            foreach(var t in Tap(Key.F))yield return t;
            Press(button:MouseButton.Right);yield return null;Press();
            end=Time.time+.52f;
            while(dojo.ShieldHits==0 && Time.time<end)yield return null;
            Check(dojo.ShieldHits==1,"persistent shield raised");
            end=Time.time+1;
            while(dojo.Incoming>0 && Time.time<end)yield return null;
            Check(dojo.ShieldHits==0 && dojo.Active=="idle","shield consumed without a parry");
            foreach(var t in Tap(Key.Space))yield return t;
            end=Time.time+.85f;
            while(dojo.Position.y<1.2f && Time.time<end)yield return null;
            Check(dojo.AirJumps==1 && dojo.Position.y>1,"takeoff");
            float left=dojo.FlightFuel;
            foreach(var t in Tap(Key.Space))yield return t;
            end=Time.time+.85f;
            while(dojo.Position.y<2.15f && Time.time<end)yield return null;
            Check(dojo.AirJumps==2 && dojo.Position.y>2,"second level flight");
            Check(dojo.FlightFuel<left-.45f,"second ascent uses first flight fuel");
            Press(button:MouseButton.Left);yield return null;Press();
            end=Time.time+.69f;
            while(dojo.Hits<1 && Time.time<end)yield return null;
            Check(dojo.Hits>0 && dojo.Position.y>1,"aerial bolt hits ground enemy");
            var start=dojo.Position;
            foreach(var t in Tap(Key.LeftShift))yield return t;
            end=Time.time+.75f;
            while((dojo.Position-start).magnitude<4 && Time.time<end)yield return null;
            Check((dojo.Position-start).magnitude>3.9f && dojo.Position.y>.5f,"air dash");
            end=Time.time+2.6f;
            while((dojo.AirJumps>0 || dojo.Active!="idle") && Time.time<end)yield return null;
            Check(dojo.AirJumps==0 && dojo.Position.y<.01f && dojo.Active=="idle","land after aerial sequence");
            var normalFlight=mage.space;
            mage.space=new(){new DojoSlot("jump",2).WithProfile(profile)};
            foreach(var t in Tap(Key.Space))yield return t;
            foreach(var t in Tap(Key.Space))yield return t;
            Check(dojo.AirJumps==1 && dojo.FlightFuel>6.5f,"same slot doubles duration only");
            mage.space=normalFlight;
            foreach(var t in ResetPlayer())yield return t;
            bool hidden=false;
            foreach(var t in Tap(Key.LeftShift))yield return t;
            end=Time.time+.85f;
            while(dojo.Active=="blink" && Time.time<end){hidden|=dojo.Concealed;yield return null;}
            Check(hidden && !dojo.Concealed && Vector3.Distance(spawn,dojo.Position)>4,"ground blink relocates and restores body");
            foreach(var t in ResetPlayer())yield return t;
            mage.left=new(){new DojoSlot("charge").WithProfile(profile),new DojoSlot("slash").Add("multi").Add("fire").Add("expand").WithProfile(profile)};
            Press(button:MouseButton.Left);yield return null;
            end=Time.time+2f;
            while(dojo.Active!="bolt" && Time.time<end)yield return null;
            Press();yield return null;
            end=Time.time+.72f;
            while(dojo.Hits<2 && Time.time<end)yield return null;
            Check(dojo.Hits>=2 && dojo.TotalDamageDealt>65,"charged multi shot");
            foreach(var t in Tap(Key.Tab))yield return t;
            swap=DojoPanel.HeroRect.center;
            foreach(var t in Gesture(swap,swap))yield return t;
            Check(dojo.Editing && warrior==dojo.Loadout && dojo.SpellCount==0,"restore sword and clear spells");
            foreach(var t in Gesture(swap,swap))yield return t;
            Check(mage==dojo.Loadout && mage.left.Count==2,"separate bars persist");
            var presets=DojoPanel.Presets.center;
            foreach(var t in Gesture(presets,presets))yield return t;
            var pair=DojoPanel.RecipeRect(2).center;
            foreach(var t in Gesture(pair,pair))yield return t;
            Check(mage.left[0].Clip=="lift" && mage.left[1].Clip=="slam","mage preset resolves wand clips");
            foreach(var t in Tap(Key.Tab))yield return t;
            foreach(var t in ResetPlayer())yield return t;
            Press(button:MouseButton.Left);end=Time.time+2.4f;
            while(dojo.Reactions==0 && Time.time<end)yield return null;
            Press();yield return null;
            Check(dojo.Reactions>0 && dojo.LastReaction==DojoElements.Steam,"frost lift into fire impact");
            Check(dojo.Convergences==1,"steam earns an additional updraft");
            foreach(var t in CheckWandPatterns(mage)) yield return t;
            mage.left=basic;
            foreach(var t in Tap(Key.G))yield return t;
            Press(button:MouseButton.Left);
            end=Time.time+3;
            while(dojo.Hits==0 && Time.time<end)yield return null;
            Press();yield return null;
            Check(dojo.Fighting && dojo.Hits>0,"spell hits moving sentinel");
        }
    }
}
#endif
