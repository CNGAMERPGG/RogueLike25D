using System.Collections.Generic;

namespace RogueLike25D.Moonwell
{
    internal static class WarriorSkills
    {
        internal static void Register(List<SkillDefinition> entries)
        {
            entries.Add(new SkillDefinition(Skill.Surge, SkillKind.Active, "破潮突",
                "突进并推走首敌。撞墙破甲，撞敌则双方击飞。升级延长破甲。", 4, DraftRule.Standard));
            entries.Add(new SkillDefinition(Skill.Parry, SkillKind.Active, "回浪势",
                "架刀 0.85 秒。格挡成功立即刷新冷却，1.45 秒内再按穿身反击。落空短斩。升级提高反击伤害。", 5, DraftRule.Standard));
            entries.Add(new SkillDefinition(Skill.Thunder, SkillKind.Active, "雷衣",
                "6 秒近战附雷，已有雷属性时向两侧放电。升级提高雷伤。", 10, DraftRule.Standard));
            entries.Add(new SkillDefinition(Skill.Waves, SkillKind.Active, "剑气纵横",
                "6 秒内近战发射固定宽度的剑气，继承附魔。旋斩向四方发射。升级提高伤害，略微加宽。", 10, DraftRule.Scaling()));
            entries.Add(new SkillDefinition(Skill.Hunt, SkillKind.Active, "追血令",
                "首击划伤，攻击流血目标必暴击，包括剑气。升级延长持续时间。", 11, DraftRule.Scaling(7)));
            entries.Add(new SkillDefinition(Skill.Hook, SkillKind.Active, "钩月",
                "钩回首敌。碰墙或首领改为自身拉近，落地横扫。升级提高横扫伤害。", 5, DraftRule.Standard));
            entries.Add(new SkillDefinition(Skill.Draw, SkillKind.Active, "断潮拔刀",
                "按住蓄力，松开穿身拔刀。斩中蓄力敌人追加回斩。升级提高伤害。", 4, DraftRule.Standard));
            entries.Add(new SkillDefinition(Skill.Quake, SkillKind.Active, "碎甲踏",
                "震地破甲，留下裂缝。敌人被推拉经过时引爆击飞。升级提高破甲。", 6, DraftRule.Standard));
            entries.Add(new SkillDefinition(Skill.Scale, SkillKind.Active, "逆鳞",
                "积攒 55% 减伤，满半心抵扣并蓄力。再按或 3 秒后附加到劈斩。升级提高上限。", 8, DraftRule.Scaling()));
            entries.Add(new SkillDefinition(Skill.Shadow, SkillKind.Active, "换影斩",
                "切至目标背后斩击，再按返回影子并沿途回斩。升级提高回斩伤害。", 6, DraftRule.Scaling()));
            entries.Add(new SkillDefinition(Skill.Wake, SkillKind.Passive, "裂潮步",
                "闪避和突进留下延迟爆开的水痕，同批不重复命中。升级提高伤害。", 0, DraftRule.Standard));
            entries.Add(new SkillDefinition(Skill.Triple, SkillKind.Passive, "三叠浪",
                "前三击加速，连续三击同一目标使其流血。完美闪避重置加速。升级提高流血伤害。", 0, DraftRule.Standard));
            entries.Add(new SkillDefinition(Skill.Delay, SkillKind.Passive, "迟伤诀",
                "半心伤害延后 3 秒结算，完美格挡或闪避可消除。升级延长宽限并提高消除量。", 0, DraftRule.Standard));
            entries.Add(new SkillDefinition(Skill.Bleed, SkillKind.Passive, "开刃",
                "近战命中造成流血，叠至 3 层后刷新。升级提高每层伤害。", 0, DraftRule.Standard));
            entries.Add(new SkillDefinition(Skill.Lightning, SkillKind.Passive, "鸣雷附刃",
                "近战附雷。对流血目标触发感电，打断普通敌人并跳电。升级提高雷伤。", 0, DraftRule.Standard.WithDelay(Skill.Hunt, 7)));
            entries.Add(new SkillDefinition(Skill.Back, SkillKind.Passive, "背月",
                "背击留下破绽，下次正面命中消耗破绽并追加重击。升级提高重击伤害。", 0, DraftRule.Scaling()));
            entries.Add(new SkillDefinition(Skill.Riposte, SkillKind.Passive, "锋回",
                "完美格挡或闪避后，下一次近战追加一次背击。升级提高追击伤害。", 0, DraftRule.Scaling()));
            entries.Add(new SkillDefinition(Skill.Barrier, SkillKind.Passive, "叩关",
                "推拉或积累首领破势时获得护盾，碰撞翻倍。同次只触发一次。升级提高盾量或持续时间。", 0, DraftRule.Standard));
            entries.Add(new SkillDefinition(Skill.Resolve, SkillKind.Passive, "战意不息",
                "满战意释放武器技能后，保留部分战意。升级提高保留量。", 0, DraftRule.Standard));
            entries.Add(new SkillDefinition(Skill.Edge, SkillKind.Passive, "寸劲",
                "刀锋外缘削甲，贴身命中则额外积累战意。升级提高削甲。", 0, DraftRule.Standard));
            entries.Add(new SkillDefinition(Skill.MoonDraw, SkillKind.Active, "拔刀斩",
                "按住蓄力，松开向前放出逐渐展开的斩波。蓄力提高射程、范围和伤害。升级提高伤害。", 5.5f, DraftRule.Standard));
            entries.Add(new SkillDefinition(Skill.Frost, SkillKind.Active, "凝霜环",
                "震碎身边飞弹，冻结附近敌人。升级提高伤害和控制时间。", 8, DraftRule.Midgame, starter: false));
            entries.Add(new SkillDefinition(Skill.Starfall, SkillKind.Active, "落星印",
                "向前刻下星印，短暂延迟后爆炸。升级提高爆炸伤害。", 6, DraftRule.Midgame, starter: false));
            entries.Add(new SkillDefinition(Skill.Rally, SkillKind.Active, "振军",
                "获得半颗护盾心，5 秒内加快普攻。升级提高攻速加成。", 11, DraftRule.Midgame, starter: false));
            entries.Add(new SkillDefinition(Skill.Siphon, SkillKind.Passive, "饮露",
                "每四次近战命中积累回复，满 100 回复半颗心。升级提高积累。", 0, DraftRule.Midgame, starter: false));
            entries.Add(new SkillDefinition(Skill.Ambush, SkillKind.Passive, "先手",
                "近战攻击高于 75% 生命的敌人时伤害提高。升级提高增伤。", 0, DraftRule.Midgame, starter: false));
            entries.Add(new SkillDefinition(Skill.Reverb, SkillKind.Passive, "震荡",
                "近战命中溅射周围其他敌人。升级提高溅射伤害。", 0, DraftRule.Midgame, starter: false));
        }
    }
}
