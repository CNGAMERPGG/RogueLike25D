using System;
namespace RogueLike25D.GAS.Core
{
    public static class SwordAttackGeometry
    {
        public static bool Intersects(float forward,float side,float victimRadius,float reach,float halfWidth,float start=0.18f)
        {
            GameplayAttributeSet.RequireFinite(forward,nameof(forward));GameplayAttributeSet.RequireFinite(side,nameof(side));
            GameplayAttributeSet.RequireFinite(victimRadius,nameof(victimRadius));GameplayAttributeSet.RequireFinite(reach,nameof(reach));
            GameplayAttributeSet.RequireFinite(halfWidth,nameof(halfWidth));GameplayAttributeSet.RequireFinite(start,nameof(start));
            if(victimRadius<0||reach<0||halfWidth<0||start<0)throw new ArgumentOutOfRangeException("Invalid cut dimensions.");
            if(reach<=0)return false;
            double nearest=Math.Max(Math.Min(start,reach),Math.Min(reach,forward));
            double dx=forward-nearest;
            double dz=side-Math.Max(-halfWidth,Math.Min(halfWidth,side));
            return dx*dx+dz*dz<=(double)victimRadius*victimRadius;
        }
    }
}
