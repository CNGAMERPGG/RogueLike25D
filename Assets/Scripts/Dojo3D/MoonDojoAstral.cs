using UnityEngine;
using static UnityEngine.Mathf;

namespace Moonwell.Dojo3D
{
    // The wand shares the four authored bars, simulation clock and targets with
    // the sword. Flight and shield both persist independently of the cast pose.
    public sealed partial class MoonDojo
    {
        const float BlinkStart=.15f, BlinkEnd=.24f;
        float flightFuel, altitude, riseBase, ascent, shieldTime, chargeTime, shieldFlash;
        float strideSpeed, linkWindow, showerTime;
        int stars;
        DojoWandCast gesture, previousCast;
        internal int StarRainCount { get; private set; }
        internal int Stars => stars;
        int shieldHits, chargeRank, flightButton=-1, flightSlot=-1, spellIndex=-1;
        bool falling;
        internal int ShieldHits => shieldHits;
        internal float FlightFuel => flightFuel;
        internal bool Concealed => panel.Mage && move.id=="blink" && clock>=BlinkStart && clock<BlinkEnd;

        void ResetAstral()
        {
            ClearSpells();
            flightFuel=altitude=riseBase=ascent=shieldTime=chargeTime=strideSpeed=shieldFlash=0;
            ResetStars();
            StarRainCount=0;
            shieldHits=chargeRank=0;
            flightButton=flightSlot=spellIndex=-1;
            falling=false;
            actor.Conceal(false);
        }

        void ResetStars()
        {
            gesture=previousCast=default;
            stars=0;
            linkWindow=showerTime=0;
        }

        string AstralStatus()
        {
            string result=label;
            if(showerTime>0) result+="  ·  星雨";
            else if(stars>0) result+="  ·  星轨 "+stars+"/3";
            if(shieldHits>0) result+="  ·  护盾 "+shieldHits;
            if(chargeTime>0) result+="  ·  聚能就绪";
            if(flightFuel>0) result+="  ·  "+(flightFuel/airJumps).ToString("0.0")+"s";
            return result;
        }

        void BeginAstralHurt()
        {
            actor.Conceal(false);
            ResetStars();
            Begin(actor[altitude>.1f?"airHurt":"hurt"],.055f);
            spellIndex=-1;
        }

        bool AstralDefend(bool real)
        {
            if(Concealed || (move.id=="dash" && clock is >=.11f and <.24f))
            {
                label="跃迁无伤";
                if(real) Notify(label);
                return true;
            }
            if(shieldHits==0) return false;
            shieldHits--;
            shieldFlash=.24f;
            if(real) grace=.21f;
            Sound("guard");
            label="护盾吸收";
            if(real) Notify(label);
            fx.Impact(Position+Vector3.up*1.42f+facing,false);
            return true;
        }

        static int SpellIndex(string key) => key switch
        {
            "bolt"=>0, "sweep"=>1, "lift"=>2, "slam"=>3, "crush"=>4, _=>-1
        };

        void TryAstral(int button,Vector3 walk)
        {
            var bar=Loadout.Sequence(button);
            if(bar.Count==0){nextAction=-1;return;}
            int at=comboTime[button]>0 ? nextSlot[button]%bar.Count : 0;
            var slot=bar[at];
            bool tap=nextAction>=0;
            bool blink=slot.id=="dash", fly=slot.id=="jump";
            bool flying=airJumps>0;
            if(fly && flying && (falling || button!=flightButton || at!=flightSlot+1))
            {
                nextAction=-1;bufferedSteps=0;
                return;
            }
            // Holding casts a chain but cannot endlessly replace a shield,
            // wrap into a fresh blink, or spend a second flight unintentionally.
            if(!tap && (fly || blink || slot.id=="guard") && (at==0 || lastButton!=button)) return;
            var rules=Loadout.Profile.Transitions;
            string id=slot.Clip;
            float trim=0;
            if(!standing)
            {
                bool mobile=move.id is "fly" or "dash" or "blink";
                float gate=move.id switch
                {
                    "fly"=>.32f, "dash"=>.41f, "blink"=>.32f,
                    "shield" or "airShield"=>.33f, "land"=>.21f,
                    _=>move.duration
                };
                if(move.cuts.Length>0)
                {
                    // Transition keys do not include the animation tier or the air prefix.
                    float lead=slot.HasStrike?rules.Lead(move.key,slot.Plan.WandCast.Key,slot.rank):-1;
                    if(lead>=0){gate=move.join;trim=lead;}
                    else if(!slot.HasStrike) gate=move.join;
                    if(blink && tap) gate=Min(gate,move.cuts[0].hit+.025f);
                }
                if(clock<gate) return;
                if(mobile && !tap && slot.id==move.id) return;
            }

            if(tap && bufferedSteps>0){bufferedSteps--;queueTime=.43f;}
            else nextAction=-1;
            if(fly)
            {
                flightButton=button;flightSlot=at;
                airJumps++;
                riseBase=altitude;ascent=0;
                // Extra slots buy altitude. Only copies in one slot buy time.
                if(!flying) flightFuel=3.6f*slot.rank;
                else flightFuel+=3.6f*(slot.rank-1);
            }
            if(flying && (slot.HasStrike || slot.id is "guard" or "charge"))
                id=DojoWeaponRules.AirClip(id);
            if(flying && blink) id="dash";
            var next=actor[id];
            Begin(next,rules.Blend);
            spellIndex=SpellIndex(next.key);
            gesture=slot.Plan.WandCast;
            if(!slot.HasStrike) ResetStars();
            if(trim>0) clock=Min(trim,next.cuts[0].hit*.4f);
            if(fly && flying) clock=.17f;
            actionRank=slot.rank;
            active=DojoAffixes.Read(slot);
            if(slot.HasStrike) readyBlade=active.infusion.Mask;
            comboTime[button]=fly?flightFuel+1:next.duration+.72f;
            nextSlot[button]=(at+1)%bar.Count;
            lastButton=panel.Selected=button;
            if(touchEnabled) panel.Playing(button,slot,false);
            label=DojoPanel.Summary(slot);
            if(blink || fly)
            {
                facing=walk.sqrMagnitude>.01f && (!touchEnabled || touchSteer==Vector2.zero) ? walk.normalized : aim;
                Sound("step");
                if(fly) label=flying ? "升空 ×"+airJumps : "起飞";
                else if(flying) label="空中冲刺";
            }
            else facing=aim;
            if(slot.id=="charge") Sound("draw");
        }

        void AstralLocomotion(Vector3 walk)
        {
            // Keyboard input goes straight to the full stride. Only the analogue
            // stick has a slow gait. Hysteresis prevents chatter near half tilt.
            float strength=Clamp01(walk.magnitude);
            bool moving=strength>.035f;
            bool strolling=strength<(move.id=="walk"?.59f:.49f);
            string id=airJumps>0 ? "hover" : !moving ? "idle" : strolling ? "walk" : "run";
            strideSpeed=moving ? strength*4.1f : 0;
            if(move.id!=id)
            {
                bool strideChange=move.id is "run" or "walk" && id is "run" or "walk";
                float phase=strideChange ? clock/move.duration : 0;
                Begin(actor[id],strideChange?.11f:moving?.095f:.15f);
                clock=phase*move.duration;
                standing=true;
                spellIndex=-1;
            }
            // A stationary cursor should not whip the body around on key-up.
            if(moving) facing=walk.normalized;
            label=airJumps>0 ? moving?"滑行":"悬停" : moving?"移动":"待机";
        }

        void AstralHeight(float dt)
        {
            if(airJumps==0) return;
            if(!falling)
            {
                ascent+=dt;
                float tilt=SmoothStep(0,1,(ascent-(airJumps==1?.12f:0))/.43f);
                altitude=Lerp(riseBase,1.45f+.98f*(airJumps-1)+.083f*Sin(ascent*4),tilt);
                flightFuel=Max(0,flightFuel-dt*airJumps);
                if(flightFuel<=0 && move.id!="dash")
                {
                    falling=true;
                    riseBase=altitude;ascent=0;
                }
                return;
            }
            ascent+=dt;
            altitude=riseBase*(1-SmoothStep(0,1,ascent/.42f));
            if(ascent<.42f) return;
            airJumps=0;
            falling=false;
            if(flightButton>=0)
            {
                var bar=Loadout.Sequence(flightButton);
                int index=nextSlot[flightButton];
                if(index<bar.Count && bar[index].id=="jump") nextSlot[flightButton]=0;
            }
            flightButton=flightSlot=-1;
            if(standing)
            {
                Begin(actor["land"],.08f);
                label="落地";Sound("step");
            }
        }

        void ShiftAstral(Vector3 walk,float dt,float prev)
        {
            if(move.id=="blink" && prev<.2f && clock>=.2f)
            {
                // Search backward only for a valid destination. No sweep on the
                // teleport itself: crossing a rock is legal, ending in it is not.
                var goal=ground+facing*(4.6f+1.1f*(actionRank-1));
                if(!OnCrag) ground=MoonCourt.ClampToFloor(stage,goal);
                else for(int n=32;n>0;n--)
                {
                    var at=Vector3.Lerp(ground,goal,n/32f);
                    if(!Boundary.Contains(at,FossilRim.BodyRadius)) continue;
                    ground=at;break;
                }
            }
            else
            {
                var start=ground;
                if(move.id=="dash")
                {
                    float distance=SmoothStep(0,1,(clock-.1f)/.3f)*(5+.97f*(actionRank-1));
                    ground+=facing*(distance-travel);
                    travel=distance;
                }
                else if(standing && airJumps==0) ground+=facing*(strideSpeed*dt);
                else if(standing || move.id=="fly" || airJumps>0 && move.cuts.Length>0)
                    ground+=walk*(dt*(standing?5.1f:2.45f));
                ground=OnCrag ? Boundary.Move(start,ground,FossilRim.BodyRadius) : MoonCourt.ClampToFloor(stage,ground);
            }
            actor.Conceal(Concealed);
            actor.Body.position=ground+Vector3.up*altitude;
            actor.Body.rotation=Quaternion.RotateTowards(actor.Body.rotation,Quaternion.LookRotation(facing),dt*(standing?720:2250));
        }

        void StepAstral(float dt,Vector3 walk,int input)
        {
            showerTime=Max(0,showerTime-dt);
            if(linkWindow>0 && (linkWindow-=dt)<=0) {previousCast=default; stars=0;}
            shieldFlash=Max(0,shieldFlash-dt);
            if(shieldHits>0 && (shieldTime-=dt)<=0) shieldHits=0;
            if(chargeRank>0 && (chargeTime-=dt)<=0) chargeRank=0;
            if(input>=0)TryAstral(input,walk);
            if(standing) AstralLocomotion(walk);
            float prev=clock;
            float pace=move.id=="run" ? strideSpeed/4.1f :
                move.id=="walk" ? Max(.2f,strideSpeed/1.95f) : 1;
            clock+=dt*pace;fade+=dt;
            if(standing)clock%=move.duration;
            actor.Sample(move,clock,transition<=0?1:SmoothStep(0,1,fade/transition));
            AstralHeight(dt);
            ShiftAstral(walk,dt,prev);
            if(move.key=="shield" && prev<.14f && clock>=.14f)
            {
                shieldHits=1+(actionRank-1)/2;shieldTime=3+.8f*actionRank;
                Sound("guard");
            }
            if(spellIndex>=0 && prev<move.cuts[0].hit && clock>=move.cuts[0].hit)
            {
                float boost=chargeRank>0?1.55f+.15f*(chargeRank-1):1;
                // Commit the link only at release. A cancelled windup cannot
                // build a star. Linked gestures work across different buttons.
                stars=previousCast.LinksTo(gesture,Loadout.Profile.Transitions) ? stars+1 : 0;
                bool shower=stars>=3;
                if(shower) {stars=0; StarRainCount++; showerTime=.78f;}
                CastSpell(spellIndex,gesture,active,boost,shower);
                previousCast=gesture;
                linkWindow=move.duration-clock+.72f;
                chargeTime=chargeRank=0;
                Sound(attack.Swing(actionRank));
            }
            if(guardTap>0 && (guardTap-=dt)<=0) TestGuard(false);
            int before=targets.Hits;
            combat.Step(dt);
            TickSpells(dt);
            if(targets.Hits>before && soundGate<=0){Sound("hit");soundGate=.095f;}
            fx.Astral(Position,origin,actor.Tip,facing,move,clock,altitude,shieldHits,shieldFlash,
                chargeRank>0,standing?readyBlade:active.infusion.Mask,active.infusion);
            if(targets.Fighting)
            {
                int contact=targets.AdvanceFoes(dt,Position,duelSound);
                if(contact>=0 && grace<=0) TestGuard(false,contact);
            }
            targets.Step(dt,Position);
            if(targets.Fighting) targets.PoseFoes(fx);
            if(!standing && clock>=move.duration)
            {
                if(move.key=="charge")
                {
                    chargeRank=actionRank;chargeTime=Loadout.Profile.Transitions.ChargeHold;
                }
                standing=true;
                AstralLocomotion(walk);
            }
        }
    }
}
