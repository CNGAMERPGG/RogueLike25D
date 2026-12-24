using UnityEngine;
using RogueLike25D.GAS.Core;
namespace RogueLike25D.GAS
{
    public sealed class WarriorBleed:MonoBehaviour
    {
        private AbilitySystemComponent source,target;private float damage,end,next;private EffectHandle effect;
        public static void Apply(AbilitySystemComponent source,AbilitySystemComponent target,float damagePerSecond,float seconds)
        {
            if(!target||target.Model.Tags.Has("State.Dead"))return;
            var bleed=target.GetComponent<WarriorBleed>();if(!bleed)bleed=target.gameObject.AddComponent<WarriorBleed>();
            if(bleed.target&&bleed.target.Model!=null)bleed.target.Model.RemoveEffect(bleed.effect);
            bleed.source=source;bleed.target=target;bleed.damage=damagePerSecond*0.5f;
            bleed.end=target.Model.Time+(double)seconds>float.MaxValue?float.MaxValue:(float)(target.Model.Time+seconds);
            bleed.next=(float)target.Model.Time+0.5f;
            bleed.effect=target.Model.ApplyEffect(new GameplayEffectDefinition{Id="Effect.Warrior.Bleed",Duration=EffectDuration.Timed,DurationSeconds=seconds,GrantedTags=new[]{"Debuff.Bleeding"}},source.Model);
        }
        private void Update()
        {
            if(PlayerProgression.ChoiceOpen)return;
            if(!source||!target||source.Model==null||target.Model==null||target.Model.Tags.Has("State.Dead")){Destroy(this);return;}
            float time=(float)target.Model.Time;
            while(next<=Mathf.Min(time,end)+0.0001f){next+=0.5f;WarriorDamage.Deal(source,target,damage,false,null,"Damage.Physical.Bleed");if(target.Model.Tags.Has("State.Dead"))break;}
            if(time>=end)Destroy(this);
        }
        private void OnDestroy(){if(target&&target.Model!=null)target.Model.RemoveEffect(effect);}
    }
}
