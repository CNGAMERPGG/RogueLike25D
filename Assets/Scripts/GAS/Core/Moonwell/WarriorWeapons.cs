using System.Collections.Generic;

namespace RogueLike25D.Moonwell
{
    internal static class WarriorWeapons
    {
        internal static void Register(List<SkillDefinition> entries)
        {
            entries.Add(new SkillDefinition(Skill.Greatsword, new SpinWeapon(2, .49f, 129, 1.42f, true), "玄潮大剑",
                "宽斩。右键旋转两圈，每圈触发近战特效，可缓慢移动。", 4.5f, DraftRule.Weapon, true, "斜劈 → 回旋横斩",
                new WeaponProfile("双手剑", .64f, 1.66f, 70, 1.19f, new ComboTiming(38, 12, 4, 4), Motion.Cleave),
                new WeaponProfile("双手剑", .74f, 2.02f, 76, 1.65f, new ComboTiming(45, 18, 5, 5, 38), Motion.Sweep)));
            entries.Add(new SkillDefinition(Skill.Twins, new SpinWeapon(3, .33f, 114, .9f, false, .32f), "潮月双刃",
                "快速交替连斩。右键放出三圈环刃，可自由移动。", 4, DraftRule.Weapon, true, "左斩 → 右斩 → 快切 → 十字斩",
                new WeaponProfile("双剑", .23f, .57f, 48, .82f, new ComboTiming(14, 2, 2, 1)),
                new WeaponProfile("双剑", .21f, .55f, 49, .88f, new ComboTiming(13, 3, 2, 1, 14), Motion.Reverse),
                new WeaponProfile("双剑", .19f, .51f, 52, .66f, new ComboTiming(11, 3, 2, 1, 27)),
                new WeaponProfile("双剑", .32f, .87f, 55, 1.04f, new ComboTiming(19, 6, 3, 2, 38), Motion.Cross)));
            entries.Add(new SkillDefinition(Skill.Magic, new MagicSword(), "鸣雷魔剑",
                "挥砍积累额外战意。右键突刺放电吸血，满战意沿剑路扩散。", 4.8f, DraftRule.Weapon, true, "横斩 → 反挑 → 雷刺",
                new WeaponProfile("单手剑", .42f, 1.03f, 58, .98f, new ComboTiming(25, 6, 3, 2)),
                new WeaponProfile("单手剑", .39f, .97f, 60, .91f, new ComboTiming(23, 6, 3, 2, 25), Motion.Reverse),
                new WeaponProfile("单手剑", .52f, 1.38f, 73, 0, new ComboTiming(31, 10, 4, 2, 48), Motion.Thrust)));
            entries.Add(new SkillDefinition(Skill.Hammer, new HammerWeapon(), "祈潮战锤",
                "重击。右键消耗战意震退敌人，撞墙破甲。命中蓄力敌人时恢复生命。", 5, DraftRule.Weapon, true, "横抡 → 震地",
                new WeaponProfile("大锤", .69f, 1.88f, 60, .78f, new ComboTiming(41, 15, 5, 5)),
                new WeaponProfile("大锤", .81f, 2.42f, 64, .88f, new ComboTiming(49, 22, 5, 6, 41), Motion.Slam)));
            entries.Add(new SkillDefinition(Skill.Spear, new SpearWeapon(), "流星长枪",
                "长柄直刺。右键贯穿前排，推退并破甲。满战意时刺得更远。", 4.4f, DraftRule.Weapon, true, "直刺 → 探枪 → 扫腿",
                new WeaponProfile("长柄", .45f, 1.16f, 84, 0, new ComboTiming(27, 7, 3, 2), Motion.Thrust),
                new WeaponProfile("长柄", .43f, 1.18f, 91, 0, new ComboTiming(26, 6, 3, 2, 27), Motion.Thrust),
                new WeaponProfile("长柄", .56f, 1.42f, 72, 1.39f, new ComboTiming(34, 11, 4, 3, 53), Motion.Sweep)));
        }
    }
}
