using System.Collections.Generic;
using UnityEngine;
using RogueLike25D.GAS.Core;

namespace RogueLike25D.GAS
{
    [DefaultExecutionOrder(-70)]
    [RequireComponent(typeof(AbilitySystemComponent))]
    public sealed class UnitPhasing : MonoBehaviour
    {
        public const float DashDuration = 0.7f;
        private AbilitySystemComponent actor;
        private Collider body;private bool includeAllies;private float syncDelay;
        private EffectHandle effect;
        private readonly Dictionary<Collider, bool> pairs = new Dictionary<Collider, bool>();
        public bool Active => isActiveAndEnabled && actor && actor.Model != null
            && !actor.Model.Tags.Has("State.Dead") && actor.Model.Tags.Has("State.UnitPhasing");
        public int PairCount => pairs.Count;

        private void Awake()
        {
            actor = GetComponent<AbilitySystemComponent>();
            body = GetComponent<CharacterController>();
            if (!body) body = GetComponent<Collider>();
        }

        public static UnitPhasing Begin(AbilitySystemComponent owner, float seconds = DashDuration,bool allUnits=false)
        {
            var phasing = owner.GetComponent<UnitPhasing>();
            if (!phasing) phasing = owner.gameObject.AddComponent<UnitPhasing>();
            phasing.enabled = true;phasing.includeAllies=allUnits;
            if (phasing.effect.IsValid) owner.Model.RemoveEffect(phasing.effect);
            phasing.effect = owner.Model.ApplyEffect(new GameplayEffectDefinition {
                Id = "Effect.Warrior.UnitPhasing", Duration = EffectDuration.Timed,
                DurationSeconds = seconds, GrantedTags = new[] { "State.UnitPhasing" }
            }, owner.Model);
            phasing.Sync();
            return phasing;
        }

        // Register a wave spawned inside an active phase before either controller moves.
        public static void NotifySpawned(AbilitySystemComponent unit)
        {
            if (!unit) return;
            foreach (var owner in AbilitySystemComponent.Actors)
            {
                if (!owner) continue;
                var phasing = owner.GetComponent<UnitPhasing>();
                if (phasing && phasing.Active) phasing.IgnoreUnit(unit);
            }
        }

        private void IgnoreUnit(AbilitySystemComponent unit)
        {
            if (!body || !unit || unit == actor || (!includeAllies&&unit.isPlayer == actor.isPlayer)) return;
            foreach (var other in unit.GetComponentsInChildren<Collider>())
            {
                if (!other || !other.enabled || other.isTrigger || other == body) continue;
                if (!pairs.ContainsKey(other)) pairs.Add(other, Physics.GetIgnoreCollision(body, other));
                if (!Physics.GetIgnoreCollision(body, other)) Physics.IgnoreCollision(body, other, true);
            }
        }

        private void Sync()
        {
            foreach (var unit in AbilitySystemComponent.Actors) IgnoreUnit(unit);
        }

        private void Update()
        {
            if (!Active) { End(); return; }
            if(!includeAllies||(syncDelay-=Time.deltaTime)<=0){Sync();syncDelay=.15f;}
        }

        public void End()
        {
            if (body)
                foreach (var pair in pairs)
                    if (pair.Key) Physics.IgnoreCollision(body, pair.Key, pair.Value);
            pairs.Clear();
            if (actor && actor.Model != null && effect.IsValid) actor.Model.RemoveEffect(effect);
            effect = default;
        }

        private void OnDisable() { End(); }
        private void OnDestroy() { End(); }
    }
}
