using System;
using System.Collections.Generic;
using RogueLike25D.Moonwell;
using UnityEngine;

namespace RogueLike25D.GAS
{
    // Local training has its own combatants. It never starts a room or a reward roll.
    internal sealed class SwordPractice : IDisposable
    {
        const float Dt = 1f / 60;
        internal readonly SwordDeck Deck;
        internal readonly SwordAtlas Atlas;
        internal readonly Fighter Hero;
        internal readonly Enemy[] Posts;
        internal readonly List<Cue> Events = new List<Cue>();
        readonly CombatRules combat;
        readonly Action<string> play;
        readonly System.Random rng = new System.Random(7919);
        internal SwordBeat[] Plan { get; private set; }
        internal int Active { get; private set; } = -1;
        internal int Ticks, Hits, Whiffs, Damage, Parries, Received;
        internal int Next, Frame, ChainTicks;
        internal bool Editing, Examples, Effects = true, Paused;
        internal bool Counter { get; private set; }
        internal float Speed = 1;
        internal string Note;
        internal bool Playing => Active >= 0;
        internal SwordBeat Beat => Plan[Active];
        internal SwordSlot Slot => Deck.Slots[Active];
        internal SwordMove Posture => Slot.Move;
        internal bool DrawCut => Playing && Beat.Title.Contains("居合");
        internal bool Moving => Hero.Moving;
        internal V Direction { get; private set; }
        internal V AimPreview { get; private set; }
        Press previousHold;
        internal float Radius, HalfAngle, AirHeight, Progress;
        internal int Threat;
        internal V BoltFrom, BoltDir, BoltPos;
        internal bool Flying => boltTime > 0;
        internal bool Charging => Playing && Posture == SwordMove.Charge && charged && holdTicks < 60;
        internal bool Armed => Playing && Posture == SwordMove.Guard && Hero.Guard > 0;
        int age, contact, length, handoff, queued, buffer, wind, holdTicks, boltTime, freeze;
        internal int ContactDelta => age-contact;
        internal int WindupTicks => contact;
        internal int RecoveryTicks => length-contact;
        internal int LinkTicks => handoff-contact;
        internal bool FlowingIn { get; private set; }
        bool charged, struck, deflected;
        V origin;
        float carryHeight, travel;

        internal SwordPractice(Action<string> sound, bool persist)
        {
            play = sound;
            Atlas = new SwordAtlas();
            Hero = new Fighter { Id = 1, Points = (int[])Blades.Balanced.Clone(), Forge = new ForgeBuild { Weapon = 0 } };
            Hero.Slots[0] = Skill.Magic;
            // The rehearsal blade uses the original cadence, without allocation bonuses.
            Hero.Points[(int)Stat.Haste]=0;
            CombatAttributes.Initialize(Hero);
            Posts = new Enemy[3];
            for (int i=0;i<Posts.Length;i++)
                Posts[i] = new Enemy { Id = i+2, Hp = 10000, HpMax = 10000 };
            combat = new CombatRules(new[] { Hero }, Posts, rng.Next, (a,b)=>Court.Clear(a,b), Emit);
            Deck = new SwordDeck(persist);
            Deck.Changed = Compile;
            Compile();
            Reset();
        }

        public void Dispose() { Deck.Save(); Atlas.Dispose(); }
        internal void Compile()
        {
            Plan = SwordSequence.Compile(Atlas, Deck.Slots);
            StopChain();
        }
        void StopChain()
        {
            previousHold=0;
            Active = queued = -1;
            Next = ChainTicks = buffer = wind = freeze = 0;
            Hero.Guard = Hero.Dash = AirHeight = 0;
            Hero.PerfectGuardTicks = 0;
            charged = deflected = false;
        }
        internal void Edit(bool open)
        {
            Editing = open;
            Examples = Paused = false;
            StopChain();
            Hero.Moving = false;
            Note = "自由练习";
        }
        internal void Reset()
        {
            StopChain();
            Ticks = Hits = Whiffs = Damage = Parries = Received = boltTime = 0;
            Threat = 105;
            Events.Clear();
            Hero.Pos = Court.Shrine;
            Hero.Aim = Hero.Facing = Direction = AimPreview = new V(1,0);
            Hero.Recoil = default;
            Hero.Hp = Hero.HpMax;
            Hero.Stagger = Hero.HitFlash = Hero.Immunity = Hero.Stride = Hero.ArmorCharge = 0;
            Hero.Moving = Paused = false;
            Posts[0].Pos = Hero.Pos + new V(59,0);
            Posts[1].Pos = Hero.Pos + new V(-38,-104);
            Posts[2].Pos = Hero.Pos + new V(-69,78);
            foreach(var p in Posts)
            {
                p.Flash = p.Air = p.Stun = 0;
                p.Hp = p.HpMax;
            }
            Note = "自由练习";
        }
        internal void ToggleCounter()
        {
            Counter = !Counter;
            Threat = 90;
            boltTime = 0;
        }
        internal void CycleSpeed() => Speed = Speed == 1 ? .5f : Speed == .5f ? .25f : 1;

        static int Requested(Press p) => (p & Press.Dodge)!=0 ? 2 : (p & Press.Weapon)!=0 ? 1 :
            (p & Press.Attack)!=0 ? 0 : -1;

        // Each accepted command is one real 60 Hz game tick. A tap commits only one
        // move. Later attacks need another press, a held input or the release of a draw.
        internal void Advance(Command command, Press held)
        {
            if (Editing) return;
            var move = command.Move.Unit;
            var aim = command.Aim.Length > .01f ? command.Aim.Unit : Hero.Aim;
            AimPreview=aim;
            // A held pointer is sampled every tick. Queue actual presses, not
            // the last 14 samples of a hold after the player lets go.
            int press = Requested(Playing ? command.Buttons & ~(previousHold & held) : command.Buttons);
            previousHold=held;
            if (press >= 0)
            {
                queued = press;
                // A second deliberate tap can queue the next cut during anticipation.
                // A held button is sampled at the link and never becomes a queued tap.
                buffer = Playing && press==Deck.Bar && Posture<=SwordMove.Thrust && Active+1<Plan.Length
                    ? Mathf.Max(14,handoff-age+1) : 14;
            }
            if (freeze>0) { freeze--; return; }
            Ticks++;
            while (Events.Count>0 && Ticks-Events[0].Tick>35) Events.RemoveAt(0);
            foreach (var p in Posts) combat.Effects.Tick(p);
            combat.Vitals.Tick(Hero);
            Hero.HitFlash = Mathf.Max(0,Hero.HitFlash-Dt);
            Hero.Stagger = Mathf.Max(0,Hero.Stagger-Dt);
            Hero.Moving = false;
            if (Hero.Stagger<=0)
            {
                if (Playing && queued==2 && Deck.Bar!=2 && Deck.FirstMove(2)==SwordMove.Dodge)
                {
                    StopChain();
                    Start(2,aim,move);
                }
                if (!Playing)
                {
                    Hero.Aim = Direction = aim;
                    if (ChainTicks > 0 && --ChainTicks==0) { Next=0; wind=0; Note="自由练习"; }
                    if (queued>=0) Start(queued,aim,move);
                }
                if (Playing) Act(aim,move,held);
                else Walk(move,1);
            }
            if (buffer > 0 && --buffer == 0) queued = -1;
            // Switching to another bar also recompiles it and clears the buffer.
            // Keep the physical hold so it can't become a second press.
            previousHold=held;
            if (Counter) UpdateCounter();
        }
        void Walk(V move, float factor)
        {
            if (move.Length < .01f) return;
            var prev = Hero.Pos;
            Move(move * (Hero.StatValue(Stat.Speed) * factor * Dt), false);
            Hero.Moving = (Hero.Pos-prev).Length > .01f;
            Hero.Facing = move;
            Hero.Stride += (Hero.Pos-prev).Length;
        }
        void Move(V offset,bool pass)
        {
            V p = Court.Move(Hero.Pos,offset);
            if (!pass)
            {
                foreach (var e in Posts)
                {
                    V d = p-e.Pos;
                    float gap = e.Radius+10;
                    if (d.Length >= gap) continue;
                    var away = d.Length < .01f ? Direction * -1 : d.Unit;
                    p = Court.Move(p,away*(gap-d.Length));
                }
            }
            Hero.Pos=p;
        }
        void Start(int bar,V aim,V move,bool linked=false)
        {
            Deck.Switch(bar);
            FlowingIn=linked;
            queued=-1; buffer=0;
            if (Plan.Length==0) { Note="该栏为空，按 B 编排"; return; }
            Active = Next;
            ChainTicks=0;
            age=holdTicks=0;
            charged=struck=deflected=false;
            var kind = Posture;
            var tier = SwordSequence.Tier(Slot);
            bool motion = kind==SwordMove.Dodge || kind==SwordMove.Jump;
            Direction = motion && move.Length>.01f ? move : aim;
            if (Beat.Turn) Direction = Hero.Aim * -1;
            Hero.Aim=Hero.Facing=Direction;
            origin=Hero.Pos;
            carryHeight=AirHeight;
            var baseHit=WeaponProfile.Of(Skill.Magic,kind==SwordMove.Thrust?2:kind==SwordMove.Reverse?1:0);
            HalfAngle=kind==SwordMove.Thrust?0 : kind==SwordMove.Rise?.68f : kind==SwordMove.Down?.72f :
                baseHit.HalfAngle + .16f*tier + (DrawCut?.23f:0);
            Radius = baseHit.Reach + tier*7 + (DrawCut?15:0);
            Frame=Beat.From;
            Progress=0;
            Note=Beat.Title;
            SetTiming(kind,tier);
            travel=kind==SwordMove.Dodge?66+tier*29 : kind==SwordMove.Jump?(move.Length>.01f?45:0) :
                kind==SwordMove.Thrust?(tier==2?99:14+tier*15) :
                kind==SwordMove.Guard || kind==SwordMove.Charge ? 0 : (DrawCut?25:4+tier*3);
            if(kind==SwordMove.Guard)
            {
                Hero.GuardFacing=Direction;
                Hero.Guard=(length-5)*Dt;
                Hero.PerfectGuardTicks=WeavePlan.PerfectTicks;
            }
            if (kind==SwordMove.Dodge || kind==SwordMove.Jump) play?.Invoke("step");
        }

        void SetTiming(SwordMove kind,int tier)
        {
            // The sequence is authored at 30 fps, simulation runs at 60 Hz.
            // From..To is inclusive and ALREADY shortened at natural links.
            const int ticksPerFrame=2;
            // The first few frames of an exhibition take are idle, before input.
            int start=Mathf.Max(Beat.From,Beat.Clip.parts[0].start);
            if(kind<=SwordMove.Thrust)
            {
                contact=Mathf.Max(4,(Beat.Hit-start)*ticksPerFrame);
                // A late input after the blade returned to rest needs a fresh
                // windup. Only a live link can borrow the previous pose.
                if(!FlowingIn && Active>0 && !DrawCut && Beat.Link!="同向复位" && Beat.Link!="复位")
                    contact=Mathf.Max(contact,14);
                int tail=(Beat.To+1-Beat.Hit)*ticksPerFrame;
                int settle=(kind==SwordMove.Down ? 26 : 24)+tier*2;
                int recovery=Mathf.Clamp(tail,18,settle);
                // Do not lock input for the idle hold at the end of a preview.
                // Preserve the extra time for actually returning the sword to its sheath.
                if(Slot.Sheathe && Active+1<Plan.Length && Plan[Active+1].Link=="后摇收刀")
                    recovery=Mathf.Max(recovery,tail);
                // Carry the launch into the follow-up instead of landing at the seam.
                if(kind==SwordMove.Rise && tier==2 && Active+1<Plan.Length && Plan[Active+1].Link=="浮空追击")
                    recovery=Mathf.Max(recovery,tail+10);
                length=contact+recovery;
                handoff=contact+Mathf.Clamp(tail,6,recovery);
                return;
            }
            if(kind==SwordMove.Charge)
            {
                contact=Mathf.Max(4,(Beat.Hit-start)*ticksPerFrame);
                length=contact+4;
                handoff=contact+1;
                return;
            }
            // Defensive actions keep their existing gameplay windows.
            length=kind==SwordMove.Dodge ? 15+3*tier : kind==SwordMove.Jump ? 30+6*tier : 28+5*tier;
            float ratio=(Beat.Hit-Beat.From+1f)/(Beat.To-Beat.From+1f);
            contact=kind==SwordMove.Jump ? length/2 : Mathf.Clamp(Mathf.RoundToInt(length*ratio),4,length-4);
            handoff=kind==SwordMove.Dodge ? length-2 : kind==SwordMove.Jump ? length*2/3 : length-4;
        }

        void Act(V aim,V move,Press held)
        {
            var kind=Posture;
            int tier=SwordSequence.Tier(Slot);
            if (kind==SwordMove.Charge)
            {
                Hero.Aim=Direction=aim;
                Walk(move,.36f);
                if (charged && Requested(held)==Deck.Bar && holdTicks++<60) return;
            }
            ++age;
            Progress=age/(float)length;
            // Never round up to a contact pose before damage is actually applied.
            Frame=age<contact ?
                Mathf.FloorToInt(Mathf.Lerp(Beat.From,Beat.Hit,age/(float)contact)) :
                Mathf.RoundToInt(Mathf.Lerp(Beat.Hit,Beat.To,(age-contact)/(float)(length-contact)));
            if (kind==SwordMove.Guard)
            {
                Hero.Guard=Mathf.Max(0,Hero.Guard-Dt);
                Hero.PerfectGuardTicks=Mathf.Max(0,WeavePlan.PerfectTicks+1-age);
            }
            if (kind==SwordMove.Dodge) Hero.Dash=age<length-3 ? Dt : 0;
            float height=kind==SwordMove.Jump ? 26+13*tier : kind==SwordMove.Rise && tier==2?32 : 0;
            AirHeight=carryHeight*(1-Progress)+height*4*Progress*(1-Progress);
            if (travel>0)
            {
                int start = kind==SwordMove.Dodge || kind==SwordMove.Jump ? 0 : Mathf.Max(0,contact-5);
                int end = kind==SwordMove.Dodge || kind==SwordMove.Jump ? length :
                    kind==SwordMove.Thrust && tier==2 ? contact+5 : contact;
                float At(int tick)=>Mathf.SmoothStep(0,travel,Mathf.InverseLerp(start,end,tick));
                float distance=At(age)-At(age-1);
                if(distance>0) Move(Direction*distance,Hero.Dash>0 || AirHeight>12 || kind==SwordMove.Thrust && tier==2);
            }
            if (age==contact-3 && kind<=SwordMove.Thrust)
                play?.Invoke(DrawCut?"draw":kind==SwordMove.Thrust?"stab":kind==SwordMove.Down?"spin":"slash");
            if (age==contact)
            {
                if (kind==SwordMove.Charge)
                {
                    charged=true;
                    wind=Slot.Count;
                    Note="已蓄满";
                    play?.Invoke("mark");
                }
                else if (kind<=SwordMove.Thrust) Strike(tier);
            }
            int next=Active+1;
            bool hasNext=next<Plan.Length;
            bool release=kind==SwordMove.Charge && hasNext;
            bool connect=hasNext && (queued==Deck.Bar || Requested(held)==Deck.Bar || release || deflected);
            bool join=hasNext && Plan[next].Link!="复位" && Plan[next].Link!="同向复位";
            int seam = deflected && kind==SwordMove.Guard ? age : handoff;
            if (age<length && !(connect && join && age>=seam)) return;
            bool stanceOnly=hasNext && (Plan[next].Link=="后摇收刀" || Plan[next].Link=="空中借力" ||
                Plan[next].Link=="空中接招" || Plan[next].Link=="浮空追击" || Plan[next].Link=="空中下劈" ||
                Plan[next].Turn);
            Hero.Dash=Hero.Guard=0;
            Hero.PerfectGuardTicks=0;
            Active=-1;
            Next=hasNext && (connect || !stanceOnly) ? next : 0;
            ChainTicks=Next>0?28:0;
            if (!connect) AirHeight=0;
            if (!hasNext) wind=0;
            if (connect)
            {
                Start(Deck.Bar,aim,move,join);
            }
        }

        void Strike(int tier)
        {
            var kind=Posture;
            var profile=WeaponProfile.Of(Skill.Magic, kind==SwordMove.Thrust?2:kind==SwordMove.Reverse?1:0);
            float power=profile.Damage * (1+.10f*(Slot.Count-1)+.23f*tier)*(1+.17f*wind) *
                (DrawCut?1.55f:kind==SwordMove.Down?1.28f:1);
            wind=0;
            foreach (var target in Posts)
            {
                bool hit=kind==SwordMove.Thrust ? WeaponCombat.InLane(Hero,target,Radius,9+tier*2) :
                    WeaponCombat.InCone(Hero,target,Radius,Mathf.Cos(HalfAngle));
                if (!hit && kind==SwordMove.Thrust && tier==2)
                    hit=(Court.Nearest(target.Pos,origin,Hero.Pos)-target.Pos).Length<=target.Radius+9 &&
                        Court.Clear(origin,target.Pos);
                if(!hit) continue;
                struck=true;
                bool critical=rng.Next(100)<Hero.StatValue(Stat.Crit);
                // The base sword borrows Magic's body atlas, not the rare weapon's lightning affix.
                combat.Damage.Apply(Hero,target,Hero.StatValue(Stat.Attack)*power*
                    (critical?Hero.StatValue(Stat.Multiplier)*.01f:1),critical);
                combat.Effects.Interrupt(target,kind==SwordMove.Rise?.42f:.14f,kind==SwordMove.Rise);
                if(kind==SwordMove.Down) target.Air=0;
                target.Hp=target.HpMax;
                freeze=Mathf.Max(freeze,critical?4:2);
            }
            if (!struck) { Whiffs++; Note="空挥"; }
        }

        // Optional drill. Lock the shot before release and sweep its segment each tick.
        void UpdateCounter()
        {
            var p=Posts[0].Pos;
            if (--Threat==30)
            {
                BoltFrom=p;
                BoltDir=(Hero.Pos-p).Unit;
                play?.Invoke("warn");
            }
            if (Threat<=0)
            {
                Threat=126;
                BoltPos=BoltFrom;
                boltTime=94;
                play?.Invoke("stab");
            }
            if (boltTime<=0) return;
            --boltTime;
            var next=BoltPos+BoltDir*5;
            if (!Court.Clear(BoltPos,next)) { boltTime=0; return; }
            if ((Court.Nearest(Hero.Pos,BoltPos,next)-Hero.Pos).Length<13 && AirHeight<14)
            {
                boltTime=0;
                if (Hero.Dash>0) Emit("evade",Hero.Pos,BoltPos,0,Hero.Id,0);
                else combat.Vitals.Hurt(Hero,.5f,BoltDir);
                if(Hero.Hp<=0) Hero.Hp=Hero.HpMax;
            }
            BoltPos=next;
        }
        void Emit(string kind,V from,V to,float value,int owner,int step)
        {
            switch(kind)
            {
                case "hit": case "crit": Hits++; Damage+=Mathf.CeilToInt(value); break;
                case "parry":
                    deflected=true;
                    Parries++;
                    freeze=3;
                    Note=value>0?"完美弹反":"格挡";
                    break;
                case "evade": Note="闪避成功"; break;
                case "hurt": Received++; StopChain(); Note="受击"; break;
                default: return;
            }
            Events.Add(new Cue{Kind=kind,From=from,To=to,Tick=Ticks,Owner=owner,Value=value});
            play?.Invoke(kind=="evade"?"step":kind);
        }
    }
}
