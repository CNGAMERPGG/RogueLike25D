using System;
namespace RogueLike25D.GAS.Core
{
    public static class EncirclementRules
    {
        public const float TrackingMargin=7,TrackingDelay=.6f,RecycleCooldown=8;
        public const float FirstRing=75,Warning=1.6f,Lifetime=210,Hold=5,Speed=.45f,ShrinkSpeed=.28f,MinimumRadius=2.2f;
        public const int Members=96;public const float EdgeHold=60,FinalShrinkSpeed=.16f;public static float ResumedRadius(float stop,float sinceArrival){GameplayAttributeSet.RequireFinite(stop,nameof(stop));return Math.Max(MinimumRadius,stop-Math.Max(0,Time(sinceArrival)-EdgeHold)*FinalShrinkSpeed);}
        private static float Time(float seconds){GameplayAttributeSet.RequireFinite(seconds,nameof(seconds));return Math.Max(0,seconds);}
        public static float Interval(float seconds)=>Math.Max(65,100-Time(seconds)/60);
        public static float Health(float seconds)=>Math.Min(1800,220*(1+Time(seconds)/150));
        public static float Radius(float initial,float age)
        {
            GameplayAttributeSet.RequireFinite(initial,nameof(initial));return Math.Max(MinimumRadius,Math.Max(MinimumRadius,initial)-Math.Max(0,Time(age)-Hold)*ShrinkSpeed);
        }
    }
}