using System;
using System.Collections.Generic;

namespace RogueLike25D.GAS.Core
{
    public enum ModifierOperation { Add, Multiply, Override }

    public sealed class GameplayModifier
    {
        public string Attribute;
        public ModifierOperation Operation;
        public float Magnitude;
        public string SourceAttribute;
        public float SourceCoefficient;
        public string SetByCaller;
        public int Priority;
        public GameplayModifier() { }
        public GameplayModifier(string attribute, ModifierOperation operation, float magnitude)
        { Attribute = attribute; Operation = operation; Magnitude = magnitude; }
    }

    internal sealed class ResolvedModifier
    {
        public string Attribute;
        public ModifierOperation Operation;
        public float Magnitude;
        public int Priority, Stacks;
        public long Sequence;
    }

    public sealed class GameplayAttributeSet
    {
        private sealed class Entry { public float Base, Min, Max; public string MaximumAttribute; }
        private readonly Dictionary<string, Entry> entries = new Dictionary<string, Entry>(StringComparer.Ordinal);
        internal Func<IEnumerable<ResolvedModifier>> ModifierProvider;
        public event Action<string, float, float> Changed;
        public IEnumerable<string> Names => entries.Keys;
        public bool Contains(string attribute) { return entries.ContainsKey(attribute); }

        internal static void RequireFinite(float value, string label)
        {
            if (float.IsNaN(value) || float.IsInfinity(value)) throw new ArgumentOutOfRangeException(label);
        }

        public void Define(string name, float value, float min = 0f, float max = 1000000000f, string maximumAttribute = null)
        {
            GameplayTag.Validate(name);
            RequireFinite(value, name); RequireFinite(min, name); RequireFinite(max, name);
            if (max < min || maximumAttribute == name) throw new ArgumentException("Invalid attribute bounds.");
            if (entries.ContainsKey(name)) throw new InvalidOperationException("Attribute already exists: " + name);
            entries.Add(name, new Entry {Base = Math.Max(min, Math.Min(max, value)), Min = min, Max = max, MaximumAttribute = maximumAttribute});
            Changed?.Invoke(name, 0f, Get(name));
        }

        public float GetBase(string name) { return EntryFor(name).Base; }
        public float Get(string name) { return Evaluate(name, new HashSet<string>()); }
        private Entry EntryFor(string name)
        {
            Entry entry;
            if (!entries.TryGetValue(name, out entry)) throw new KeyNotFoundException("Undefined attribute: " + name);
            return entry;
        }

        private float Evaluate(string name, HashSet<string> visiting)
        {
            var entry = EntryFor(name);
            if (!visiting.Add(name)) throw new InvalidOperationException("Cyclic attribute limits: " + name);
            double add = 0, multiply = 1;
            ResolvedModifier winner = null;
            if (ModifierProvider != null) foreach (var modifier in ModifierProvider())
            {
                if (modifier.Attribute != name) continue;
                if (modifier.Operation == ModifierOperation.Add) add += modifier.Magnitude * modifier.Stacks;
                else if (modifier.Operation == ModifierOperation.Multiply) multiply *= Math.Pow(modifier.Magnitude, modifier.Stacks);
                else if (winner == null || modifier.Priority > winner.Priority ||
                         (modifier.Priority == winner.Priority && modifier.Sequence > winner.Sequence)) winner = modifier;
            }
            double calculated = winner != null ? winner.Magnitude : (entry.Base + add) * multiply;
            float upper = entry.Max;
            if (entry.MaximumAttribute != null && entries.ContainsKey(entry.MaximumAttribute))
                upper = Math.Min(upper, Evaluate(entry.MaximumAttribute, visiting));
            visiting.Remove(name);
            if (double.IsNaN(calculated) || double.IsInfinity(calculated)) throw new InvalidOperationException("Attribute overflow: " + name);
            return (float)Math.Max(entry.Min, Math.Min(Math.Max(entry.Min, upper), calculated));
        }

        public void SetBase(string name, float value)
        {
            RequireFinite(value, name);
            var previous = Snapshot();
            SetBaseQuiet(name, value);
            Notify(previous);
        }

        internal void SetBaseQuiet(string name, float value)
        {
            RequireFinite(value, name);
            var entry = EntryFor(name);
            float upper = entry.MaximumAttribute != null && entries.ContainsKey(entry.MaximumAttribute)
                ? Math.Min(entry.Max, Get(entry.MaximumAttribute)) : entry.Max;
            entry.Base = Math.Max(entry.Min, Math.Min(Math.Max(entry.Min, upper), value));
        }

        internal Dictionary<string, float> Snapshot()
        {
            var values = new Dictionary<string, float>(StringComparer.Ordinal);
            foreach (var name in entries.Keys) values.Add(name, Get(name));
            return values;
        }

        internal void Notify(Dictionary<string, float> previous)
        {
            // Resource caps remove excess base value too, so expired max-health buffs cannot store hidden health.
            foreach (var entry in entries)
                if (entry.Value.MaximumAttribute != null) SetBaseQuiet(entry.Key, entry.Value.Base);
            var changes = new List<Tuple<string, float, float>>();
            foreach (var name in entries.Keys)
            {
                float before; previous.TryGetValue(name, out before);
                float after = Get(name);
                if (Math.Abs(before - after) > 0.00001f) changes.Add(Tuple.Create(name, before, after));
            }
            foreach (var change in changes) Changed?.Invoke(change.Item1, change.Item2, change.Item3);
        }

        internal void Execute(IList<ResolvedModifier> modifiers, int stacks)
        {
            var before = Snapshot();
            foreach (var modifier in modifiers)
            {
                float value = GetBase(modifier.Attribute);
                if (modifier.Operation == ModifierOperation.Add) value += modifier.Magnitude * stacks;
                else if (modifier.Operation == ModifierOperation.Multiply) value *= (float)Math.Pow(modifier.Magnitude, stacks);
                else value = modifier.Magnitude;
                SetBaseQuiet(modifier.Attribute, value);
            }
            Notify(before);
        }
    }
}
