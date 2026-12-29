using System;
using System.Collections.Generic;

namespace RogueLike25D.Moonwell
{
    public enum SkillKind { Empty, Weapon, Active, Passive }

    // Immutable authoring data. No player, session, resource loading or mutable cooldowns.
    public sealed class SkillDefinition
    {
        public Skill Id { get; }
        public SkillKind Kind { get; }
        public string Name { get; }
        public string Description { get; }
        public float Cooldown { get; }
        public bool Starter { get; }
        public DraftRule Draft { get; }
        public string Chain { get; }
        public SpellAction Execute { get; }
        public WeaponBehavior Weapon { get; }

        public SkillDefinition(Skill id, WeaponBehavior weapon, string name, string description, float cooldown,
            DraftRule draft, bool starter, string chain, params WeaponProfile[] strikes)
            : this(id, SkillKind.Weapon, name, description, cooldown, draft, starter, chain, strikes)
        {
            Weapon = weapon ?? throw new ArgumentNullException(nameof(weapon));
        }
        public IReadOnlyList<WeaponProfile> Strikes { get; }

        public SkillDefinition(Skill id, string name, string description, float cooldown,
            DraftRule draft, SpellAction execute, bool starter = false)
            : this(id, SkillKind.Active, name, description, cooldown, draft, starter)
        {
            Execute = execute ?? throw new ArgumentNullException(nameof(execute));
        }

        public SkillDefinition(Skill id, SkillKind kind, string name, string description, float cooldown,
            DraftRule draft, bool starter = true, string chain = null, params WeaponProfile[] strikes)
        {
            if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(description) ||
                cooldown < 0 || float.IsNaN(cooldown) || float.IsInfinity(cooldown))
                throw new ArgumentException("Invalid skill metadata: " + id);
            if (kind == SkillKind.Weapon ? strikes.Length == 0 || string.IsNullOrEmpty(chain) : strikes.Length != 0)
                throw new ArgumentException("Invalid attack chain: " + id);
            Id = id; Kind = kind; Name = name; Description = description; Cooldown = cooldown;
            Starter = starter; Draft = draft; Chain = chain;
            Strikes = Array.AsReadOnly((WeaponProfile[])strikes.Clone());
        }
    }

    // Stable numeric IDs preserve snapshots and deterministic ordering across source file moves.
    public static class SkillCatalog
    {
        static readonly Dictionary<Skill, SkillDefinition> byId = new Dictionary<Skill, SkillDefinition>();
        static readonly Dictionary<SkillKind, IReadOnlyList<Skill>> starters = new Dictionary<SkillKind, IReadOnlyList<Skill>>();
        public static IReadOnlyList<SkillDefinition> All { get; }
        public static int WeaponCount { get; }
        public static int LevelCapacity { get; }

        static SkillCatalog()
        {
            var entries = new List<SkillDefinition>();
            WarriorSkills.Register(entries);
            WarriorWeapons.Register(entries);
            entries.Sort((a, b) => ((int)a.Id).CompareTo((int)b.Id));
            byId.Add(Skill.None, new SkillDefinition(Skill.None, SkillKind.Empty, "空槽", "过关后选择新技能", 0, default, false));
            foreach (var entry in entries)
            {
                if (!Enum.IsDefined(typeof(Skill), entry.Id) || (int)entry.Id <= 0 ||
                    (entry.Kind == SkillKind.Weapon && entry.Weapon == null) ||
                    entry.Kind == SkillKind.Empty || entry.Draft.FirstRoom < 1 || byId.ContainsKey(entry.Id))
                    throw new InvalidOperationException("Invalid or duplicate skill: " + entry.Id);
                byId.Add(entry.Id, entry);
                if (entry.Kind == SkillKind.Weapon) WeaponCount++;
            }
            if (byId.Count != Enum.GetValues(typeof(Skill)).Length)
                throw new InvalidOperationException("Missing definition or duplicate numeric skill ID");
            LevelCapacity = (int)entries[entries.Count - 1].Id + 1;
            All = entries.AsReadOnly();
            foreach (SkillKind kind in Enum.GetValues(typeof(SkillKind)))
            {
                var ids = new List<Skill>();
                foreach (var entry in entries) if (entry.Starter && entry.Kind == kind) ids.Add(entry.Id);
                starters.Add(kind, ids.AsReadOnly());
            }
        }

        public static SkillDefinition Get(Skill id) => byId[id];
        public static bool Is(Skill id, SkillKind kind) => byId.TryGetValue(id, out var entry) && entry.Kind == kind;
        public static bool CanStart(Skill id, SkillKind kind) => Is(id, kind) && Get(id).Starter;
        public static IReadOnlyList<Skill> Starters(SkillKind kind) => starters[kind];
    }
}
