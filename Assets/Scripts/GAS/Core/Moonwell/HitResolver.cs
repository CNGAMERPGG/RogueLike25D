using System;
using System.Collections.Generic;
using static RogueLike25D.Moonwell.Skill;

namespace RogueLike25D.Moonwell
{
    public enum HitKind { Spell, Blade, Wave, Backstab }

    // The order here is gameplay. Visual consumers must never decide the outcome of a hit.
    public sealed class HitResolver
    {
        readonly IReadOnlyList<Enemy> enemies;
        readonly Func<V, V, bool> clear;
        readonly Func<int, int> roll;
        readonly DamageResolver damage;
        readonly EnemyEffects effects;
        readonly PlayerVitals vitals;
        readonly ElementReactions reactions;
        readonly CombatCue emit;

        internal HitResolver(IReadOnlyList<Enemy> enemies, Func<V, V, bool> clear, Func<int, int> roll,
            DamageResolver damage, EnemyEffects effects, PlayerVitals vitals, ElementReactions reactions, CombatCue emit)
        {
            this.enemies = enemies;
            this.clear = clear;
            this.roll = roll;
            this.damage = damage;
            this.effects = effects;
            this.vitals = vitals;
            this.reactions = reactions;
            this.emit = emit;
        }

        public void Resolve(Fighter f, Enemy e, float baseDamage, HitKind kind)
        {
            if (e.Hp <= 0) return;
            bool blade = kind == HitKind.Blade || kind == HitKind.Backstab;
            bool back = kind == HitKind.Backstab || (f.Pos - e.Pos).Unit.Dot(e.Dir) < -.38f;
            if (kind != HitKind.Spell && !back && e.Block > 0)
            {
                e.Retaliate = true;
                e.Block = 0;
                e.Cooldown = .06f;
                e.Decide = 0;
                emit("block", e.Pos);
                return;
            }

            // Hunt marks BEFORE the roll. Guaranteed crits must not advance the session RNG.
            bool guaranteed = f.Hunt > 0;
            if (guaranteed)
            {
                if (e.Stacks == 0) EnemyEffects.ApplyBleed(f, e, 0);
                emit("hunt", e.Pos);
            }
            bool crit = guaranteed || roll(100) < f.StatValue(Stat.Crit);
            if (blade && e.Hp > .75f * e.HpMax) baseDamage *= 1 + .18f * f.Rank(Ambush);
            damage.Apply(f, e, baseDamage * (crit ? f.StatValue(Stat.Multiplier) / 100 : 1), crit);

            // Lifesteal and splash are allowed on lethal strikes. Enchants require a surviving target.
            if (blade) OnContact(f, e, baseDamage);
            if (kind == HitKind.Spell || e.Hp <= 0) return;
            if (blade) Flinch(f, e, kind == HitKind.Backstab);
            Enchant(f, e, blade);
            if (blade) FollowUp(f, e, back);
        }

        void OnContact(Fighter f, Enemy e, float baseDamage)
        {
            if (f.Rank(Siphon) > 0 && ++f.LeechHits % 4 == 0)
                vitals.Drain(f, e, 12 + 8 * f.Rank(Siphon));
            if (f.Rank(Reverb) == 0) return;
            for (int i = 0; i < enemies.Count; i++)
            {
                var other = enemies[i];
                if (other == e || other.Hp <= 0 || (other.Pos - e.Pos).Length > 78 || !clear(e.Pos, other.Pos)) continue;
                damage.Apply(f, other, baseDamage * (.09f + .06f * f.Rank(Reverb)));
                emit("echoHit", e.Pos, other.Pos);
            }
        }

        void Flinch(Fighter f, Enemy e, bool forceBack)
        {
            if (e.Boss || e.Travel > 0 || e.FlinchLock > 0 || e.Strike > 0) return;
            bool finisher = f.Spin > 0 || forceBack || f.ChargeSlot >= 0;
            if (e.Windup > 0 && !finisher) return;
            e.FlinchLock = .86f;
            effects.Interrupt(e, finisher ? .18f : .105f);
        }

        void Enchant(Fighter f, Enemy e, bool blade)
        {
            if (f.Rank(Bleed) > 0) EnemyEffects.ApplyBleed(f, e, f.Rank(Bleed));
            bool electric = f.Rank(Lightning) > 0 || SkillCatalog.Get(f.Slots[0]).Weapon?.Lightning == true;
            if (!electric && f.Thunder <= 0) return;
            float power = f.MagicDamage() * (.32f + .09f * f.Rank(Lightning)
                + .075f * f.Rank(Thunder) * (f.Thunder > 0 ? 1 : 0));
            reactions.Strike(f, e, power);
            if (blade && electric && f.Thunder > 0) reactions.Fork(f, e, f.MagicDamage() * .37f);
        }

        void FollowUp(Fighter f, Enemy e, bool back)
        {
            float attack = f.StatValue(Stat.Attack);
            if (f.ReadyStrike)
            {
                f.ReadyStrike = false;
                damage.Apply(f, e, attack * (.55f + .2f * f.Rank(Riposte)));
                emit("riposte", e.Pos + e.Dir * (-35), e.Pos);
                back = true;
            }
            if (f.Rank(Back) > 0)
            {
                if (back) e.WeakOwner = f.Id;
                else if (e.WeakOwner == f.Id)
                {
                    e.WeakOwner = 0;
                    emit("weakHit", e.Pos);
                    damage.Apply(f, e, attack * (.75f + .25f * f.Rank(Back)));
                }
            }
            if (f.Rank(Edge) > 0)
            {
                if ((e.Pos - f.Pos).Length > .78f * WeaponProfile.Of(f.Slots[0]).Reach)
                    effects.Shred(e, 2, .06f + .04f * f.Rank(Edge));
                else FighterBuffs.Gain(f, 3);
            }
        }
    }
}
