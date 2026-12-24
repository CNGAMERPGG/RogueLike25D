using System;
using UnityEngine;
using RogueLike25D.GAS.Core;

namespace RogueLike25D.GAS
{
    [Serializable]
    public sealed class EffectModifierData
    {
        public string attribute = "Health";
        public ModifierOperation operation;
        public float magnitude;
        public string sourceAttribute;
        public float sourceCoefficient;
        public string setByCaller;
        public int priority;
    }

    [CreateAssetMenu(menuName = "RogueLike25D/GAS/Gameplay Effect")]
    public sealed class GameplayEffectAsset : ScriptableObject
    {
        public string effectId = "Effect.New";
        public EffectDuration durationPolicy;
        [Min(0)] public float duration = 3f;
        [Min(0)] public float period;
        [Min(1)] public int maximumStacks = 1;
        public EffectStacking stacking;
        public bool refreshDuration = true, executeOnApply;
        public string[] grantedTags = Array.Empty<string>();
        public string[] requiredTags = Array.Empty<string>();
        public string[] blockedTags = Array.Empty<string>();
        public string cueTag;
        public EffectModifierData[] modifiers = Array.Empty<EffectModifierData>();
        public GameplayEffectDefinition Build()
        {
            var resolved = new GameplayModifier[modifiers.Length];
            for (int i = 0; i < resolved.Length; i++)
            {
                var item = modifiers[i];
                resolved[i] = new GameplayModifier(item.attribute, item.operation, item.magnitude) {
                    SourceAttribute = item.sourceAttribute, SourceCoefficient = item.sourceCoefficient,
                    SetByCaller = item.setByCaller, Priority = item.priority};
            }
            return new GameplayEffectDefinition {Id = effectId, Duration = durationPolicy, DurationSeconds = duration,
                PeriodSeconds = period, MaximumStacks = maximumStacks, Stacking = stacking, RefreshDuration = refreshDuration,
                ExecuteOnApply = executeOnApply, GrantedTags = grantedTags, RequiredTags = requiredTags,
                BlockedTags = blockedTags, CueTag = cueTag, Modifiers = resolved};
        }
    }
}
