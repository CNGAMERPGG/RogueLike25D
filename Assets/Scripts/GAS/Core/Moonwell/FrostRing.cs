namespace RogueLike25D.Moonwell
{
    // All skill-specific tuning lives here. The session still owns cancellation and cooldown.
    public static class FrostRing
    {
        public const float Radius = 135;
        public static readonly SkillDefinition Definition = new SkillDefinition(
            Skill.Frost, "凝霜环", "震碎身边飞弹，冻结附近敌人。升级提高伤害和控制时间。",
            8, DraftRule.Midgame, Cast);

        public static void Cast(SpellCast cast, ISpellActions actions)
        {
            float damage = cast.MagicDamage * (.85f + .22f * cast.Rank);
            float seconds = .65f + .13f * cast.Rank;
            actions.ClearProjectiles(cast.Origin, Radius);
            foreach (int target in actions.VisibleEnemies(cast.Origin, Radius))
            {
                actions.SpellHit(cast.Owner, target, damage);
                actions.Freeze(target, seconds);
            }
            actions.Pulse(new AreaPulse(Skill.Frost, cast.Owner, cast.Origin, Radius));
        }
    }
}
