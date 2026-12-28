using System;

namespace RogueLike25D.Moonwell
{
    public sealed partial class BladeSession
    {
        // Life and shields are exact multiples of half a heart. Fractional gains live only in meters.
        void ChargeHeal(Fighter f, ref float meter, float points)
        {
            if (f.Hp <= 0 || f.Hp >= f.HpMax) return;
            float before = f.Hp;
            meter += points;
            while (meter >= 100 && f.Hp < f.HpMax) { meter -= 100; f.Hp += .5f; }
            if (f.Hp > before) Emit("recover", f.Pos, default, f.Hp - before, f.Id);
            meter = Math.Min(meter, 99.99f);
        }
        void LoseHearts(Fighter f, float amount)
        {
            if (amount <= 0) return;
            f.Hp = Math.Max(0, f.Hp - amount);
            f.HitFlash = .23f;
            if (f.Hp > 0 && f.Hp <= 2 && f.Stack(Blessing.Spring) > 0 && !f.SpringUsed)
            { f.SpringUsed = true; f.Hp += .5f * f.Stack(Blessing.Spring); Emit("spring", f.Pos, default, 0, f.Id); }
            Emit(f.Hp <= 0 ? "fall" : "hurt", f.Pos, default, amount, f.Id);
        }
        void TickHearts(Fighter f)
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
            ChargeHeal(f, ref f.RegenCharge, f.Stats[4] * Dt);
        }
        void Hurt(Fighter f, float amount, V direction, bool contact = false)
        {
            if (f.Hp <= 0) return;
            if (f.Guard > 0 || f.Dash > 0)
            {
                if (f.Guard > 0 && f.GuardSlot >= 0)
                {
                    // Only refund the action that opened this guard, never a dodge or shield.
                    f.Cd[f.GuardSlot] = 0;
                    if (f.Slots[f.GuardSlot] == Skill.Parry) f.Counter = 1.45f;
                    f.Guard = 0;
                    var towardAttack = direction.Length > .001f ? direction.Unit * -1 : f.Aim;
                    Emit("parry", f.Pos, f.Pos + towardAttack, 0, f.Id);
                }
                else Emit("guard", f.Pos, default, 0, f.Id);
                if (f.Dash > 0) { f.Fast = 3; Emit("evade", f.Pos, f.Pos - direction.Unit * 38, 0, f.Id); }
                f.ReprisalReady = f.Stack(Blessing.Reprisal) > 0; f.ReadyStrike = f.Rank(Skill.Riposte) > 0;
                if (f.Debt > 0 && f.Rank(Skill.Delay) > 0) Emit("cleanse", f.Pos);
                f.Debt = Math.Max(0, f.Debt - .5f * f.Rank(Skill.Delay));
                f.ContactGrace = Math.Max(f.ContactGrace, .25f);
                Gain(f, 20); return;
            }
            if (f.Immunity > 0) return;
            f.Immunity = .8f;
            if (f.Scale > 0)
            {
                f.ScaleCharge += amount * .55f;
                float saved = .5f * (int)(2 * f.ScaleCharge);
                f.ScaleCharge -= saved;
                f.Stored = Math.Min(42 + 24 * f.Rank(Skill.Scale), f.Stored + saved * 48);
                amount -= saved;
                if (saved > 0) Emit("store", f.Pos);
            }
            float absorbed = Math.Min(amount, f.Shield);
            f.Shield -= absorbed; amount -= absorbed;
            if (absorbed > 0) Emit("absorb", f.Pos, f.Pos - direction.Unit, f.Shield);
            if (amount > 0)
            {
                if (f.ArmorCharge >= 100) { f.ArmorCharge -= 100; amount -= .5f; }
                f.ArmorCharge += f.Stats[2];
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
                Emit("stagger", f.Pos, default, f.Stagger, f.Id);
            }
            int rank = f.Rank(Skill.Delay);
            if (amount > 0 && rank > 0)
            {
                if (f.Debt == 0) f.DebtTime = 3 + .25f * (rank - 1);
                f.Debt += .5f; amount -= .5f;
                Emit("defer", f.Pos);
            }
            if (amount > 0) LoseHearts(f, amount);
            else if (f.Debt == 0) Emit("guard", f.Pos, default, 0, f.Id);
        }
        void Contacts()
        {
            foreach (var e in enemies)
            {
                if (e.Hp <= 0 || e.Stun > 0 || e.Air > 0 || e.Travel > 0 || e.ContactLock > 0 ||
                   e.Vulnerable > 0 || e.Feint > 0 || e.Windup > 0 && e.Attack == Pattern.Thrust) continue;
                foreach (var f in players)
                {
                    var delta = f.Pos - e.Pos;
                    if (f.Hp <= 0 || f.Dash > 0 || f.Immunity > 0 || f.ContactGrace > 0 ||
                        delta.Length > e.Radius + 12 || !Court.Clear(f.Pos, e.Pos)) continue;
                    var n = delta.Length < .01f ? e.Dir : delta.Unit;
                    Hurt(f, .5f, n, true);
                    if (!e.Boss && e.Windup <= 0)
                        Travel(e, Court.Move(e.Pos, n * (-17), e.Radius, false), .13f, true);
                    e.ContactLock = .8f;
                }
            }
        }
    }
}
