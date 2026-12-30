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
            // Composition is commutative even though the editor preserves drop order.
            foreach (string motion in new[] { "jump", "dash" })
                foreach (string move in new[] { "slash", "reverse", "rise", "cleave", "thrust", "charge", "dash" })
                {
                    if (motion == move) continue;
                    var a = new DojoSlot(motion, 2).Add(move).Add(move).Add(move);
                    var b = new DojoSlot(move, 3).Add(motion).Add(motion);
                    Check(a.Fused && Is(a, a.id, 3, 2) && Is(b, a.id, 3, 2) &&
                        a.Row(0).id == motion && b.Row(0).id == move, "both orders fuse " + motion + " + " + move);
                }
            Check(Is(new DojoSlot("guard").Add("dash").Add("jump").Add("jump"), "JF", 1, 2) &&
                Is(new DojoSlot("charge").Add("guard").Add("dash"), "FC"), "a guard row does not block fusion");
            // Use the actual panel hit areas and a private loadout. Never touch the player's prefs.
            var d = new DojoLoadout();
            using (var panel = new DojoPanel { Open = true, Selected = 2 })
            {
                Vector2 Slot(int i) => DojoPanel.SlotRect(i).center;
                Vector2 Handle(int i) => DojoPanel.HandleRect(i).center;
                Vector2 Row(int i, int row) => DojoPanel.RowRect(i, row, d.space[i].RowCount).center;
                Vector2 Gap(int i) => DojoPanel.GapRect(i).center;
                Vector2 ActionAt(int i) => DojoPanel.ActionRect(i).center;
                void Drag(Vector2 from, Vector2 to)
                {
                    panel.BeginDrag(d, from);
                    panel.EndDrag(d, to);
                }

                const int slash = 0, reverse = 1, rise = 2, cleave = 3, thrust = 4, charge = 5,
                    guard = 6, jump = 7, dash = 8;
                Check(d.space.Count == 1 && Is(d.space[0], "jump"), "initial Space bar");
                Drag(ActionAt(cleave), Slot(0));
                Drag(ActionAt(cleave), Slot(0));
                Drag(ActionAt(jump), Slot(0));
                Drag(ActionAt(cleave), Slot(0));
                Check(d.space.Count == 1 && Is(d.space[0], "JD", 3, 2), "independent fusion ranks");

                Drag(ActionAt(slash), Slot(1));
                string beforeSwap = JsonUtility.ToJson(d);
                Vector2 upper = Row(0, 0), lower = Row(0, 1);
                Vector2 bin = DojoPanel.Bin.center;
                Drag(upper, bin);
                Check(d.space.Count == 2 && Is(d.space[0], "cleave", 3), "remove all jump stacks only");
                panel.Undo(d);
                Drag(lower, bin);
                Check(d.space.Count == 2 && Is(d.space[0], "jump", 2), "remove all cleave stacks only");
                panel.Undo(d);
                panel.BeginDrag(d, Handle(0));
                Check(panel.DragItem?.RowCount == 2 && Is(panel.DragItem, "JD", 3, 2), "handle carries the whole slot");
                panel.EndDrag(d, bin);
                Check(d.space.Count == 1 && Is(d.space[0], "slash"), "remove the entire group by its handle");
                panel.Undo(d);
                var rect = DojoPanel.SlotRect(0);
                foreach (var padding in new[] { new Vector2(rect.x + 10, Handle(0).y), new Vector2(rect.center.x, rect.yMax - 2) })
                {
                    panel.BeginDrag(d, padding);
                    Check(panel.DragItem == null, "blank area has no drag item");
                    panel.EndDrag(d, padding.y < rect.center.y ? Slot(1) : bin);
                    Check(JsonUtility.ToJson(d) == beforeSwap, "padding cannot remove or swap a slot");
                }

                panel.BeginDrag(d, lower);
                Check(panel.DragItem?.RowCount == 1 && Is(panel.DragItem, "cleave", 3), "row carries only its full stack");
                panel.EndDrag(d, Gap(1));
                Check(d.space.Count == 3 && Is(d.space[0], "jump", 2) && Is(d.space[1], "cleave", 3) &&
                    Is(d.space[2], "slash"), "split one row at the arrow");
                panel.Undo(d);
                Check(JsonUtility.ToJson(d) == beforeSwap, "undo split restores the original row order and ranks");
                Drag(lower, Slot(2));
                Check(d.space.Count == 3 && Is(d.space[0], "jump", 2) && Is(d.space[2], "cleave", 3),
                    "drop on empty space splits the row into its own slot");
                Drag(Row(2, 0), Slot(0));
                Check(JsonUtility.ToJson(d) == beforeSwap, "merge last row back without leaving a gap");

                for (int i = 0; i < 3; i++) Drag(ActionAt(cleave), Slot(1));
                Drag(lower, Row(1, 1));
                Check(d.space.Count == 2 && Is(d.space[0], "jump", 2) && d.space[0].RowCount == 1 &&
                    Is(d.space[1], "slash") && d.space[1].RowCount == 2 && d.space[1].Row(1).id == "cleave" &&
                    d.space[1].Row(1).rank == 6, "merge one stack across slots without moving either sibling");
                Drag(ActionAt(cleave), Slot(0));
                string capped = JsonUtility.ToJson(d);
                Drag(Row(0, 1), Row(1, 1));
                Check(JsonUtility.ToJson(d) == capped, "a capped destination must not consume the source row");
                for (int i = 0; i < 5; i++) panel.Undo(d); // one addition, one merge, three setup additions
                Check(JsonUtility.ToJson(d) == beforeSwap, "undo merge is atomic and rejected drops do not add history");
                Drag(Handle(0), Slot(1));
                Check(d.space.Count == 2 && Is(d.space[0], "slash") && Is(d.space[1], "JD", 3, 2),
                    "whole-slot swap lost a component or rank");
                Drag(Slot(0), Slot(0)); // click to select, then click an action
                Drag(ActionAt(reverse), ActionAt(reverse));
                Check(Is(d.space[0], "slash") && d.space[0].RowCount == 2 &&
                    d.space[0].Row(1).id == "reverse", "store conflict below first strike");
                Drag(ActionAt(reverse), Slot(0));
                Check(d.space[0].RowCount == 2 && d.space[0].Row(1).rank == 2 &&
                    Is(d.space[0], "slash"), "stack the inactive strike in place");
                Drag(Row(0, 0), bin);
                Check(Is(d.space[0], "reverse", 2), "removing first strike promotes the next at its own rank");
                panel.Undo(d);
                panel.Undo(d);
                panel.Undo(d);
                Check(d.space[0].RowCount == 1 && Is(d.space[0], "slash"), "undo conflict edits");
                panel.Undo(d);
                Check(JsonUtility.ToJson(d) == beforeSwap, "undo swap after row edits");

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
                Drag(lower, Gap(2));
                Check(JsonUtility.ToJson(d) == full, "a full bar cannot lose a row to a rejected split");
                Drag(Handle(0), Gap(5));
                Check(d.space.Count == 6 && Is(d.space[0], "thrust") && Is(d.space[1], "slash")
                    && Is(d.space[2], "reverse") && Is(d.space[3], "rise")
                    && Is(d.space[4], "JD", 2, 2) && Is(d.space[5], "charge"), "move within full bar");
                Drag(Handle(4), Gap(1));
                Check(Is(d.space[0], "thrust") && Is(d.space[1], "JD", 2, 2)
                    && Is(d.space[2], "slash") && Is(d.space[5], "charge"), "move group toward start");

                // A full bar still accepts all nine actions in one slot. Stored
                // order and the baked movement-first clip order are independent.
                foreach (int action in new[] { guard, slash, reverse, rise, cleave, thrust, dash, jump, slash })
                    Drag(ActionAt(action), Slot(5));
                var all = d.space[5];
                Check(all.RowCount == 9 && Is(all, "FH", 2), "first attack and first movement form the active pair");
                var order = new[] { "charge", "guard", "slash", "reverse", "rise", "cleave", "thrust", "dash", "jump" };
                var bounds = DojoPanel.SlotRect(5);
                float bottom = bounds.y + 12;
                for (int i = 0; i < order.Length; i++)
                {
                    var line = DojoPanel.RowRect(5, i, all.RowCount);
                    Check(all.Row(i).id == order[i] && line.xMin >= bounds.xMin && line.xMax <= bounds.xMax &&
                        line.yMin >= bottom && line.yMax <= bounds.yMax && line.height > 0 && line.width > 0,
                        "ordered, separate row inside slot " + i);
                    bottom = line.yMax;
                }
                panel.ReduceAt(d, Row(5, 2));
                Check(Is(d.space[5], "FH") && d.space[5].RowCount == 9, "decrement one copy in middle row");
                Drag(Row(5, 8), bin);
                Check(d.space[5].RowCount == 8 && d.space[5].Row(7).id == "dash", "remove only bottom row");
                panel.Undo(d);
                panel.Undo(d);
            }

            const string v1 = @"{""left"":[{""id"":""JD"",""rank"":3},{""id"":""JF"",""rank"":1}],
                ""right"":[{""id"":""FP"",""rank"":2}],""jump"":4,""dash"":5}";
            var old = DojoLoadout.Read(v1, true, null);
            Check(old != null && Is(old.space[0], "jump", 4) && Is(old.shift[0], "dash", 5)
                && Is(old.left[0], "JD", 3, 4) && Is(old.left[1], "JF", 5, 4)
                && Is(old.right[0], "FP", 2, 5), "v1 movement rank migration");
            const string v2 = @"{""left"":[{""id"":""JD"",""rank"":3,""motionRank"":2}],""right"":[],
                ""space"":[],""shift"":[{""id"":""dash"",""rank"":4,""motionRank"":1}]}";
            var migrated = DojoLoadout.Read(v2, false, null);
            Check(migrated != null && migrated.right.Count == 0 && migrated.space.Count == 0 &&
                Is(migrated.shift[0], "dash", 4) && Is(migrated.left[0], "JD", 3, 2) &&
                migrated.left[0].Row(0).id == "jump" && migrated.left[0].Row(1).rank == 3, "v2 row migration");
            string saved = JsonUtility.ToJson(d);
            var restored = DojoLoadout.Read(saved, false, null);
            Check(restored != null && JsonUtility.ToJson(restored) == saved && restored.space[5].RowCount == 9 &&
                Is(restored.space[5], "FH", 2), "multi-row save preserves order, ranks and active fusion");
            Debug.Log("[DojoWeave] OK nine rows, first attack, click, handle, row split/merge, stack, swap, insert, remove row/group, undo, reduce, capacity, saves");
        }
    }
}
#endif
