using System;
namespace RogueLike25D.GAS.Core
{
    public static class WhirlwindContact
    {
        // Earliest swept-circle entry, rather than the registry order of overlapped actors.
        public static bool TryEntry(float along,float perpendicularSquared,float step,float radius,out float entry)
        {
            entry=0;
            float r2=radius*radius;if(perpendicularSquared>r2)return false;
            float half=(float)Math.Sqrt(Math.Max(0,r2-perpendicularSquared));
            float near=along-half,far=along+half;
            if(far<0||near>step)return false;
            entry=Math.Max(0,near);return true;
        }
    }
}
