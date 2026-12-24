using UnityEngine;
using RogueLike25D.GAS.Core;
namespace RogueLike25D.GAS
{
    public static class WarriorDamage
    {
        public static float Deal(AbilitySystemComponent source,AbilitySystemComponent target,float damage,bool canCrit=true,float? roll=null,string damageTag=null)
        {
            if(!source||!target||source.Model==null||target.Model==null||target.Model.Tags.Has("State.Dead"))return 0;
            var a=source.Model.Attributes;
            bool critical=canCrit&&(roll??Random.value)<a.Get("CritChance");
            if(critical)damage*=a.Get("CritDamage");
            if(a.Contains("DamageMultiplier"))damage*=a.Get("DamageMultiplier");
            float dealt=DamageExecution.Apply(source.Model,target.Model,damage,critical?"Damage.Physical.Critical":damageTag??"Damage.Physical.Warrior");
            if(dealt>0&&!source.Model.Tags.Has("State.Dead"))a.SetBase("Health",a.GetBase("Health")+dealt*a.Get("Lifesteal"));
            return dealt;
        }
    }
}
