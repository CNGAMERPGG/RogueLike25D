using System;
namespace RogueLike25D.GAS.Core
{
    public struct ArcSlashStats {public float Reach,Cooldown;}
    public static class ArcSlashRules
    {
        public static ArcSlashStats Evaluate(int level,float rangeMultiplier=1,float rateMultiplier=1,
            float baseReach=3.2f,float baseCooldown=6,float maximumReach=15,float minimumCooldown=0.8f)
        {
            foreach(float value in new[]{rangeMultiplier,rateMultiplier,baseReach,baseCooldown,maximumReach,minimumCooldown})
            {GameplayAttributeSet.RequireFinite(value,"Arc parameter");if(value<=0)throw new ArgumentOutOfRangeException("Arc parameter");}
            var sword=SwordAttackScaling.Evaluate(level);
            return new ArcSlashStats{Reach=Math.Min(maximumReach,baseReach*(sword.Reach/2.1f)*rangeMultiplier),
                Cooldown=Math.Max(minimumCooldown,baseCooldown*(sword.Interval/0.55f)/rateMultiplier)};
        }
        public static bool InSector(float forward,float side,float radius,float reach,float angle=140)
        {
            foreach(float value in new[]{forward,side,radius,reach,angle})GameplayAttributeSet.RequireFinite(value,"Sector parameter");
            if(radius<0||reach<=0||angle<=0||angle>180)throw new ArgumentOutOfRangeException("Sector parameter");
            double distance=Math.Sqrt((double)forward*forward+(double)side*side);
            if(distance>reach+radius)return false;if(distance<=radius)return true;
            double actual=Math.Atan2(Math.Abs(side),forward)*180/Math.PI;
            double slack=Math.Asin(Math.Min(1,radius/distance))*180/Math.PI;
            return actual<=angle*0.5+slack;
        }
    }
}
