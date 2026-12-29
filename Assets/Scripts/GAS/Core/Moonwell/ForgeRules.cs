using System;

namespace RogueLike25D.Moonwell
{
    public enum TestKind { Every, Crowd, Fury, Wounded, Bleeding, Depth, Perfect, Near, Execute, Always }
    public enum Bonus { Cyclone, Crescent, Lightning, Ice, Rupture, Flame, Break, Recall, Recovery }

    [Serializable]
    public struct RuleTest
    {
        public TestKind Kind;
        public int Value;
        public RuleTest(TestKind kind, int value) { Kind = kind; Value = value; }
        public static readonly string[] Names = { "每 N 次", "周围敌人", "战意至少", "生命至多", "近敌流血", "逻辑深度", "完美闪避后", "敌人贴身", "近敌残血", "每次" };
        public static int Min(TestKind k) => k == TestKind.Every ? 2 : 1;
        public static int Max(TestKind k) => k == TestKind.Every ? 10 : k == TestKind.Crowd ? 6 :
            k == TestKind.Wounded ? 5 : k == TestKind.Depth ? 100 : k == TestKind.Fury ? 100 : 1;
        public bool Valid => (uint)Kind < Names.Length && Value >= Min(Kind) && Value <= Max(Kind);
        public override string ToString()
        {
            switch (Kind)
            {
                case TestKind.Every: return "每 " + Value + " 次";
                case TestKind.Crowd: return "附近 ≥ " + Value + " 敌人";
                case TestKind.Fury: return "战意 ≥ " + Value;
                case TestKind.Wounded: return "生命 ≤ " + Value + " 心";
                case TestKind.Depth: return "深度 ≥ " + Value;
                case TestKind.Perfect: return "完美闪避 / 格挡后 2 秒";
                case TestKind.Execute: return "近敌生命 ≤ 30%";
                default: return Names[(int)Kind];
            }
        }
        public bool Pass(int count, int depth, float fury, float hp, int crowd, bool perfect, Enemy enemy, V pos)
        {
            switch (Kind)
            {
                case TestKind.Every: return count > 0 && count % Value == 0;
                case TestKind.Crowd: return crowd >= Value;
                case TestKind.Fury: return fury >= Value;
                case TestKind.Wounded: return hp <= Value;
                case TestKind.Bleeding: return enemy != null && enemy.Stacks > 0;
                case TestKind.Depth: return depth >= Value;
                case TestKind.Perfect: return perfect;
                case TestKind.Near: return enemy != null && (enemy.Pos - pos).Length <= 64;
                case TestKind.Execute: return enemy != null && enemy.Hp <= enemy.HpMax * .3f;
                default: return Kind == TestKind.Always;
            }
        }
    }

    [Serializable]
    public struct ForgeRule
    {
        public bool Enabled;
        public RuleTest First, Second;
        public int Join, Gate; // 0 single, 1 all, 2 either
        public Bonus Result;
        public static readonly string[] Names = { "旋风斩", "双月剑气", "连锁落雷", "冰环", "血刃", "焚地", "碎甲震波", "追影斩", "回气" };
        public static readonly string[] Effects = {
            "移动中旋斩三圈，每圈触发武器附魔。", "连续射出两道向前飞行的弧形剑气。",
            "劈向近敌，遇流血目标触发感电。", "周围叠加寒冷，流血或已寒冷的目标冻结。",
            "范围斩击，附加两层流血。", "原地留下持续两秒的火场。",
            "击碎附近敌人的护甲三秒。", "影子在前方延迟补上一刀。", "恢复 15 战意，保留原本动作。"
        };
        public static readonly float[] Times = { 1.05f, 1.3f, 1.6f, 2.4f, 1.5f, 2.8f, 2.3f, 1.6f, 3 };
        public string When => First.ToString() + (Join == 0 ? "" : (Join == 1 ? " 且 " : " 或 ") + Second);
        public string Action => Names[(int)Result];
        public float Cooldown => Times[(int)Result];
        public bool Valid => First.Valid && Second.Valid && (uint)Join < 3 && (uint)Gate <= 100 && (uint)Result < Names.Length;
        public static ForgeRule Make(TestKind test, int value, Bonus result, bool enabled = true) =>
            new ForgeRule { First = new RuleTest(test, value), Second = new RuleTest(TestKind.Crowd, 2), Result = result, Enabled = enabled };
        public static ForgeRule[] Default() => new[] {
            Make(TestKind.Every,3,Bonus.Cyclone), Make(TestKind.Crowd,2,Bonus.Break),
            Make(TestKind.Perfect,1,Bonus.Ice), Make(TestKind.Every,2,Bonus.Lightning)
        };
        public static bool ValidSet(ForgeRule[] rules)
        {
            if (rules == null || rules.Length != 4) return false;
            foreach (var rule in rules) if (!rule.Valid) return false;
            return true;
        }
    }

    [Serializable]
    public sealed class RuleState
    {
        public ForgeRule[] Rules = ForgeRule.Default();
        public int[] Counts = new int[4], Ready = new int[4];
        public int BasicCount, Last = -1, Shown, Depth, LastTick = -300;
        public string Message = "";
        public RuleState Copy() => new RuleState
        {
            Rules = (ForgeRule[])Rules.Clone(),
            Counts = (int[])Counts.Clone(),
            Ready = (int[])Ready.Clone(),
            BasicCount = BasicCount,
            Last = Last,
            Shown = Shown,
            Depth = Depth,
            LastTick = LastTick,
            Message = Message
        };
    }

    public sealed partial class BladeSession
    {
        internal bool EditRules(int owner, ForgeRule[] rules)
        {
            if ((phase != Phase.Battle && phase != Phase.Cleared) || !ForgeRule.ValidSet(rules)) return false;
            var f = players.Find(x => x.Id == owner);
            if (f?.Forge == null) return false;
            f.Forge.Weave = f.Forge.WeaveArt = f.Forge.WeaveStep = null;
            f.Forge.Flow.Rules = (ForgeRule[])rules.Clone();
            return true;
        }

        sealed partial class ForgeFighter
        {
            // A secondary effect is terminal. Even a four-hit weapon cannot enter a second rule recursively.
            bool Rule(int lane, V point, Enemy target = null, float? priorFury = null)
            {
                if (b.Weave != null) return false;
                var log = b.Flow;
                var r = log.Rules[lane];
                int count = ++log.Counts[lane];
                if (!r.Enabled) return false;
                var enemy = target ?? Closest(P, 135);
                int around = CountNear(135);
                int depth = lane == 0 || lane == 3 ? b.Depth : Depth(false);
                bool Pass(RuleTest c) => c.Pass(count, depth, priorFury ?? f.Fury, f.Hp, around, T - perfect <= 120, enemy, P);
                bool firstOk = Pass(r.First), secondOk = r.Join != 0 && Pass(r.Second);
                if (!(r.Join == 0 ? firstOk : r.Join == 1 ? firstOk && secondOk : firstOk || secondOk)) return false;
                int Weight(RuleTest c) => c.Kind == TestKind.Every ? c.Value : c.Kind == TestKind.Always ? 0 : 1;
                int score = depth + (r.Join == 2 ? Math.Max(firstOk ? Weight(r.First) : 0, secondOk ? Weight(r.Second) : 0) :
                    Weight(r.First) + (r.Join == 1 ? Weight(r.Second) : 0));
                log.Last = lane; log.LastTick = T; log.Depth = score; log.Shown = count;
                if (score < r.Gate || T < log.Ready[lane])
                {
                    log.Message = score < r.Gate ? "深度 " + score + " / " + r.Gate : "分支冷却中";
                    return false;
                }
                log.Ready[lane] = T + (int)Math.Ceiling(r.Cooldown * Hz);
                log.Message = r.Action;
                float n = Atk * (lane == 0 ? 1 : .6f);
                V dir = Aim;
                Show("skill", point, point + dir * 60);
                switch (r.Result)
                {
                    case Bonus.Cyclone:
                        void Arc()
                        {
                            Show("spin", P);
                            foreach (var e in Foes) if (Near(e, P, 91)) WeaponHit(e, lane == 0 ? .58f : .28f, false);
                        }
                        Arc(); Later(9, Arc); Later(18, Arc);
                        if (lane == 0) f.SpinTime = .33f;
                        break;
                    case Bonus.Crescent:
                        Wave(point, dir, n * .95f); Later(8, () => Wave(point, dir, n * .95f)); break;
                    case Bonus.Lightning:
                        if (enemy == null || enemy.Hp <= 0) enemy = Closest(point, 173);
                        if (enemy != null) { Bolt(enemy); Hit(enemy, n * .95f); } else Blast(point, 83, n);
                        break;
                    case Bonus.Ice: Blast(point, 99, n * .78f, Cold); break;
                    case Bonus.Rupture: Blast(point, 84, n * 1.15f, e => Bleed(e, 2)); break;
                    case Bonus.Flame: Pool(point, 2, true); break;
                    case Bonus.Break: Blast(point, 92, n, e => Fx.Shred(e, 3, .3f)); break;
                    case Bonus.Recall: Delay(point + dir * 67, 16, 73, n * 1.65f); break;
                    case Bonus.Recovery: Gain(15); return false;
                }
                return true;
            }
        }
    }
}
