using System;

namespace RogueLike25D.GAS.Core
{
    public struct SwordAttackStats
    {
        public float Reach, Interval;
    }

    public static class SwordAttackScaling
    {
        public static SwordAttackStats Evaluate(int level, float baseReach = 2.1f, float reachPerLevel = 0.16f,
            float baseInterval = 0.55f, float speedPerLevel = 0.1f, float minimumInterval = 0.12f, float maximumReach = 8f)
        {
            GameplayAttributeSet.RequireFinite(baseReach, nameof(baseReach));
            GameplayAttributeSet.RequireFinite(reachPerLevel, nameof(reachPerLevel));
            GameplayAttributeSet.RequireFinite(baseInterval, nameof(baseInterval));
            GameplayAttributeSet.RequireFinite(speedPerLevel, nameof(speedPerLevel));
            GameplayAttributeSet.RequireFinite(minimumInterval, nameof(minimumInterval));
            GameplayAttributeSet.RequireFinite(maximumReach, nameof(maximumReach));
            if(baseReach<=0 || reachPerLevel<0 || baseInterval<=0 || speedPerLevel<0 || minimumInterval<=0 ||
                minimumInterval>baseInterval || maximumReach<baseReach) throw new ArgumentOutOfRangeException("Invalid sword scaling settings.");
            int growth=Math.Max(1,Math.Min(100,level))-1;
            return new SwordAttackStats {
                Reach=(float)Math.Min(maximumReach,baseReach+(double)reachPerLevel*growth),
                Interval=(float)Math.Max(minimumInterval,baseInterval/(1d+speedPerLevel*growth))};
        }
    }
}
