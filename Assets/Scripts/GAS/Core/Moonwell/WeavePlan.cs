using System;

namespace RogueLike25D.Moonwell
{
    public enum WeaveMove { Weapon, Sweep, Thrust, Spin, Wave, Frost, Quake, Hook, Native, Parry, Blades, BloodMoon, Storm, Nova, Charge, Refresh }
    public enum WeaveLink { Input, Hit, End, Perfect, PerfectParry, Crit, Kill, Third, Delay, Return, Loop, Charged }
    public enum WeaveMod { None, Blood, Thunder, Chill, Triple, Echo, Split, Seek, Bounce, Pierce }

    [Serializable]
    public struct WeaveCard
    {
        public WeaveMove Move;
        public WeaveLink Link;
        public WeaveMod Mod, Extra;
        public WeaveCard(WeaveMove move, WeaveLink link = WeaveLink.Input, WeaveMod mod = WeaveMod.None, WeaveMod extra = WeaveMod.None)
        { Move = move; Link = link; Mod = mod; Extra = extra; }
        public string Name => WeavePlan.Moves[(int)Move];
        public int Cost
        {
            get
            {
                int price = WeavePlan.Prices[(int)Move];
                if (Mod == WeaveMod.None && Extra == WeaveMod.None) return price;
                // Integer rounding keeps the UI, host simulation and replay in agreement.
                return (Math.Max(4, price) * WeavePlan.Factor(Mod) * WeavePlan.Factor(Extra) + 99) / 100;
            }
        }
    }

    // Each input group starts with a manual action. Its following cards are
    // continuations, never additional inputs. Source arrays are copied at the host boundary.
    public static class WeavePlan
    {
        public const int Capacity = 12;
        public const int ChargeTicks = 60;
        public const float LeftParryCooldown = .85f;
        public const int PerfectTicks = 9; // 150 ms, including the guard's first tick at 60 Hz.
        public static readonly string[] Moves = { "武器攻击", "横斩", "突刺", "旋风斩", "剑气", "冰环", "震地", "钩刃", "原生技", "弹反", "万剑归宗", "血月斩", "雷暴", "核爆", "蓄力斩", "刷新" };
        public static readonly string[] Mods = { "无修饰", "流血", "附雷", "寒霜", "三重", "回响", "分裂", "追踪", "折射", "穿透" };
        public static readonly string[] Links = { "下次按键", "命中时", "结束时", "完美闪避", "完美弹反", "暴击时", "击杀时", "每第三次", "延迟", "返回", "循环", "蓄满后" };
        public static readonly int[] Prices = { 0, 0, 3, 8, 5, 6, 7, 4, 0, 0, 20, 12, 16, 30, 6, 0 };
        static readonly int[] factors = { 10, 12, 12, 12, 22, 16, 18, 13, 15, 14 };
        internal static int Factor(WeaveMod mod) => factors[(int)mod];
        public static readonly string[] ModDetails = {
            "保留动作本身的效果。", "命中附加流血。", "命中附加雷击。", "命中叠加寒冷。",
            "向两侧各复制一份半伤动作。", "稍后在原地重放一次。", "命中后分裂出两道追击。",
            "自动瞄准附近敌人。", "命中后弹向附近目标。", "穿透判定范围扩大 25%。"
        };
        public static readonly string[] LinkDetails = {
            "下一次按键发动。", "首次命中后接招。", "前招结束时接招。", "完美闪避后接招，临时升两阶。",
            "完美弹反后接招，临时升两阶。", "暴击后接招，临时升一阶。", "击杀后接招，临时升一阶。",
            "每第三次发动时接招。", "前招结束后延迟半秒接招。", "接招并复读前一招一次，额外付费。",
            "再执行本组两次，每次重新支付战意。", "蓄满后松开右键接招，临时升一阶。"
        };
        public static readonly string[] Details ={
            "起手使用当前武器的原生攻击。作为后招时，在触发点补一记武器斩。",
            "朝前方挥出宽刃，覆盖近距离扇形区域。",
            "沿瞄准方向穿刺。起手向前踏步，后招由影子在远处施展。",
            "连续旋斩三圈。起手跟随自己移动，后招留在触发地点。",
            "向前发出可穿透的月牙。命中接招从首个命中点释放，结束接招从射程末端释放。",
            "在释放点叠加寒冷。目标流血或已有寒冷时冻结。",
            "短暂延迟后落锤震地，击碎范围内敌人的护甲。",
            "拉近直线上的敌人，让接下来的近战招式更容易命中。",
            "保留当前装备的主动技或闪避，可在施放后继续接招。",
            "朝起手方向格挡 0.5 秒。前 0.15 秒为完美弹反。成功反击。接「完美弹反 → 刷新」可返还本键冷却。",
            "在瞄准区域连续落下剑雨。", "消耗半颗心发动大范围血色斩击。", "向目标区域降下雷暴。", "触发大范围核爆。",
            "按住右键蓄力，松开朝前斩击，伤害由 100% 增至 240%。1 秒蓄满，闪避可取消。",
            "手动完美弹反时刷新本键冷却，或手动完美闪避时返还一次闪避。"
        };
        public static WeaveCard[] Default(int bar) =>
            bar == 0 ? Example(1) : new[] { new WeaveCard(WeaveMove.Native) };

        public static bool CanParry(WeaveMove move, int bar, int art) =>
            move == WeaveMove.Parry && (bar == 0 || bar == 1) ||
            move == WeaveMove.Native && bar == 1 && (art == 2 || art == 7);

        // Keep the counter chain playable after swapping out a native guard.
        public static WeaveCard[] ForArt(WeaveCard[] cards, int art)
        {
            if (cards == null || CanParry(WeaveMove.Native, 1, art)) return cards;
            WeaveCard[] result = cards;
            for (int i = 1; i < cards.Length; i++)
            {
                if (cards[i].Link != WeaveLink.PerfectParry || cards[i - 1].Move != WeaveMove.Native) continue;
                if (result == cards) result = (WeaveCard[])cards.Clone();
                result[i - 1].Move = WeaveMove.Parry;
            }
            return result;
        }

        public static bool Valid(WeaveCard[] cards, int bar = 0, int art = -1, int maxDepth = 3)
        {
            if ((uint)bar > 2 || cards == null || cards.Length < 1 || cards.Length > Capacity || cards[0].Link != WeaveLink.Input) return false;
            int depth = 0;
            bool afterNative = false, afterParry = false, afterCharge = false, afterRefresh = false;
            foreach (var c in cards)
            {
                if ((uint)c.Move >= Moves.Length || (uint)c.Link >= Links.Length || (uint)c.Mod >= Mods.Length || (uint)c.Extra >= Mods.Length) return false;
                if (c.Extra != WeaveMod.None && (c.Mod == WeaveMod.None || c.Mod == c.Extra)) return false;
                // Native actions consume their own cooldown or dodge charge. They
                // cannot be cloned as payloads or generated by secondary hits.
                if (c.Move == WeaveMove.Native && (bar == 0 || c.Link != WeaveLink.Input || c.Mod != WeaveMod.None)) return false;
                if (c.Move == WeaveMove.Parry && (bar == 2 || c.Link != WeaveLink.Input || c.Mod != WeaveMod.None)) return false;
                if (c.Move == WeaveMove.Charge && (bar != 1 || c.Link != WeaveLink.Input)) return false;
                if (c.Link == WeaveLink.Charged && !afterCharge) return false;
                // A refund consumes one real defence event. It cannot open a group, be
                // modified, or be reached by a delayed, copied or replayed attack.
                if (c.Move == WeaveMove.Refresh && (c.Mod != WeaveMod.None ||
                    c.Link != (bar == 2 ? WeaveLink.Perfect : WeaveLink.PerfectParry))) return false;
                if ((afterRefresh || afterCharge) && (c.Link == WeaveLink.Return || c.Link == WeaveLink.Loop)) return false;
                if (c.Link == WeaveLink.PerfectParry && !afterParry) return false;
                if (c.Link == WeaveLink.Perfect && (bar != 2 || !afterNative)) return false;
                if ((c.Link == WeaveLink.Hit || c.Link == WeaveLink.Crit || c.Link == WeaveLink.Kill) && (afterNative || afterParry || afterRefresh)) return false;
                afterCharge = c.Move == WeaveMove.Charge;
                afterRefresh = c.Move == WeaveMove.Refresh;
                afterParry = CanParry(c.Move, bar, art);
                afterNative = c.Move == WeaveMove.Native;
                depth = c.Link == WeaveLink.Input ? 1 : depth + 1;
                if (depth > maxDepth) return false;
            }
            return true;
        }
        public static bool OnCounter(WeaveCard[] cards, int index) =>
            cards != null && index + 1 < cards.Length && cards[index + 1].Link == WeaveLink.PerfectParry;

        public static int First(WeaveCard[] cards, bool reverse = false) =>
            reverse ? Next(cards, 0, true) : 0;

        public static int Next(WeaveCard[] cards, int index, bool reverse = false)
        {
            // Reverse the sequence of input groups, keeping their conditional tails intact.
            if (reverse)
            {
                for (int i = index - 1; i >= 0; --i) if (cards[i].Link == WeaveLink.Input) return i;
                for (int i = cards.Length - 1; i >= 0; --i) if (cards[i].Link == WeaveLink.Input) return i;
                return 0;
            }
            for (int i = index + 1; i < cards.Length; i++) if (cards[i].Link == WeaveLink.Input) return i;
            return 0;
        }
        public static int Cost(WeaveCard[] cards, int index, int artCost = 0)
        {
            int value = cards[index].Move == WeaveMove.Native ? artCost : cards[index].Cost;
            for (int i = index + 1; i < cards.Length && cards[i].Link != WeaveLink.Input; i++) value += cards[i].Cost;
            return value;
        }
        public static WeaveCard[] Example(int i)
        {
            if (i == 0) return new[] { new WeaveCard(WeaveMove.Sweep), new WeaveCard(WeaveMove.Thrust), new WeaveCard(WeaveMove.Spin) };
            if (i == 3) return new[]{new WeaveCard(WeaveMove.Weapon),new WeaveCard(WeaveMove.Weapon),new WeaveCard(WeaveMove.Wave),
                new WeaveCard(WeaveMove.Quake,WeaveLink.End,WeaveMod.Echo)};
            var spin = new WeaveCard(WeaveMove.Spin, WeaveLink.Input, WeaveMod.Blood);
            var wave = new WeaveCard(WeaveMove.Wave, WeaveLink.Input, WeaveMod.Thunder);
            var first = i == 1 ? spin : wave;
            var second = i == 1 ? wave : spin;
            second.Link = WeaveLink.Hit;
            return new[] { new WeaveCard(WeaveMove.Weapon), first, second };
        }
    }

    [Serializable]
    public sealed class WeaveState
    {
        public WeaveCard[] Cards;
        public int Cursor, Last = -1, LastTick = -999, Serial;
        public bool Fallback;
        public WeaveState Copy()
        {
            var snapshot = (WeaveState)MemberwiseClone();
            snapshot.Cards = (WeaveCard[])Cards.Clone();
            return snapshot;
        }
    }
}
