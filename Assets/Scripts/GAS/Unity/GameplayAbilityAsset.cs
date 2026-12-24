using System;
using System.Collections.Generic;
using UnityEngine;
using RogueLike25D.GAS.Core;

namespace RogueLike25D.GAS
{
    public enum AbilityExecutionKind { Melee, Projectile, Dash, Heal, SelfEffects, SwordSlash, ArcSlash, Warrior }

    [CreateAssetMenu(menuName = "RogueLike25D/GAS/Gameplay Ability")]
    public sealed class GameplayAbilityAsset : ScriptableObject
    {
        public string abilityId = "Ability.New", displayName = "New ability", keyLabel = "Q";
        public string triggerEventTag;
        public bool showInHud = true;
        public AbilityExecutionKind executionKind;
        public WarriorAction warriorAction;
        [Min(0)] public float energyCost = 10, cooldown = 2, castTime;
        [Min(0)] public float power = 20, attackCoefficient = 1, range = 2.2f;
        [Min(0.01f)] public float projectileSpeed = 10, dashDuration = 0.18f, dashDistance = 3.2f;
        public string[] abilityTags = Array.Empty<string>();
        public string[] requiredTags = Array.Empty<string>();
        public string[] blockedTags = {"State.Dead", "State.Stunned", "State.Casting", "State.Dashing"};
        public string[] cancelOnTags = {"State.Dead", "State.Stunned"};
        public GameplayEffectAsset[] selfEffects = Array.Empty<GameplayEffectAsset>();
        public GameplayEffectAsset[] targetEffects = Array.Empty<GameplayEffectAsset>();
        public Color cueColor = new Color(1f, 0.6f, 0.25f);

        public GameplayAbilityDefinition Build(AbilitySystemComponent owner)
        {
            return new GameplayAbilityDefinition {
                Id = abilityId, AbilityTags = abilityTags, RequiredTags = requiredTags, BlockedTags = blockedTags,
                CancelOnTags = cancelOnTags, ActivationTags = castTime > 0 ? new[] {"State.Casting"} : Array.Empty<string>(),
                Costs = new Dictionary<string, float> {{"Energy", energyCost}}, CooldownSeconds = cooldown, CastSeconds = castTime,
                TriggerEventTag = string.IsNullOrWhiteSpace(triggerEventTag) ? null : triggerEventTag,
                ValidateTarget = context => owner.ValidateTarget(this, context), Execute = context => owner.Execute(this, context)
            };
        }
    }

    public sealed class AbilityTargetData
    {
        public Vector3 point, direction;
        public AbilityTargetData(Vector3 point, Vector3 direction) {this.point = point; this.direction = direction;}
    }
}
