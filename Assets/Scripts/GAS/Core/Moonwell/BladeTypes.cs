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
        None, Surge, Parry, Thunder, Waves, Hunt, Hook, Draw, Quake, Scale, Shadow,
        Wake, Triple, Delay, Bleed, Lightning, Back, Riposte, Barrier, Resolve, Edge,
        Greatsword, Twins, Magic, Hammer, MoonDraw, Spear,
        Frost, Starfall, Rally, Siphon, Ambush, Reverb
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
        public static readonly string[] Names = { "空槽", "破潮突", "回浪势", "雷衣", "剑气纵横", "追血令", "钩月", "断潮拔刀", "碎甲踏", "逆鳞", "换影斩", "裂潮步", "三叠浪", "迟伤诀", "开刃", "鸣雷附刃", "背月", "锋回", "叩关", "战意不息", "寸劲", "玄潮大剑", "潮月双刃", "鸣雷魔剑", "祈潮战锤", "拔刀斩", "流星长枪", "凝霜环", "落星印", "振军", "饮露", "先手", "震荡" };
        public static readonly string[] Descriptions ={
            "过关后选择新技能",
            "突进并推走首敌。撞墙破甲，撞敌则双方击飞。升级延长破甲。",
            "架刀 0.85 秒。格挡成功立即刷新冷却，1.45 秒内再按穿身反击。落空短斩。升级提高反击伤害。",
            "6 秒近战附雷，已有雷属性时向两侧放电。升级提高雷伤。",
            "6 秒内近战发射固定宽度的剑气，继承附魔。旋斩向四方发射。升级提高伤害，略微加宽。",
            "首击划伤，攻击流血目标必暴击，包括剑气。升级延长持续时间。",
            "钩回首敌。碰墙或首领改为自身拉近，落地横扫。升级提高横扫伤害。",
            "按住蓄力，松开穿身拔刀。斩中蓄力敌人追加回斩。升级提高伤害。",
            "震地破甲，留下裂缝。敌人被推拉经过时引爆击飞。升级提高破甲。",
            "积攒 55% 减伤，满半心抵扣并蓄力。再按或 3 秒后附加到劈斩。升级提高上限。",
            "切至目标背后斩击，再按返回影子并沿途回斩。升级提高回斩伤害。",
            "闪避和突进留下延迟爆开的水痕，同批不重复命中。升级提高伤害。",
            "前三击加速，连续三击同一目标使其流血。完美闪避重置加速。升级提高流血伤害。",
            "半心伤害延后 3 秒结算，完美格挡或闪避可消除。升级延长宽限并提高消除量。",
            "近战命中造成流血，叠至 3 层后刷新。升级提高每层伤害。",
            "近战附雷。对流血目标触发感电，打断普通敌人并跳电。升级提高雷伤。",
            "背击留下破绽，下次正面命中消耗破绽并追加重击。升级提高重击伤害。",
            "完美格挡或闪避后，下一次近战追加一次背击。升级提高追击伤害。",
            "推拉或积累首领破势时获得护盾，碰撞翻倍。同次只触发一次。升级提高盾量或持续时间。",
            "满战意释放武器技能后，保留部分战意。升级提高保留量。",
            "刀锋外缘削甲，贴身命中则额外积累战意。升级提高削甲。",
            "宽斩。右键旋转两圈，每圈触发近战特效，可缓慢移动。",
            "快速交替连斩。右键放出三圈环刃，可自由移动。",
            "挥砍积累额外战意。右键突刺放电吸血，满战意沿剑路扩散。",
            "重击。右键消耗战意震退敌人，撞墙破甲。命中蓄力敌人时恢复生命。",
            "按住蓄力，松开向前放出逐渐展开的斩波。蓄力提高射程、范围和伤害。升级提高伤害。",
            "长柄直刺。右键贯穿前排，推退并破甲。满战意时刺得更远。",
            "震碎身边飞弹，冻结附近敌人。升级提高伤害和控制时间。",
            "向前刻下星印，短暂延迟后爆炸。升级提高爆炸伤害。",
            "获得半颗护盾心，5 秒内加快普攻。升级提高攻速加成。",
            "每四次近战命中积累回复，满 100 回复半颗心。升级提高积累。",
            "近战攻击高于 75% 生命的敌人时伤害提高。升级提高增伤。",
            "近战命中溅射周围其他敌人。升级提高溅射伤害。"
        };
        public static readonly float[] Cooldown = { 0, 4, 5, 10, 10, 11, 5, 4, 6, 8, 6, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 4.5f, 4, 4.8f, 5, 5.5f, 4.4f, 8, 6, 11, 0, 0, 0 };
        public static string Name(Skill s) => Names[(int)s];
        public static bool Active(Skill s) => s == Skill.MoonDraw || (s >= Skill.Frost && s <= Skill.Rally) || (int)s >= 1 && (int)s <= 10;
        public static bool Passive(Skill s) => (s >= Skill.Siphon && s <= Skill.Reverb) || (int)s >= 11 && (int)s <= 20;
        public static bool Weapon(Skill s) => s == Skill.Spear || (int)s >= 21 && (int)s <= 24;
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
        public static int Count(Skill id) => id == Skill.Twins ? 4 : id == Skill.Spear || id == Skill.Magic ? 3 : 2;
        public static string Chain(Skill id)
        {
            switch (id)
            {
                case Skill.Twins: return "左斩 → 右斩 → 快切 → 十字斩";
                case Skill.Magic: return "横斩 → 反挑 → 雷刺";
                case Skill.Spear: return "直刺 → 探枪 → 扫腿";
                case Skill.Hammer: return "横抡 → 震地";
                default: return "斜劈 → 回旋横斩";
            }
        }
        WeaponProfile(string family, float period, float damage, float reach, float angle, ComboTiming timing, Motion move = Motion.Cut)
        {
            Move = move; Family = family; Period = period; Damage = damage;
            Reach = reach; HalfAngle = angle; Timing = timing;
        }
        public static WeaponProfile Of(Skill id, int step = 0)
        {
            if (step > 0)
            {
                switch (id)
                {
                    case Skill.Twins:
                        if (step == 1) return new WeaponProfile("双剑", .21f, .55f, 49, .88f, new ComboTiming(13, 3, 2, 1, 14), Motion.Reverse);
                        if (step == 2) return new WeaponProfile("双剑", .19f, .51f, 52, .66f, new ComboTiming(11, 3, 2, 1, 27));
                        return new WeaponProfile("双剑", .32f, .87f, 55, 1.04f, new ComboTiming(19, 6, 3, 2, 38), Motion.Cross);
                    case Skill.Magic:
                        return step == 1 ? new WeaponProfile("单手剑", .39f, .97f, 60, .91f, new ComboTiming(23, 6, 3, 2, 25), Motion.Reverse)
                            : new WeaponProfile("单手剑", .52f, 1.38f, 73, 0, new ComboTiming(31, 10, 4, 2, 48), Motion.Thrust);
                    case Skill.Spear:
                        return step == 1 ? new WeaponProfile("长柄", .43f, 1.18f, 91, 0, new ComboTiming(26, 6, 3, 2, 27), Motion.Thrust)
                            : new WeaponProfile("长柄", .56f, 1.42f, 72, 1.39f, new ComboTiming(34, 11, 4, 3, 53), Motion.Sweep);
                    case Skill.Greatsword: return new WeaponProfile("双手剑", .74f, 2.02f, 76, 1.65f, new ComboTiming(45, 18, 5, 5, 38), Motion.Sweep);
                    case Skill.Hammer: return new WeaponProfile("大锤", .81f, 2.42f, 64, .88f, new ComboTiming(49, 22, 5, 6, 41), Motion.Slam);
                }
            }
            switch (id)
            {
                case Skill.Twins: return new WeaponProfile("双剑", .23f, .57f, 48, .82f, new ComboTiming(14, 2, 2, 1));
                case Skill.Magic: return new WeaponProfile("单手剑", .42f, 1.03f, 58, .98f, new ComboTiming(25, 6, 3, 2));
                case Skill.Spear: return new WeaponProfile("长柄", .45f, 1.16f, 84, 0, new ComboTiming(27, 7, 3, 2), Motion.Thrust);
                case Skill.Greatsword: return new WeaponProfile("双手剑", .64f, 1.66f, 70, 1.19f, new ComboTiming(38, 12, 4, 4), Motion.Cleave);
                case Skill.Hammer: return new WeaponProfile("大锤", .69f, 1.88f, 60, .78f, new ComboTiming(41, 15, 5, 5));
                default: throw new ArgumentException("Unknown weapon");
            }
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
        public int[] Levels = new int[Blades.Names.Length];
        public float[] Cd = new float[5], Stats = new float[9];
        public Offer[] Offers = Array.Empty<Offer>();
        public float Immunity, ContactGrace, ArmorCharge, RegenCharge, DrainCharge, ScaleCharge;
        public V Recoil;
        public float Stagger, FocusTime;
        public int DryRolls, Rhythm, Gold, BonusGold, Sold, DraftWait, LeechHits, ChainStep;
        public float ChainWindow;
        public Press Buffered;
        public bool InBasic => BasicLength > 0 && Cd[3] > 0;
        public ulong LastDraft, OlderDraft, LastShelf, OlderShelf;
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
