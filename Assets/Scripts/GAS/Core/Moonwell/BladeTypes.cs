using System;
using System.Collections.Generic;
using RogueLike25D.GAS.Core;

namespace RogueLike25D.Moonwell
{
    [Serializable]
    public struct V
    {
        public float X, Y;
        public V(float x, float y) { X = x; Y = y; }
        public float Length => (float)Math.Sqrt(X * X + Y * Y);
        public V Unit => Length < .001f ? default : this * (1 / Length);
        public static V operator +(V a, V b) => new V(a.X + b.X, a.Y + b.Y);
        public static V operator -(V a, V b) => new V(a.X - b.X, a.Y - b.Y);
        public static V operator *(V a, float f) => new V(a.X * f, a.Y * f);
        public float Dot(V b) => X * b.X + Y * b.Y;
        public bool Valid => !float.IsNaN(X) && !float.IsNaN(Y) && Math.Abs(X) < 10000 && Math.Abs(Y) < 10000;
    }

    // Simulation coordinates are scaled from the room art, independent of any player's camera.
    public static class Court
    {
        public const float Scale = .5933f, Width = 1672 * Scale, Height = 941 * Scale;
        public static V Map(float x, float y) => new V(x, y) * Scale;
        public static V Shrine => new V(Width / 2, Height / 2);
        public const float Reach = 70;
        public const int FirstPillar = 3;
        public const float PondScale = 1.55f;
        public static readonly V[] PoolCenters = { new V(488, 374), new V(1165, 578) };
        static V[] Pillar(float x, float y) => new[] {
            new V(x-28,y-18), new V(x-18,y-28),new V(x+18,y-28),new V(x+28,y-18),
            new V(x+28,y+18), new V(x+18,y+28),new V(x-18,y+28),new V(x-28,y+18) };
        static Court()
        {
            for (int n = 0; n < PoolCenters.Length; n++)
            {
                var center = PoolCenters[n];
                var pool = Walls[n + 1];
                for (int i = 0; i < pool.Length; i++) pool[i] = center + (pool[i] - center) * PondScale;
            }
            foreach (var polygon in Walls)
                for (int i = 0; i < polygon.Length; i++) polygon[i] *= Scale;
        }
        public static readonly V[][] Walls ={
            new V[]{new V(48,602),new V(90,572),new V(170,546),new V(170,439),new V(104,388),new V(105,319),new V(146,287),new V(278,287),new V(353,230),new V(412,230),new V(412,174),new V(448,157),new V(916,157),new V(955,191),new V(955,222),new V(1030,222),new V(1085,182),new V(1085,141),new V(1144,103),new V(1254,103),new V(1300,130),new V(1328,130),new V(1493,151),new V(1538,175),new V(1560,175),new V(1610,213),new V(1611,301),new V(1471,402),new V(1471,477),new V(1542,520),new V(1606,522),new V(1610,598),new V(1566,638),new V(1523,638),new V(1499,654),new V(1434,654),new V(1356,705),new V(1280,705),new V(1230,755),new V(1230,814),new V(1174,855),new V(951,855),new V(854,800),new V(771,800),new V(748,782),new V(748,738),new V(616,738),new V(560,777),new V(560,818),new V(514,838),new V(273,838),new V(222,807),new V(155,807),new V(108,805),new V(108,789),new V(49,740)},
            new V[]{new V(403,340),new V(455,315),new V(518,315),new V(573,343),new V(573,395),new V(528,432),new V(449,432),new V(403,397)},
            new V[]{new V(1081,544),new V(1130,517),new V(1197,517),new V(1249,547),new V(1249,599),new V(1197,638),new V(1129,638),new V(1081,602)},
            Pillar(374,573), Pillar(1294,343)
        };
        public static V Nearest(V p, V a, V b)
        {
            var v = b - a;
            return a + v * Math.Clamp((p - a).Dot(v) / Math.Max(.0001f, v.Dot(v)), 0, 1);
        }
        public static bool Open(V p, float radius = 12)
        {
            for (int k = 0; k < Walls.Length; k++)
            {
                bool inside = false;
                var ring = Walls[k];
                V a = ring[ring.Length - 1];
                foreach (var b in ring)
                {
                    if ((a.Y > p.Y) != (b.Y > p.Y) && p.X < (b.X - a.X) * (p.Y - a.Y) / (b.Y - a.Y) + a.X) inside = !inside;
                    if (p.X >= Math.Min(a.X, b.X) - radius && p.X <= Math.Max(a.X, b.X) + radius &&
                       p.Y >= Math.Min(a.Y, b.Y) - radius && p.Y <= Math.Max(a.Y, b.Y) + radius &&
                       (p - Nearest(p, a, b)).Length < radius) return false;
                    a = b;
                }
                if (inside != (k == 0)) return false;
            }
            return true;
        }
        public static V Move(V p, V delta, float radius = 12, bool slide = true)
        {
            int steps = Math.Max(1, (int)Math.Ceiling(delta.Length / 7));
            var step = delta * (1f / steps);
            for (int i = 0; i < steps; i++)
            {
                if (Open(p + step, radius)) p += step;
                else if (!slide) break;
                else if (Open(p + new V(step.X, 0), radius)) p.X += step.X;
                else if (Open(p + new V(0, step.Y), radius)) p.Y += step.Y;
            }
            return p;
        }
        public static bool Clear(V a, V b, float radius = 3) => (Move(a, b - a, radius, false) - b).Length < .1f;
    }

    public enum Phase { Setup, Battle, Cleared, Reward, Won, Lost }
    public enum Skill
    {
        None = 0,
        Surge = 1,
        Parry = 2,
        Thunder = 3,
        Waves = 4,
        Hunt = 5,
        Hook = 6,
        Draw = 7,
        Quake = 8,
        Scale = 9,
        Shadow = 10,
        Wake = 11,
        Triple = 12,
        Delay = 13,
        Bleed = 14,
        Lightning = 15,
        Back = 16,
        Riposte = 17,
        Barrier = 18,
        Resolve = 19,
        Edge = 20,
        Greatsword = 21,
        Twins = 22,
        Magic = 23,
        Hammer = 24,
        MoonDraw = 25,
        Spear = 26,
        Frost = 27,
        Starfall = 28,
        Rally = 29,
        Siphon = 30,
        Ambush = 31,
        Reverb = 32
    }
    public static class Blades
    {
        public const int Budget = 30, MaxRank = 5;
        public static readonly string[] Stats = { "攻击力", "攻击速度", "防御积累", "生命上限", "回复积累", "法术强度", "移动速度", "暴击几率", "暴击伤害" };
        public static readonly string[] Keys = { "Attack", "Haste", "Armor", "Health", "Regen", "Power", "Speed", "Crit", "Multiplier" };
        public static readonly int[] Balanced = { 8, 6, 5, 0, 3, 4, 4, 0, 0 };
        public static float Value(int i, int points)
        {
            switch (i)
            {
                case 0: return 18 + 2 * points;
                case 1: return 100 + 7 * points;
                case 2: return 8 + 2 * points;
                case 3: return 5 + .5f * Math.Min(points, 10);
                case 4: return 2 + .5f * points;
                case 5: return 6 * points;
                case 6: return 112 + 2 * Math.Min(12, points);
                case 7: return 5 + 5 * Math.Min(4, points);
                default: return 150 + 12 * Math.Min(4, points);
            }
        }
        public static string Name(Skill s) => SkillCatalog.Get(s).Name;
        public static bool Active(Skill s) => SkillCatalog.Is(s, SkillKind.Active);
        public static bool Passive(Skill s) => SkillCatalog.Is(s, SkillKind.Passive);
        public static bool Weapon(Skill s) => SkillCatalog.Is(s, SkillKind.Weapon);
    }

    // Base stats at 100% attack speed. Hit timing and the rendered poses share one clock.
    public enum Motion { Cut, Reverse, Cross, Thrust, Sweep, Slam, Cleave }
    // A tick is one simulation step. Trim preparation and recovery before touching the
    // drive or the contact pose. Never let two damaging steps occupy the same tick.
    public readonly struct ComboTiming
    {
        public readonly int Length, Contact, Drive, Hold;
        readonly int start;
        public ComboTiming(int length, int contact, int drive, int hold, int start = 0)
        {
            Length = length; Contact = contact; Drive = drive; Hold = hold;
            this.start = start;
        }
        public int Duration(float timeScale)
        {
            // Round the boundaries, so rounding errors do not accumulate along a chain.
            int first = (int)Math.Round(start * timeScale);
            int end = (int)Math.Round((start + Length) * timeScale);
            return Math.Max(Drive + Hold + 2, end - first);
        }
        public int Impact(int duration) =>
            Math.Clamp((int)Math.Round((double)Contact * duration / Length), Drive, duration - Hold - 1);

        // Map simulation ticks to the artist's 60 Hz track. The protected section is 1:1.
        public int Sample(int elapsed, int duration)
        {
            int hit = Impact(duration);
            if (elapsed < hit - Drive)
                return elapsed * (Contact - Drive) / (hit - Drive);
            if (elapsed <= hit + Hold)
                return Contact + elapsed - hit;
            int recovery = duration - hit - Hold;
            return Contact + Hold + (elapsed - hit - Hold) * (Length - Contact - Hold) / recovery;
        }
    }

    public readonly struct WeaponProfile
    {
        public readonly float Period, Damage, Reach, HalfAngle;
        public readonly ComboTiming Timing;
        public readonly string Family;
        public readonly Motion Move;
        public static int Count(Skill id) => SkillCatalog.Get(id).Strikes.Count;
        public static string Chain(Skill id) => SkillCatalog.Get(id).Chain;

        public WeaponProfile(string family, float period, float damage, float reach, float angle, ComboTiming timing, Motion move = Motion.Cut)
        {
            Move = move; Family = family; Period = period; Damage = damage;
            Reach = reach; HalfAngle = angle; Timing = timing;
        }
        public static WeaponProfile Of(Skill id, int step = 0)
        {
            var strikes = SkillCatalog.Get(id).Strikes;
            if (strikes.Count == 0) throw new ArgumentException("Unknown weapon");
            return strikes[Math.Max(0, Math.Min(step, strikes.Count - 1))];
        }
    }

    [Flags] public enum Press { Attack = 1, Weapon = 2, E = 4, R = 8, Dodge = 16, Interact = 32 }
    [Serializable]
    public struct Command
    {
        public int Player, Tick;
        public V Move, Aim;
        public Press Buttons;
    }
    [Serializable]
    public struct Offer
    {
        public Skill Id;
        public int Rank;
        public Offer(Skill id, int rank) { Id = id; Rank = rank; }
    }
    [Serializable]
    public sealed class Fighter
    {
        public int Id, Hits, ComboTarget, Combo, Fast, Spin, ChargeSlot = -1, Kills;
        public V Pos, Aim = new V(1, 0), Facing = new V(1, 0), Origin;
        public Skill[] Slots = new Skill[5]; // weapon, E, R, two passives
        public int[] Points = new int[9];
        public int[] Levels = new int[SkillCatalog.LevelCapacity];
        public float[] Cd = new float[5], Stats = new float[9];
        public Offer[] Offers = Array.Empty<Offer>();
        public float Immunity, ContactGrace, ArmorCharge, RegenCharge, DrainCharge, ScaleCharge;
        public V Recoil;
        public float Stagger, FocusTime;
        public int DryRolls, Rhythm, Gold, BonusGold, Sold, DraftWait, LeechHits, ChainStep;
        public float ChainWindow;
        public Press Buffered;
        public bool InBasic => BasicLength > 0 && Cd[3] > 0;
        public DraftHand LastDraft, OlderDraft;
        public ulong LastShelf, OlderShelf;
        public Skill LastUpgrade;
        public float BasicLength, RallyTime, ArtTime;
        public V SwingAim;
        public const int MaxDodges = 2;
        public int Dodges = MaxDodges;
        public float DodgeInterval => 1.25f - .1f * Stack(Blessing.Current);
        public bool CanDodge => Dodges > 0 && Dash <= 0 && (Stagger <= 0 || InBasic);
        internal int GuardSlot { get; private set; } = -1;
        public bool Winding;
        internal void BeginGuard(int slot, float duration)
        {
            GuardSlot = slot;
            Guard = duration;
        }
        public int AttackTicks => (int)Math.Round(BasicLength * BladeSession.Hz);
        public int ElapsedTicks => Math.Max(0, AttackTicks - (int)Math.Round(Cd[3] * BladeSession.Hz));
        public RewardPage Page;
        public Loot Prize;
        public bool NextShield, Trained, Refreshed;
        public bool SpringUsed, ReprisalReady;
        public int[] Boons = new int[Blessings.Names.Length];
        public Blessing[] Choices = Array.Empty<Blessing>();
        public int Stack(Blessing b) => Boons[(int)b];
        public float HookDelay, Hp, Shield, Fury, HpMax, Debt, DebtTime, Charge, Hunt, Waves, Thunder, Guard, Counter, Return, Scale, Stored, Dash, SpinTime, AttackTime, HitFlash, ShieldTime, Stride, Idle;
        public bool Chosen, Moving, ReadyStrike, Empowered;
        public int Rank(Skill s) => Levels[(int)s];
        public Fighter Copy()
        {
            var f = (Fighter)MemberwiseClone();
            f.Points = (int[])Points.Clone(); f.Boons = (int[])Boons.Clone(); f.Choices = (Blessing[])Choices.Clone();
            f.Slots = (Skill[])Slots.Clone(); f.Levels = (int[])Levels.Clone();
            f.Stats = (float[])Stats.Clone(); f.Cd = (float[])Cd.Clone(); f.Offers = (Offer[])Offers.Clone();
            return f;
        }
    }
    public enum BoltStyle { Weapon, Strike, Conduct, Fork }
    public enum Pattern { Thrust, Sweep, Bolt, Rain, Nova, Barrage, Heavy, Fan }
    public enum Intent { Pursue, Flank, Ambush, Intercept, Screen, Retreat, Strafe, Cover, Crossfire, Lure, Hop, Block, Attack, Recover }
    [Serializable]
    public sealed class Enemy
    {
        public int Id, Target, BleedOwner, Stacks, WeakOwner;
        public bool Ranged, Boss, Moving, Alert;
        public Pattern Attack;
        public Intent Intent;
        public int Stage, Chain;
        public int PhaseNumber => Hp > .7f * HpMax ? 1 : Hp > .35f * HpMax ? 2 : 3;
        // Presentation sub-timers of Stun. Shock is the reaction lockout, never the control duration.
        public float Frozen, Paralyzed;
        public float FlinchLock;
        public float Decide, Block, DefenseCd, Feint, Vulnerable, Sidestep, ContactLock;
        public bool Retaliate, FollowUp;
        public V Goal;
        public int Cycle, Sector, Contacts;
        public float Travel, TravelMax;
        public V Start, End;
        public V[] Marks = Array.Empty<V>();
        public float ImpactRadius => Boss ? 62 : 44;
        public float HalfAngle => Boss ? 1.85f : 1.27f;
        public float SweepRadius => Boss ? 202 : Attack == Pattern.Heavy ? 134 : 108;
        public float Width => Boss ? 54 : 25;
        public bool Pushed;
        public V Pos, Dir = new V(-1, 0), Aim, Origin, Waypoint;
        public float Hp, HpMax, Damage, Speed, Cooldown, Windup, Strike, Stun, Air, Bleed, BleedDamage, BleedTick, Shock, ArmorTime, Shred, Flash, Poise, PathTime;
        public float Radius => Boss ? 37 : 15;
        public float Range => Boss ? 295 : Ranged ? 310 : 127;
        public float Tell => Attack == Pattern.Rain ? (Boss ? .87f : 1.03f) :
            Boss ? (Attack == Pattern.Barrage ? .42f : Attack == Pattern.Nova ? .78f : .55f) : Ranged ? .23f :
            Attack == Pattern.Heavy ? .85f : Attack == Pattern.Sweep ? .45f : .55f;
        public Enemy Copy()
        {
            var e = (Enemy)MemberwiseClone();
            if (Marks.Length > 0) e.Marks = (V[])Marks.Clone();
            return e;
        }
    }
    [Serializable]
    public struct Crescent
    {
        public V Origin, Dir;
        public int Owner;
        public float Distance, Reach, FixedRadius;
        public const float HalfAngle = .84f;
        public bool Expanding => FixedRadius == 0;
        public float Radius => Expanding ? Distance : FixedRadius;
        public V Center => Origin + Dir * (Distance - Radius);
        public V Point(float angle)
        {
            var side = new V(-Dir.Y, Dir.X);
            return Center + (Dir * (float)Math.Cos(angle) + side * (float)Math.Sin(angle)) * Radius;
        }

        // Sweep the arc from its previous position. Cap both ends with the enemy's hurt radius.
        public bool Touches(V target, float body, float previous)
        {
            var delta = target - Origin;
            float x = delta.Dot(Dir), y = Math.Abs(delta.Dot(new V(-Dir.Y, Dir.X)));
            float center = 0, r = Radius;
            if (!Expanding)
            {
                float lateral = Math.Min(y, r * (float)Math.Sin(HalfAngle));
                float ideal = x - (float)Math.Sqrt(r * r - lateral * lateral);
                center = Math.Max(previous - r, Math.Min(Distance - r, ideal));
            }
            float angle = Math.Min(HalfAngle, (float)Math.Atan2(y, x - center));
            float c = (float)Math.Cos(angle), s = (float)Math.Sin(angle);
            if (Expanding) r = Math.Max(previous, Math.Min(Distance, x * c + y * s));
            float dx = x - center - r * c, dy = y - r * s;
            return dx * dx + dy * dy <= body * body;
        }
    }
    [Serializable] public struct Shot { public int Id; public V Pos, Dir; public float Damage, Life; }
    [Serializable]
    public struct Cue
    {
        public const string Area = "spellArea", Thaw = "thaw";
        public Skill Source;
        public AreaPulse AsArea() => Kind == Area
            ? new AreaPulse(Source, Owner, From, Value)
            : throw new InvalidOperationException("Not an area cue");
        public V From, To;
        public string Kind;
        public int ChainStep;
        public float Value;
        public int Owner, Tick;
    }
    [Serializable]
    public sealed class Snapshot
    {
        public int Tick, Room, Seed, Wave, WaveDelay;
        public V[] Arrivals;
        public Phase Phase;
        public Fighter[] Players;
        public Enemy[] Enemies;
        public Shot[] Shots;
        public Crescent[] Waves;
        public Cue[] Events;
    }
    // A transport supplies the authenticated owner separately. Only the authority rolls and resolves.
    public interface IBladeSession
    {
        bool Join(int owner, int[] allocation, Skill weapon, Skill active, Skill passive);
        bool Begin();
        bool Submit(int owner, Command input);
        void Step();
        bool Choose(int owner, int room, int offer, int slot);
        bool Claim(int owner, int revision, bool recover);
        bool Buy(int owner, int revision, int index);
        bool Train(int owner, int revision, int slot);
        bool Refresh(int owner, int revision);
        bool Skip(int owner, int revision);
        Snapshot Read();
    }
}
