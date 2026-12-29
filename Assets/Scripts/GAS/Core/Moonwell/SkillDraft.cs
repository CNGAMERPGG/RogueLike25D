using System;
using System.Collections.Generic;
using static RogueLike25D.Moonwell.Skill;

namespace RogueLike25D.Moonwell
{
    public readonly struct DraftRule
    {
        public readonly int FirstRoom;
        public readonly bool Featured;
        readonly int baseWeight, delayUntil;
        readonly bool scales;
        readonly Skill delayedBy;

        public DraftRule(int weight, int firstRoom = 1, bool featured = false, bool scales = false,
            Skill delayedBy = None, int delayUntil = 0)
        {
            if (weight <= 0 || firstRoom < 1) throw new ArgumentOutOfRangeException();
            baseWeight = weight; FirstRoom = firstRoom; Featured = featured; this.scales = scales;
            this.delayedBy = delayedBy; this.delayUntil = delayUntil;
        }
        public static DraftRule Standard => new DraftRule(3);
        public static DraftRule Weapon => new DraftRule(4);
        public static DraftRule Midgame => new DraftRule(5, 6, featured: true);
        public static DraftRule Scaling(int firstRoom = 1) => new DraftRule(1, firstRoom, scales: true);
        public DraftRule WithDelay(Skill skill, int untilRoom) =>
            new DraftRule(baseWeight, FirstRoom, Featured, scales, skill, untilRoom);

        public int Weight(int room, Fighter owner)
        {
            if (room < FirstRoom || room < delayUntil && delayedBy != None && owner.Rank(delayedBy) > 0) return 0;
            return baseWeight + (scales ? room / 4 : 0);
        }
    }

    // History stores at most three new picks per hand, independent of the numeric ID range.
    [Serializable]
    public struct DraftHand
    {
        public Skill First, Second, Third;
        public bool Empty => First == None;
        public bool Contains(Skill id) => id != None && (First == id || Second == id || Third == id);
        public bool Overlaps(DraftHand other) => Contains(other.First) || Contains(other.Second) || Contains(other.Third);
        internal void Add(Skill id)
        {
            if (First == None) First = id;
            else if (Second == None) Second = id;
            else if (Third == None) Third = id;
            else throw new InvalidOperationException("Draft hand is full");
        }
    }

    internal static class SkillDraft
    {
        internal static Offer[] Deal(Fighter f, int room, Func<int, int> roll)
        {
            var result = new List<Offer>();
            // One opportunity to improve an equipped skill, plus open draws even at full slots.
            var upgrades = new List<Skill>();
            for (int i = 1; i < 5; i++) if (f.Slots[i] != None && f.Rank(f.Slots[i]) < BladeSession.RankCap(room)) upgrades.Add(f.Slots[i]);
            if (upgrades.Count > 0)
            {
                if (upgrades.Count > 1) upgrades.Remove(f.LastUpgrade);
                var id = upgrades[roll(upgrades.Count)];
                f.LastUpgrade = id;
                result.Add(new Offer(id, f.Rank(id) + 1));
            }
            var bag = new List<Skill>();
            foreach (var entry in SkillCatalog.All)
            {
                var id = entry.Id;
                if (Array.IndexOf(f.Slots, id) >= 0 || f.LastDraft.Contains(id) || f.OlderDraft.Contains(id)) continue;
                int weight = entry.Draft.Weight(room, f);
                if (weight == 0) continue;
                if (Blades.Active(id) && f.Slots[2] == None || Blades.Passive(id) && f.Slots[4] == None) weight *= 2;
                for (int j = 0; j < weight; j++) bag.Add(id);
            }
            f.OlderDraft = f.LastDraft;
            f.LastDraft = default;
            while (result.Count < 3)
            {
                // The first midgame draft slot introduces a new mechanic when possible.
                var fresh = room >= 6 && room <= 14 && f.LastDraft.Empty ? bag.FindAll(x => SkillCatalog.Get(x).Draft.Featured) : null;
                var source = fresh != null && fresh.Count > 0 ? fresh : bag;
                if (source.Count == 0) throw new InvalidOperationException("Insufficient eligible draft entries");
                Skill id = source[roll(source.Count)];
                f.LastDraft.Add(id);
                bag.RemoveAll(x => x == id);
                if (Blades.Weapon(id)) bag.RemoveAll(Blades.Weapon);
                int rank = 1;
                if (!Blades.Weapon(id))
                    for (int j = 1; j < BladeSession.RankCap(room) - 1; j++) if (roll(100) < Math.Min(80, room * 4)) rank++;
                result.Add(new Offer(id, rank));
            }
            // Keep the guaranteed upgrade in slot one.
            return result.ToArray();
        }
    }
}
