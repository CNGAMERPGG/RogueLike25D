using System;
using System.Collections.Generic;
using UnityEngine;

namespace Moonwell.Dojo3D
{
    [Serializable] internal struct DojoRow
    {
        public string id;
        public int rank;
        public DojoRow(string id, int rank) { this.id = id; this.rank = rank; }
    }

    // Persist the authored input and the legacy playback fields. Everything
    // derived from the selected weapon is rebuilt on load or edit.
    [Serializable] internal sealed class DojoSlot
    {
        public const int MaxRank = 6;
        const int MaxStoredRows = 64; // Includes retired term IDs across content revisions.
        public string id;
        public int rank;
        public int motionRank;
        // The old save fields above are also the playable projection. Editable
        // rows retain the precise drop order, including inactive alternatives.
        [SerializeField] DojoRow[] rows;

        [NonSerialized] DojoWeaponRules profile;
        [NonSerialized] DojoPlan compiled;
        [NonSerialized] DojoSlot airborne;
        internal DojoWeaponRules Profile => profile ?? DojoWeaponRules.Default;
        internal DojoPlan Plan => compiled ??= new DojoPlan(SourceRows(), Profile);

        public DojoSlot(string id, int rank = 1, int motionRank = 1)
        {
            this.id = id;
            this.rank = rank;
            this.motionRank = motionRank;
            // Presets use the same compiler as edited rows, including recipes
            // that only need a single kind of action.
            if (id != "empty" && (Known(id) || Fused && Second != null)) Resolve();
        }

        public bool Playable => id != "empty";
        public bool HasStrike => Dominant != null;
        public bool IsPair => Plan.Pair != null;
        // A ranked movement already contains every impact. Legacy single-cut
        // movement clips still use the original damage compensation.
        public bool RankedMotion => Plan.RankedMotion;
        public string Dominant => Plan.Dominant;
        public bool Fused => DojoMotion.Motion(id) != null;
        public string First => DojoMotion.Motion(id) ?? id;
        public string Second => Fused ? DojoMotion.Main(id) : null;
        public int FirstRank => Fused ? motionRank : rank;
        public int JumpRank => First == "jump" ? FirstRank : 1;
        public int DashRank => First == "dash" ? FirstRank : Second == "dash" ? rank : 1;
        public string Clip => Plan.Clip;
        public int RowCount => rows != null && rows.Length > 0 ? rows.Length : Fused ? 2 : 1;
        public DojoRow Row(int i)
        {
            if (rows != null && rows.Length > 0) return rows[i];
            // Presets and v1/v2 saves contain a single action or a baked pair.
            return i == 0 ? new DojoRow(First, FirstRank) : new DojoRow(Second, rank);
        }

        internal static bool Basic(string key) => DojoTerms.Basic(key);
        internal static bool Modifier(string key) => DojoTerms.Modifier(key);
        internal static DojoElement ElementOf(string key) => DojoTerms.ElementOf(key);
        internal static bool Element(string key) => ElementOf(key) != DojoElement.None;
        static bool Known(string key) => DojoTerms.Known(key);

        DojoRow[] SourceRows() => rows != null && rows.Length > 0 ? rows :
            Fused ? new[] { Row(0), Row(1) } : new[] { Row(0) };

        void Resolve()
        {
            var authored = SourceRows();
            profile ??= DojoWeaponRules.Default;
            compiled = new DojoPlan(authored, profile);
            // Keep compact legacy serialization when it still describes exactly
            // the same input. Otherwise retain the source before projecting.
            if (id != compiled.Id || rank != compiled.Rank || Fused && motionRank != compiled.MotionRank)
                rows = authored;
            airborne = null;
            id = compiled.Id;
            rank = compiled.Rank;
            motionRank = compiled.MotionRank;
        }

        // Keep the original row order and copies, even when another weapon
        // would select a different action or leave a modifier unused.
        internal DojoSlot WithProfile(DojoWeaponRules rules)
        {
            if (rules == null) throw new ArgumentNullException(nameof(rules));
            if (profile == rules && compiled != null) return this;
            var slot = new DojoSlot("empty") { profile = rules, rows = SourceRows() };
            slot.Resolve();
            return slot;
        }

        internal DojoSlot AirborneStrike()
        {
            if (First != "jump" || !HasStrike) return this;
            if (airborne != null) return airborne;
            // Only the jump became unavailable. Re-evaluate the rest so a
            // dash, a grounded attack pair and all modifiers remain eligible.
            for (int i = 0; i < RowCount; i++)
                if (Row(i).id == "jump") return airborne = Reduce(i, true);
            return this;
        }

        public bool Valid()
        {
            if (rows != null && rows.Length > 0)
            {
                // A removed custom term stays inert and editable. It must not
                // invalidate the other three bindings or erase a player's setup.
                if (rows.Length > MaxStoredRows) return false;
                for (int i = 0; i < rows.Length; i++)
                {
                    var r = rows[i];
                    if (string.IsNullOrWhiteSpace(r.id) || r.id == "empty" || DojoMotion.Motion(r.id) != null
                        || r.rank < 1 || r.rank > MaxRank) return false;
                    for (int j = 0; j < i; j++) if (rows[j].id == r.id) return false;
                }
            }
            else
            {
                if (string.IsNullOrEmpty(id) || rank < 1 || rank > MaxRank) return false;
                if (Fused ? motionRank < 1 || motionRank > MaxRank || Second == null : !Basic(id)) return false;
            }
            Resolve();
            return true;
        }

        // A history entry can share old slots and rows, never mutate them in place.
        DojoSlot WithRows(DojoRow[] edited)
        {
            var slot = new DojoSlot("empty") { rows = edited, profile = profile };
            slot.Resolve();
            return slot;
        }

        public DojoSlot Add(string move, int copies = 1)
        {
            if (!Known(move) || copies < 1 || copies > MaxRank) return null;
            int at = 0;
            while (at < RowCount && Row(at).id != move) at++;
            if (at == RowCount && at >= MaxStoredRows) return null;
            if (at < RowCount && Row(at).rank + copies > MaxRank) return null;
            var edited = new DojoRow[at == RowCount ? RowCount+1 : RowCount];
            for (int i = 0; i < RowCount; i++) edited[i] = Row(i);
            edited[at] = new DojoRow(move, edited[at].rank + copies);
            return WithRows(edited);
        }

        public DojoSlot MoveRow(int from, int to)
        {
            var edited = new DojoRow[RowCount];
            for (int i = 0, dst = 0; i < RowCount; i++)
            {
                if (i == from) continue;
                if (dst == to) dst++;
                edited[dst++] = Row(i);
            }
            edited[to] = Row(from);
            return WithRows(edited);
        }

        public DojoSlot Reduce(int at, bool wholeRow = false)
        {
            bool remove = wholeRow || Row(at).rank == 1;
            if (remove && RowCount == 1) return null;
            var edited = new DojoRow[RowCount - (remove ? 1 : 0)];
            for (int i = 0, dst = 0; i < RowCount; i++)
            {
                if (i == at && remove) continue;
                var r = Row(i);
                if (i == at) r.rank--;
                edited[dst++] = r;
            }
            return WithRows(edited);
        }
    }

    internal static class DojoEdit
    {
        public const int Capacity = 6;

        public static bool Swap(List<DojoSlot> bar, int first, int second)
        {
            if ((uint)first >= bar.Count || (uint)second >= bar.Count || first == second) return false;
            (bar[first], bar[second]) = (bar[second], bar[first]);
            return true;
        }

        // Boundary is in the original list, before the dragged item is removed.
        public static bool Insert(List<DojoSlot> bar, int source, int boundary)
        {
            if ((uint)source >= bar.Count || (uint)boundary > bar.Count) return false;
            int target = source < boundary ? boundary - 1 : boundary;
            if (target == source) return false;
            var item = bar[source];
            bar.RemoveAt(source);
            bar.Insert(target, item);
            return true;
        }
    }

    [Serializable] internal sealed class DojoLoadout
    {
        const string OldKey = "Moonwell.Dojo3D.Combo.1", RowsKey = "Moonwell.Dojo3D.Combo.2";
        const string Key = "Moonwell.Dojo3D.Combo.3", WandKey = "Moonwell.Dojo3D.Astral.1";

        internal static DojoLoadout Wand(bool fresh) =>
            (!fresh ? Read(PlayerPrefs.GetString(WandKey), false, null) : null) ?? new DojoLoadout
            {
                left = new() {new("slash"),new("reverse"),new("rise"),new("cleave"),new("thrust")},
                right = new() {new("guard")},
                space = new() {new("jump"),new("jump")},
                shift = new() {new("dash")}
            };
        public List<DojoSlot> left = new List<DojoSlot> { new DojoSlot("slash"), new DojoSlot("reverse"),
            new DojoSlot("rise", 3), new DojoSlot("cleave", 3) };
        public List<DojoSlot> right = new List<DojoSlot> { new DojoSlot("charge", 3), new DojoSlot("reverse", 6) };
        public List<DojoSlot> space = new List<DojoSlot> { new DojoSlot("jump") };
        public List<DojoSlot> shift = new List<DojoSlot> { new DojoSlot("dash") };

        public List<DojoSlot> Bar(int input) => input switch
        {
            0 => left, 1 => right, 2 => space, 3 => shift, _ => throw new ArgumentOutOfRangeException(nameof(input))
        };

        // The owner supplies the equipped weapon. Never put resource objects or
        // compiled plans into PlayerPrefs, and never overwrite authored ranks.
        [NonSerialized] DojoWeaponRules profile;
        internal DojoWeaponRules Profile => profile ?? DojoWeaponRules.Default;

        internal void Equip(DojoWeaponRules rules, DojoActor actor = null)
        {
            if (rules == null) throw new ArgumentNullException(nameof(rules));
            actor?.Validate(rules);
            var bound=new DojoSlot[4][];
            for (int i = 0; i < bound.Length; i++)
            {
                var bar = Bar(i);
                bound[i]=new DojoSlot[bar.Count];
                for (int j = 0; j < bar.Count; j++) bound[i][j]=bar[j].WithProfile(rules);
            }
            // Preserve list identity for the editor and commit all four bars together.
            for(int i=0;i<bound.Length;i++)
                for(int j=0;j<bound[i].Length;j++) Bar(i)[j]=bound[i][j];
            profile = rules;
        }

        // Combat reads a compact view. Staging a modifier on its own must
        // not consume a button press or split a pair of consecutive jumps.
        [NonSerialized] List<DojoSlot>[] playable;
        public List<DojoSlot> Sequence(int input)
        {
            playable ??= new List<DojoSlot>[4];
            var sequence = playable[input] ??= new List<DojoSlot>(DojoEdit.Capacity);
            sequence.Clear();
            foreach (var slot in Bar(input))
                if (slot.Playable) sequence.Add(slot);
            return sequence;
        }

        [Serializable] sealed class Legacy
        {
            public List<DojoSlot> left = null, right = null;
            public int jump = 1, dash = 1;
        }

        // The previous editor kept movement levels outside both attack bars.
        internal static DojoLoadout Read(string json, bool legacy, DojoActor actor)
        {
            if (string.IsNullOrEmpty(json)) return null;
            try
            {
                DojoLoadout data;
                if (legacy)
                {
                    var old = JsonUtility.FromJson<Legacy>(json);
                    if (old == null || old.left == null || old.right == null) return null;
                    data = new DojoLoadout { left = old.left, right = old.right };
                    data.space[0] = new DojoSlot("jump", old.jump);
                    data.shift[0] = new DojoSlot("dash", old.dash);
                    for (int i = 0; i < 2; i++)
                        foreach (var s in data.Bar(i))
                        {
                            if (s == null || string.IsNullOrEmpty(s.id)) return null;
                            s.motionRank = !s.Fused ? 1 : s.id[0] == 'J' ? old.jump : old.dash;
                            if (s.id == "JF") s.rank = old.dash;
                        }
                }
                else data = JsonUtility.FromJson<DojoLoadout>(json);
                if (data == null) return null;
                for (int i = 0; i < 4; i++)
                {
                    var bar = data.Bar(i);
                    if (bar == null || bar.Count > DojoEdit.Capacity) return null;
                    foreach (var s in bar)
                        if (s == null || !s.Valid() || s.Playable && actor != null && !actor.Contains(s.Clip)) return null;
                }
                return data;
            }
            catch (ArgumentException) { return null; }
        }

        public static DojoLoadout Load(DojoActor actor) =>
            Read(PlayerPrefs.GetString(Key), false, actor) ??
            Read(PlayerPrefs.GetString(RowsKey), false, actor) ??
            Read(PlayerPrefs.GetString(OldKey), true, actor) ?? new DojoLoadout();

        public void Save()
        {
            PlayerPrefs.SetString(Profile.Wand ? WandKey : Key, JsonUtility.ToJson(this));
            PlayerPrefs.Save();
        }
    }
}
