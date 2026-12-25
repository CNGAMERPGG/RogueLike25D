using UnityEngine;
using RogueLike25D.GAS.Core;
namespace RogueLike25D.GAS
{
    public sealed partial class WarriorCombatController
    {
        private const string GuardTag="Buff.Warrior.WindGuard";
        private float guardReduction;
        public float WindGuardReduction=>actor&&actor.Model!=null&&actor.Model.Tags.Has(GuardTag)?guardReduction:0;
        public float WindGuardRemaining{get{if(actor&&actor.Model!=null)foreach(var effect in actor.Model.ActiveEffects)if(effect.Id=="Effect.Warrior.WindGuard")return (float)effect.Remaining(actor.Model.Time);return 0;}}
        private void ApplyWindGuard(int hits)
        {
            float reduction=WarriorRules.WindGuardReduction(hits);if(reduction<=0||actor.Model.Tags.Has("State.Dead"))return;
            guardReduction=Mathf.Max(WindGuardReduction,reduction);actor.Model.RemoveEffectsWithTag(GuardTag);
            actor.Model.ApplyEffect(new GameplayEffectDefinition{Id="Effect.Warrior.WindGuard",Duration=EffectDuration.Timed,DurationSeconds=WarriorRules.WindGuardDuration,GrantedTags=new[]{GuardTag},Modifiers=new[]{new GameplayModifier("DamageTakenMultiplier",ModifierOperation.Multiply,1-guardReduction)}},actor.Model);
        }
        private void ClearWindGuard(){if(actor&&actor.Model!=null)actor.Model.RemoveEffectsWithTag(GuardTag);guardReduction=0;}
    }
}