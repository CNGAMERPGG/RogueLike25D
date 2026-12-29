using System;

namespace RogueLike25D.Moonwell
{
    // Terminal damage only. DoT, splash and lightning must not roll crit or trigger blade passives.
    public sealed class DamageResolver
    {
        readonly CombatCue emit;
        public DamageResolver(CombatCue emit) { this.emit = emit ?? throw new ArgumentNullException(nameof(emit)); }

        public static float Calculate(Fighter f, Enemy e, float amount)
        {
            if (e.Hp <= 0 || amount <= 0) return 0;
            if (e.Hp < e.HpMax * .35f) amount *= 1 + .15f * f.Stack(Blessing.Mercy);
            if (e.Stun > 0 || e.Shred > 0 || e.Vulnerable > 0) amount *= 1 + .18f * f.Stack(Blessing.Breaker);
            if (f.FocusTime > 0) amount *= 1 + .1f * f.Stack(Blessing.Focus);
            return amount * (1 + e.Shred + (e.Vulnerable > 0 ? .35f : 0));
        }

        // Return actual HP removed; the number cue continues to include overkill.
        public float Apply(Fighter f, Enemy e, float amount, bool critical = false)
        {
            float n = Calculate(f, e, amount);
            if (n <= 0) return 0;
            float before = e.Hp;
            e.Hp = Math.Max(0, e.Hp - n);
            e.Alert = true;
            e.Flash = .105f;
            emit(critical ? "crit" : "hit", e.Pos, f.Pos, n, f.Id);
            if (e.Hp <= 0)
            {
                if (e.Frozen > 0) emit(Cue.Thaw, e.Pos);
                f.Kills++;
                f.Cd[0] = Math.Max(0, f.Cd[0] - .35f * f.Stack(Blessing.Tide));
                FighterBuffs.Gain(f, 8);
                emit("break", e.Pos, default, 0, f.Id);
            }
            return before - e.Hp;
        }
    }
}
