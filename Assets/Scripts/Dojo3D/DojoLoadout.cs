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

    // Fusion clip IDs mirror the existing skeleton bake. The prefix moves the
    // character, the suffix plays the strike, sheathe, or (for JF) dash.
    [Serializable] internal sealed class DojoSlot
    {
        public const int MaxRank = 6;
        public string id;
        public int rank;
        public int motionRank;
        // The old save fields above are also the playable projection. Editable
        // rows retain the precise drop order, including inactive alternatives.
        [SerializeField] DojoRow[] rows;

        public DojoSlot(string id, int rank = 1, int motionRank = 1)
        {
            this.id = id;
            this.rank = rank;
            this.motionRank = motionRank;
            if (Modifier(id) || Element(id))
            {
                rows = new[] { new DojoRow(id, rank) };
                Resolve();
            }
        }

        public bool Playable => id != "empty";
        public bool HasStrike => IsStrike(Second ?? First);
        public bool Fused => id.Length == 2;
        public string First => Fused ? (id[0] == 'J' ? "jump" : "dash") : id;
        public string Second => Fused ? Decode(id[1]) : null;
        public int FirstRank => Fused ? motionRank : rank;
        public int JumpRank => First == "jump" ? FirstRank : 1;
        public int DashRank => First == "dash" ? FirstRank : Second == "dash" ? rank : 1;
        public string Clip => !Fused && Code(id) != null && id != "charge" && id != "dash" ? id + rank : id;
        public int RowCount => rows != null && rows.Length > 0 ? rows.Length : Fused ? 2 : 1;
        public DojoRow Row(int i)
        {
            if (rows != null && rows.Length > 0) return rows[i];
            // Presets and v1/v2 saves contain a single action or a baked pair.
            return i == 0 ? new DojoRow(First, FirstRank) : new DojoRow(Second, rank);
        }

        static string Code(string move) => move switch
        {
            "slash" => "H", "reverse" => "R", "rise" => "U", "cleave" => "D",
            "thrust" => "P", "charge" => "C", "dash" => "F", _ => null
        };
        static string Decode(char code) => code switch
        {
            'H' => "slash", 'R' => "reverse", 'U' => "rise", 'D' => "cleave",
            'P' => "thrust", 'C' => "charge", 'F' => "dash", _ => null
        };
        public static bool Basic(string move) => move == "jump" || move == "guard" || Code(move) != null;

        static bool IsStrike(string move) => move is "slash" or "reverse" or "rise" or "cleave" or "thrust";
        public static bool Modifier(string move) =>
            move is "wave" or "expand" or "poise" or "pull" or "delay" or "sunder" or "multi";
        public static DojoElement ElementOf(string move) => move switch
        {
            "thunder" => DojoElement.Thunder, "frost" => DojoElement.Frost,
            "fire" => DojoElement.Fire, "wind" => DojoElement.Wind, _ => DojoElement.None
        };
        public static bool Element(string move) => ElementOf(move) != DojoElement.None;
        static bool Known(string move) => Basic(move) || Modifier(move) || Element(move);

        // Resolve once on edit/load, not in the per-frame combat loop. Movement
        // may modify the first strike. A later strike never replaces it.
        void Resolve()
        {
            int first = -1, movement = -1, strike = -1, charge = -1, leap = -1;
            for (int i = 0; i < rows.Length; i++)
            {
                string move = rows[i].id;
                if (!Basic(move)) continue;
                if (first < 0) first = i;
                if (move == "jump" || move == "dash")
                {
                    if (movement < 0) movement = i;
                    else leap = i;
                }
                else if (move == "charge") charge = i;
                else if (move != "guard" && strike < 0) strike = i;
            }
            // Standalone modifiers are editable even before an action is added.
            if (first < 0)
            {
                id = "empty";
                motionRank = rank = 1;
                return;
            }
            // Without a strike, take the first available movement pair. An
            // unrelated guard row must not prevent a leap or a moving charge.
            if (strike < 0 && leap >= 0 && (charge < 0 || leap < charge))
            {
                id = "JF";
                bool jumpFirst = rows[movement].id == "jump";
                motionRank = rows[jumpFirst ? movement : leap].rank;
                rank = rows[jumpFirst ? leap : movement].rank;
                return;
            }
            int main = strike >= 0 ? strike : charge;
            bool paired = main >= 0 && movement >= 0;
            var active = rows[paired ? main : strike >= 0 ? strike : first];
            id = active.id;
            rank = active.rank;
            motionRank = 1;
            if (paired)
            {
                id = (rows[movement].id == "jump" ? "J" : "F") + Code(id);
                motionRank = rows[movement].rank;
            }
        }

        public bool Valid()
        {
            if (rows != null && rows.Length > 0)
            {
                if (rows.Length > 20) return false;
                for (int i = 0; i < rows.Length; i++)
                {
                    var r = rows[i];
                    if (!Known(r.id) || r.rank < 1 || r.rank > MaxRank) return false;
                    for (int j = 0; j < i; j++) if (rows[j].id == r.id) return false;
                }
                Resolve();
                if (!Playable) return true;
            }
            if (string.IsNullOrEmpty(id) || rank < 1 || rank > MaxRank) return false;
            if (!Fused) return Basic(id);
            return motionRank >= 1 && motionRank <= MaxRank && (id[0] == 'J' || id[0] == 'F')
                && Second != null && id != "FF";
        }

        // A history entry can share old slots and rows, never mutate them in place.
        DojoSlot WithRows(DojoRow[] edited)
        {
            var slot = new DojoSlot(id) { rows = edited };
            slot.Resolve();
            return slot;
        }

        public DojoSlot Add(string move, int copies = 1)
        {
            if (!Known(move) || copies < 1 || copies > MaxRank) return null;
            int at = 0;
            while (at < RowCount && Row(at).id != move) at++;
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
        const string Key = "Moonwell.Dojo3D.Combo.3";
        public List<DojoSlot> left = new List<DojoSlot> { new DojoSlot("slash"), new DojoSlot("reverse"),
            new DojoSlot("rise", 3), new DojoSlot("cleave", 3) };
        public List<DojoSlot> right = new List<DojoSlot> { new DojoSlot("charge", 3), new DojoSlot("reverse", 6) };
        public List<DojoSlot> space = new List<DojoSlot> { new DojoSlot("jump") };
        public List<DojoSlot> shift = new List<DojoSlot> { new DojoSlot("dash") };

        public List<DojoSlot> Bar(int input) => input switch
        {
            0 => left, 1 => right, 2 => space, 3 => shift, _ => throw new ArgumentOutOfRangeException(nameof(input))
        };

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
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(this));
            PlayerPrefs.Save();
        }
    }
}
