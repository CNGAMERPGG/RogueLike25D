using System;
namespace RogueLike25D.GAS.Core
{
    public struct SurvivalStats
    {
        public int Tier,Batch,Experience;
        public float Interval,HealthMultiplier,DamageMultiplier,SpeedMultiplier;
    }
    public static class SurvivalRules
    {
        public static SurvivalStats Evaluate(float seconds)
        {
            GameplayAttributeSet.RequireFinite(seconds,nameof(seconds));
            seconds=Math.Max(0,seconds);
            int tier=(int)Math.Min(100,Math.Floor(seconds/30d));
            return new SurvivalStats{Tier=tier+1,Batch=2+Math.Min(10,tier),Experience=20+tier*2,
                Interval=Math.Max(1.5f,5-tier*0.25f),HealthMultiplier=Math.Min(20,1+seconds/150),
                DamageMultiplier=Math.Min(12,1+seconds/200),SpeedMultiplier=Math.Min(1.75f,1+seconds/1200)};
        }
    }
}
