using System;
using System.Collections.Generic;
using UnityEngine;

namespace Moonwell.Dojo3D
{
    internal enum DojoEffect { None, Wave, Expand, Poise, Pull, Delay, Sunder, Multi, RecipeOnly, Seeker, Echo }

    // The editor and the move compiler share a single catalogue. Array order is
    // display order only. Saved rows and weapon rules refer to the stable IDs.
    internal static class DojoTerms
    {
        const string Path = "DojoRules/Terms";

        [Serializable] internal sealed class Card
        {
            public string id = null, name = null, caption = null, help = null, element = null, effect = null;
            public bool strike = false;
            [NonSerialized] internal string category;
            [NonSerialized] internal DojoElement affinity;
            [NonSerialized] internal DojoEffect behavior;
        }

        [Serializable] internal sealed class Group
        {
            public string id = null, name = null, help = null, note = null;
            public Card[] cards = null;
        }

        [Serializable] sealed class Catalog
        {
            public Group[] groups = null;
            public Card[] ranged = null;
            [NonSerialized] internal Dictionary<string, Card> index;
        }

        static Catalog current;
        static Catalog Current => current ??= Load();

        // Reset even when Enter Play Mode has domain reload disabled.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        internal static void Reset() => current = null;

        internal static int Count => Current.index.Count;
        internal static Group[] Groups => Current.groups;
        internal static IEnumerable<string> Actions
        {
            get
            {
                foreach (var card in Groups[0].cards) yield return card.id;
            }
        }

        internal static Card Lookup(string id) =>
            id != null && Current.index.TryGetValue(id, out var card) ? card : null;

        internal static bool Known(string id) => Lookup(id) != null;
        internal static bool Basic(string id) => Lookup(id)?.category == "action";
        internal static bool Strike(string id) => Lookup(id)?.strike == true;
        internal static bool Modifier(string id) => Lookup(id)?.category == "modifier";
        internal static DojoEffect EffectOf(string key) => Lookup(key)?.behavior ?? DojoEffect.None;
        internal static DojoElement ElementOf(string id) => Lookup(id)?.affinity ?? DojoElement.None;

        static Catalog Load()
        {
            var asset = Resources.Load<TextAsset>(Path);
            if (!asset) throw new InvalidOperationException($"Missing resource: {Path}");
            return Read(asset.text);
        }

        // Validate proposed content without replacing the live catalogue.
        internal static void Validate(string json) => Read(json);

        static Catalog Read(string json)
        {
            Catalog data;
            try { data = JsonUtility.FromJson<Catalog>(json); }
            catch (ArgumentException e) { throw new InvalidOperationException($"{Path}: {e.Message}", e); }

            // The first tab has single-line cards. The two others show captions.
            // Three tabs share the same hit boxes as the three preset pages.
            string[] layout = { "action", "modifier", "element" };
            Require(data?.groups?.Length == layout.Length, "expected action, modifier and element tabs");

            // Legacy row IDs are part of the save format. The modifier tab may
            // also contain new IDs backed by existing effects or just a recipe.
            string[] required =
            {
                "charge cleave dash guard jump reverse rise slash thrust",
                "delay expand multi poise pull sunder wave",
                "fire frost thunder wind"
            };
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            data.index = new Dictionary<string, Card>(StringComparer.Ordinal);
            var elements = DojoElement.None;
            for (int i = 0; i < layout.Length; i++)
            {
                var group = data.groups[i];
                Require(group?.id == layout[i], $"expected {layout[i]} at tab {i}");
                Require(Text(group.name) && Text(group.help) && Text(group.note), $"missing text for {group.id}");
                Require(group.cards != null && group.cards.Length is > 0 and <= 9, $"{group.id} requires 1-9 cards");
                var missing = new HashSet<string>(required[i].Split(' '), StringComparer.Ordinal);
                foreach (var card in group.cards)
                {
                    Require(Text(card?.id) && Text(card.name), $"missing id or name in {group.id}");
                    Require(card.id != "empty" && DojoMotion.Motion(card.id) == null && !HasWhitespace(card.id),
                        $"invalid or reserved term id {card.id}");
                    Require(data.index.TryAdd(card.id, card), $"duplicate term {card.id}");
                    Require(names.Add(card.name.Trim()), $"duplicate term name {card.name}");
                    Require(missing.Remove(card.id) || group.id == "modifier", $"unknown term {card.id}");
                    card.category = group.id;
                    if (group.id != "action")
                    {
                        Require(!card.strike, $"strike only applies to actions: {card.id}");
                        Require(Text(card.caption) && Text(card.help), $"missing caption or help for {card.id}");
                    }
                    if (group.id == "modifier")
                        card.behavior = Parse<DojoEffect>(card.effect, "effect", card.id);
                    else
                        Require(string.IsNullOrEmpty(card.effect), $"unexpected effect for {card.id}");

                    if (group.id != "element")
                    {
                        Require(string.IsNullOrEmpty(card.element), $"unexpected element for {card.id}");
                        continue;
                    }
                    var value = Parse<DojoElement>(card.element, "element", card.id);
                    Require((elements & value) == 0, $"duplicate element {value}");
                    elements |= value;
                    card.affinity = value;
                }
                Require(missing.Count == 0, "missing terms: " + string.Join(", ", missing));
            }
            Require(elements == (DojoElement.Thunder | DojoElement.Frost | DojoElement.Fire | DojoElement.Wind),
                "expected four distinct elements");
            // Additional ranged terms participate in the same save vocabulary
            // without taking a place in the sword's three visible groups.
            foreach (var card in data.ranged ?? Array.Empty<Card>())
            {
                Require(Text(card?.id) && Text(card.name) && Text(card.help) && Text(card.caption)
                    && !card.strike && !HasWhitespace(card.id) && card.id != "empty"
                    && DojoMotion.Motion(card.id) == null && data.index.TryAdd(card.id, card)
                    && names.Add(card.name.Trim()), "invalid or duplicate ranged term");
                card.category = "modifier";
                card.behavior = Parse<DojoEffect>(card.effect,"effect",card.id);
            }
            return data;
        }

        // Require an exact, single symbolic name. Enum.TryParse on its own
        // also accepts numeric values, comma-separated lists and zero (None).
        static T Parse<T>(string value, string field, string id) where T : struct, Enum
        {
            Require(Enum.TryParse(value, out T parsed) && !parsed.Equals(default(T)) &&
                Enum.IsDefined(typeof(T), parsed) && parsed.ToString() == value,
                $"invalid {field} for {id}: {value}");
            return parsed;
        }

        static bool HasWhitespace(string key)
        {
            foreach (char c in key) if (char.IsWhiteSpace(c)) return true;
            return false;
        }

        static bool Text(string value) => !string.IsNullOrWhiteSpace(value);
        static void Require(bool valid, string message)
        {
            if (!valid) throw new InvalidOperationException($"{Path}: {message}");
        }
    }
}
