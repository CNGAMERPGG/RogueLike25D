using System;
namespace RogueLike25D.GAS.Core
{
    public struct BossArenaBounds
    {
        public readonly float MinX,MaxX,MinZ,MaxZ;
        public BossArenaBounds(float minX,float maxX,float minZ,float maxZ){foreach(var n in new[]{minX,maxX,minZ,maxZ})GameplayAttributeSet.RequireFinite(n,nameof(n));if(minX>=maxX||minZ>=maxZ)throw new ArgumentOutOfRangeException();MinX=minX;MaxX=maxX;MinZ=minZ;MaxZ=maxZ;}
        private static float Clamp(float position,float min,float max,float inset){GameplayAttributeSet.RequireFinite(position,nameof(position));GameplayAttributeSet.RequireFinite(inset,nameof(inset));if(inset<0)throw new ArgumentOutOfRangeException(nameof(inset));float margin=Math.Min(inset,(max-min)*.5f);return Math.Max(min+margin,Math.Min(max-margin,position));}
        public float ClampX(float x,float inset)=>Clamp(x,MinX,MaxX,inset);public float ClampZ(float z,float inset)=>Clamp(z,MinZ,MaxZ,inset);
        public bool Contains(float x,float z,float inset)=>Math.Abs(ClampX(x,inset)-x)<.001f&&Math.Abs(ClampZ(z,inset)-z)<.001f;
    }
}