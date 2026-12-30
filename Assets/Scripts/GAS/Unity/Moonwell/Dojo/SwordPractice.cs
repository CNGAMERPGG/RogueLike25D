using System;
using UnityEngine;

namespace RogueLike25D.GAS
{
    // A separate fixed clock. No MatchHost, rewards, global time scale or combat state.
    internal sealed class SwordPractice : IDisposable
    {
        internal readonly SwordDeck Deck;
        internal readonly SwordAtlas Atlas;
        internal SwordBeat[] Plan { get; private set; }
        internal SwordFrame Pose { get; private set; }
        internal readonly Vector2 Target = new Vector2(227,158);
        internal Vector2 Feet { get; private set; }
        internal int Facing { get; private set; } = 1;
        internal int Active { get; private set; }
        internal int Frame { get; private set; }
        internal int Hits, Damage, LastHit, Whiffs, Rebound, LiftTicks;
        internal float Lift, Recoil, Speed = 1;
        internal bool Loop, Paused, Effects = true, Examples;
        internal string Note;
        internal bool Playing => Active >= 0;
        internal bool ShowSpark => Playing && (Rebound > 0 || Beat.Kind == "guard" || Beat.Kind == "store");
        internal SwordBeat Beat => Plan[Active];
        internal int Elapsed { get; private set; }
        internal int Duration { get; private set; }
        internal int WindUp;
        readonly Action<string> sound;
        readonly SwordClip idle, walk;
        float clock, walkIndex, liftPeak;
        int liftDuration, impulse, repeat;
        internal SwordPractice(Action<string> play, bool persist)
        {
            sound = play;
            Atlas = new SwordAtlas();
            idle = Atlas.Get("H0");
            walk = Atlas.Get("Walk");
            Deck = new SwordDeck(persist);
            Deck.Changed = Compile;
            Compile();
        }
        public void Dispose() { Deck.Save(); Atlas.Dispose(); }
        void Compile()
        {
            Plan = SwordSequence.Compile(Atlas,Deck.Slots);
            Duration = 0;
            foreach (var beat in Plan) Duration += beat.To - beat.From + 1;
            Reset();
        }
        internal void Reset()
        {
            Feet = new Vector2(138,158);
            Facing = 1;
            Pose = idle.frames[0];
            Active = -1;
            Hits = Damage = LastHit = Whiffs = Elapsed = repeat = WindUp = 0;
            Rebound = LiftTicks = 0;
            Lift = Recoil = clock = walkIndex = 0;
            Paused = false;
            Note = Plan.Length == 0 ? "点击动作，添加第一招" : "准备就绪";
        }
        internal bool Start(int bar, bool center)
        {
            if (Playing && !center) return false;
            Vector2 last = Feet;
            Deck.Switch(bar);
            Reset();
            if (!center) Feet = last;
            if (Plan.Length == 0) return false;
            Examples = false;
            Begin(0);
            return true;
        }

        void Begin(int i)
        {
            bool same = Playing && Beat.Clip == Plan[i].Clip && Beat.To+1 == Plan[i].From;
            Active = i;
            if (!same) Facing = Feet.x <= Target.x ? 1 : -1;
            Frame = Beat.From;
            Note = Beat.Title;
            Place(same);
        }
        void Place(bool contiguous)
        {
            var next = Beat.Clip.frames[Frame];
            if (contiguous) Feet = Bound(Feet + new Vector2((next.x-Pose.x)*Facing, next.y-Pose.y));
            Pose = next;
            ++Elapsed;
            if (Frame == Beat.Hit) Resolve();
            if (Frame == Beat.Hit-2 && Beat.Kind != "guard" && Beat.Kind != "store")
            {
                sound?.Invoke(Beat.Kind == "stab" ? "stab" : Beat.Kind == "jump" || Beat.Kind == "dash" ? "step" :
                    Beat.Title.Contains("居合") ? "draw" : Beat.Kind == "slam" ? "spin" : "slash");
            }
        }

        static Vector2 Bound(Vector2 p) => new Vector2(Mathf.Clamp(p.x,49,335),Mathf.Clamp(p.y,144,191));
        internal void Walk(Vector2 input,float dt)
        {
            if (Playing || Paused) return;
            if (input.sqrMagnitude < .02f)
            {
                Pose = idle.frames[(int)(Time.unscaledTime*7) % 5];
                return;
            }
            repeat = 0;
            Feet = Bound(Feet + Vector2.ClampMagnitude(input,1) * (112*dt));
            if (Mathf.Abs(input.x) > .05f) Facing = input.x>0 ? 1 : -1;
            walkIndex = (walkIndex+dt*30) % walk.frames.Length;
            Pose = walk.frames[(int)walkIndex];
        }
        internal void Tick(float seconds)
        {
            if (Paused) return;
            clock += Mathf.Clamp(seconds,0,.2f)*Speed*30;
            while (clock >= 1) { clock -= 1; Step(); }
        }
        internal void SingleStep()
        {
            if (!Playing) Start(Deck.Bar,true);
            else Step();
            Paused = Playing;
            clock = 0;
        }
        internal void Step()
        {
            if (Rebound > 0) Rebound--;
            Recoil = impulse * Mathf.Sin((9-Rebound)*Mathf.PI/9)*Rebound*1.1f;
            if (LiftTicks > 0)
            {
                LiftTicks--;
                float t = 1-LiftTicks/(float)liftDuration;
                Lift = liftPeak*4*t*(1-t);
            }
            if (!Playing)
            {
                if (repeat>0 && --repeat==0 && Loop) Start(Deck.Bar,true);
                return;
            }
            if (Frame < Beat.To) { ++Frame; Place(true); return; }
            if (Active+1 < Plan.Length) { Begin(Active+1); return; }
            Active = -1;
            Pose = idle.frames[0];
            Facing = Feet.x<=Target.x ? 1 : -1;
            Note = Whiffs>0 ? "空挥 " + Whiffs + " 次" : "连段结束";
            repeat = Loop ? 14 : 0;
        }
        void Resolve()
        {
            var beat = Beat;
            var slot = Deck.Slots[Active];
            switch (beat.Kind)
            {
                case "guard": sound?.Invoke("parry"); Note = "格挡成功"; return;
                case "store": sound?.Invoke("mark"); WindUp = slot.Count; Note = "蓄力完成"; return;
                case "jump": case "dash": return;
            }

            // The dummy stands on the same ground in every take. Sweep the real blade span
            // at contact. A reverse cut after a through-stab reaches behind the fighter.
            var strike = beat.Clip.Strike(Frame);
            float reach = strike.tipX-Pose.x;
            float dx = (Target.x-Feet.x)*Facing * (reach<0 ? -1 : 1);
            float tipY = Feet.y + strike.tipY;
            float dummyBase = Target.y + 12 - Lift;
            bool meets = dx >= -12 && dx <= Mathf.Abs(reach)+18 && Mathf.Abs(Feet.y-Target.y)<=22 &&
                         tipY >= dummyBase-80 && tipY <= dummyBase+7;
            int charge = WindUp;
            WindUp = 0;
            if (!meets)
            {
                Whiffs++; Note = "空挥"; Rebound = 0; Recoil = 0;
                return;
            }
            int tier = SwordSequence.Tier(slot);
            float power = slot.Move == SwordMove.Down ? 1.25f : slot.Move == SwordMove.Thrust ? 1.1f : 1;
            if (beat.Title.Contains("居合")) power *= 1.6f;
            LastHit = Mathf.RoundToInt((100 + 12*(slot.Count-1) + (tier==1 ? 45 : tier==2 ? 170 : 0)) * power * (1+.18f*charge));
            Damage += LastHit;
            Hits++;
            Rebound = 9;
            impulse = (reach<0 ? -1 : 1)*Facing;
            if (beat.Kind == "rise")
            {
                liftPeak = tier==2 && Pose.j>0 ? 46 : 29;
                LiftTicks = liftDuration = liftPeak>35 ? 22 : 16;
            }
            else if (beat.Kind == "air" && Lift>0)
            {
                liftPeak = Lift+3;
                liftDuration=20; LiftTicks=10;
            }
            else if (beat.Kind == "airdown" || beat.Kind=="slam")
            {
                LiftTicks=0; Lift=0;
            }
            Note = beat.Title;
            sound?.Invoke("hit");
        }
    }
}
