using System;

namespace RogueLike25D.Moonwell
{
    public static partial class WeaveTraits
    {
        // Indices are part of the loadout. Append new entries instead of reordering.
        internal static readonly ForgeCard[] Left = {
            new ForgeCard("三叠浪", "左键专属", "每第 3 次出手，朝前扇形发射三道剑气，每道造成 38% 攻击力伤害。", 0f, 0),
            new ForgeCard("疾拍", "左键专属", "每次出手叠加 8% 攻速，最多 4 层。停攻 1.5 秒清空。", 0f, 0),
            new ForgeCard("寻锋", "左键专属", "每第 2 次出手，0.2 秒后追斩最近的敌人，造成 65% 攻击力伤害。", 0f, 0),
            new ForgeCard("断章", "左键专属", "每第 4 次出手，斩杀身边剩余生命不高于 20% 的普通敌人，对残血首领另斩 160%。", 0f, 0),
            new ForgeCard("碎雨", "左键专属", "每次出手劈掉刀路上的一枚弹丸，成功时回复 4 战意。", 0f, 0),
            new ForgeCard("月缺", "左键专属", "停攻 1.5 秒后首次出手，在前方砸下月印，造成 90% 攻击力伤害。", 0f, 0),
            new ForgeCard("赶月", "左键专属", "每第 4 次出手，右键剩余冷却缩短 0.7 秒。", 0f, 0),
            new ForgeCard("绞盘", "左键专属", "每第 3 次出手将前方敌人向自己拉近，并使其破甲 20%，持续 2 秒。", 0f, 0),
            new ForgeCard("护尾", "左键专属", "每第 2 次出手，朝背后补一记 55% 攻击力的横切。", 0f, 0),
            new ForgeCard("冰线", "左键专属", "连续两次出手位置相隔至少 60 时，沿两点间补斩 40% 攻击力并附寒冷。", 0f, 0),
            new ForgeCard("慢半拍", "左键专属", "每第 3 次出手留下剑影，0.5 秒后从原地朝最新瞄准方向发出 85% 剑气。", 0f, 0),
            new ForgeCard("烛阵", "左键专属", "每第 5 次出手，在最近敌人脚下点燃持续 2 秒的火池。", 0f, 0),
            new ForgeCard("截势", "左键专属", "每第 2 次出手，打断身边正在蓄力的敌人，另造成 45% 攻击力伤害。", 0f, 0),
            new ForgeCard("燕归", "左键专属", "每第 3 次出手，闪避当前充能缩短 0.5 秒。", 0f, 0),
            new ForgeCard("分水", "左键专属", "每第 2 次出手向左右各斩一刀，造成 40% 攻击力伤害并附潮湿 2 秒。", 0f, 0),
            new ForgeCard("袖里雷", "左键专属", "每第 5 次出手，在身边释放雷环，造成 70% 攻击力伤害并引雷。", 0f, 0),
        };
        internal static readonly ForgeCard[] Weapons = {
            new ForgeCard("透骨钉", "武器专属", "直击穿透目标，刺向其身后的敌人，附加本击 35% 的伤害。", 0f, 0),
            new ForgeCard("跃银", "武器专属", "直击弹射至 120 范围内另一名敌人，造成该击 40% 伤害。", 0f, 0),
            new ForgeCard("双锋", "武器专属", "直击 0.15 秒后在同一目标身上补一刀，造成该击 28% 伤害。", 0f, 0),
            new ForgeCard("雷炼", "武器专属", "直击燃烧的敌人时将余火转为雷击，每剩 1 秒燃烧追加 12% 攻击力伤害。", 0f, 0),
            new ForgeCard("霜釉", "武器专属", "直击把潮湿转为冻结。转化成功时附加 45% 攻击力伤害。", 0f, 0),
            new ForgeCard("独斗", "武器专属", "目标周围 110 范围内没有其他敌人时，直击暴击率增加 25 个百分点。", 0f, 0),
            new ForgeCard("引雷针", "武器专属", "直击处于感电或麻痹的敌人必定暴击。", 0f, 0),
            new ForgeCard("月碎", "武器专属", "暴击溅射目标周围 65 范围内的其他敌人，造成该次直击 45% 伤害。", 0f, 0),
            new ForgeCard("破盾楔", "武器专属", "直击正面格挡时无视格挡减伤并解除格挡。", 0f, 0),
            new ForgeCard("缝影针", "武器专属", "直击背部钉住敌影，使其减速 1.5 秒并叠一层流血。", 0f, 0),
            new ForgeCard("追魂钟", "武器专属", "直击击杀时在原地敲响丧钟，0.3 秒后爆发 90% 攻击力伤害。", 0f, 0),
            new ForgeCard("赤晶", "武器专属", "目标每有一层流血，本次直击的暴击伤害增加 18 个百分点。", 0f, 0),
            new ForgeCard("错金", "武器专属", "每第 6 次直击必定暴击。三相剑的三段伤害合计一次。", 0f, 0),
            new ForgeCard("短烛", "武器专属", "直击受到眩晕的敌人会将其点燃 4 秒，并破甲 18%，持续 2 秒。", 0f, 0),
            new ForgeCard("换弦", "武器专属", "直击切换目标时在两者间拉出一道伤害为 35% 攻击力的弦，最长 180。", 0f, 0),
            new ForgeCard("雪崩", "武器专属", "直击冻结的敌人，向周围敌人扩散寒冷。每 0.8 秒一次。", 0f, 0),
            new ForgeCard("回锋", "武器专属", "每第 3 次直击追加本击 18% 的伤害。", 0f, 0),
            new ForgeCard("交刃", "武器专属", "0.65 秒内连续直击同一个目标，后续直击追加本击 8% 的伤害。", 0f, 0),
            new ForgeCard("余刃", "武器专属", "直击时，向目标附近 70 范围内的另一名敌人溅射本击 12% 的伤害。", 0f, 0),
            new ForgeCard("凿痕", "武器专属", "直击使目标破甲 8%，持续 1.5 秒。", 0f, 0),
            new ForgeCard("寸芒", "武器专属", "与目标距离至少 68 时，直击追加本击 10% 的伤害。", 0f, 0),
        };
    }

    public sealed partial class BladeSession
    {
        sealed partial class ForgeFighter
        {
            int bladeLast = -999, rhythm, directHits, snowReady;
            V bladeFrom;
            Enemy lastThread;
            bool LeftTrait(int id) => b.Trait(0, id);
            bool EdgeTrait(int id) => b.Trait(3, id);
            float BladeRate() => LeftTrait(1) && T - bladeLast < 90 ? 1 + .08f * rhythm : 1;

            // Strike runs only after the wind-up finishes. A cancelled swing,
            // a triple copy and a chained payload must never add extra beats.
            void BladeBeat(V origin, V dir)
            {
                int n = b.Weave.Serial;
                bool reset = T - bladeLast >= 90;
                rhythm = !LeftTrait(1) ? 0 : reset ? 1 : Math.Min(4, rhythm + 1);
                float attack = Atk;
                V side = Side(dir);
                if (n % 3 == 0)
                {
                    if (LeftTrait(0))
                        for (int i = -1; i <= 1; i++) Wave(origin, (dir + side * (.48f * i)).Unit, attack * .38f);
                    if (LeftTrait(7))
                    {
                        var end = Court.Move(origin, dir * 150, 4, false);
                        Show("hook", origin, end);
                        foreach (var e in Foes) if (On(e, origin, end, 23))
                        {
                            Fx.Shred(e, 2, .2f);
                            Push(e, (origin - e.Pos).Unit * Math.Min(50, Math.Max(0, (origin - e.Pos).Length - 25)));
                        }
                    }
                    if (LeftTrait(10))
                    {
                        Show("star", origin, default, 28);
                        Later(30, () => Wave(origin, Aim, attack * .85f));
                    }
                    if (LeftTrait(13) && f.Dodges < 2) f.Cd[4] = Math.Max(0, f.Cd[4] - .5f);
                }
                if (n % 2 == 0)
                {
                    if (LeftTrait(2))
                        Later(12, () =>
                        {
                            var victim = Closest(P, 170);
                            if (victim == null) return;
                            Show("cut", P, victim.Pos); Hit(victim, attack * .65f);
                        });
                    if (LeftTrait(8))
                    {
                        var rear = Court.Move(origin, dir * -53, 4, false);
                        Ray(Court.Move(rear, side * 55, 4, false), Court.Move(rear, side * -55, 4, false), 25, attack * .55f);
                    }
                    if (LeftTrait(12))
                        foreach (var e in Foes) if (e.Windup > 0 && Near(e, origin, 102))
                        {
                            Show("cut", origin, e.Pos); Fx.Interrupt(e, .28f); Hit(e, attack * .45f);
                        }
                    if (LeftTrait(14))
                        for (int i = -1; i <= 1; i += 2)
                            Ray(origin, Court.Move(origin, side * (i * 105), 4, false), 13, attack * .4f, e => e.Wet = Math.Max(e.Wet, 2));
                }
                if (n % 4 == 0)
                {
                    if (LeftTrait(3))
                        foreach (var e in Foes) if (Near(e, origin, 110) && e.Hp <= e.HpMax * .2f)
                        {
                            Show("cut", origin, e.Pos); Hit(e, e.Boss ? attack * 1.6f : e.Hp);
                        }
                    if (LeftTrait(6)) f.Cd[1] = Math.Max(0, f.Cd[1] - .7f);
                }
                if (n % 5 == 0)
                {
                    if (LeftTrait(11))
                    {
                        var target = Closest(origin, 220);
                        if (target != null) Pool(target.Pos, 2, true);
                    }
                    if (LeftTrait(15)) Blast(origin, 125, attack * .7f, Bolt);
                }
                if (LeftTrait(4) && ClearShots(origin, Court.Move(origin, dir * 106, 4, false), 18, 1) == 1) Gain(4);
                if (LeftTrait(5) && reset) Delay(Court.Move(origin, dir * 76, 4, false), 16, 61, attack * .9f);
                if (LeftTrait(9) && bladeLast >= 0 && (origin - bladeFrom).Length >= 60 && Court.Clear(bladeFrom, origin))
                    Ray(bladeFrom, origin, 15, attack * .4f, Cold);
                bladeLast = T; bladeFrom = origin;
            }

            int returnHits, twinTick;
            Enemy twinTarget;

            void InfuseBlade(Enemy e, bool back)
            {
                if (EdgeTrait(19)) Fx.Shred(e, 1.5f, .08f);
                if (EdgeTrait(9) && back)
                {
                    e.Slow = Math.Max(1.5f, e.Slow);
                    Bleed(e);
                }
                if (EdgeTrait(3) && e.Burn > 0)
                {
                    float heatLeft = e.Burn;
                    e.Burn = 0;
                    Bolt(e);
                    Hit(e, Atk * heatLeft * .12f);
                }
                if (e.Hp <= 0) return;
                if (EdgeTrait(4) && e.Wet > 0 && e.Frozen <= 0)
                {
                    Cold(e);
                    e.Wet = 0;
                    if (e.Frozen > 0) Hit(e, Atk * .45f);
                }
                if (EdgeTrait(13) && e.Stun > 0 && e.Hp > 0)
                {
                    Burn(e);
                    Fx.Shred(e, 2, .18f);
                }
            }

            // Run once per direct hit, not once per blade of a split weapon.
            // All secondary hits are terminal: they cannot bounce or multiply again.
            void BladeAfterHit(Enemy target, float amount, bool critical)
            {
                V point = target.Pos;
                // Aggregate starter procs once, even on a split hit or a mixed loadout.
                float extra = 0;
                returnHits = EdgeTrait(16) ? returnHits + 1 : 0;
                if (returnHits == 3) { extra += .18f; returnHits = 0; }
                if (EdgeTrait(17))
                {
                    if (twinTarget == target && T - twinTick <= 39) extra += .08f;
                    twinTarget = target;
                    twinTick = T;
                }
                else twinTarget = null;
                if (EdgeTrait(20) && (point - P).Length >= 68) extra += .10f;
                if (extra > 0 && target.Hp > 0) Hit(target, amount * extra);
                if (EdgeTrait(0))
                {
                    V forward = (point - P).Unit;
                    if (forward.Length < .01f) forward = Aim;
                    V end = Court.Move(point, forward * 126, 4, false);
                    Show("cut", point, end);
                    foreach (var e in Foes)
                        if (e != target && (e.Pos - point).Dot(forward) > 0 && On(e, point, end, 10))
                            Hit(e, amount * .35f);
                }
                if (EdgeTrait(1))
                {
                    var next = Closest(point, 120, target);
                    if (next != null) { Show("cut", point, next.Pos); Hit(next, amount * .4f); }
                }
                if (EdgeTrait(2) && target.Hp > 0)
                    Later(9, () =>
                    {
                        if (target.Hp <= 0) return;
                        Show("cut", target.Pos - new V(14, 16), target.Pos + new V(14, 16));
                        Hit(target, amount * .28f);
                    });
                if (EdgeTrait(18))
                {
                    var next = Closest(point, 70, target);
                    if (next != null) { Show("cut", point, next.Pos); Hit(next, amount * .12f); }
                }
                if (EdgeTrait(7) && critical)
                {
                    Show("quake", point, default, 65);
                    foreach (var e in Foes) if (e != target && Near(e, point, 65)) Hit(e, amount * .45f);
                }
                if (EdgeTrait(10) && target.Hp <= 0) Delay(point, 18, 71, Atk * .9f);
                if (EdgeTrait(14))
                {
                    if (lastThread != null && lastThread != target && Near(lastThread, point, 180))
                        Ray(lastThread.Pos, point, 10, Atk * .35f);
                    lastThread = target;
                }
                else lastThread = null;
                if (EdgeTrait(15) && target.Frozen > 0 && T >= snowReady)
                {
                    snowReady = T + 48;
                    Show("weaveFrost", point, default, 82);
                    foreach (var e in Foes) if (e != target && Near(e, point, 82)) Cold(e);
                }
            }
        }
    }
}
