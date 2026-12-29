using System;
using System.Collections.Generic;
using static RogueLike25D.Moonwell.CombatClock;

namespace RogueLike25D.Moonwell
{
    public sealed class EnemyEffects
    {
        readonly IReadOnlyList<Fighter> players;
        readonly DamageResolver damage;
        readonly CombatCue emit;

        public EnemyEffects(IReadOnlyList<Fighter> players, DamageResolver damage, CombatCue emit)
        {
            this.players = players;
            this.damage = damage;
            this.emit = emit;
        }

        public void Shred(Enemy e, float seconds, float amount)
        {
            if (amount > e.Shred) emit("shred", e.Pos);
            e.ArmorTime = Math.Max(e.ArmorTime, seconds);
            e.Shred = Math.Max(e.Shred, amount);
        }

        // Refresh duration and ownership without moving the periodic tick or reducing strength.
        public static void ApplyBleed(Fighter source, Enemy e, int rank)
        {
            e.Stacks = Math.Min(3, e.Stacks + 1);
            e.Bleed = 3;
            e.BleedDamage = Math.Max(e.BleedDamage, source.StatValue(Stat.Attack) * (.087f + .03f * rank));
            e.BleedOwner = source.Id;
        }

        public bool Interrupt(Enemy e, float duration, bool lift = false)
        {
            if (e.Boss)
            {
                emit("resist", e.Pos);
                e.Poise += lift ? 34 : 16;
                if (e.Poise >= 100)
                {
                    e.Poise = 0;
                    Shred(e, 3, .45f);
                    emit("breakGuard", e.Pos);
                }
                return false;
            }
            e.Block = e.Feint = 0;
            e.FollowUp = e.Retaliate = false;
            e.Decide = e.Windup = e.Strike = e.Travel = 0;
            e.Marks = Array.Empty<V>();
            e.ShotPaths = Array.Empty<EnemyShotPath>();
            e.Cooldown = Math.Max(.45f, e.Cooldown);
            e.Stun = Math.Max(e.Stun, duration);
            if (lift) e.Air = .42f;
            return true;
        }

        public void Freeze(Enemy target, float seconds)
        {
            if (Interrupt(target, seconds) && target.Hp > 0)
                target.Frozen = Math.Max(target.Frozen, seconds);
        }

        public void Paralyze(Enemy target, float seconds)
        {
            if (Interrupt(target, seconds)) target.Paralyzed = Math.Max(target.Paralyzed, seconds);
        }

        public void Tick(Enemy e)
        {
            e.FlinchLock = Down(e.FlinchLock);
            e.Flash = Down(e.Flash);
            e.Shock = Down(e.Shock);
            e.Stun = Down(e.Stun);
            if (e.Air > 0 && (e.Air = Down(e.Air)) == 0) emit("land", e.Pos);
            e.Paralyzed = Down(e.Paralyzed);
            if (e.Frozen > 0 && (e.Frozen = Down(e.Frozen)) == 0) emit(Cue.Thaw, e.Pos);
            e.ArmorTime = Down(e.ArmorTime);
            if (e.ArmorTime <= 0) e.Shred = 0;
            if (e.Bleed <= 0) return;
            e.Bleed = Down(e.Bleed);
            e.BleedTick -= Step;
            if (e.BleedTick <= 0)
            {
                e.BleedTick = .5f;
                for (int i = 0; i < players.Count; i++)
                {
                    var source = players[i];
                    if (source.Id != e.BleedOwner) continue;
                    damage.Apply(source, e, e.Stacks * e.BleedDamage);
                    break;
                }
            }
            if (e.Bleed <= 0) { e.Stacks = 0; e.BleedDamage = 0; }
        }
    }
}
