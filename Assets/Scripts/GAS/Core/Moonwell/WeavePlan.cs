using System;

namespace RogueLike25D.Moonwell
{
    public enum WeaveMove { Weapon, Sweep, Thrust, Spin, Wave, Frost, Quake, Hook }
    public enum WeaveLink { Input, Hit, End }
    public enum WeaveMod { None, Blood, Thunder, Chill, Triple, Echo }

    [Serializable]
    public struct WeaveCard
    {
        public WeaveMove Move;
        public WeaveLink Link;
        public WeaveMod Mod;
        public WeaveCard(WeaveMove move, WeaveLink link = WeaveLink.Input, WeaveMod mod = WeaveMod.None)
        { Move = move; Link = link; Mod = mod; }
        public string Name => WeavePlan.Moves[(int)Move];
        public int Cost => WeavePlan.Prices[(int)Move] + (Mod == WeaveMod.None ? 0 : Mod == WeaveMod.Triple ? 9 : Mod == WeaveMod.Echo ? 6 : 2);
    }

    // Each input group starts with a manual action. Its following cards are
    // continuations, never additional inputs. Source arrays are copied at the host boundary.
    public static class WeavePlan
    {
        public const int Capacity = 6;
        public static readonly string[] Moves = { "武器攻击", "横斩", "突刺", "旋风斩", "剑气", "冰环", "震地", "钩刃" };
        public static readonly string[] Mods = { "无修饰", "流血", "附雷", "寒霜", "三重", "回响" };
        public static readonly string[] Links = { "下次左键", "命中时", "结束时" };
        public static readonly int[] Prices = { 0, 0, 3, 8, 5, 6, 7, 4 };
        public static readonly string[] Details ={
            "起手使用当前武器的原生攻击。作为后招时，在触发点补一记武器斩。",
            "朝前方挥出宽刃，覆盖近距离扇形区域。",
            "沿瞄准方向穿刺。起手向前踏步，后招由影子在远处施展。",
            "连续旋斩三圈。起手跟随自己移动，后招留在触发地点。",
            "向前发出可穿透的月牙。命中接招从首个命中点释放，结束接招从射程末端释放。",
            "在释放点叠加寒冷。目标流血或已有寒冷时冻结。",
            "短暂延迟后落锤震地，击碎范围内敌人的护甲。",
            "拉近直线上的敌人，让接下来的近战招式更容易命中。"
        };
        public static bool Valid(WeaveCard[] cards)
        {
            if (cards == null || cards.Length < 1 || cards.Length > Capacity || cards[0].Link != WeaveLink.Input) return false;
            int depth = 0;
            foreach (var c in cards)
            {
                if ((uint)c.Move >= Moves.Length || (uint)c.Link >= Links.Length || (uint)c.Mod >= Mods.Length) return false;
                depth = c.Link == WeaveLink.Input ? 1 : depth + 1;
                if (depth > 3) return false;
            }
            return true;
        }
        public static int Next(WeaveCard[] cards, int index)
        {
            for (int i = index + 1; i < cards.Length; i++) if (cards[i].Link == WeaveLink.Input) return i;
            return 0;
        }
        public static int Cost(WeaveCard[] cards, int index)
        {
            int value = cards[index].Cost;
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
