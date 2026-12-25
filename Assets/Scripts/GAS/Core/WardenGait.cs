using System;
namespace RogueLike25D.GAS.Core
{
    // Advance by actual voluntary travel, not rendering frame count or tiny collision jitter.
    public sealed class WardenGait
    {
        public const float Stride=1.26f,StopGrace=.25f,MinimumSpeed=.06f;
        public bool Moving{get;private set;}public int Frame{get;private set;}public float Phase{get;private set;}
        private float still;
        public void Reset(){Moving=false;Frame=0;Phase=0;still=0;}
        public void Advance(float seconds,float distance,bool allowed=true)
        {
            GameplayAttributeSet.RequireFinite(seconds,nameof(seconds));GameplayAttributeSet.RequireFinite(distance,nameof(distance));if(seconds<0||distance<0)throw new ArgumentOutOfRangeException();if(seconds==0)return;
            bool moving=allowed&&distance>=MinimumSpeed*seconds&&distance<=Math.Max(.25f,seconds*1.5f);
            if(moving){still=0;Moving=true;Phase=(Phase+distance/Stride)%1;Frame=Phase<.5f?0:1;}
            else{still+=seconds;if(still>=StopGrace)Reset();}
        }
    }
}