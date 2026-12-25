using UnityEngine;
namespace RogueLike25D.GAS
{
    // Scope is set only during immediate damage application. The presenter owns pooled group identity.
    public static class GunnerDamageDisplay
    {
        public static int CurrentCast;
        public static bool Show(AbilitySystemComponent victim,Vector3 point,float amount,Color color,bool critical)
        {
            if(CurrentCast==0)return false;CombatTextPresenter.GroupedDamage(victim,CurrentCast,point,amount,color,critical);return true;
        }
    }
}
