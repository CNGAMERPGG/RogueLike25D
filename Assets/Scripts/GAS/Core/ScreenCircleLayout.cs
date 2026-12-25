using System;
namespace RogueLike25D.GAS.Core
{
    public readonly struct CircleSlot
    {
        public readonly float X,Z,OutX,OutZ;
        public CircleSlot(float x,float z,float ox,float oz){X=x;Z=z;OutX=ox;OutZ=oz;}
    }
    // Compensate ground-plane foreshortening so the stopped formation is circular on screen.
    public sealed class ScreenCircleLayout
    {
        public BossArenaBounds Bounds{get;}
        public float CenterX{get;}public float CenterZ{get;}
        public float Radius{get;}public float DepthScale{get;}public float Phase{get;}
        public int Count{get;}
        public ScreenCircleLayout(BossArenaBounds viewport,float phase=0,float depthScale=1)
        {
            GameplayAttributeSet.RequireFinite(phase,nameof(phase));
            GameplayAttributeSet.RequireFinite(depthScale,nameof(depthScale));
            if(depthScale<1||depthScale>4)throw new ArgumentOutOfRangeException(nameof(depthScale));
            CenterX=(viewport.MinX+viewport.MaxX)*.5f;CenterZ=(viewport.MinZ+viewport.MaxZ)*.5f;
            Radius=(viewport.MaxX-viewport.MinX)*.5f;DepthScale=depthScale;Phase=phase-(float)Math.Floor(phase);
            Bounds=new BossArenaBounds(CenterX-Radius,CenterX+Radius,CenterZ-Radius*DepthScale,CenterZ+Radius*DepthScale);
            double perimeter=2*Math.PI*Radius*Math.Sqrt((1d+DepthScale*DepthScale)*.5d);
            int wanted=(int)Math.Min(192,Math.Ceiling(perimeter/.8));
            Count=Math.Max(96,Math.Min(192,(wanted+7)/8*8));
        }
        public CircleSlot Slot(int index,int count,float outside=0)
        {
            if(count<1||index<0||index>=count)throw new ArgumentOutOfRangeException(nameof(index));
            GameplayAttributeSet.RequireFinite(outside,nameof(outside));
            if(outside<0)throw new ArgumentOutOfRangeException(nameof(outside));
            return SlotAtRadius(index,count,Radius+outside); } public CircleSlot SlotAtRadius(int index,int count,float radius){if(count<1||index<0||index>=count)throw new ArgumentOutOfRangeException(nameof(index));GameplayAttributeSet.RequireFinite(radius,nameof(radius));if(radius<=0)throw new ArgumentOutOfRangeException(nameof(radius));double angle=2*Math.PI*((index+.5d)/count+Phase);
            float x=(float)Math.Cos(angle),z=(float)Math.Sin(angle),r=radius;
            return new CircleSlot(CenterX+x*r,CenterZ+z*r*DepthScale,x,z*DepthScale);
        }
        public static float OutsideOffset(float age)
        {
            GameplayAttributeSet.RequireFinite(age,nameof(age));
            return Math.Max(0,4-Math.Max(0,age-EncirclementRules.Hold)*EncirclementRules.ShrinkSpeed);
        }
    }
}