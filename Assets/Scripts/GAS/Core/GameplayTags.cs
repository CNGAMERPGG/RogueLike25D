using System;
using System.Collections.Generic;

namespace RogueLike25D.GAS.Core
{
    public static class GameplayTag
    {
        public static string Validate(string tag)
        {
            if (string.IsNullOrWhiteSpace(tag) || tag != tag.Trim() || tag.StartsWith(".", StringComparison.Ordinal)
                || tag.EndsWith(".", StringComparison.Ordinal) || tag.Contains(".."))
                throw new ArgumentException("Invalid gameplay tag: " + tag);
            foreach (char c in tag) if (!(char.IsLetterOrDigit(c) || c == '.' || c == '_'))
                throw new ArgumentException("Invalid gameplay tag: " + tag);
            return tag;
        }

        public static bool Matches(string owned, string query)
        {
            return owned == query || owned.StartsWith(query + ".", StringComparison.Ordinal);
        }
    }

    public sealed class GameplayTagContainer
    {
        private readonly Dictionary<string, int> counts = new Dictionary<string, int>(StringComparer.Ordinal);
        public event Action<string, int> Changed;
        public IEnumerable<string> ExplicitTags => counts.Keys;
        public int GetCount(string query)
        {
            GameplayTag.Validate(query);
            int total = 0;
            foreach (var entry in counts) if (GameplayTag.Matches(entry.Key, query)) total += entry.Value;
            return total;
        }
        public int GetExactCount(string tag) { int count; return counts.TryGetValue(tag, out count) ? count : 0; }
        public bool Has(string query) { return GetCount(query) > 0; }
        public bool HasAll(IEnumerable<string> queries)
        {
            if (queries != null) foreach (var query in queries) if (!Has(query)) return false;
            return true;
        }
        public bool HasAny(IEnumerable<string> queries)
        {
            if (queries != null) foreach (var query in queries) if (Has(query)) return true;
            return false;
        }
        public void Add(string tag)
        {
            GameplayTag.Validate(tag);
            int count = GetExactCount(tag) + 1;
            counts[tag] = count;
            Changed?.Invoke(tag, count);
        }
        public bool Remove(string tag)
        {
            int count = GetExactCount(tag);
            if (count == 0) return false;
            if (count == 1) counts.Remove(tag); else counts[tag] = count - 1;
            Changed?.Invoke(tag, count - 1);
            return true;
        }
    }
}
