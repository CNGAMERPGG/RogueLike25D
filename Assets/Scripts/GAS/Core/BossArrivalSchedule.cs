using System;
namespace RogueLike25D.GAS.Core
{
    public sealed class BossArrivalSchedule
    {
        public const int EliteCount=4;
        public const float DelayAfterFinalKill=120;
        private readonly bool[] defeated=new bool[EliteCount];
        public int DefeatedCount{get;private set;}
        public float? ArrivalTime{get;private set;}
        public bool RecordDefeat(int ordinal,float elapsed)
        {
            GameplayAttributeSet.RequireFinite(elapsed,nameof(elapsed));
            if(elapsed<0)throw new ArgumentOutOfRangeException(nameof(elapsed));
            if(ordinal<1||ordinal>EliteCount||defeated[ordinal-1])return false;
            defeated[ordinal-1]=true;DefeatedCount++;
            if(DefeatedCount==EliteCount)ArrivalTime=elapsed+DelayAfterFinalKill;
            return true;
        }
        public bool Due(float elapsed)
        {
            GameplayAttributeSet.RequireFinite(elapsed,nameof(elapsed));
            return ArrivalTime.HasValue&&elapsed>=ArrivalTime.Value;
        }
    }
}