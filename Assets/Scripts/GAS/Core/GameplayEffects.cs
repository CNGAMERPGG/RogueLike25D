using System;
using System.Collections.Generic;

namespace RogueLike25D.GAS.Core
{
    public enum EffectDuration { Instant, Timed, Infinite }
    public enum EffectStacking { Independent, BySource, ByTarget }

    public sealed class GameplayEffectDefinition
    {
        public string Id;
        public EffectDuration Duration = EffectDuration.Instant;
        public float DurationSeconds;
        public float PeriodSeconds;
        public int MaximumStacks = 1;
        public EffectStacking Stacking = EffectStacking.Independent;
        public bool RefreshDuration = true;
        public bool ExecuteOnApply;
        public string[] GrantedTags = Array.Empty<string>();
        public string[] RequiredTags = Array.Empty<string>();
        public string[] BlockedTags = Array.Empty<string>();
        public string CueTag;
        public GameplayModifier[] Modifiers = Array.Empty<GameplayModifier>();
    }

    public sealed class GameplayEffectSpec
    {
        public GameplayEffectDefinition Definition {get; private set;}
        public AbilitySystem Source {get; private set;}
        public int Level {get; private set;}
        internal readonly Dictionary<string, float> CallerMagnitudes;
        public GameplayEffectSpec(GameplayEffectDefinition definition, AbilitySystem source = null, int level = 1,
            IDictionary<string, float> setByCaller = null)
        {
            Definition = definition ?? throw new ArgumentNullException(nameof(definition));
            Source = source; Level = level;
            CallerMagnitudes = setByCaller == null ? new Dictionary<string,float>() : new Dictionary<string,float>(setByCaller);
        }
        public float Magnitude(string tag) {return CallerMagnitudes[tag];}
    }

    public struct EffectHandle : IEquatable<EffectHandle>
    {
        public readonly int Value;
        public EffectHandle(int value) { Value = value; }
        public bool IsValid => Value > 0;
        public bool Equals(EffectHandle other) { return Value == other.Value; }
        public override bool Equals(object other) { return other is EffectHandle && Equals((EffectHandle)other); }
        public override int GetHashCode() { return Value; }
    }

    public sealed class ActiveGameplayEffect
    {
        public EffectHandle Handle { get; internal set; }
        public string Id { get; internal set; }
        public AbilitySystem Source { get; internal set; }
        public int Stacks { get; internal set; }
        public double EndsAt { get; internal set; }
        public float DurationSeconds { get; internal set; }
        public bool IsInfinite { get; internal set; }
        public float Period { get; internal set; }
        public string[] GrantedTags { get; internal set; }
        internal ResolvedModifier[] Modifiers;
        internal double NextTick;
        internal int MaximumStacks;
        internal EffectStacking Stacking;
        internal string CueTag;
        public double Remaining(double now) { return IsInfinite ? double.PositiveInfinity : Math.Max(0, EndsAt - now); }
    }

    public sealed class GameplayCue
    {
        public string Tag;
        public AbilitySystem Source, Target;
        public float Magnitude;
        public object Payload;
    }

    public sealed class GameplayEvent
    {
        public string Tag;
        public AbilitySystem Instigator, Target;
        public float Magnitude;
        public object Payload;
    }
}
