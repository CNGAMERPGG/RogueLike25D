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
            return new SurvivalStats{Tier=tier+1,Batch=3+Math.Min(11,tier),Experience=28+Math.Min(8,tier/4*2),
                Interval=Math.Max(1.25f,4.5f-tier*.2f),HealthMultiplier=Math.Min(20,1+seconds/150),
                DamageMultiplier=Math.Min(12,1+seconds/200),SpeedMultiplier=Math.Min(1.75f,1+seconds/1200)};
        }
        public const float FirstRanged=18,FirstRush=45,FirstElite=120,BossStart=600,RushWarning=1.3f;
        private static float Time(float seconds){GameplayAttributeSet.RequireFinite(seconds,nameof(seconds));return Math.Max(0,seconds);}
        public static float RangedInterval(float seconds)=>Math.Max(20,28-Time(seconds)/150);
        public static int RangedLimit(float seconds)=>Time(seconds)<180?2:3;
        public static float RushInterval(float seconds)=>Math.Max(28,44-Time(seconds)/120);
        public static int RushCount(float seconds)=>14+(int)Math.Min(14,Math.Floor(Time(seconds)/90d)*2);
        public static float RushHealth(float seconds)=>Math.Min(45,20+Time(seconds)/45);
        public static float RushSpeed(float seconds)=>Math.Min(9.5f,7.8f+Time(seconds)/300);
        public static float EliteInterval(float seconds){Time(seconds);return 120;}
        public static int EliteLimit(float seconds)=>Math.Max(1,(int)Math.Min(4,Math.Floor(Time(seconds)/120d)));
    }
}
