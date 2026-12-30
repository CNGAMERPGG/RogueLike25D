#if DEBUG || UNITY_EDITOR
using System;
using UnityEngine;

namespace Moonwell.Dojo3D
{
    internal static class DojoWeaveCheck
    {
        static void Check(bool ok, string detail)
        {
            if (!ok) throw new InvalidOperationException("[DojoWeave] " + detail);
        }

        static bool Is(DojoSlot slot, string id, int rank = 1, int motion = 1) =>
            slot.id == id && slot.rank == rank && slot.motionRank == motion;

        public static void Run()
        {
            // Use the actual panel hit areas and a private loadout. Never touch the player's prefs.
            var d = new DojoLoadout();
            using (var panel = new DojoPanel { Open = true, Selected = 2 })
            {
                Vector2 Slot(int i) => DojoPanel.SlotRect(i).center;
                Vector2 Gap(int i) => DojoPanel.GapRect(i).center;
                Vector2 ActionAt(int i) => DojoPanel.ActionRect(i).center;
                void Drag(Vector2 from, Vector2 to)
                {
                    panel.BeginDrag(d, from);
                    panel.EndDrag(d, to);
                }

                const int slash = 0, reverse = 1, rise = 2, cleave = 3, thrust = 4, charge = 5, jump = 7;
                Check(d.space.Count == 1 && Is(d.space[0], "jump"), "initial Space bar");
                Drag(ActionAt(cleave), Slot(0));
                Drag(ActionAt(cleave), Slot(0));
                Drag(ActionAt(jump), Slot(0));
                Drag(ActionAt(cleave), Slot(0));
                Check(d.space.Count == 1 && Is(d.space[0], "JD", 3, 2), "independent fusion ranks");

                Drag(ActionAt(slash), Slot(1));
                string beforeSwap = JsonUtility.ToJson(d);
                Vector2 upper = Slot(0) + Vector2.down * 12, lower = Slot(0) + Vector2.up * 18;
                Vector2 bin = DojoPanel.Bin.center;
                Drag(upper, bin);
                Check(d.space.Count == 2 && Is(d.space[0], "cleave", 3), "remove all jump stacks only");
                panel.Undo(d);
                Drag(lower, bin);
                Check(d.space.Count == 2 && Is(d.space[0], "jump", 2), "remove all cleave stacks only");
                panel.Undo(d);
                foreach (float offset in new[] { -57f, 57f }) // top handle and bottom padding
                {
                    Drag(Slot(0) + Vector2.up * offset, bin);
                    Check(d.space.Count == 1 && Is(d.space[0], "slash"), "remove the entire group");
                    panel.Undo(d);
                }
                Check(JsonUtility.ToJson(d) == beforeSwap, "undo removal restores every stack");
                Drag(lower, Slot(1));
                Check(d.space.Count == 2 && Is(d.space[0], "slash") && Is(d.space[1], "JD", 3, 2),
                    "whole-slot swap lost a component or rank");
                Drag(ActionAt(reverse), Slot(0));
                Check(Is(d.space[0], "slash"), "conflicting reverse replaced slash");
                panel.Undo(d);
                Check(JsonUtility.ToJson(d) == beforeSwap, "undo swap after rejected edit");

                panel.ReduceAt(d, lower);
                Check(Is(d.space[0], "JD", 2, 2), "lower-line reduction affected jump");
                Drag(ActionAt(thrust), Gap(1));
                Check(d.space.Count == 3 && Is(d.space[0], "JD", 2, 2) && Is(d.space[1], "thrust")
                    && Is(d.space[2], "slash"), "palette insertion between occupied slots");

                Drag(ActionAt(reverse), Slot(3));
                Drag(ActionAt(rise), Slot(4));
                Drag(ActionAt(charge), Slot(5));
                Check(d.space.Count == DojoEdit.Capacity, "fill all slots");
                string full = JsonUtility.ToJson(d);
                Drag(ActionAt(jump), Gap(1));
                Check(JsonUtility.ToJson(d) == full, "new insertion displaced a full bar");
                Drag(upper, Gap(5));
                Check(d.space.Count == 6 && Is(d.space[0], "thrust") && Is(d.space[1], "slash")
                    && Is(d.space[2], "reverse") && Is(d.space[3], "rise")
                    && Is(d.space[4], "JD", 2, 2) && Is(d.space[5], "charge"), "move within full bar");
                Drag(Slot(4), Gap(1));
                Check(Is(d.space[0], "thrust") && Is(d.space[1], "JD", 2, 2)
                    && Is(d.space[2], "slash") && Is(d.space[5], "charge"), "move group toward start");
            }

            const string v1 = @"{""left"":[{""id"":""JD"",""rank"":3},{""id"":""JF"",""rank"":1}],
                ""right"":[{""id"":""FP"",""rank"":2}],""jump"":4,""dash"":5}";
            var old = DojoLoadout.Read(v1, true, null);
            Check(old != null && Is(old.space[0], "jump", 4) && Is(old.shift[0], "dash", 5)
                && Is(old.left[0], "JD", 3, 4) && Is(old.left[1], "JF", 5, 4)
                && Is(old.right[0], "FP", 2, 5), "v1 movement rank migration");
            string v2 = JsonUtility.ToJson(d);
            var restored = DojoLoadout.Read(v2, false, null);
            Check(restored != null && JsonUtility.ToJson(restored) == v2, "v2 round trip");
            Debug.Log("[DojoWeave] OK drag, stack, swap, insert, remove row/group, undo, reduce, capacity, saves");
        }
    }
}
#endif
