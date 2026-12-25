using System;
namespace RogueLike25D.GAS.Core
{
    // Time provides an earning allowance, never experience by itself. Only actual loot spends it.
    public sealed class ExperiencePacing
    {
        public const double TargetLevelsPerMinute=3.3;
        public const double ExperiencePerSecond=150*TargetLevelsPerMinute/60;
        public const double MaximumCarry=75;
        public const double MaximumLootMultiplier=3;
        private double lastTime,available,fraction;
        public long Granted{get;private set;}
        public double Fraction=>fraction;
        public void Reset(double combatTime=0)
        {
            ValidateTime(combatTime);lastTime=combatTime;available=fraction=0;Granted=0;
        }
        public int Claim(int rawValue,double combatTime)
        {
            if(rawValue<0)throw new ArgumentOutOfRangeException(nameof(rawValue));
            ValidateTime(combatTime);if(rawValue==0)return 0;
            if(combatTime<lastTime)Reset(combatTime);
            available=Math.Min(MaximumCarry,available+(combatTime-lastTime)*ExperiencePerSecond);
            lastTime=combatTime;
            double reward=Math.Min(available,rawValue*MaximumLootMultiplier);
            available-=reward;fraction+=reward;
            int whole=(int)Math.Floor(fraction+1e-9);
            fraction=Math.Max(0,fraction-whole);Granted=checked(Granted+whole);
            return whole;
        }
        private static void ValidateTime(double value)
        {
            if(double.IsNaN(value)||double.IsInfinity(value)||value<0)throw new ArgumentOutOfRangeException(nameof(value));
        }
    }
}