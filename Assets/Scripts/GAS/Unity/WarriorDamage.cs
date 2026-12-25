using UnityEngine;
using RogueLike25D.GAS.Core;
namespace RogueLike25D.GAS
{
    public static class WarriorDamage
    {
        public static float Deal(AbilitySystemComponent source,AbilitySystemComponent target,float damage,bool canCrit=true,float? roll=null,string damageTag=null)
        {
            if(!source||!target||source.Model==null||target.Model==null||source.Model.Tags.Has("State.Dead")||target.Model.Tags.Has("State.Dead"))return 0;
            var a=source.Model.Attributes;var progress=source.GetComponent<PlayerProgression>();var book=progress?progress.Book:null;
            var marker=target.GetComponent<WaveEnemy>();if(book!=null){if(book.Has(SpecialCard.Siegebreaker)&&((marker&&marker.elite)||target.Model.Tags.Has("Enemy.Boss")))damage*=1.35f;if(book.Has(SpecialCard.LastStand)&&a.Get("Health")<a.Get("MaxHealth")*.35f)damage*=1.25f;}
            bool critical=canCrit&&(roll??Random.value)<a.Get("CritChance");if(critical)damage*=a.Get("CritDamage");if(a.Contains("DamageMultiplier"))damage*=a.Get("DamageMultiplier");
            float dealt=DamageExecution.Apply(source.Model,target.Model,damage,critical?"Damage.Physical.Critical":damageTag??"Damage.Physical.Warrior");
            if(dealt>0&&!source.Model.Tags.Has("State.Dead")){float healing=dealt*a.Get("Lifesteal"),overflow=Mathf.Max(0,a.Get("Health")+healing-a.Get("MaxHealth"));a.SetBase("Health",a.GetBase("Health")+healing);if(book!=null&&book.Has(SpecialCard.BloodBarrier)&&overflow>0){float old=a.GetBase("Shield"),cap=a.Get("MaxHealth")*.3f;if(old<cap)a.SetBase("Shield",Mathf.Min(cap,old+overflow));}}
            if(damage>0&&damageTag!="Damage.Physical.Bleed"&&!target.Model.Tags.Has("State.Dead")&&!target.Model.Tags.Has("State.Invulnerable")&&source.Model.Tags.Has("Buff.Warrior.BloodEdge")){var combat=source.GetComponent<WarriorCombatController>();if(combat)combat.ApplyBleed(target);}return dealt;
        }
    }
}