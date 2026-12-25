using System;
namespace RogueLike25D.GAS.Core
{
    // Two paper poses need a deliberate cadence rather than a full cycle per half metre.
    public sealed class GunnerGait
    {
        public float Phase{get;private set;}public bool Moving{get;private set;}public int Frame=>Moving&&Phase>=.5f?1:0;private float still;
        public void Advance(float speed,float seconds)
        {
            GameplayAttributeSet.RequireFinite(speed,nameof(speed));GameplayAttributeSet.RequireFinite(seconds,nameof(seconds));if(speed<0||seconds<0)throw new ArgumentOutOfRangeException();if(seconds==0)return;
            if(speed<.1f){still+=seconds;if(still>=.12f){Moving=false;Phase=0;}return;}
            still=0;Moving=true;float cycles=Math.Min(1.65f,.9f+.1f*speed);Phase=(Phase+seconds*cycles)%1;
        }
        public void Reset(){Phase=still=0;Moving=false;}
    }
}
