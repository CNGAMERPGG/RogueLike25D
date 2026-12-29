using System;

namespace RogueLike25D.Moonwell
{
    public static partial class WeaveTraits
    {
        internal static readonly ForgeCard[] Right =
        {
            new ForgeCard("蓄月", "右键", "手动施法后按住右键蓄气，松手或满 1 秒追加扩散剑气，威力 30% 至 160%。", 0f, 0),
            new ForgeCard("流星雨", "右键", "手动施法后持续按住，随瞄准每 0.2 秒射一道 24% 穿透光刃，最多六道。", 0f, 0),
            new ForgeCard("破阵还时", "右键", "起手时近身每有一名敌人返还 10% 本次冷却，最多 30%。", 0f, 0),
            new ForgeCard("月轮", "右键", "右键编织动作（武器攻击除外）范围 +30%，装备原技起手额外冰环。", 0f, 0),
            new ForgeCard("雷核过载", "右键", "付费后若仍有 20 战意，额外消耗 20，在前方引发 165% 雷爆。", 0f, 0),
            new ForgeCard("猎首", "右键", "锁定附近血量比例最低的敌人，0.35 秒后追斩，目标每损失 10% 生命增伤 12%，基础伤害 100%。", 0f, 0),
            new ForgeCard("聚潮", "右键", "在前方布下漩涡，0.6 秒内连续三次牵引附近敌人。", 0f, 0),
            new ForgeCard("穿云", "右键", "向附近最远敌人放出电索，沿线目标受到 55% 伤害并附雷。", 0f, 0),
            new ForgeCard("裂空镜", "右键", "施法后 1 秒内最多拦截三枚近身弹丸，每枚反射一道 65% 剑气。", 0f, 0),
            new ForgeCard("落井", "右键", "周围已冻结、麻痹或眩晕的敌人受到 105% 额外伤害，并暴露弱点 2 秒。", 0f, 0),
            new ForgeCard("金钟", "右键", "护盾尚在时，刷新其持续时间至至少 5 秒，并按每半颗护盾释放一次 35% 冲击。", 0f, 0),
            new ForgeCard("两仪", "右键", "施法时向前挥出 70% 横刃，奇数次施加流血，偶数次施加寒冷。", 0f, 0),
            new ForgeCard("返潮", "右键", "起手留下泉眼，0.8 秒后仍在附近可恢复本次实付战意的一半。", 0f, 0),
            new ForgeCard("蚀甲", "右键", "前方布下裂痕，0.5 秒后造成 65% 伤害，对已破甲的目标额外造成 85% 伤害。", 0f, 0),
            new ForgeCard("三星拱", "右键", "每第三次主动向前发出三道扇形剑气，每道造成 75% 伤害。", 0f, 0),
            new ForgeCard("步火", "右键", "闪避后 1 秒内施法，沿上次闪避轨迹引爆一道 110% 火焰斩。", 0f, 0)
        };

        internal static readonly ForgeCard[] Steps =
        {
            new ForgeCard("镜返", "空格", "起点留下 1.2 秒残影，0.35 秒后残影朝落点射出 70% 剑气。", 0f, 0),
            new ForgeCard("锯线", "空格", "沿闪避路径每 0.25 秒切割一次，共三次，每次造成 25% 伤害。", 0f, 0),
            new ForgeCard("燕双飞", "空格", "闪避 0.15 秒后沿原方向再突进半程，追加 55% 路径斩，不额外消耗充能。", 0f, 0),
            new ForgeCard("月下回身", "空格", "完美闪避时向最近敌人发射 135% 反击剑气。", 0f, 0),
            new ForgeCard("穿阵", "空格", "穿过至少两名敌人，当前闪避充能倒计时缩短 0.8 秒。", 0f, 0),
            new ForgeCard("霜足", "空格", "在起点留下冰印，0.45 秒后施加寒冷，冻结已寒冷、潮湿或流血的敌人。", 0f, 0),
            new ForgeCard("孤月", "空格", "落点附近恰有一个敌人时，对其造成 90% 伤害并暴露弱点 1.5 秒。", 0f, 0),
            new ForgeCard("星火盾", "空格", "完美闪避时获得半心护盾，每 6 秒最多触发一次。", 0f, 0),
            new ForgeCard("折扇", "空格", "朝闪避路径两侧各挥出一道 50% 横刃，并击退两侧的敌人。", 0f, 0),
            new ForgeCard("沾露", "空格", "沿路敌人潮湿 3 秒，落地后可用雷击感电或用寒冷冻结。", 0f, 0),
            new ForgeCard("绞伤", "空格", "穿过流血敌人时，每层流血追加 30% 攻击力伤害，最多结算三层。", 0f, 0),
            new ForgeCard("诱爆", "空格", "起点布下诱饵，1 秒后爆炸，命中越多伤害越高，最高 120%。", 0f, 0),
            new ForgeCard("拨月", "空格", "完美闪避时返还 25% 主动剩余冷却，并使下一刀额外获得 12 深度。", 0f, 0),
            new ForgeCard("定风", "空格", "闪避穿过正在蓄力的敌人时打断其蓄力并造成 65% 伤害，首领仅削韧。", 0f, 0),
            new ForgeCard("顺风", "空格", "1.5 秒内连续同向闪避，朝前劈出一道 95% 扩散剑气。", 0f, 0),
            new ForgeCard("引雷步", "空格", "在起点和落点各留雷印，0.5 秒后两端各向最近敌人放电一次。", 0f, 0)
        };
    }

    public sealed partial class BladeSession
    {
        sealed partial class ForgeFighter
        {
            int heldAt, mirrorUntil, mirrorLeft, alternatingCuts, thirdArt;
            bool moonHeld, streamHeld;
            int stepTriggers, stepShieldReady;

            // Additional attacks use direct damage, so they never re-enter a weave.
            // Held traits use their own clock and never overwrite native charge state.
            void SkillTraitTick(Command cmd)
            {
                if (moonHeld || streamHeld)
                {
                    int age = T - heldAt;
                    bool holding = (cmd.Buttons & Press.Weapon) != 0;
                    if (f.Stagger > 0 || (cmd.Buttons & Press.Dodge) != 0)
                        moonHeld = streamHeld = false;
                    if (moonHeld && (!holding || age >= 60))
                    {
                        Wave(P, Aim, Atk * (.30f + 1.30f * Math.Min(1, age / 60f)), true);
                        moonHeld = false;
                    }
                    if (moonHeld && age % 12 == 0) Show("star", P, default, 15 + age * .7f);
                    if (streamHeld && holding && age % 12 == 0)
                        Ray(P, Court.Move(P, Aim * 232, 4, false), 12, Atk * .24f);
                    if (!holding || age >= 72) streamHeld = false;
                }
                b.MoonCharge = moonHeld ? Math.Min(1, (T - heldAt + 1) / 60f) : 0;
                if (mirrorLeft > 0 && T <= mirrorUntil)
                {
                    int caught = ClearShots(P, P, 75, mirrorLeft);
                    mirrorLeft -= caught;
                    for (int i = 0; i < caught; i++)
                    {
                        var target = Closest(P, 260);
                        Wave(P, target == null ? Aim : (target.Pos - P).Unit, Atk * .65f);
                    }
                }
            }

            void RightTraits(bool automatic, bool native, V p, V dir, int paid)
            {
                bool Has(int id) => b.Trait(1, id);
                if (!automatic)
                {
                    heldAt = T;
                    moonHeld = Has(0);
                    b.MoonCharge = moonHeld ? 1f / 60 : 0;
                    streamHeld = Has(1);
                }
                if (Has(2)) f.Cd[1] *= 1 - .10f * Math.Min(3, CountNear(125));
                if (Has(3) && native)
                {
                    Show("weaveFrost", p, p + dir, 120);
                    foreach (var enemy in Foes) if (Near(enemy, p, 120)) Cold(enemy);
                }
                var center = Court.Move(p, dir * 101, 4, false);
                if (Has(4) && f.Fury >= 20)
                {
                    f.Fury -= 20;
                    Blast(center, 83, Atk * 1.65f, Bolt);
                }
                if (Has(5))
                {
                    Enemy weak = null;
                    foreach (var e in Foes)
                        if (Near(e, p, 225) && (weak == null || e.Hp / e.HpMax < weak.Hp / weak.HpMax)) weak = e;
                    if (weak != null)
                    {
                        Show("star", weak.Pos, default, 33);
                        Later(21, () =>
                        {
                            if (weak.Hp <= 0) return;
                            Show("cut", weak.Pos - dir * 38, weak.Pos + dir * 38);
                            Hit(weak, Atk * (1 + 1.2f * (1 - weak.Hp / weak.HpMax)));
                        });
                    }
                }
                if (Has(6))
                {
                    for (int i = 1; i <= 3; i++)
                        Later(i * 12, () => Blast(center, 105, Atk * .18f, e =>
                        {
                            var delta = center - e.Pos;
                            Push(e, delta.Unit * Math.Min(33, delta.Length));
                        }));
                }
                if (Has(7))
                {
                    Enemy far = null; float length = 0;
                    foreach (var e in Foes)
                    {
                        float d = (e.Pos - p).Length;
                        if (d > length && Near(e, p, 240)) { length = d; far = e; }
                    }
                    if (far != null) Ray(p, far.Pos, 13, Atk * .55f, Bolt);
                }
                if (Has(8)) { mirrorUntil = T + 60; mirrorLeft = 3; }
                if (Has(9))
                    foreach (var e in Foes)
                        if ((e.Stun > 0 || e.Frozen > 0 || e.Paralyzed > 0) && Near(e, p, 139))
                        {
                            Show("quake", e.Pos, default, 33);
                            Hit(e, Atk * 1.05f);
                            e.Vulnerable = Math.Max(e.Vulnerable, 2);
                        }
                if (Has(10) && f.Shield > 0)
                {
                    f.ShieldTime = Math.Max(f.ShieldTime, 5);
                    for (int i = 0; i < (int)(f.Shield * 2); i++)
                        Later(i * 9 + 1, () => Blast(P, 91, Atk * .35f));
                }
                if (Has(11))
                {
                    bool firstCut = ++alternatingCuts % 2 == 1;
                    V end = Court.Move(p, dir * 89, 4, false);
                    Ray(p, end, 46, Atk * .70f, e => { if (firstCut) Bleed(e); else Cold(e); });
                }
                if (Has(12) && paid > 0)
                {
                    Show("star", p, default, 71);
                    Later(48, () => { if ((P - p).Length <= 71) { Gain(paid * .5f); Show("recover", p); } });
                }
                if (Has(13))
                {
                    Show("star", center, default, 85);
                    Later(30, () => Blast(center, 85, Atk * .65f, e => { if (e.Shred > 0) Hit(e, Atk * .85f); }));
                }
                if (Has(14) && ++thirdArt % 3 == 0)
                    for (int i = -1; i <= 1; i++) Wave(p, (dir + Side(dir) * (.56f * i)).Unit, Atk * .75f);
                if (Has(15) && T - lastStep <= 60) Ray(landing, p, 26, Atk * 1.10f, Burn);
            }

            void StepTraits(V p, V z, bool perfectNow)
            {
                bool Has(int id) => b.Trait(2, id);
                V path = z - p;
                V dir = path.Length > 1 ? path.Unit : Aim;
                if (Has(0))
                {
                    Decoy(p, Math.Max(1.2f, b.Echo));
                    Later(21, () => Wave(p, dir, Atk * .70f));
                }
                if (Has(1)) for (int i = 1; i <= 3; i++) Later(i * 15, () => Ray(p, z, 18, Atk * .25f));
                if (Has(2))
                {
                    int dashTick = T;
                    Later(9, () =>
                    {
                        if (lastStep != dashTick || f.Stagger > 0 || D == 3 && b.Recall <= 0) return;
                        var start = P;
                        Move(path * .5f);
                        Ray(start, P, 20, Atk * .55f);
                    });
                }
                if (Has(4) || Has(9) || Has(10) || Has(13))
                {
                    int crossed = 0;
                    foreach (var e in Foes)
                    {
                        if (!On(e, p, z, 18)) continue;
                        crossed++;
                        if (Has(9)) e.Wet = Math.Max(3, e.Wet);
                        if (Has(10) && e.Stacks > 0) Hit(e, Atk * .30f * Math.Min(3, e.Stacks));
                        if (Has(13) && e.Windup > 0 && e.Hp > 0)
                        {
                            Fx.Interrupt(e, .41f);
                            Hit(e, Atk * .65f);
                        }
                    }
                    if (Has(4) && crossed >= 2) f.Cd[4] = Math.Max(0, f.Cd[4] - .8f);
                }
                if (Has(5))
                {
                    Show("star", p, default, 83);
                    Later(27, () =>
                    {
                        Show("weaveFrost", p, p + dir, 83);
                        foreach (var e in Foes) if (Near(e, p, 83)) Cold(e);
                    });
                }
                if (Has(6) && CountNear(102) == 1)
                {
                    foreach (var e in Foes) if (Near(e, z, 102))
                    {
                        Hit(e, Atk * .90f);
                        e.Vulnerable = Math.Max(e.Vulnerable, 1.5f);
                        Show("cut", z, e.Pos);
                        break;
                    }
                }
                if (Has(8))
                {
                    V mid = p + path * .5f;
                    // One segment crossing the dash avoids hitting center targets twice.
                    V side = Side(dir) * 80;
                    Ray(Court.Move(mid, side, 4, false), Court.Move(mid, side * -1, 4, false),
                        20, Atk * .50f, e => Push(e, (e.Pos - mid).Unit * 31));
                }
                if (Has(11))
                {
                    Decoy(p, Math.Max(1, b.Echo));
                    Later(60, () =>
                    {
                        int count = 0;
                        foreach (var e in Foes) if (Near(e, p, 95)) count++;
                        Blast(p, 95, Atk * Math.Min(1.2f, .4f + .2f * count));
                    });
                }
                if (Has(14) && T - lastStep <= 90 && previousStep.Dot(dir) > .8f) Wave(z, dir, Atk * .95f, true);
                if (Has(15))
                {
                    void Discharge(V origin)
                    {
                        var target = Closest(origin, 135);
                        if (target == null) return;
                        Show("cut", origin, target.Pos);
                        Bolt(target);
                    }
                    Later(30, () => { Discharge(p); Discharge(z); });
                }
                // A single dodge can dodge multiple projectiles and also trigger
                // an immediate danger cue. Snapshot traits once, then consume once.
                stepTriggers = (Has(3) ? 1 : 0) | (Has(7) ? 2 : 0) | (Has(12) ? 4 : 0);
                if (perfectNow) ConfirmStepTraits();
            }

            void ConfirmStepTraits()
            {
                int triggers = stepTriggers;
                stepTriggers = 0;
                if ((triggers & 1) != 0)
                {
                    var target = Closest(P, 270);
                    Wave(P, target == null ? Aim : (target.Pos - P).Unit, Atk * 1.35f);
                }
                if ((triggers & 2) != 0 && T >= stepShieldReady)
                {
                    Shield();
                    stepShieldReady = T + 360;
                }
                if ((triggers & 4) != 0)
                {
                    f.Cd[1] *= .75f;
                    nextDepth += 12;
                }
            }
        }
    }
}
