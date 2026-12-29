using System;
using RogueLike25D.Moonwell;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RogueLike25D.GAS
{
    internal sealed partial class MoonwellView
    {
        // Selection and drops share the mouse's draft validation and undo history.
        // Only the duration of a grab differs: X picks up, X or A puts down.
        bool padHolding;
        internal bool CarryingPadCard => padHolding && heldItem.Kind != Part.Outside;

        internal void RegisterWeavePad()
        {
            Action confirm = ConfirmWeavePad;
            for (int bar = 0; bar < 4; bar++) PadTarget(WeaveTab(bar), confirm);
            if (draft.ViewingPerks) return;

            int page = draft.Page;
            if (page != WeaveTraits.Weapon)
            {
                int row = Array.IndexOf(draft.Order, page);
                int visible = page == 0 ? draft.Size(page) : Math.Min(draft.Size(page), draft.Cards.Length + 1);
                for (int i = 0; i < visible; i++) PadTarget(WeaveCell(row, i), confirm);
            }
            if (draft.HasTraits(page))
                for (int i = 0; i < WeaveTraits.Limit(page); i++) PadTarget(TraitCell(page, i), confirm);
            if (draft.PickingTraits)
            {
                for (int i = 0; i < WeaveTraits.Count(page); i++)
                {
                    var option = TraitOption(i);
                    if (option.width > 0) PadTarget(option, confirm);
                }
                return;
            }
            for (int group = 0; group < 2; group++)
            {
                bool mod = group == 1;
                int count = mod ? WeavePlan.Mods.Length : WeavePlan.Moves.Length;
                for (int i = 0; i < count; i++)
                {
                    var cell = PaletteCell(mod, i);
                    if (cell.width > 0) PadTarget(cell, confirm);
                }
            }
        }

        void FocusWeaveSelection()
        {
            if (draft.ViewingPerks) FocusPad(WeaveTab(draft.Page));
            else if (draft.PickingTraits) FocusPad(TraitCell(draft.Page, draft.TraitSlot));
            else FocusPad(WeaveCell(Array.IndexOf(draft.Order, draft.Bar), draft.Slot));
        }

        internal void ClearWeavePad()
        {
            if (padHolding) CancelWeaveDrag();
        }

        void ConfirmWeavePad()
        {
            var to = TokenAt(pointer);
            if (padHolding)
            {
                bool sort = heldItem.Kind == Part.Handle;
                bool socket = heldItem.Kind == Part.Trait || heldItem.Kind == Part.Socket;
                if (sort ? to.Kind != Part.Handle || to.Bar == WeaveTraits.Weapon :
                    socket ? to.Kind != Part.Socket || to.Bar != heldItem.Bar : to.Kind != Part.Slot)
                {
                    draft.Warning = sort ? "请选择攻击、主动或闪避页签。" :
                        socket ? "请选择本栏的专属词条槽。" : "请选择动作格，LB / RB 可跨栏。";
                    return;
                }
                var src = heldItem;
                ReleaseWeave(pointer);
                if (sort) FocusPad(WeaveTab(src.Bar));
                else FocusWeaveSelection();
                return;
            }

            if (!TakeWeave(pointer)) return;
            ReleaseWeave(pointer);
            if (draft.Warning != null) return;
            if (to.Kind == Part.Slot)
            {
                var option = PaletteCell(false, (int)draft.Selected.Move);
                if (option.width <= 0) option = PaletteCell(false, (int)WeaveMove.Weapon);
                FocusPad(option);
            }
            else if (to.Kind == Part.Socket)
            {
                int id = draft.TraitAt(to.Bar, to.Id);
                if (id < 0 || !draft.SpareTrait(to.Bar, id))
                {
                    id = -1;
                    for (int i = 0; i < WeaveTraits.Count(to.Bar); i++)
                        if (draft.SpareTrait(to.Bar, i)) { id = i; break; }
                }
                FocusPad(id >= 0 ? TraitOption(id) : TraitCell(to.Bar, to.Id));
            }
            else FocusWeaveSelection();
        }

        void CycleWeavePad(int step)
        {
            int page = draft.Page, count = 4;
            if (padHolding)
            {
                if (heldItem.Kind == Part.Socket || heldItem.Kind == Part.Trait) return;
                count = 3;
                if (heldItem.Kind == Part.Handle)
                {
                    var target = TokenAt(pointer);
                    page = target.Kind == Part.Handle && target.Bar < 3 ? target.Bar : heldItem.Bar;
                }
            }
            int row = page == WeaveTraits.Weapon ? 3 : Array.IndexOf(draft.Order, page);
            int next = (row + count + step) % count;
            int bar = next == 3 ? WeaveTraits.Weapon : draft.Order[next];
            if (padHolding && heldItem.Kind == Part.Handle) { FocusPad(WeaveTab(bar)); return; }
            if (padHolding) TrackWeave(WeaveTab(bar).center);
            else draft.OpenPage(bar);
            FocusWeaveSelection();
        }

        internal bool HandleWeavePad(Gamepad pad)
        {
            if (pad.buttonEast.wasPressedThisFrame)
            {
                if (!padHolding) return false;
                ClearWeavePad();
                FocusWeaveSelection();
            }
            else if (pad.buttonNorth.wasPressedThisFrame)
            {
                ClearWeavePad();
                draft.Undo();
                FocusWeaveSelection();
            }
            else if (pad.leftShoulder.wasPressedThisFrame || pad.rightShoulder.wasPressedThisFrame)
                CycleWeavePad(pad.leftShoulder.wasPressedThisFrame ? -1 : 1);
            else if (padHolding && (pad.buttonSouth.wasPressedThisFrame || pad.buttonWest.wasPressedThisFrame))
                ConfirmWeavePad();
            else if (pad.buttonWest.wasPressedThisFrame)
            {
                var target = TokenAt(pointer);
                if (target.Kind == Part.Handle && target.Bar == WeaveTraits.Weapon ||
                    target.Kind == Part.Slot && target.Id >= draft.Cards.Length ||
                    target.Kind == Part.Socket && draft.TraitAt(target.Bar, target.Id) < 0) return true;
                if (!TakeWeave(pointer)) return false;
                padHolding = dragging = true;
                if (target.Kind == Part.Trait) FocusPad(TraitCell(target.Bar, draft.TraitSlot));
                if (target.Kind == Part.Move || target.Kind == Part.Modifier) FocusWeaveSelection();
            }
            else return false;
            return true;
        }

        string WeavePadHelp()
        {
            if (!padHolding) return "LB / RB 切栏     A 选择     X 拿起     Y 撤销     B 返回";
            string move = heldItem.Kind == Part.Handle ? "LB / RB 选择页签" :
                heldItem.Kind == Part.Trait || heldItem.Kind == Part.Socket ? "选择词条槽" : "LB / RB 跨栏";
            return "已拿起  " + HeldWeaveName() + "      " + move + "      A / X 放置      B 取消";
        }
    }
}
