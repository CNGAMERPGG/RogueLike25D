using System;
using static RogueLike25D.Moonwell.LoomPerk;

namespace RogueLike25D.Moonwell
{
    // IDs also travel in reward snapshots. Append new entries rather than reordering.
    public enum LoomPerk
    {
        Reverse = 0,
        Polish = 1,
        Expand = 2,
        Advance = 3,
        Reroll = 4,
        Offer = 5,
        Fuse = 6,
        ResonanceSlot = 7,
        Overstep = 8,
        Inherit = 9,
        Gild = 10,
        First = 11,
        Last = 12,
        Temper = 13,
        Shift = 14,
        Wild = 15,
        DoubleMod = 16,
        Deep = 17,
        Blades = 18,
        BloodMoon = 19,
        Storm = 20,
        Nova = 21,
        Split = 22,
        Seek = 23,
        Bounce = 24,
        Pierce = 25,
        Crit = 26,
        Kill = 27,
        Third = 28,
        Delay = 29,
        Return = 30,
        Loop = 31,
        Focus = 32,
        Minimal = 33,
        Refine = 34,
        Training = 35,
        Plain = 36,
        Master = 37,
        Concentrate = 38,
        Debt = 39,
        Sacrifice = 40,
        EchoWorld = 41,
        Invert = 42,
        Parallel = 43,
        Dynamo = 44,
        Rewind = 45,
        Branch = 46,
        ChainReaction = 47,
        Resonance = 48,
        Store = 49,
        Signal = 50,
        Call = 51,
        Auto = 52,
        Recharge = 53,
        Recovery = 54,
        Compress = 55,
        Restore = 56,
        Overflow = 57,
        Duplicate = 58,
    }

    public static class LoomCards
    {
        readonly struct Card
        {
            public readonly string Title, Text;
            public readonly int Grade;
            public Card(int grade, string title, string text) { Grade = grade; Title = title; Text = text; }
        }

        static readonly Card[] cards =
        {
            new Card(2, "逆序", "左键从末招倒序起手，组内连招顺序不变。高耗招会先扣战意。"),
            new Card(1, "精工", "指定一格品质提升一阶。"),
            new Card(2, "扩容", "在选中栏末尾增加一个初阶格，最多十二格。"),
            new Card(2, "前置", "将选定格的品质与前一格对调。"),
            new Card(1, "重铸", "打乱选中栏的品质顺序，品质总量不变。"),
            new Card(2, "献祭", "删除选中动作格，提升同栏一个可升级格的品质。"),
            new Card(2, "熔合", "与相邻同品质格合为高一阶的格子。"),
            new Card(2, "共鸣", "相邻有同品质格时，本格动作伤害提高15%。"),
            new Card(3, "越阶", "指定格可装高一阶的组件，换武器后仍保留该位置的加成。"),
            new Card(2, "继承", "换武器时保留左键最高品质，保底提升新武器最后一格。"),
            new Card(3, "镀金", "下一个房间内随机将一个未满阶的动作格升至满阶。"),
            new Card(2, "首席", "所选栏首格升一阶，已满阶的栏不生效。"),
            new Card(2, "终章", "所选栏末格升两阶，最多达到满阶。"),
            new Card(2, "全面锻造", "全部初阶格提升一阶，强化保留到更换武器。"),
            new Card(3, "错位", "将所选栏末格的品质移到第一格，其他品质依次后移。"),
            new Card(4, "无视限制", "指定格可以容纳任何品质，衔接仍受起手格约束。"),
            new Card(3, "双重编织", "同一个动作可以同时附加两个不同的修饰，消耗倍率相乘。"),
            new Card(2, "超链接", "每个起手组允许多接一招，最多五招。"),
            new Card(4, "万剑归宗", "解锁动作，在目标区域落下六道65%剑雨。"),
            new Card(3, "血月斩", "解锁动作，消耗半心斩出320%月牙并叠两层流血。"),
            new Card(3, "雷暴", "解锁动作，在前方引发三次64%雷击。"),
            new Card(4, "核爆", "解锁动作，延迟0.25秒引发520%大爆炸，每次消耗30战意。"),
            new Card(3, "分裂", "解锁修饰，首击分出两道50%剑气，消耗×1.8。"),
            new Card(3, "追踪", "解锁修饰，自动瞄准附近目标，消耗×1.3。"),
            new Card(2, "折射", "解锁修饰，命中后弹向附近敌人造成85%伤害，消耗×1.5。"),
            new Card(2, "穿透", "解锁修饰，穿透范围扩大25%，消耗×1.4。"),
            new Card(2, "暴击时", "解锁暴击衔接，触发时本分支临时升一阶。"),
            new Card(2, "击杀时", "解锁击杀衔接，触发时本分支临时升一阶。"),
            new Card(1, "每第三次", "解锁每第三次发动后追加一招的衔接。"),
            new Card(1, "延迟", "解锁延迟衔接，前招结束半秒后接招。"),
            new Card(3, "返回", "解锁返回衔接，追加一招并付费重放前招一次。"),
            new Card(4, "无限回廊", "解锁循环衔接，最多额外重放本组两次，战意不足时停止。"),
            new Card(2, "一心一意", "本栏只有一个有效动作时，伤害提高60%。"),
            new Card(1, "极简主义", "每个空余左键格提高8%伤害，最多48%。"),
            new Card(1, "精炼", "动作伤害提高12%，最多三级。"),
            new Card(1, "千锤百炼", "左键首招伤害提高20%，最多五级。"),
            new Card(1, "无招胜有招", "无修饰攻击的攻速提高25%。"),
            new Card(2, "武器大师", "无衔接时武器攻击伤害提高40%。"),
            new Card(2, "专注", "连续命中同一敌人，每次增伤8%，最高40%。"),
            new Card(3, "借贷", "最多可透支30战意，回能优先偿还。"),
            new Card(4, "等价交换", "战意不足时以半颗心支付一次，自动施法不会扣血。"),
            new Card(4, "镜像世界", "攻击动作向反方向额外释放一次，造成一半伤害。"),
            new Card(4, "因果倒置", "命中衔接改为出招即触发，不再需要命中。"),
            new Card(4, "并行处理", "左键额外发动下一组攻击，照常消耗战意，不复制防御。"),
            new Card(4, "永动机关", "完成动作链后返还实付战意的25%。"),
            new Card(4, "时间回溯", "完美弹反后付费重放上次右键编织攻击，不复制原技。"),
            new Card(3, "旁路", "左键每组首段命中后额外发射一道70%剑气。"),
            new Card(4, "连锁反应", "元素反应引发一次额外范围放电。"),
            new Card(2, "元素共鸣", "同栏每多一张相同元素修饰，消耗降低10%，最多40%。"),
            new Card(2, "蓄能", "每剩余10战意，攻击伤害提高3%。"),
            new Card(2, "危险感知", "自动化组件。监测来袭攻击，需事件调用与自律武装。"),
            new Card(2, "事件调用", "自动化组件。将危险感知信号连接到自律武装。"),
            new Card(3, "自律武装", "集齐危险感知和事件调用后可自动闪避，保留手动按键，共用充能。"),
            new Card(1, "回气", "每秒额外回复2战意，最多三级。"),
            new Card(1, "轻身", "闪避充能时间缩短8%，最多三级。"),
            new Card(3, "压缩", "复杂动作造成的额外释放间隔减半。"),
            new Card(2, "返璞归真", "获得后每次献祭或熔合删格增伤12%，最多三次。"),
            new Card(4, "禁术解放", "可越阶一档编织，超出品质的动作消耗翻倍。"),
            new Card(2, "复制", "将选中的动作和修饰复制到同栏末尾，必须满足品质。"),
        };

        public static int Count => cards.Length;
        public static string Title(LoomPerk p) => cards[(int)p].Title;
        public static string Description(LoomPerk p) => cards[(int)p].Text;
        public static int Grade(LoomPerk p) => cards[(int)p].Grade;
        public static bool Targeted(LoomPerk p) => p == Polish || p == Expand || p == Advance || p == Reroll ||
            p == LoomPerk.Offer || p == Fuse || p == Overstep || p == First || p == Last || p == Shift || p == Wild || p == Duplicate;
        public static int MaxRank(LoomPerk p)
        {
            if (p == Training) return 5;
            if (p == Refine || p == Recharge || p == Recovery) return 3;
            if (p == Deep) return 2;
            return Targeted(p) || p == Gild || p == Temper ? 99 : 1;
        }
        public static bool CanTake(ForgeBuild b, LoomPerk p)
        {
            if (b?.Loom == null || (uint)p >= Count || b.Loom.Rank(p) >= MaxRank(p)) return false;
            if (b.Loom.IsJourney && (Grade(p) > LoomDeal.RewardLimit(b.Loom.Stage) ||
                b.Loom.Stage < 3 && (p == Third || p == Delay))) return false;
            if (p == Auto && !b.Loom.Has(Signal) && !b.Loom.Has(Call)) return false;
            return !Targeted(p) && p != Gild && p != Temper || b.Loom.FindTarget(b, p) >= 0;
        }
    }
}
