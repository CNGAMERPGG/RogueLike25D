using System;
using static RogueLike25D.Moonwell.CombatClock;

namespace RogueLike25D.Moonwell
{
    public sealed class PlayerVitals
    {
        readonly CombatCue emit;
        public PlayerVitals(CombatCue emit) { this.emit = emit ?? throw new ArgumentNullException(nameof(emit)); }

        public void Drain(Fighter f, Enemy e, float points)
        {
            if (points > 0 && f.Hp > 0 && f.Hp < f.HpMax) emit("drain", e.Pos, f.Pos, 0, f.Id);
            ChargeHeal(f, ref f.DrainCharge, points);
        }
        // Life and shields are exact multiples of half a heart. Fractional gains live only in meters.
        void ChargeHeal(Fighter f, ref float meter, float points)
        {
            if (f.Hp <= 0 || f.Hp >= f.HpMax) return;
            float before = f.Hp;
            meter += points;
            while (meter >= 100 && f.Hp < f.HpMax) { meter -= 100; f.Hp += .5f; }
            if (f.Hp > before) emit("recover", f.Pos, default, f.Hp - before, f.Id);
            meter = Math.Min(meter, 99.99f);
        }
        void LoseHearts(Fighter f, float amount)
        {
            if (amount <= 0) return;
            f.Hp = Math.Max(0, f.Hp - amount);
            f.HitFlash = .23f;
            if (f.Hp > 0 && f.Hp <= 2 && f.Stack(Blessing.Spring) > 0 && !f.SpringUsed)
            { f.SpringUsed = true; f.Hp += .5f * f.Stack(Blessing.Spring); emit("spring", f.Pos, default, 0, f.Id); }
            emit(f.Hp <= 0 ? "fall" : "hurt", f.Pos, default, amount, f.Id);
        }
        public void Tick(Fighter f)
        {
            f.Immunity = Down(f.Immunity);
            f.ContactGrace = Down(f.ContactGrace);
            if (f.Recoil.Length > .1f)
            {
                f.Pos = Court.Move(f.Pos, f.Recoil * .25f);
                f.Recoil *= .75f;
            }
            if (f.Debt > 0 && (f.DebtTime = Down(f.DebtTime)) == 0)
            {
                LoseHearts(f, f.Debt);
                f.Debt = 0;
            }
            ChargeHeal(f, ref f.RegenCharge, f.StatValue(Stat.Regen) * Step);
        }
        public void Hurt(Fighter f, float amount, V direction, bool contact = false)
        {
            if (f.Hp <= 0) return;
            if ((f.Guard > 0 && (f.Forge == null || f.Aim.Dot(direction.Unit) <= .05f)) || f.Dash > 0)
            {
                if (f.Guard > 0 && f.GuardSlot >= 0)
                {
                    // Only refund the action that opened this guard, never a dodge or shield.
                    f.Cd[f.GuardSlot] = 0;
                    if (f.Slots[f.GuardSlot] == Skill.Parry) f.Counter = 1.45f;
                    f.Guard = 0;
                    var towardAttack = direction.Length > .001f ? direction.Unit * -1 : f.Aim;
                    emit("parry", f.Pos, f.Pos + towardAttack, 0, f.Id);
                }
                else emit("guard", f.Pos, default, 0, f.Id);
                if (f.Dash > 0) { f.Fast = 3; emit("evade", f.Pos, f.Pos - direction.Unit * 38, 0, f.Id); }
                f.ReprisalReady = f.Stack(Blessing.Reprisal) > 0; f.ReadyStrike = f.Rank(Skill.Riposte) > 0;
                if (f.Debt > 0 && f.Rank(Skill.Delay) > 0) emit("cleanse", f.Pos);
                f.Debt = Math.Max(0, f.Debt - .5f * f.Rank(Skill.Delay));
                f.ContactGrace = Math.Max(f.ContactGrace, .25f);
                FighterBuffs.Gain(f, 20); return;
            }
            if (f.Immunity > 0) return;
            f.Immunity = .8f;
            if (f.Forge != null && f.Forge.Sanctuary)
            {
                var build = f.Forge;
                build.GuardMeter += amount * .25f;
                float saved = .5f * (int)(build.GuardMeter * 2);
                build.GuardMeter -= saved;
                build.Saved += saved;
                amount -= saved;
            }
            if (f.Scale > 0)
            {
                f.ScaleCharge += amount * .55f;
                float saved = .5f * (int)(2 * f.ScaleCharge);
                f.ScaleCharge -= saved;
                f.Stored = Math.Min(42 + 24 * f.Rank(Skill.Scale), f.Stored + saved * 48);
                amount -= saved;
                if (saved > 0) emit("store", f.Pos);
            }
            float absorbed = Math.Min(amount, f.Shield);
            f.Shield -= absorbed; amount -= absorbed;
            if (absorbed > 0) emit("absorb", f.Pos, f.Pos - direction.Unit, f.Shield);
            if (amount > 0)
            {
                if (f.ArmorCharge >= 100) { f.ArmorCharge -= 100; amount -= .5f; }
                f.ArmorCharge += f.StatValue(Stat.Armor);
            }
            if (amount > 0)
            {
                f.Stagger = contact ? .12f : amount >= 1.5f ? .32f : amount >= 1 ? .26f : .18f;
                f.Recoil = direction.Unit * (contact ? 22 : amount >= 1 ? 27 : 14);
                // Damage and recoil still apply, but cannot cancel committed basic attacks.
                if (f.InBasic) f.Recoil *= .32f;
                else
                {
                    f.Winding = false; f.BasicLength = f.ArtTime = 0;
                    f.Spin = 0; f.ChargeSlot = -1; f.Moving = false;
                    f.Charge = f.AttackTime = f.SpinTime = f.HookDelay = 0;
                }
                emit("stagger", f.Pos, default, f.Stagger, f.Id);
            }
            int rank = f.Rank(Skill.Delay);
            if (amount > 0 && rank > 0)
            {
                if (f.Debt == 0) f.DebtTime = 3 + .25f * (rank - 1);
                f.Debt += .5f; amount -= .5f;
                emit("defer", f.Pos);
            }
            if (amount > 0) LoseHearts(f, amount);
            else if (f.Debt == 0) emit("guard", f.Pos, default, 0, f.Id);
        }
    }
}
