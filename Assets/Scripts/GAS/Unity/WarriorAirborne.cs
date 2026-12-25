using UnityEngine;
using RogueLike25D.GAS.Core;
namespace RogueLike25D.GAS
{
    public sealed class WarriorAirborne:MonoBehaviour
    {
        private AbilitySystemComponent actor;private EffectHandle effect;private float elapsed,duration,ground;
        public static void Apply(AbilitySystemComponent target,float seconds)
        {
            if(!target||target.Model==null||target.Model.Tags.Has("State.Dead")||target.Model.Tags.Has("State.KnockupImmune"))return;
            var lift=target.GetComponent<WarriorAirborne>();if(!lift)lift=target.gameObject.AddComponent<WarriorAirborne>();
            if(lift.actor==null){lift.actor=target;lift.ground=target.transform.position.y;}
            else target.Model.RemoveEffect(lift.effect);
            lift.duration=seconds;lift.elapsed=0;
            lift.effect=target.Model.ApplyEffect(new GameplayEffectDefinition{Id="Effect.Warrior.Airborne",Duration=EffectDuration.Timed,DurationSeconds=seconds,
                GrantedTags=new[]{"State.Airborne","State.Stunned","Debuff.Airborne"}},target.Model);
        }
        private void Update()
        {
            if(PlayerProgression.ChoiceOpen)return;
            if(!actor||actor.Model==null||actor.Model.Tags.Has("State.Dead")){Destroy(this);return;}
            elapsed+=Time.deltaTime;var point=transform.position;point.y=ground+Mathf.Sin(Mathf.Clamp01(elapsed/duration)*Mathf.PI)*1.35f;transform.position=point;
            if(elapsed>=duration)Destroy(this);
        }
        private void OnDestroy(){if(actor&&actor.Model!=null)actor.Model.RemoveEffect(effect);if(actor&&actor.Model!=null&&!actor.Model.Tags.Has("State.Dead")){var point=transform.position;point.y=ground;transform.position=point;}}
    }
}
