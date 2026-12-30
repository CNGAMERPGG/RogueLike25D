using System;
using System.Collections.Generic;
using static RogueLike25D.Moonwell.Skill;

namespace RogueLike25D.Moonwell
{
    // Resolves common attack timing and hit shapes. Weapon-specific effects live in the catalog.
    public sealed class WeaponCombat : IWeaponActions
    {
        const float Dt = CombatClock.Step;
        readonly IReadOnlyList<Enemy> enemies;
        readonly CombatRules combat;
        readonly Action<Fighter, V> dash;
        readonly Action<Fighter, Enemy, V> push;
        readonly Action<Fighter, bool> launchWave;
        public CombatCue Signal { get; }

        public WeaponCombat(IReadOnlyList<Enemy> enemies, CombatRules combat, CombatCue emit,
            Action<Fighter, V> dash, Action<Fighter, Enemy, V> push, Action<Fighter, bool> launchWave)
        {
            this.enemies = enemies ?? throw new ArgumentNullException(nameof(enemies));
            this.combat = combat ?? throw new ArgumentNullException(nameof(combat));
            Signal = emit ?? throw new ArgumentNullException(nameof(emit));
            this.dash = dash ?? throw new ArgumentNullException(nameof(dash));
            this.push = push ?? throw new ArgumentNullException(nameof(push));
            this.launchWave = launchWave ?? throw new ArgumentNullException(nameof(launchWave));
        }

        void IWeaponActions.Dash(Fighter f, V offset) => dash(f, offset);
        void IWeaponActions.Push(Fighter f, Enemy e, V offset) => push(f, e, offset);
        void IWeaponActions.Drain(Fighter f, Enemy e, float points) => combat.Vitals.Drain(f, e, points);
        void IWeaponActions.Shred(Enemy e, float seconds, float amount) => combat.Effects.Shred(e, seconds, amount);

        enum Source { Basic, Art, Skill }

        void IWeaponActions.ArtStrike(Fighter f, float radius, float multiplier, WeaponShape shape) =>
            Swing(f, radius, multiplier, Source.Art, shape);

        public void SkillStrike(Fighter f, float radius, float multiplier, bool circle = false) =>
            Swing(f, radius, multiplier, Source.Skill, circle ? WeaponShape.Circle : WeaponShape.Cone);

        public static bool InCone(Fighter f, Enemy e, float radius, float cosine)
        {
            var delta = e.Pos - f.Pos;
            return e.Hp > 0 && delta.Length <= radius + e.Radius && (delta.Length <= e.Radius || delta.Unit.Dot(f.Aim) >= cosine) && Court.Clear(f.Pos, e.Pos);
        }

        public static bool InLane(Fighter f, Enemy e, float radius, float width)
        {
            var delta = e.Pos - f.Pos;
            float along = delta.Dot(f.Aim);
            float across = Math.Abs(delta.X * f.Aim.Y - delta.Y * f.Aim.X);
            return e.Hp > 0 && along >= -e.Radius && along <= radius + e.Radius &&
                across <= width + e.Radius && Court.Clear(f.Pos, e.Pos);
        }

        static bool Touches(Fighter f, Enemy e, float radius, WeaponShape shape, bool basic,
            WeaponProfile strike, WeaponBehavior behavior)
        {
            if (shape == WeaponShape.Pierce) return InLane(f, e, radius, 22);
            if (basic && strike.Move == Motion.Thrust) return InLane(f, e, radius, 9);
            if (basic && strike.Move == Motion.Slam)
                return e.Hp > 0 && (e.Pos - f.Pos - f.Aim * (radius * .59f)).Length <= radius * .41f + e.Radius &&
                    Court.Clear(f.Pos, e.Pos);
            return InCone(f, e, radius, basic ? (float)Math.Cos(strike.HalfAngle) :
                shape == WeaponShape.Circle ? -1.01f : behavior.ConeCosine);
        }

        void Swing(Fighter f, float radius, float mult, Source source, WeaponShape shape)
        {
            var id = f.Slots[0];
            var behavior = SkillCatalog.Get(id).Weapon;
            bool basic = source == Source.Basic, landed = false;
            var strike = WeaponProfile.Of(id, basic ? f.ChainStep : 0);
            if (f.Waves > 0) launchWave(f, shape == WeaponShape.Circle);
            for (int i = 0; i < enemies.Count; i++)
            {
                var e = enemies[i];
                if (!Touches(f, e, radius, shape, basic, strike, behavior)) continue;
                bool winding = e.Windup > 0;
                if (!landed)
                {
                    if (basic && behavior.Heavy)
                        Signal("weight", f.Pos, f.Pos + f.Aim, (int)id, f.Id, f.ChainStep);
                    landed = true; FighterBuffs.Gain(f, behavior.FuryGain);
                    if (f.Rank(Triple) > 0)
                    {
                        f.Combo = f.ComboTarget == e.Id ? f.Combo + 1 : 1; f.ComboTarget = e.Id;
                        if (f.Combo >= 3) { EnemyEffects.ApplyBleed(f, e, f.Rank(Triple)); f.Combo = 0; }
                    }
                }
                float before = e.Hp;
                combat.Hits.Resolve(f, e, f.StatValue(Stat.Attack) * mult, HitKind.Blade);
                if (basic && e.Hp > 0 && strike.Move == Motion.Slam) combat.Effects.Interrupt(e, .35f);
                if (basic && e.Hp > 0 && strike.Move == Motion.Sweep && behavior.SweepStun > 0)
                    combat.Effects.Interrupt(e, behavior.SweepStun);
                if (source == Source.Art) behavior.OnArtHit(f, e, this, winding, before - e.Hp);
            }
        }

        public static void CancelBasic(Fighter f)
        {
            if (!f.InBasic) return;
            f.BasicLength = f.Cd[3] = f.ChainWindow = f.AttackTime = 0;
            f.Winding = false;
            f.Buffered = 0;
        }

        public bool TryArt(Fighter f)
        {
            if (f.Slots[0] == None || f.Cd[0] > 0 || f.Spin > 0 || f.SpinTime > 0 || f.ArtTime > 0 ||
                f.Stagger > 0 || f.ChargeSlot >= 0 || f.Hp <= 0) return false;
            var definition = SkillCatalog.Get(f.Slots[0]);
            var behavior = definition.Weapon;
            if (behavior == null) return false;
            CancelBasic(f);
            f.Cd[0] = definition.Cooldown;
            f.Empowered = f.Fury >= 100;
            float force = behavior.ConsumeFury(f);
            f.ArtTime = behavior.ArtDuration;
            f.SwingAim = f.Aim;
            behavior.Begin(f, this, force);
            return true;
        }

        // Called after movement, dodge and skill cancellation have had priority.
        internal void Advance(Fighter f, Press buttons, Press edge, bool wasBasic)
        {
            if (f.InBasic)
            {
                if (f.Cd[3] <= .12f && (edge & Press.Attack) != 0) f.Buffered = Press.Attack;
                f.Facing = f.SwingAim;
                var profile = WeaponProfile.Of(f.Slots[0], f.ChainStep);
                if (f.Winding && f.ElapsedTicks >= profile.Timing.Impact(f.AttackTicks))
                {
                    f.Winding = false;
                    V aim = f.Aim;
                    f.Aim = f.SwingAim;
                    float mult = FighterBuffs.OnBasicImpact(f, profile.Damage);
                    Signal("slash", f.Pos, f.Pos + f.Aim * profile.Reach, (int)f.Slots[0], f.Id, f.ChainStep);
                    Swing(f, profile.Reach, mult, Source.Basic, WeaponShape.Cone);
                    f.Aim = aim;
                }
                return;
            }
            edge |= f.Buffered;
            f.Buffered = 0;
            if (f.Spin == 0) f.SpinTime = CombatClock.Down(f.SpinTime);
            if (f.Spin > 0)
            {
                f.SpinTime -= Dt;
                if (f.SpinTime <= 0)
                {
                    SkillCatalog.Get(f.Slots[0]).Weapon.Spin(f, this);
                }
                return;
            }
            // Holding attack must not restart a cancelled swing on the cast tick.
            if (wasBasic) return;
            if (((buttons | edge) & Press.Attack) != 0 && f.SpinTime <= 0 && f.Guard <= 0 && f.ArtTime <= 0 && f.AttackTime < .00001f && f.ChargeSlot < 0 && f.HookDelay <= 0)
            {
                f.ChainStep = f.ChainWindow > 0 ? (f.ChainStep + 1) % WeaponProfile.Count(f.Slots[0]) : 0;
                var profile = WeaponProfile.Of(f.Slots[0], f.ChainStep);
                float rate = profile.Period * 100 / f.StatValue(Stat.Haste);
                rate = FighterBuffs.ConsumeAttackPeriod(f, rate);
                rate = profile.Timing.Duration(rate / profile.Period) * Dt;
                f.Cd[3] = f.BasicLength = rate;
                f.SwingAim = f.Aim; f.Winding = true;
                f.AttackTime = rate; f.ChainWindow = rate + .42f;
            }
        }
    }
}
