using System;
namespace RogueLike25D.GAS.Core
{
    // A burst owns a fixed window. Further crits never extend it or queue a later shake.
    public sealed class CriticalShakeEnvelope
    {
        public const float Duration=.14f, Interval=.45f;
        public float Remaining { get; private set; }
        public float Cooldown { get; private set; }
        public int Accepted { get; private set; }
        public int Merged { get; private set; }
        public bool TryImpulse()
        {
            if(Cooldown>0){Merged++;return false;}
            Remaining=Duration;Cooldown=Interval;Accepted++;return true;
        }
        public void Advance(float seconds)
        {
            GameplayAttributeSet.RequireFinite(seconds,nameof(seconds));
            if(seconds<0)throw new ArgumentOutOfRangeException(nameof(seconds));
            Remaining=Math.Max(0,Remaining-seconds);Cooldown=Math.Max(0,Cooldown-seconds);
        }
        public void Reset(){Remaining=Cooldown=0;Accepted=Merged=0;}
    }
}
