using System;
namespace RogueLike25D.Moonwell
{
    public sealed class ForgeCard
    {
        public readonly string Name, Tag, Text;
        public readonly float Rate, Power;
        internal ForgeCard(string name, string tag, string text, float rate, int power)
        { Name = name; Tag = tag; Text = text; Rate = rate; Power = power * .01f; }
    }
    // Stable indices per pool. New entries append; a network pick carries a pool and index.
    public static class ForgeCatalog
    {
        public static readonly string[] Names = { "武器", "主动", "闪避", "武器词条", "主动词条", "闪避词条", "逻辑词条" };
        public static readonly string[] Styles = { "三段连斩，第三剑可转向", "左右交替，第六刀交叉切入", "横扫接下劈，收招时可蓄下一剑", "侧撞接砸地，锤头命中削韧翻倍", "两刺接横扫，枪尖最后四分之一为甜点区", "盾推接剑斩，起手 0.15 秒可正面格挡", "拔刀接斜斩，停攻 0.6 秒归鞘", "直拳连打，第五拳上勾", "斜砍接回拉，内刃把敌人拉近半步", "甩出再收回，往返各分一半伤害", "连刺三次，最后一刺前踏半步", "半环割草，外沿命中留下 3 秒镰痕", "双轮轮流掷出，去回各一半，接住可立即续掷", "伞尖点刺两次，第三次开伞横扫", "旗杆横击，第三段在脚下插旗 6 秒，限一面", "逐柄射出六剑，第六击后自动收剑 0.7 秒" };
        public static int Count(int pool) => Rows[pool].Length;
        public static ForgeCard Get(int pool, int id) => Rows[pool][id];

        // Journey starters share the family's pose and slot layout, not its unique effects.
        // Do not append them to Rows: those indices are also draft and save identifiers.
        static readonly ForgeCard[] starters =
        {
            new ForgeCard("单手剑", "单手剑", "横斩 → 反挑 → 直刺。攻速适中，末击向前刺出。", 1.70f, 80),
            new ForgeCard("双刀", "双刀", "左斩 → 右斩 → 快切 → 十字斩。攻速最快，距离短。", 3.00f, 45),
            new ForgeCard("双手剑", "双手剑", "斜劈 → 回旋横斩。出手慢，第二击覆盖更宽。", 1.05f, 132),
            new ForgeCard("大锤", "大锤", "横抡 → 下砸。出手最慢，单击伤害最高。", .92f, 154),
            new ForgeCard("长枪", "长枪", "直刺 → 探枪 → 横扫。前两击窄而远，第三击扫向两侧。", 1.65f, 82)
        };
        public static ForgeCard Starter(int style) => starters[style];
        internal static readonly ForgeCard BasicGuard = new ForgeCard("格挡", "弹反",
            "正面格挡 0.5 秒，前 0.15 秒为完美弹反。成功时反击。接「完美弹反 → 刷新」可返还冷却。", 8f, 0);
        internal static readonly ForgeCard BasicDodge = new ForgeCard("闪避", "位移",
            "沿移动方向闪避 3 米，静止时朝鼠标方向闪避。可储存两次。", 3f, 0);
        static readonly ForgeCard[][] Rows ={
            new [] {
                new ForgeCard("听潮", "单手剑", "每第三次普攻发射一道固定宽度的月牙，造成 70% 伤害。", 1.70f, 90),
                new ForgeCard("三相剑", "单手剑", "每次武器命中分为三道剑气，各占本击的 40%。分路每种附魔一次。统一让血、寒、雷三段重复生效。", 1.70f, 90),
                new ForgeCard("拾遗", "单手剑", "空挥把这一剑寄存 4 秒，下一次命中从身后补出。最多存两剑。", 1.70f, 90),
                new ForgeCard("燕尾", "双刀", "左刀挂一层流血，右刀背击立即结算一跳，不耗层。", 3.00f, 51),
                new ForgeCard("日夜", "双刀", "左刀命中记录坐标，右刀命中在两点间划出一道火线，持续 2 秒。", 3.00f, 51),
                new ForgeCard("剪影", "双刀", "连续命中同一敌人的正面与背面后剪断影子，敌人 1 秒内重复承受 30% 直伤。冷却 6 秒。", 3.00f, 51),
                new ForgeCard("门闩", "双手剑", "下劈后留一道短墙 2 秒，敌人绕行，玩家可穿过。", 1.05f, 150),
                new ForgeCard("暮钟", "双手剑", "前摇期间每有敌人蓄力，落剑就多一圈钟波。最多三圈。", 1.05f, 150),
                new ForgeCard("寂灭之刃", "双手剑", "斩击必出，深度达 100 时追加一次核爆，造成 300% 攻击力加 500% 法强的法术伤害，内置冷却 8 秒。", 1.05f, 150),
                new ForgeCard("叩山", "战锤", "锤头命中在地面留下裂纹，下次砸中裂纹将其引爆，额外造成 90% 伤害。", 0.92f, 174),
                new ForgeCard("熔心", "战锤", "命中破甲敌人或每第三击积一格热量。三格后下一锤把地面熔成持续 4 秒的熔池。", 0.92f, 174),
                new ForgeCard("负山", "战锤", "移动可积蓄力量。连续行走 5 米后，落锤会沿刚走过的路线再砸一遍。", 0.92f, 174),
                new ForgeCard("白鹭", "长枪", "枪尖命中令下一刺多伸出 1 米，最多叠三次，近身命中重置。", 1.65f, 94),
                new ForgeCard("穿星", "长枪", "每穿透一个目标，下一目标额外受到 25% 伤害，最高 100%。", 1.65f, 94),
                new ForgeCard("定海针", "长枪", "枪尖命中时钉下一根雷针。三根针连成三角放电后消失。重合时改为单点雷爆。", 1.65f, 94),
                new ForgeCard("铁砧", "剑盾", "格挡后下一次盾推附加 150% 防御力伤害。", 1.40f, 102),
                new ForgeCard("镜湖", "剑盾", "正面格挡会收藏一枚反击能量，下一剑朝鼠标方向返还。", 1.40f, 102),
                new ForgeCard("城门", "剑盾", "完美格挡留下盾影 3 秒。再次格挡时旧盾影向前冲出，沿途重复一次盾推。", 1.40f, 102),
                new ForgeCard("初雪", "太刀", "归鞘后首击附加两层寒冷，命中即冻结普通敌人。", 1.35f, 114),
                new ForgeCard("迟月", "太刀", "拔刀留下延迟 0.8 秒的斩线。期间穿过斩线的敌人也会被斩。", 1.35f, 114),
                new ForgeCard("断帧", "太刀", "归鞘前最多记录三次命中的敌人。下次拔刀同时斩向所有记录目标。", 1.35f, 114),
                new ForgeCard("炉火", "拳甲", "连打升温，第五拳点燃目标，停手 1 秒散热。", 2.65f, 58),
                new ForgeCard("逆鳞", "拳甲", "完美闪避后，下三拳直接使用上勾拳段，不能再次延长击飞。", 2.65f, 58),
                new ForgeCard("借力", "拳甲", "把上一记主动技能产生的自身位移距离存入拳套。下拳每米加 25%，上限 150%。", 2.65f, 58),
                new ForgeCard("伐木人", "战斧", "回拉命中有流血的敌人时，增加两层流血。", 1.12f, 139),
                new ForgeCard("断头台", "战斧", "斜砍斩杀生命低于 15% 的普通敌人，对同血线的精英和首领改为 80% 额外伤害。", 1.12f, 139),
                new ForgeCard("分水岭", "战斧", "斧刃命中两侧敌人时，把较高的一次直伤复制 50% 给另一侧最近目标。单体时给自身回 8 战意。", 1.12f, 139),
                new ForgeCard("锚钩", "链刃", "回收命中把轻敌拉近 1 米，重敌则拉动自己 1 米。", 1.48f, 99),
                new ForgeCard("雷索", "链刃", "链条去程带雷，回程对已感电目标分叉，最多再弹两次。", 1.48f, 99),
                new ForgeCard("缝合线", "链刃", "连续命中两个目标，将二者缝合 4 秒，互传 30% 直伤。2 秒内没命中第二人则将首个目标缝在地面，跨线受伤。", 1.48f, 99),
                new ForgeCard("蜂刺", "刺剑", "连续刺中同一目标三次，使目标易伤 3 秒。", 2.12f, 73),
                new ForgeCard("决斗书", "刺剑", "连续 3 秒只命中一名敌人，下一刺必暴击。触发后重新计时。", 2.12f, 73),
                new ForgeCard("秒针", "刺剑", "每秒亮起一次刻度。亮起后 0.2 秒内出手，额外发出一次不耗时的刺击。", 2.12f, 73),
                new ForgeCard("秋收", "战镰", "击中带镰痕的目标时，每个返还 3 战意，按目标数结算。", 1.22f, 124),
                new ForgeCard("摆渡人", "战镰", "收割带镰痕的敌人留下魂火，自动收入镰中。下一挥放出最多三枚追踪魂火。", 1.22f, 124),
                new ForgeCard("残月", "战镰", "外沿命中记录目标生命。3 秒后追加期间损失生命的 25% 为伤害，上限 250% 攻击力。", 1.22f, 124),
                new ForgeCard("回雁", "飞轮", "接轮前闪避，轮子改追新落点。改道后回程伤害翻倍。", 1.60f, 92),
                new ForgeCard("打水漂", "飞轮", "飞轮遇墙弹射两次，每次弹射附加一层寒冷。", 1.60f, 92),
                new ForgeCard("日蚀双环", "飞轮", "两枚飞轮轨迹首次相交处生成持续 2 秒的切割场。每对飞轮只触发一次。", 1.60f, 92),
                new ForgeCard("纸雨", "机关伞", "开伞打碎前方普通弹丸，每枚转成 5 战意，最多 20。", 1.56f, 96),
                new ForgeCard("檐下", "机关伞", "开伞留下伞面 3 秒，穿过伞面的武器攻击附加潮湿。", 1.56f, 96),
                new ForgeCard("百骨伞", "机关伞", "开伞可挡正面普通弹丸。每阻挡一枚弹丸点亮一根伞骨。主动释放时将亮起的伞骨集中射出，最多八根。近战格挡也点亮。", 1.56f, 96),
                new ForgeCard("归营", "军旗", "旗帜周围 3 米内每秒回复 1% 最大生命。", 1.30f, 111),
                new ForgeCard("烽火", "军旗", "插旗时点燃附近目标，拔出旧旗时引爆剩余燃烧的一半。", 1.30f, 111),
                new ForgeCard("换防", "军旗", "闪避指向军旗时优先与军旗换位，获得半颗心护盾。换位冷却 5 秒。", 1.30f, 111),
                new ForgeCard("竹简", "剑匣", "第六剑命中后，插在目标身上的剑同时归匣，各附加一次 25% 回收伤害。", 1.85f, 80),
                new ForgeCard("六律", "剑匣", "六柄剑循环附着雷、血、寒、雷、血、寒。可与附魔组合触发反应。", 1.85f, 80),
                new ForgeCard("空匣", "剑匣", "最后一剑停在空中。收剑时以它为中心，把前五剑拉成五条切割线，再一起回匣。", 1.85f, 80),
            },
            new [] {
                new ForgeCard("旋风斩", "旋转", "1 秒内发出四次 60% 武器命中，允许移动，出手计数只加一。", 4f, 0),
                new ForgeCard("拔刀斩", "蓄力", "蓄力最多 1.2 秒，发射从窄到宽的斩波，伤害由 120% 提升至 320%。", 5f, 0),
                new ForgeCard("回浪式", "格挡", "正面格挡 0.6 秒，前 0.15 秒完美弹反。成功回斩 160% 并恢复冷却。", 6f, 0),
                new ForgeCard("破阵刺", "位移", "沿指向突进 5 米，路径造成 130% 伤害，命中末端再追加 90%。", 4f, 0),
                new ForgeCard("剑气纵横", "架势", "持续 5 秒，每次普攻额外发射一道固定宽度的剑气，单道 65%。", 12f, 0),
                new ForgeCard("血债", "架势", "持续 4 秒，对带三层流血的敌人，允许暴击的直接伤害必暴击。", 10f, 0),
                new ForgeCard("落雷架", "阵地", "向前掷一枚引雷桩，持续 5 秒。击中范围内目标时落雷，每秒最多两次。", 7f, 0),
                new ForgeCard("借刀", "格挡", "正面格挡 0.5 秒，前 0.15 秒完美弹反。成功回斩 200% 并恢复冷却。", 8f, 0),
                new ForgeCard("问路石", "投掷", "丢出一块石印，持续 3 秒。再按一次跃至石印，落地造成 180% 冲击。", 4f, 0),
                new ForgeCard("背水诀", "献祭", "消耗当前生命的 25%，保留至少半颗心。5 秒内获得 35% 攻速和 命中吸血。", 12f, 0),
                new ForgeCard("断潮", "剑气", "横切 5 米，清除普通弹幕。每清一枚弹丸，剑气增加 15%，最多翻倍。", 6f, 0),
                new ForgeCard("擂鼓", "节奏", "持续 4 秒，每 0.8 秒出现鼓点。在鼓点前后 0.15 秒出手，附加一次 60% 震荡。", 9f, 0),
                new ForgeCard("铁索横江", "牵引", "在自身与落点间拉起锁链 4 秒，敌人首次越线受 150% 伤害并减速。", 8f, 0),
                new ForgeCard("碎甲令", "破甲", "重击前方，削韧 200%，令敌人接下来 4 秒承受的物理伤害提高 25%。", 7f, 0),
                new ForgeCard("封鞘", "蓄力", "收起武器最多 2 秒，期间无法普攻。松开后斩出 150% 至 350% 的近身圆斩。", 6f, 0),
                new ForgeCard("立碑", "地形", "升起一面碑墙，持续 4 秒。提前击碎它会向背面打出 220% 石片。", 9f, 0),
                new ForgeCard("悬刃", "延迟", "标记圆形区域，2 秒后落剑，造成 300%。第二次输入可提前落剑。", 7f, 0),
                new ForgeCard("追魂索", "处决", "锁定生命比例最低的近敌，冲到背后斩击 180%。完成击杀返还一半冷却。", 6f, 0),
                new ForgeCard("聚刃归心", "召回", "召回场上己方飞轮、飞剑与地上或携带的魂火。每枚沿归途造成 50% 伤害，空场改为 140% 近身斩。", 6f, 0),
                new ForgeCard("逆火", "元素", "引爆目标身上的燃烧与流血，立即结算剩余伤害的 75%，并向附近敌人扩散一层。", 8f, 0),
                new ForgeCard("守夜", "阵地", "放下 4 秒守夜灯，范围内减伤 25%。灯灭时将吸收量转成冲击，最多 300% 攻击力。", 10f, 0),
                new ForgeCard("留白", "回响", "记录接下来 2 秒的前三次手动普攻。影子在原位按原朝向逐次重放，各 55%。", 8f, 0),
                new ForgeCard("移星", "换位", "与附近的旗、石印或剑交换位置，沿线斩击 180%。无锚点时先放置一个，3 秒内可再按。", 7f, 0),
                new ForgeCard("赌命一剑", "精准", "按住蓄力 1 秒，在 0.65 至 0.85 秒松开斩出 400%，错过为 120%。自动释放按普通档结算。", 9f, 0),
            },
            new [] {
                new ForgeCard("翻身步", "位移", "沿移动方向翻滚 3 米，无方向时朝鼠标移动。", 3f, 0),
                new ForgeCard("穿花步", "背击", "向前穿过首个敌人，停在其背后一米，下一击背击加伤 40%。", 4f, 0),
                new ForgeCard("留影步", "回响", "原地留下持续 1.5 秒的残影，吸引普通敌人的下一次攻击。", 4f, 0),
                new ForgeCard("回燕步", "换位", "起点保留一处回返标记，1.2 秒内再按可无消耗回去，返程无无敌。", 4f, 0),
                new ForgeCard("踏雷步", "雷电", "沿途留下两枚雷印，敌人踩中后受到 40% 法强伤害并附雷。", 4f, 0),
                new ForgeCard("踏雪步", "寒冷", "滑出 4 米，在路径上留冰 2 秒，每名敌人最多获得一层寒冷。", 4f, 0),
                new ForgeCard("烬行", "火焰", "穿过燃烧目标可延长 1 米，并拖出火径，延长最多两次。", 4f, 0),
                new ForgeCard("沉肩", "格挡", "向前挪动 1 米并格挡正面 0.35 秒，替代原无敌。成功返还本次充能。", 3.5f, 0),
                new ForgeCard("寸止", "精准", "后撤 1.2 米，无敌 0.14 秒。完美闪避后下一击无前摇。", 2.5f, 0),
                new ForgeCard("纸鸢", "弹射", "向后跃出 3 米，触墙会沿墙滑行 2 米，后半程可受伤。", 4f, 0),
                new ForgeCard("影缝", "换位", "与自己最近的残影交换位置，没有残影时正常翻滚并留下 3 秒残影。", 4.5f, 0),
                new ForgeCard("拔旗步", "阵地", "优先冲向最近军旗或引雷桩，抵达后将其剩余时间延长 1 秒，每个锚点一次。", 4f, 0),
                new ForgeCard("转轮步", "回收", "绕鼠标所指目标侧移四分之一圈，移动途中自动接回附近飞轮。", 3.5f, 0),
                new ForgeCard("裂地步", "破甲", "落地震碎周围的薄甲，造成 80% 伤害与双倍削韧。", 5f, 0),
                new ForgeCard("血遁", "流血", "对穿过的敌人各施加一层流血。经过两个不同敌人回复半颗心，每 5 秒一次。", 4f, 0),
                new ForgeCard("借风步", "弹反", "贴近一枚来袭普通弹丸时折向侧方并弹回该弹丸，无弹丸时沿输入方向短闪。", 3.5f, 0),
            },
            new [] {
                new ForgeCard("蛇齿", "武器词条", "命中附一层流血，持续 3 秒。", 0f, 0),
                new ForgeCard("引雷槽", "武器词条", "命中附雷，流血或潮湿目标会感电。", 0f, 0),
                new ForgeCard("霜刃", "武器词条", "命中叠寒冷，两层或遇流血立即冻结。", 0f, 0),
                new ForgeCard("油芯", "武器词条", "每第三次普攻点燃敌人 4 秒。", 0f, 0),
                new ForgeCard("开刃", "武器词条", "首刀对满血敌人增伤 45%。", 0f, 0),
                new ForgeCard("回气孔", "武器词条", "每次普攻命中额外回 5 战意。", 0f, 0),
                new ForgeCard("血尺", "武器词条", "每层流血使该敌人受到的直伤增加 8%。", 0f, 0),
                new ForgeCard("水银刃", "武器词条", "附着潮湿 3 秒，遇雷感电，遇寒结冰。", 0f, 0),
                new ForgeCard("钝背", "武器词条", "伤害降低 10%，每第三刀震晕目标。", 0f, 0),
                new ForgeCard("压舱铁", "武器词条", "普攻伤害提高 28%，攻击间隔延长 15%。", 0f, 0),
                new ForgeCard("空拍", "武器词条", "停攻满 0.8 秒后，起手增加 60% 伤害。", 0f, 0),
                new ForgeCard("夹击", "武器词条", "背击额外结算两次流血伤害。", 0f, 0),
                new ForgeCard("挑灯", "武器词条", "背击后暴露弱点 2 秒，承伤提高 35%。", 0f, 0),
                new ForgeCard("倒刺", "武器词条", "命中外沿目标，把目标拉回 24 距离。", 0f, 0),
                new ForgeCard("逆缠", "武器词条", "贴身出刀打两侧，扩大 35° 攻击角。", 0f, 0),
                new ForgeCard("鹤距", "武器词条", "普攻射程增加 22%，贴身伤害降低 15%。", 0f, 0),
                new ForgeCard("绷弦", "武器词条", "连续攻击同一目标，每刀增伤 6%，最多五次。", 0f, 0),
                new ForgeCard("破门栓", "武器词条", "攻击破甲敌人追加 55% 攻击力伤害。", 0f, 0),
                new ForgeCard("卸力环", "武器词条", "格挡后下一刀击退目标并造成双倍伤害。", 0f, 0),
                new ForgeCard("针脚", "武器词条", "连续命中同一目标的第五刀使其定身 0.6 秒。", 0f, 0),
                new ForgeCard("冰凿", "武器词条", "击打已冻结的目标会碎冰，追加 130% 攻击力伤害。", 0f, 0),
                new ForgeCard("烧痕", "武器词条", "暴击燃烧目标，在脚下留下 2 秒火池。", 0f, 0),
                new ForgeCard("引渡", "武器词条", "击杀时把流血传给最近的敌人。", 0f, 0),
                new ForgeCard("雷桥", "武器词条", "每第三次普攻向附近另一名敌人放电。", 0f, 0),
                new ForgeCard("刻漏", "武器词条", "额外寄存本击 40% 伤害，1.2 秒后在原处爆发。", 0f, 0),
                new ForgeCard("留痕", "武器词条", "每第三刀沿自身来路补斩。", 0f, 0),
                new ForgeCard("断弦", "武器词条", "格挡后下一刀额外发一道剑气。", 0f, 0),
                new ForgeCard("夹页", "武器词条", "每第三刀在 0.4 秒后重放半伤斩击。", 0f, 0),
                new ForgeCard("战鼓钉", "武器词条", "每第五刀破甲 3 秒。", 0f, 0),
                new ForgeCard("双生火", "武器词条", "攻击燃烧中的敌人额外施加寒冷。", 0f, 0),
                new ForgeCard("燃血", "武器词条", "消耗敌人一层流血，引燃并追加 60% 伤害。", 0f, 0),
                new ForgeCard("白虹", "武器词条", "普攻有 30% 几率向前释放固定宽度剑气。", 0f, 0),
                new ForgeCard("折光棱", "武器词条", "多段攻击末段向邻敌折射 50% 伤害。", 0f, 0),
                new ForgeCard("追猎", "武器词条", "对低于 30% 生命的敌人必暴击。", 0f, 0),
                new ForgeCard("逆鳞纹", "武器词条", "生命不超过两颗心时普攻吸取生命。", 0f, 0),
                new ForgeCard("冲车", "武器词条", "每第三刀将敌人击退，撞墙时破甲。", 0f, 0),
                new ForgeCard("余光", "武器词条", "空挥后下一次命中附加一次 80% 伤害。", 0f, 0),
                new ForgeCard("冷铁", "武器词条", "攻击附加 75% 防御积累的物理伤害。", 0f, 0),
                new ForgeCard("星砂", "武器词条", "每段附加 35% 法强的法术伤害。", 0f, 0),
                new ForgeCard("血月", "武器词条", "每击杀四名敌人恢复半颗心。", 0f, 0),
            },
            new [] {
                new ForgeCard("暖手", "主动词条", "本关首次手动主动不消耗战意。", 0f, 0),
                new ForgeCard("收势", "主动词条", "释放后下一刀跳过前摇。", 0f, 0),
                new ForgeCard("鸣金", "主动词条", "主动花费减少 6 战意。", 0f, 0),
                new ForgeCard("碎甲令纹", "主动词条", "释放时击碎近敌护甲 3 秒。", 0f, 0),
                new ForgeCard("留一线", "主动词条", "施放时发出一道固定宽度的剑气。", 0f, 0),
                new ForgeCard("余震", "主动词条", "0.6 秒后在起手位置引爆一次冲击。", 0f, 0),
                new ForgeCard("快刀", "主动词条", "主动冷却缩短 18%。", 0f, 0),
                new ForgeCard("推掌", "主动词条", "释放时震开贴身的敌人。", 0f, 0),
                new ForgeCard("血誓", "主动词条", "施放时仅剩两颗心及以下，获得半颗心护盾。", 0f, 0),
                new ForgeCard("埋伏", "主动词条", "施法后放下一个诱敌残影，持续 2 秒。", 0f, 0),
                new ForgeCard("追针", "主动词条", "在前方目标脚下降下一枚延迟落剑。", 0f, 0),
                new ForgeCard("霜降", "主动词条", "主动起手在周围叠一层寒冷。", 0f, 0),
                new ForgeCard("留火", "主动词条", "在起点留下 3 秒燃烧区。", 0f, 0),
                new ForgeCard("封箱", "主动词条", "战意满时施法，下一刀额外获得 16 深度。", 0f, 0),
                new ForgeCard("转盘", "主动词条", "施放后 2 秒内走动速度提高 45%。", 0f, 0),
                new ForgeCard("破浪", "主动词条", "清除附近普通弹丸，每枚回 3 战意。", 0f, 0),
                new ForgeCard("回手", "主动词条", "主动后下一次普攻附加一段 65% 伤害。", 0f, 0),
                new ForgeCard("空匣印", "主动词条", "战意不够时可花半颗心施放，至少保留半颗。", 0f, 0),
                new ForgeCard("脱手", "主动词条", "施法时发出两道交叉斜斩。", 0f, 0),
                new ForgeCard("剪线", "主动词条", "连斩自身到前方 5 米内的敌人，造成 75% 伤害。", 0f, 0),
                new ForgeCard("逆读", "主动词条", "施法后下一刀对流血目标必暴击。", 0f, 0),
                new ForgeCard("后手", "主动词条", "本次技能期间格挡成功时回复半颗心，每 6 秒一次。", 0f, 0),
                new ForgeCard("摊牌", "主动词条", "消耗额外 10 战意，下一击必定暴击。", 0f, 0),
                new ForgeCard("急就", "主动词条", "蓄力时间缩短 40%。", 0f, 0),
                new ForgeCard("换轨", "主动词条", "施法后立刻向前踏出 1.5 米。", 0f, 0),
                new ForgeCard("借壳", "主动词条", "在上次闪避起点额外释放一次 110% 冲击。", 0f, 0),
                new ForgeCard("押注", "主动词条", "起手范围内有三个敌人时返还 20 战意。", 0f, 0),
                new ForgeCard("走马", "主动词条", "施法后回复一格闪避，冷却 8 秒。", 0f, 0),
                new ForgeCard("替身符", "主动词条", "0.6 秒后前方影子挥出一道 140% 斩击。", 0f, 0),
                new ForgeCard("续命香", "主动词条", "施法后 3 秒内首次击杀回复半颗心。", 0f, 0),
                new ForgeCard("落雷符", "主动词条", "向最近敌人施加雷击。", 0f, 0),
                new ForgeCard("反冲", "主动词条", "施法后沿来路炸出两圈延迟冲击。", 0f, 0),
            },
            new [] {
                new ForgeCard("温存", "闪避词条", "双充能时起步距离增加 25%。", 0f, 0),
                new ForgeCard("滑步", "闪避词条", "闪避后获得 0.7 秒加速。", 0f, 0),
                new ForgeCard("扫尘", "闪避词条", "路径上的敌人减速 1.5 秒。", 0f, 0),
                new ForgeCard("起跳刃", "闪避词条", "起跳时留下一次 60% 圆斩。", 0f, 0),
                new ForgeCard("回炉", "闪避词条", "消耗最后一格时回 12 战意。", 0f, 0),
                new ForgeCard("擦火", "闪避词条", "穿过的敌人燃烧 4 秒。", 0f, 0),
                new ForgeCard("翻面", "闪避词条", "闪避后下一刀自动朝向最近敌人。", 0f, 0),
                new ForgeCard("甩尾", "闪避词条", "落地时甩出一次 65% 圆斩。", 0f, 0),
                new ForgeCard("藏锋", "闪避词条", "闪避使武器立即归鞘，下一击获得停手加成。", 0f, 0),
                new ForgeCard("盐霜", "闪避词条", "落地向附近目标施加一层寒冷。", 0f, 0),
                new ForgeCard("电刷", "闪避词条", "沿途向敌人附雷。", 0f, 0),
                new ForgeCard("藏兵", "闪避词条", "原地残影吸引普通敌人 1.5 秒。", 0f, 0),
                new ForgeCard("泼墨", "闪避词条", "沿途敌人流血。", 0f, 0),
                new ForgeCard("卷土", "闪避词条", "落地震碎周围敌人的护甲。", 0f, 0),
                new ForgeCard("截流", "闪避词条", "击碎移动路径上的弹幕。", 0f, 0),
                new ForgeCard("摆钟", "闪避词条", "连续两次反向闪避时，连线上斩出 120% 伤害。", 0f, 0),
                new ForgeCard("走马灯", "闪避词条", "0.7 秒后重复一次路径斩击。", 0f, 0),
                new ForgeCard("借势", "闪避词条", "每次闪避让主动剩余冷却减少 0.6 秒。", 0f, 0),
                new ForgeCard("短靴", "闪避词条", "距离缩短 20%，充能时间减少 25%。", 0f, 0),
                new ForgeCard("追风", "闪避词条", "从上一次闪避起点朝当前位置射出剑气。", 0f, 0),
                new ForgeCard("留一手", "闪避词条", "自动闪避仅可用第一格，自动发动回 8 战意。", 0f, 0),
                new ForgeCard("偷步", "闪避词条", "手动完美闪避额外获得 10 战意，冷却 7 秒。", 0f, 0),
                new ForgeCard("蹬人", "闪避词条", "落点推开近敌，撞墙破甲。", 0f, 0),
                new ForgeCard("踏浪印", "闪避词条", "每次闪避让下一击额外获得 8 深度。", 0f, 0),
                new ForgeCard("纸符", "闪避词条", "第二次闪避消耗 15 战意，获得半颗心护盾。", 0f, 0),
                new ForgeCard("拾火", "闪避词条", "穿过燃烧敌人后，下一击必暴击。", 0f, 0),
                new ForgeCard("裂隙", "闪避词条", "路径两端留下延迟爆炸。", 0f, 0),
                new ForgeCard("换气", "闪避词条", "闪避后首次普攻命中回复 12 战意。", 0f, 0),
            },
            new [] {
                new ForgeCard("三拍", "逻辑词条", "每第三次普攻额外提供 3 深度。", 0f, 0),
                new ForgeCard("量锋", "逻辑词条", "每 3 攻击力折算 1 深度。", 0f, 0),
                new ForgeCard("算准", "逻辑词条", "每 2% 暴击率增加 1 深度。", 0f, 0),
                new ForgeCard("借甲", "逻辑词条", "每 2 点防御积累提供 1 深度。", 0f, 0),
                new ForgeCard("破绽", "逻辑词条", "完美闪避或格挡后 2 秒内深度增加 12。", 0f, 0),
                new ForgeCard("近危", "逻辑词条", "低于或等于两颗心时增加 15 深度。", 0f, 0),
                new ForgeCard("围猎", "逻辑词条", "周围每个敌人增加 5 深度，最多 20。", 0f, 0),
                new ForgeCard("丈量", "逻辑词条", "每移动 1 米增加 2 深度，最多 16，每次普攻清空。", 0f, 0),
                new ForgeCard("余量", "逻辑词条", "每 5 战意提供 1 深度。", 0f, 0),
                new ForgeCard("危险感知", "逻辑词条", "预测来袭攻击并发出闪避信号。配合改写入口和事件调用。", 0f, 0),
                new ForgeCard("斩后", "逻辑词条", "普攻击杀发出主动信号。配合改写入口和事件调用。", 0f, 0),
                new ForgeCard("法术暴击", "逻辑词条", "法术附伤与核爆可按人物暴击率暴击。", 0f, 0),
                new ForgeCard("伤口计量", "逻辑词条", "最近敌人每层流血增加 5 深度。", 0f, 0),
                new ForgeCard("折返乘算", "逻辑词条", "命中三拍或五拍时总深度乘以拍数。", 0f, 0),
                new ForgeCard("蓄存", "逻辑词条", "未达到 100 深度时，存入乘算前深度的一半，最多 40。", 0f, 0),
                new ForgeCard("五拍", "逻辑词条", "每第五次普攻提供 5 深度，优先于三拍。", 0f, 0),
                new ForgeCard("改写入口", "逻辑词条", "信号和调用凑齐后替换对应手动入口，单独持有不停用按键。", 0f, 0),
                new ForgeCard("事件调用", "逻辑词条", "通过斩后或危险感知调用技能，成功率由本局词条数值与深度决定。", 0f, 0),
                new ForgeCard("并联", "逻辑词条", "恢复被改写的手动按键，手动与自动共用冷却。", 0f, 0),
                new ForgeCard("隔拍", "逻辑词条", "每第二次信号才尝试自动调用，成功率提高 20 个百分点。", 0f, 0),
                new ForgeCard("过载", "逻辑词条", "达到 35 深度的普攻额外附雷。", 0f, 0),
                new ForgeCard("冷却唤醒", "逻辑词条", "配改写入口，主动就绪且附近有敌人时尝试自动释放，失败等待完整冷却。", 0f, 0),
                new ForgeCard("倒带", "逻辑词条", "达到 60 深度的普攻命中后主动冷却减少 1 秒。", 0f, 0),
                new ForgeCard("无声警戒", "逻辑词条", "停攻 2 秒后下次自动闪避必过概率判定，仍需充能。", 0f, 0),
            },
        };
    }
    [Serializable]
    public sealed partial class ForgeBuild
    {
        public WeaveLoom Loom;
        public float MoonCharge;
        public int[] Traits = WeaveTraits.Empty();
        public bool Trait(int bar, int id)
        {
            if (Weave == null || (uint)bar > WeaveTraits.Weapon || id < 0) return false;
            int offset = WeaveTraits.Start(bar);
            return Traits[offset] == id || Traits[offset + 1] == id ||
                (bar == WeaveTraits.Weapon && Traits[offset + 2] == id);
        }
        public WeaveState Weave, WeaveArt, WeaveStep;
        public WeaveState Bar(int bar) => bar == 0 ? Weave : bar == 1 ? WeaveArt : bar == 2 ? WeaveStep : null;
        public RuleState Flow = new RuleState();
        public float ArtPeriod => Card(1).Rate * .78f * (Has(4, 6) ? .82f : 1) * (1 - .08f * (Level - 1));
        int BaseArtCost => Art == 2 || Art == 7 ? 0 : 14;
        int Discount(int cost) => Has(4, 2) ? Math.Max(0, cost - 6) : cost;
        public int ArtCost => Discount(BaseArtCost);
        internal bool UsedManualArt;
        // Only the opener is charged up front. A guard bills its follow-up on success.
        public int ArtOpeningCost(bool automatic)
        {
            var cards = WeaveArt?.Cards;
            int index = WeaveArt?.Cursor ?? 0;
            if (WeavePlan.OnCounter(cards, index)) return 0;
            if (Loom == null || cards == null) return GetArtCost(cards, index, automatic);
            if (!automatic && !UsedManualArt && Has(4, 0)) return 0;
            return cards[index].Move == WeaveMove.Native ? ArtCost : Discount(Loom.Price(cards, 1, index));
        }
        public bool BloodArt => Loom != null && WeaveArt != null &&
            WeaveArt.Cards[WeaveArt.Cursor].Move == WeaveMove.BloodMoon;

        // Number of half-hearts owed, or -1 if the move is unavailable. Keep HUD and simulation in sync.
        public int HalfHeartsDue(int price, float fury, float hp, bool automatic, bool blood, bool art)
        {
            if (blood && (automatic || hp <= .5f)) return -1;
            int hearts = blood ? 1 : 0;
            if (price == 0 || fury >= price || Loom?.Has(LoomPerk.Debt) == true && fury + 30 >= price) return hearts;
            if (automatic || !(Loom?.Has(LoomPerk.Sacrifice) == true || art && Has(4, 17))) return -1;
            return hp > (hearts + 1) * .5f ? hearts + 1 : -1;
        }
        public int GetArtCost(WeaveCard[] cards, int index, bool automatic = false)
        {
            // Total for the editor, including conditional follow-ups.
            bool free = !automatic && !UsedManualArt && Has(4, 0);
            if (cards == null || Loom == null)
                return free ? 0 : cards == null ? ArtCost : Discount(WeavePlan.Cost(cards, index, BaseArtCost));
            int opener = cards[index].Move == WeaveMove.Native ? BaseArtCost : Loom.Price(cards, 1, index);
            return Loom.Total(cards, 1, index, BaseArtCost) - opener + (free ? 0 : Discount(opener));
        }
        public int Weapon = 1, Art, Step = 5, Level = 1, StepLevel = 1, CallChance = 60, AutoChance = 70;
        public int[] Mods = { 0, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1 };
        public int[] Deals = Array.Empty<int>();
        public int Depth, Count, Storage;
        public float Recall, Echo, AnchorLife;
        public V Anchor, AfterImage;
        public bool Lab, Split = true, Sanctuary;
        public float Saved, GuardMeter;
        public static int Start(int g) => g == 3 ? 0 : g == 4 ? 3 : g == 5 ? 5 : 7;
        public static int Limit(int g, int floor, bool lab)
        {
            int max = g == 3 ? 3 : g == 6 ? 4 : 2;
            return lab ? max : Math.Min(max, 1 + floor / 5);
        }
        public int Index(int g) => g == 0 ? Weapon : g == 1 ? Art : Step;
        internal bool StarterWeapon => Loom?.IsStarter == true && (uint)Family < 5 && Weapon % 3 == 0;
        internal bool BasicGuard => Loom?.IsJourney == true && Art == 7;
        public ForgeCard Card(int g)
        {
            if (g == 0 && StarterWeapon) return ForgeCatalog.Starter(Family);
            if (g == 1 && BasicGuard) return ForgeCatalog.BasicGuard;
            if (g == 2 && Loom?.IsJourney == true && Step == 0) return ForgeCatalog.BasicDodge;
            return ForgeCatalog.Get(g, Index(g));
        }
        public int Family => Weapon / 3;
        public bool Has(int g, int i) => Array.IndexOf(Mods, i, Start(g), Limit(g, 20, true)) >= 0;
        bool AutoKit => Loom != null && Loom.Has(LoomPerk.Signal) && Loom.Has(LoomPerk.Call) && Loom.Has(LoomPerk.Auto);
        public bool DodgeAuto => AutoKit || Has(6, 16) && Has(6, 17) && Has(6, 9);
        public bool ArtAuto => Has(6, 16) && (Has(6, 21) || Has(6, 17) && Has(6, 10));
        public bool Parallel => AutoKit || Has(6, 18);
        public float Interval => Card(2).Rate * (1 - .08f * (Loom?.Rank(LoomPerk.Recovery) ?? 0)) * (Has(5, 18) ? .75f : 1) * (1 - .1f * (StepLevel - 1));
        public Skill Pose => poses[Family];
        static readonly Skill[] poses ={Skill.Magic,Skill.Twins,Skill.Greatsword,Skill.Hammer,Skill.Spear,
            Skill.Magic,Skill.Magic,Skill.Twins,Skill.Hammer,Skill.Spear,Skill.Spear,Skill.Greatsword,Skill.Twins,Skill.Spear,Skill.Spear,Skill.Magic};
        public ForgeBuild Copy()
        {
            var b = (ForgeBuild)MemberwiseClone();
            b.Loom = Loom?.Copy();
            b.Traits = (int[])Traits.Clone();
            b.Flow = Flow.Copy();
            b.Weave = Weave?.Copy();
            b.WeaveArt = WeaveArt?.Copy();
            b.WeaveStep = WeaveStep?.Copy();
            b.Mods = (int[])Mods.Clone(); b.Deals = (int[])Deals.Clone(); return b;
        }
        public bool Valid()
        {
            if (!WeaveTraits.Valid(Traits)) return false;
            if (Loom != null && (Weave == null || WeaveArt == null || WeaveStep == null || Loom.TraitError(Traits) != null)) return false;
            if (Weave == null && (WeaveArt != null || WeaveStep != null)) return false;
            for (int bar = 0; bar < 3; bar++)
                if (Bar(bar) != null && (Loom == null ? !WeavePlan.Valid(Bar(bar).Cards, bar, Art) : Loom.Error(Bar(bar).Cards, bar, Art) != null)) return false;
            if (Loom?.IsJourney == true && Loom.StockError(new[] { Weave.Cards, WeaveArt.Cards, WeaveStep.Cards }) != null)
                return false;
            if (Flow == null || !ForgeRule.ValidSet(Flow.Rules)) return false;
            if (Mods == null || Mods.Length != 11) return false;
            for (int g = 0; g < 3; g++) if (Index(g) < 0 || Index(g) >= ForgeCatalog.Count(g)) return false;
            for (int g = 3; g <= 6; g++) for (int j = 0; j < Limit(g, 20, true); j++)
                {
                    int n = Mods[Start(g) + j];
                    if (n < -1 || n >= ForgeCatalog.Count(g) || (!Lab && n >= 0 && (g != 3 || j != 0 || n > 7))) return false;
                    if (n >= 0 && Array.IndexOf(Mods, n, Start(g), j) >= 0) return false;
                }
            return true;
        }
        public int Slot(int g, int floor)
        {
            if (g < 3) return 0;
            for (int j = 0; j < Limit(g, floor, Lab); j++) if (Mods[Start(g) + j] < 0) return j;
            return -1;
        }
    }
}
