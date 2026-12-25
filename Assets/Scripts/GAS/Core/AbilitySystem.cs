using System;
using System.Collections.Generic;

namespace RogueLike25D.GAS.Core
{
    /// <summary>Single-threaded, engine-independent authority for attributes, effects, tags and ability tasks.</summary>
    public sealed class AbilitySystem : IDisposable
    {
        public readonly GameplayAttributeSet Attributes = new GameplayAttributeSet();
        public readonly GameplayTagContainer Tags = new GameplayTagContainer();
        private readonly List<ActiveGameplayEffect> effects = new List<ActiveGameplayEffect>();
        private readonly List<GrantedAbility> abilities = new List<GrantedAbility>();
        private readonly List<AbilityActivation> activations = new List<AbilityActivation>();
        private readonly Dictionary<string, int> looseTags = new Dictionary<string, int>(StringComparer.Ordinal);
        private int nextHandle, eventDepth;
        private long sequence;
        private bool committing, disposed, ownsDeadTag;
        public string Name { get; }
        public double Time { get; private set; }
        public IReadOnlyList<ActiveGameplayEffect> ActiveEffects => effects;
        public IReadOnlyList<GrantedAbility> Abilities => abilities;
        public IReadOnlyList<AbilityActivation> ActiveAbilities => activations;
        public event Action<ActiveGameplayEffect> EffectApplied, EffectRemoved;
        public event Action<AbilityActivation> AbilityStarted, AbilityEnded;
        public event Action<GameplayCue> CueRaised;
        public event Action<GameplayEvent> EventReceived;
        public event Action<Exception> ExecutionError;

        public AbilitySystem(string name = "Actor")
        {
            Name = name;
            Attributes.ModifierProvider = AggregateModifiers;
            Attributes.Changed += OnAttributeChanged;
            Tags.Changed += OnTagChanged;
        }

        private void RequireAliveObject() { if (disposed) throw new ObjectDisposedException(Name); }
        private int NewHandle() { return ++nextHandle; }

        public void AddLooseTag(string tag)
        {
            RequireAliveObject(); GameplayTag.Validate(tag);
            int count; looseTags.TryGetValue(tag, out count); looseTags[tag] = count + 1;
            Tags.Add(tag);
        }
        public bool RemoveLooseTag(string tag)
        {
            int count;
            if (!looseTags.TryGetValue(tag, out count)) return false;
            if (count == 1) looseTags.Remove(tag); else looseTags[tag] = count - 1;
            return Tags.Remove(tag);
        }

        private IEnumerable<ResolvedModifier> AggregateModifiers()
        {
            foreach (var effect in effects)
            {
                if (effect.Period > 0f) continue;
                foreach (var modifier in effect.Modifiers)
                {
                    // A per-query value avoids mutating the captured specification during evaluation.
                    yield return new ResolvedModifier {Attribute = modifier.Attribute, Operation = modifier.Operation,
                        Magnitude = modifier.Magnitude, Priority = modifier.Priority, Sequence = modifier.Sequence, Stacks = effect.Stacks};
                }
            }
        }

        public EffectHandle ApplyEffect(GameplayEffectSpec spec)
        {
            if (spec == null) throw new ArgumentNullException(nameof(spec));
            return ApplyEffect(spec.Definition, spec.Source, spec.Level, spec.CallerMagnitudes);
        }

        public EffectHandle ApplyEffect(GameplayEffectDefinition definition, AbilitySystem source = null, int level = 1,
            IDictionary<string, float> setByCaller = null)
        {
            RequireAliveObject();
            if (definition == null) throw new ArgumentNullException(nameof(definition));
            GameplayTag.Validate(definition.Id);
            GameplayAttributeSet.RequireFinite(definition.DurationSeconds, "Duration");
            GameplayAttributeSet.RequireFinite(definition.PeriodSeconds, "Period");
            if (level < 1 || definition.MaximumStacks < 1 || definition.PeriodSeconds < 0f ||
                (definition.PeriodSeconds > 0f && definition.PeriodSeconds < 0.01f) ||
                (definition.Duration == EffectDuration.Timed && definition.DurationSeconds <= 0f))
                throw new ArgumentException("Invalid gameplay effect timing or stacking.");
            ValidateTags(definition.GrantedTags); ValidateTags(definition.RequiredTags); ValidateTags(definition.BlockedTags);
            if (!Tags.HasAll(definition.RequiredTags) || Tags.HasAny(definition.BlockedTags)) return default(EffectHandle);
            if(Tags.Has("State.ControlImmune")&&ControlImmunity.Blocks(definition))return default(EffectHandle);
            source = source ?? this;
            var resolved = ResolveModifiers(definition.Modifiers, source, level, setByCaller);
            if (definition.Duration == EffectDuration.Instant)
            {
                Attributes.Execute(resolved, 1);
                RaiseCue(definition.CueTag, source, 1f);
                return default(EffectHandle);
            }
            var previous = Attributes.Snapshot();
            ActiveGameplayEffect existing = null;
            if (definition.Stacking != EffectStacking.Independent)
                existing = effects.Find(item => item.Id == definition.Id && item.Stacking == definition.Stacking &&
                    (definition.Stacking == EffectStacking.ByTarget || ReferenceEquals(item.Source, source)));
            if (existing != null)
            {
                existing.Stacks = Math.Min(existing.MaximumStacks, existing.Stacks + 1);
                if (definition.RefreshDuration && !existing.IsInfinite) { existing.EndsAt = Time + definition.DurationSeconds; existing.DurationSeconds = definition.DurationSeconds; }
                Attributes.Notify(previous);
                if (definition.ExecuteOnApply && existing.Period > 0f) Attributes.Execute(existing.Modifiers, existing.Stacks);
                EffectApplied?.Invoke(existing);
                RaiseCue(definition.CueTag, source, existing.Stacks);
                return existing.Handle;
            }
            var active = new ActiveGameplayEffect {
                Handle = new EffectHandle(NewHandle()), Id = definition.Id, Source = source, Stacks = 1,
                IsInfinite = definition.Duration == EffectDuration.Infinite,
                EndsAt = definition.Duration == EffectDuration.Infinite ? double.PositiveInfinity : Time + definition.DurationSeconds,
                DurationSeconds = definition.DurationSeconds,
                Period = definition.PeriodSeconds, NextTick = Time + definition.PeriodSeconds,
                MaximumStacks = definition.MaximumStacks, Stacking = definition.Stacking,
                GrantedTags = (string[])definition.GrantedTags.Clone(), Modifiers = resolved, CueTag = definition.CueTag
            };
            effects.Add(active);
            foreach (var tag in active.GrantedTags) Tags.Add(tag);
            Attributes.Notify(previous);
            if (active.Period > 0f && definition.ExecuteOnApply) Attributes.Execute(active.Modifiers, active.Stacks);
            EffectApplied?.Invoke(active);
            RaiseCue(active.CueTag, source, active.Stacks);
            return active.Handle;
        }

        private ResolvedModifier[] ResolveModifiers(GameplayModifier[] modifiers, AbilitySystem source, int level,
            IDictionary<string, float> setByCaller)
        {
            if (modifiers == null) return Array.Empty<ResolvedModifier>();
            var resolved = new ResolvedModifier[modifiers.Length];
            long applicationOrder = ++sequence;
            for (int i = 0; i < modifiers.Length; i++)
            {
                var modifier = modifiers[i];
                if (modifier == null || !Attributes.Contains(modifier.Attribute))
                    throw new ArgumentException("Effect targets an undefined attribute.");
                float magnitude = modifier.Magnitude;
                if (!string.IsNullOrEmpty(modifier.SourceAttribute)) magnitude += source.Attributes.Get(modifier.SourceAttribute) * modifier.SourceCoefficient;
                if (!string.IsNullOrEmpty(modifier.SetByCaller))
                {
                    float caller;
                    if (setByCaller == null || !setByCaller.TryGetValue(modifier.SetByCaller, out caller))
                        throw new ArgumentException("Missing SetByCaller magnitude: " + modifier.SetByCaller);
                    magnitude += caller;
                }
                // Effect levels scale additive/override magnitudes. Multipliers remain dimensionless.
                if (modifier.Operation != ModifierOperation.Multiply) magnitude *= level;
                GameplayAttributeSet.RequireFinite(magnitude, "Resolved effect magnitude");
                if (modifier.Operation == ModifierOperation.Multiply && magnitude < 0f) throw new ArgumentException("Negative multiplier.");
                resolved[i] = new ResolvedModifier {Attribute = modifier.Attribute, Operation = modifier.Operation,
                    Magnitude = magnitude, Priority = modifier.Priority, Sequence = applicationOrder, Stacks = 1};
            }
            return resolved;
        }

        public bool RemoveEffect(EffectHandle handle)
        {
            var effect = effects.Find(item => item.Handle.Equals(handle));
            if (effect == null) return false;
            var previous = Attributes.Snapshot();
            effects.Remove(effect);
            foreach (var tag in effect.GrantedTags) Tags.Remove(tag);
            Attributes.Notify(previous);
            EffectRemoved?.Invoke(effect);
            return true;
        }

        public int RemoveEffectsWithTag(string query)
        {
            GameplayTag.Validate(query);
            int removed = 0;
            foreach (var effect in effects.ToArray())
                foreach (var tag in effect.GrantedTags)
                    if (GameplayTag.Matches(tag, query)) { if (RemoveEffect(effect.Handle)) removed++; break; }
            return removed;
        }

        public GrantedAbility Grant(GameplayAbilityDefinition definition, int level = 1)
        {
            RequireAliveObject();
            if (definition == null) throw new ArgumentNullException(nameof(definition));
            GameplayTag.Validate(definition.Id); GameplayTag.Validate(definition.ResolvedCooldownTag);
            if (level < 1 || abilities.Exists(item => item.Definition.Id == definition.Id)) throw new ArgumentException("Invalid level or duplicate ability id.");
            ValidateTags(definition.AbilityTags); ValidateTags(definition.RequiredTags); ValidateTags(definition.BlockedTags);
            ValidateTags(definition.ActivationTags); ValidateTags(definition.CancelOnTags);
            ValidateTags(definition.CancelAbilitiesWithTags); ValidateTags(definition.BlockAbilitiesWithTags);
            if (definition.TriggerEventTag != null) GameplayTag.Validate(definition.TriggerEventTag);
            GameplayAttributeSet.RequireFinite(definition.CooldownSeconds, "Cooldown");
            GameplayAttributeSet.RequireFinite(definition.CastSeconds, "Cast duration");
            if (definition.CooldownSeconds < 0 || definition.CastSeconds < 0) throw new ArgumentException("Negative ability timing.");
            foreach (var cost in definition.Costs)
            {
                GameplayAttributeSet.RequireFinite(cost.Value, "Cost");
                if (cost.Value < 0) throw new ArgumentException("Negative ability cost.");
            }
            var grant = new GrantedAbility {Handle = NewHandle(), Definition = definition, Level = level};
            abilities.Add(grant); return grant;
        }

        public bool Revoke(int grantHandle)
        {
            var grant = abilities.Find(item => item.Handle == grantHandle);
            if (grant == null) return false;
            foreach (var activation in activations.ToArray()) if (activation.Grant == grant) Cancel(activation.Handle);
            return abilities.Remove(grant);
        }

        public ActivationResult CanActivate(string id, AbilitySystem target = null, object payload = null)
        {
            RequireAliveObject();
            if (committing) return ActivationResult.Reject(ActivationFailure.Busy);
            var grant = abilities.Find(item => item.Definition.Id == id);
            if (grant == null) return ActivationResult.Reject(ActivationFailure.NotGranted);
            var definition = grant.Definition;
            if (activations.Exists(item => item.Grant == grant)) return ActivationResult.Reject(ActivationFailure.AlreadyActive);
            if (Tags.Has(definition.ResolvedCooldownTag)) return ActivationResult.Reject(ActivationFailure.Cooldown);
            if (!Tags.HasAll(definition.RequiredTags)) return ActivationResult.Reject(ActivationFailure.MissingTags);
            if (Tags.HasAny(definition.BlockedTags)) return ActivationResult.Reject(ActivationFailure.BlockedTags);
            foreach (var active in activations)
                foreach (var blocked in active.Context.Definition.BlockAbilitiesWithTags)
                    foreach (var tag in definition.AbilityTags)
                        if (GameplayTag.Matches(tag, blocked)) return ActivationResult.Reject(ActivationFailure.BlockedTags);
            foreach (var cost in definition.Costs)
            {
                if (!Attributes.Contains(cost.Key)) return ActivationResult.Reject(ActivationFailure.InvalidDefinition, cost.Key);
                if (Attributes.Get(cost.Key) + 0.00001f < cost.Value) return ActivationResult.Reject(ActivationFailure.InsufficientResource, cost.Key);
            }
            if (definition.ValidateTarget != null)
            {
                try
                {
                    if (!definition.ValidateTarget(ContextFor(grant, target, payload))) return ActivationResult.Reject(ActivationFailure.InvalidTarget);
                }
                catch (Exception error) { return ActivationResult.Reject(ActivationFailure.InvalidTarget, error.Message); }
            }
            return new ActivationResult();
        }

        private AbilityContext ContextFor(GrantedAbility grant, AbilitySystem target, object payload)
        { return new AbilityContext {Owner = this, Target = target, Payload = payload, Definition = grant.Definition, Level = grant.Level, StartedAt = Time}; }

        public ActivationResult TryActivate(string id, AbilitySystem target = null, object payload = null)
        {
            var check = CanActivate(id, target, payload);
            if (!check.Succeeded) return check;
            var grant = abilities.Find(item => item.Definition.Id == id);
            var definition = grant.Definition;
            var context = ContextFor(grant, target, payload);
            AbilityTask task;
            try { task = definition.TaskFactory != null ? definition.TaskFactory(context) : new WaitDelayTask(definition.CastSeconds); }
            catch (Exception error) { return ActivationResult.Reject(ActivationFailure.InvalidDefinition, error.Message); }
            if (task == null) return ActivationResult.Reject(ActivationFailure.InvalidDefinition, "Task factory returned null.");
            var activation = new AbilityActivation {Handle = NewHandle(), Context = context, Grant = grant, Task = task,
                State = ActivationState.Waiting, OwnedTags = (string[])definition.ActivationTags.Clone(),
                PaidCosts = new Dictionary<string, float>(definition.Costs, StringComparer.Ordinal)};
            committing = true;
            try
            {
                var previous = Attributes.Snapshot();
                foreach (var cost in activation.PaidCosts) Attributes.SetBaseQuiet(cost.Key, Attributes.GetBase(cost.Key) - cost.Value);
                Attributes.Notify(previous);
                if (definition.CooldownSeconds > 0f)
                    ApplyEffect(new GameplayEffectDefinition {Id = definition.ResolvedCooldownTag, Duration = EffectDuration.Timed,
                        DurationSeconds = definition.CooldownSeconds, GrantedTags = new[] {definition.ResolvedCooldownTag}}, this);
                foreach (var query in definition.CancelAbilitiesWithTags) CancelAbilitiesWithTag(query);
                activations.Add(activation);
                foreach (var tag in activation.OwnedTags) {activation.AddedOwnedTags++; Tags.Add(tag);}
                task.Start(context);
                AbilityStarted?.Invoke(activation);
            }
            catch (Exception error)
            {
                Finish(activation, ActivationState.Failed); ExecutionError?.Invoke(error);
                return new ActivationResult {Failure = ActivationFailure.ExecutionFailed, Activation = activation, Detail = error.Message};
            }
            finally {committing = false;}
            if (activation.IsActive && task.Completed) ExecuteActivation(activation);
            return new ActivationResult {Failure = activation.State == ActivationState.Failed ? ActivationFailure.ExecutionFailed : ActivationFailure.None, Activation = activation};
        }

        private void ExecuteActivation(AbilityActivation activation)
        {
            if (!activation.IsActive) return;
            try
            {
                activation.Task.Dispose();
                activation.Context.Definition.Execute?.Invoke(activation.Context);
                if (activation.IsActive) Finish(activation, ActivationState.Completed);
            }
            catch (Exception error) {Finish(activation, ActivationState.Failed); ExecutionError?.Invoke(error);}
        }

        private void Finish(AbilityActivation activation, ActivationState state)
        {
            if (!activation.IsActive) return;
            activation.State = state;
            activations.Remove(activation);
            if (state == ActivationState.Cancelled) activation.Task.Cancel(); else activation.Task.Dispose();
            for (int i = 0; i < activation.AddedOwnedTags; i++) Tags.Remove(activation.OwnedTags[i]);
            AbilityEnded?.Invoke(activation);
        }

        public bool Cancel(int activationHandle)
        {
            var activation = activations.Find(item => item.Handle == activationHandle);
            if (activation == null) return false;
            Finish(activation, ActivationState.Cancelled);
            if (activation.Context.Definition.RefundCostsOnCancel)
            {
                var previous = Attributes.Snapshot();
                foreach (var cost in activation.PaidCosts) Attributes.SetBaseQuiet(cost.Key, Attributes.GetBase(cost.Key) + cost.Value);
                Attributes.Notify(previous);
            }
            activation.Context.Definition.Cancel?.Invoke(activation.Context);
            return true;
        }

        public int CancelAll()
        {
            int count = 0;
            foreach (var activation in activations.ToArray()) if (Cancel(activation.Handle)) count++;
            return count;
        }

        public int CancelAbilitiesWithTag(string query)
        {
            GameplayTag.Validate(query); int count = 0;
            foreach (var activation in activations.ToArray())
                foreach (var tag in activation.Context.Definition.AbilityTags)
                    if (GameplayTag.Matches(tag, query)) {if (Cancel(activation.Handle)) count++; break;}
            return count;
        }

        public double CooldownRemaining(string abilityId)
        {
            var grant = abilities.Find(item => item.Definition.Id == abilityId);
            if (grant == null) return 0;
            double remaining = 0;
            foreach (var effect in effects) foreach (var tag in effect.GrantedTags)
                if (GameplayTag.Matches(tag, grant.Definition.ResolvedCooldownTag)) remaining = Math.Max(remaining, effect.Remaining(Time));
            return remaining;
        }

        public double SetCooldownRemaining(string abilityId,double seconds)
        {
            RequireAliveObject();
            if(double.IsNaN(seconds)||double.IsInfinity(seconds)||seconds<0||seconds>1000000)throw new ArgumentOutOfRangeException(nameof(seconds));
            var grant=abilities.Find(item=>item.Definition.Id==abilityId);if(grant==null)return 0;
            string tag=grant.Definition.ResolvedCooldownTag;bool found=false;
            foreach(var effect in effects.ToArray())foreach(var owned in effect.GrantedTags)
                if(GameplayTag.Matches(owned,tag)){found=true;if(seconds<=0)RemoveEffect(effect.Handle);else effect.EndsAt=Time+seconds;break;}
            if(!found&&seconds>0)ApplyEffect(new GameplayEffectDefinition{Id=tag,Duration=EffectDuration.Timed,DurationSeconds=(float)seconds,GrantedTags=new[]{tag}},this);
            return CooldownRemaining(abilityId);
        }
        public void Tick(float deltaSeconds)
        {
            RequireAliveObject(); GameplayAttributeSet.RequireFinite(deltaSeconds, nameof(deltaSeconds));
            if (deltaSeconds < 0) throw new ArgumentOutOfRangeException(nameof(deltaSeconds));
            Time += deltaSeconds;
            foreach (var effect in effects.ToArray())
            {
                if (!effects.Contains(effect)) continue;
                if (effect.Period > 0)
                {
                    double limit = Math.Min(Time, effect.EndsAt);
                    int safety = 0;
                    while (effect.NextTick <= limit + 0.0000001 && effects.Contains(effect))
                    {
                        if (++safety > 100000) throw new InvalidOperationException("Periodic effect catch-up exceeded safety budget.");
                        effect.NextTick += effect.Period;
                        Attributes.Execute(effect.Modifiers, effect.Stacks);
                        RaiseCue(effect.CueTag, effect.Source, effect.Stacks);
                    }
                }
                if (!effect.IsInfinite && Time + 0.0000001 >= effect.EndsAt) RemoveEffect(effect.Handle);
            }
            foreach (var activation in activations.ToArray())
            {
                if (!activation.IsActive) continue;
                try {activation.Task.Tick(); if (activation.Task.Completed) ExecuteActivation(activation);}
                catch (Exception error) {Finish(activation, ActivationState.Failed); ExecutionError?.Invoke(error);}
            }
        }

        private void OnTagChanged(string tag, int count)
        {
            foreach (var activation in activations.ToArray())
                if (Tags.HasAny(activation.Context.Definition.CancelOnTags)) Cancel(activation.Handle);
        }

        private void OnAttributeChanged(string attribute, float before, float after)
        {
            if (attribute != "Health") return;
            if (after <= 0f && !ownsDeadTag) {ownsDeadTag = true; AddLooseTag("State.Dead"); CancelAll();}
            else if (after > 0f && ownsDeadTag) {ownsDeadTag = false; RemoveLooseTag("State.Dead");}
        }

        public void RaiseCue(string tag, AbilitySystem source = null, float magnitude = 0f, object payload = null)
        {
            if (string.IsNullOrEmpty(tag)) return;
            GameplayTag.Validate(tag); GameplayAttributeSet.RequireFinite(magnitude, nameof(magnitude));
            CueRaised?.Invoke(new GameplayCue {Tag = tag, Source = source ?? this, Target = this, Magnitude = magnitude, Payload = payload});
        }

        public void SendEvent(GameplayEvent data)
        {
            RequireAliveObject();
            if (data == null) throw new ArgumentNullException(nameof(data));
            GameplayTag.Validate(data.Tag);
            if (eventDepth >= 16) throw new InvalidOperationException("Gameplay event recursion limit exceeded.");
            eventDepth++;
            try
            {
                EventReceived?.Invoke(data);
                foreach (var grant in abilities.ToArray())
                    if (grant.Definition.TriggerEventTag != null && GameplayTag.Matches(data.Tag, grant.Definition.TriggerEventTag))
                        TryActivate(grant.Definition.Id, data.Target, data);
            }
            finally {eventDepth--;}
        }

        private static void ValidateTags(string[] tags)
        { if (tags == null) throw new ArgumentException("Tag arrays must not be null."); foreach (var tag in tags) GameplayTag.Validate(tag); }

        public void Dispose()
        {
            if (disposed) return;
            CancelAll();
            foreach (var effect in effects.ToArray()) RemoveEffect(effect.Handle);
            Attributes.Changed -= OnAttributeChanged; Tags.Changed -= OnTagChanged;
            disposed = true;
        }
    }

    public static class DamageExecution
    {
        public static float Apply(AbilitySystem source, AbilitySystem target, float rawDamage, string damageTag = "Damage.Physical")
        {
            if (source == null || target == null) throw new ArgumentNullException();
            GameplayAttributeSet.RequireFinite(rawDamage, nameof(rawDamage));
            if (rawDamage < 0) throw new ArgumentOutOfRangeException(nameof(rawDamage));
            GameplayTag.Validate(damageTag);
            if (target.Tags.Has("State.Invulnerable") || target.Tags.Has("State.Dead")) return 0f;
            float armor = target.Attributes.Contains("Armor") ? Math.Max(0f, target.Attributes.Get("Armor")) : 0f;
            float taken=target.Attributes.Contains("DamageTakenMultiplier")?Math.Max(0,target.Attributes.Get("DamageTakenMultiplier")):1;float damage = rawDamage * 100f / (100f + armor)*taken;
            float shield = target.Attributes.Contains("Shield") ? target.Attributes.Get("Shield") : 0f;
            float absorbed = Math.Min(shield, damage);
            if (absorbed > 0f) target.Attributes.SetBase("Shield", target.Attributes.GetBase("Shield") - absorbed);
            float healthBefore = target.Attributes.Get("Health");
            target.Attributes.SetBase("Health", target.Attributes.GetBase("Health") - Math.Max(0f, damage - absorbed));
            float dealt = Math.Max(0f, healthBefore - target.Attributes.Get("Health"));
            target.RaiseCue("Cue.Hit", source, dealt + absorbed, damageTag);
            target.SendEvent(new GameplayEvent {Tag = "Event.Combat.DamageTaken", Instigator = source, Target = target, Magnitude = dealt, Payload = damageTag});
            source.SendEvent(new GameplayEvent {Tag = "Event.Combat.DamageDealt", Instigator = source, Target = target, Magnitude = dealt, Payload = damageTag});
            return dealt;
        }
    }
}
