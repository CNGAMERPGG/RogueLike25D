using System;
namespace RogueLike25D.GAS.Core
{
    public static class SpiderBossRules
    {
        public static int Phase(float health,float max){GameplayAttributeSet.RequireFinite(health,nameof(health));GameplayAttributeSet.RequireFinite(max,nameof(max));if(max<=0)throw new ArgumentOutOfRangeException(nameof(max));return health<=max*.35f?3:health<=max*.7f?2:1;}
        public static int Volley(int phase)=>phase>=3?5:3;
        public static int Ring(int phase)=>16+4*Math.Max(0,Math.Min(2,phase-1));
    }
}