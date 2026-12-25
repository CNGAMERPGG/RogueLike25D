using System;
namespace RogueLike25D.GAS.Core
{
    public enum UpgradeKind {Damage,Range,AttackSpeed}
    public sealed class ExperienceProgression
    {
        public int Level{get;private set;}
        public int Experience{get;private set;}
        public long TotalExperience{get;private set;}
        public int PendingChoices{get;private set;}
        public int DamageRanks{get;private set;}
        public int RangeRanks{get;private set;}
        public int SpeedRanks{get;private set;}
        public int ExperienceNeeded=>Level>=100?0:(int)Math.Ceiling(30+6d*(Level-1)+.2d*(Level-1)*(Level-1));
        public float DamageMultiplier=>1+DamageRanks*0.2f;
        public float RangeMultiplier=>1+RangeRanks*0.15f;
        public float RateMultiplier=>1+SpeedRanks*0.15f;
        public event Action Changed;
        public ExperienceProgression(int level=1){if(level<1||level>100)throw new ArgumentOutOfRangeException(nameof(level));Level=level;}
        public int AddExperience(int amount)
        {
            if(amount<0)throw new ArgumentOutOfRangeException(nameof(amount));
            if(amount==0)return 0;
            long total=checked(TotalExperience+amount),remaining=(long)Experience+amount;
            int levels=0;
            while(Level<100&&remaining>=ExperienceNeeded){remaining-=ExperienceNeeded;Level++;PendingChoices++;levels++;}
            Experience=Level>=100?0:(int)remaining;TotalExperience=total;Changed?.Invoke();return levels;
        }
        public bool GrantLevel(){if(Level>=100)return false;Level++;if(Level>=100)Experience=0;Changed?.Invoke();return true;}
        public bool SpendChoice(){if(PendingChoices==0)return false;PendingChoices--;Changed?.Invoke();return true;}
        public void ClearPending(){if(PendingChoices==0)return;PendingChoices=0;Changed?.Invoke();}
        public bool Choose(UpgradeKind kind)
        {
            if(!Enum.IsDefined(typeof(UpgradeKind),kind))throw new ArgumentOutOfRangeException(nameof(kind));
            if(PendingChoices==0)return false;
            if(kind==UpgradeKind.Damage)DamageRanks++;else if(kind==UpgradeKind.Range)RangeRanks++;else SpeedRanks++;
            PendingChoices--;Changed?.Invoke();return true;
        }
    }
}
