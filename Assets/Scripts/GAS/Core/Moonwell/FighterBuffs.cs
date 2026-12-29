using System;
using static RogueLike25D.Moonwell.Skill;
using static RogueLike25D.Moonwell.CombatClock;

namespace RogueLike25D.Moonwell
{
    // No global buff list. Timers belong to the fighter and are included in snapshots.
    public static class FighterBuffs
    {
        public static void Gain(Fighter f, float amount) => f.Fury = Math.Min(100, f.Fury + amount);

        public static void Tick(Fighter f)
        {
            f.RallyTime = Down(f.RallyTime);
            f.FocusTime = Down(f.FocusTime);
            f.Hunt = Down(f.Hunt);
            f.Waves = Down(f.Waves);
            f.Thunder = Down(f.Thunder);
            f.Counter = Down(f.Counter);
            f.Return = Down(f.Return);
            f.ShieldTime = Down(f.ShieldTime);
            if (f.ShieldTime <= 0) f.Shield = 0;
        }

        public static void OnCast(Fighter f)
        {
            f.FocusTime = 3;
            Gain(f, 7);
        }

        public static void ApplyRally(Fighter f)
        {
            f.RallyTime = 5;
            f.Shield = Math.Max(.5f, f.Shield);
            f.ShieldTime = Math.Max(5, f.ShieldTime);
        }

        public static void ApplyThunder(Fighter f) => f.Thunder = 6;
        public static void ApplyWaves(Fighter f) => f.Waves = 6;
        public static void ApplyHunt(Fighter f) => f.Hunt = 3.5f + .6f * f.Rank(Hunt);
        public static void BeginScale(Fighter f) { f.Scale = 3; f.Stored = 0; }

        public static float ConsumeAttackPeriod(Fighter f, float period)
        {
            if (f.RallyTime > 0) period /= 1.2f + .07f * f.Rank(Rally);
            if (f.Rank(Triple) > 0 && f.Fast > 0) { period *= .65f; f.Fast--; }
            return period;
        }

        public static float OnBasicImpact(Fighter f, float mult)
        {
            f.Rhythm = (f.Rhythm + 1) % 3;
            if (f.Rhythm == 0) mult *= 1 + .25f * f.Stack(Blessing.Tempo);
            if (f.ReprisalReady)
            {
                mult *= 1 + .45f * f.Stack(Blessing.Reprisal);
                f.ReprisalReady = false;
            }
            return mult;
        }

        public static void BarrierFor(Fighter f, bool collision)
        {
            int rank = f.Rank(Barrier);
            if (rank == 0) return;
            f.Shield = Math.Max(f.Shield, .5f * ((rank + 1) / 2) * (collision ? 2 : 1));
            f.ShieldTime = 3 + .5f * rank;
        }
    }
}
