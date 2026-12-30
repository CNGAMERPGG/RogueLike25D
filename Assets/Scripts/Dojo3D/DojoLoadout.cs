using System;
using System.Collections.Generic;
using UnityEngine;

namespace Moonwell.Dojo3D
{
    // Fusion clip IDs mirror the existing skeleton bake. The prefix moves the
    // character, the suffix plays the strike, sheathe, or (for JF) dash.
    [Serializable] internal sealed class DojoSlot
    {
        public const int MaxRank = 6;
        public string id;
        public int rank;
        public int motionRank;

        public DojoSlot(string id, int rank = 1, int motionRank = 1)
        {
            this.id = id;
            this.rank = rank;
            this.motionRank = motionRank;
        }

        public bool Fused => id.Length == 2;
        public string First => Fused ? (id[0] == 'J' ? "jump" : "dash") : id;
        public string Second => Fused ? Decode(id[1]) : null;
        public int FirstRank => Fused ? motionRank : rank;
        public int JumpRank => First == "jump" ? FirstRank : 1;
        public int DashRank => First == "dash" ? FirstRank : Second == "dash" ? rank : 1;
        public string Clip => !Fused && Code(id) != null && id != "charge" && id != "dash" ? id + rank : id;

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

        public bool Valid()
        {
            if (string.IsNullOrEmpty(id) || rank < 1 || rank > MaxRank) return false;
            if (!Fused) return Basic(id);
            return motionRank >= 1 && motionRank <= MaxRank && (id[0] == 'J' || id[0] == 'F')
                && Second != null && id != "FF";
        }

        // Return a new value on each edit. Undo snapshots can then safely share untouched slots.
        public DojoSlot Add(string move)
        {
            if (!Basic(move)) return null;
            if (Fused && First == move)
                return motionRank < MaxRank ? new DojoSlot(id, rank, motionRank + 1) : null;
            if (move == id || move == Second)
                return rank < MaxRank ? new DojoSlot(id, rank + 1, motionRank) : null;
            if (Fused) return null;

            bool addingMovement = move == "jump" || move == "dash" && id != "jump";
            string lead = addingMovement ? move : id;
            string follow = addingMovement ? id : move;
            string code = Code(follow);
            if (code == null || (lead != "jump" && lead != "dash")) return null;
            return new DojoSlot((lead == "jump" ? "J" : "F") + code,
                addingMovement ? rank : 1, addingMovement ? 1 : rank);
        }

        public DojoSlot Reduce(bool lowerLine)
        {
            if (!Fused) return rank > 1 ? new DojoSlot(id, rank - 1) : null;
            if (lowerLine)
                return rank > 1 ? new DojoSlot(id, rank - 1, motionRank) : new DojoSlot(First, motionRank);
            return motionRank > 1 ? new DojoSlot(id, rank, motionRank - 1) : new DojoSlot(Second, rank);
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
        const string OldKey = "Moonwell.Dojo3D.Combo.1", Key = "Moonwell.Dojo3D.Combo.2";
        public List<DojoSlot> left = new List<DojoSlot> { new DojoSlot("slash"), new DojoSlot("reverse"),
            new DojoSlot("rise", 3), new DojoSlot("cleave", 3) };
        public List<DojoSlot> right = new List<DojoSlot> { new DojoSlot("charge", 3), new DojoSlot("reverse", 6) };
        public List<DojoSlot> space = new List<DojoSlot> { new DojoSlot("jump") };
        public List<DojoSlot> shift = new List<DojoSlot> { new DojoSlot("dash") };

        public List<DojoSlot> Bar(int input) => input switch
        {
            0 => left, 1 => right, 2 => space, 3 => shift, _ => throw new ArgumentOutOfRangeException(nameof(input))
        };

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
                        if (s == null || !s.Valid() || actor != null && !actor.Contains(s.Clip)) return null;
                }
                return data;
            }
            catch (ArgumentException) { return null; }
        }

        public static DojoLoadout Load(DojoActor actor) =>
            Read(PlayerPrefs.GetString(Key), false, actor) ??
            Read(PlayerPrefs.GetString(OldKey), true, actor) ?? new DojoLoadout();

        public void Save()
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(this));
            PlayerPrefs.Save();
        }
    }
}
