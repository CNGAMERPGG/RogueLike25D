using System;
using System.Collections.Generic;
using RogueLike25D.Moonwell;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RogueLike25D.GAS
{
    internal sealed partial class MoonwellView
    {
        internal bool padMode, padMissing;
        bool layoutOnly;
        readonly List<(Rect area, Action click)> padItems = new List<(Rect, Action)>();
        int padIndex = -1, padScreen = -1;
        int heldDirection;
        float nextRepeat;
        Rect? padRequest;
        internal Rect SelectedPadArea => padIndex >= 0 && padIndex < padItems.Count ? padItems[padIndex].area : default;

        int MenuId => Practice != null ? 35 : shopOpen ? 4 : Mode == Phase.Setup ? (choosingWeapon ? 2 : 1) :
            rulesOpen ? 3 : InRoom ? (paused ? 5 : 0) : Mode != Phase.Reward ? 6 :
            replacing >= 0 ? 20 + replacing : 10 + (int)Self.Page;

        internal void ResetPadMenu()
        {
            padScreen = padIndex = -1;
            padRequest = null;
            heldDirection = 0;
            padItems.Clear();
            ClearWeavePad();
        }

        void PadTarget(Rect area, Action click = null)
        {
            if (padMode && area.width > 0 && area.height > 0) padItems.Add((area, click));
        }
        void FocusPad(Rect area)
        {
            if (area.width > 0 && area.height > 0) padRequest = area;
        }

        Vector2 DefaultPadPoint()
        {
            if (Practice != null) return PracticeDefault;
            float x = (w - 1110) * .5f, y = (h - 690) * .5f;
            if (shopOpen) return BuyArea(0).center;
            if (Mode == Phase.Setup) return choosingWeapon
                ? new Vector2(x + starterStyle * 224 + 107, y + 302)
                : new Vector2(x + 104, y + 627);
            if (rulesOpen) return WeaveCell(Array.IndexOf(draft.Order, draft.Bar), draft.Slot).center;
            if (InRoom) return new Vector2(w / 2 + 358, h / 2 + 297);
            if (Mode == Phase.Reward && replacing >= 0) return new Vector2(w / 2 - 310, h / 2 + 140);
            return new Vector2(w / 2, h / 2 + 40);
        }

        // Build hit regions from the very same menu as the mouse. On entry a pad can
        // send a command before IMGUI's next repaint, including in a headless player.
        internal void PreparePadMenu()
        {
            if (!padMode || MenuId == 0 || !journey) return;
            if (padItems.Count > 0 && padScreen == MenuId && !padRequest.HasValue) return;
            layoutOnly = true;
            try { buttons.Clear(); MenuOverlay(); }
            finally { layoutOnly = false; }
        }

        void MenuOverlay()
        {
            int screen = MenuId;
            if (screen == 0) { padScreen = 0; return; }
            padItems.Clear();
            if (Practice != null) DrawDojo();
            else if (shopOpen) DrawTraitShop();
            else if (Mode == Phase.Setup)
            {
                if (journey && forgeMode) JourneySetup();
                else Setup();
            }
            else if (rulesOpen)
            {
                WeaveBoard();
                if (padMode) RegisterWeavePad();
            }
            else if (InRoom) PauseScreen();
            else if (Mode == Phase.Reward) Rewards();
            else End();

            if (padMissing && InRoom && !rulesOpen && !shopOpen)
                Text("手柄已断开    ·    重新连接后按 Menu，或按 Esc 继续", 0, 0, w, 46, 20, gold);
            if (!padMode || Practice != null && !Practice.Editing) return;
            padItems.AddRange(buttons);
            Vector2 point = padRequest?.center ?? (padScreen != screen ? DefaultPadPoint() : pointer);
            if (screen != padScreen) heldDirection = 0;
            padRequest = null;
            padScreen = screen;
            padIndex = -1;
            float closest = float.PositiveInfinity;
            for (int i = 0; i < padItems.Count; i++)
            {
                float dist = (padItems[i].area.center - point).sqrMagnitude;
                if (dist >= closest) continue;
                closest = dist;
                padIndex = i;
            }
            if (padIndex < 0) return;
            var r = SelectedPadArea;
            pointer = r.center;
            if (Mode == Phase.Setup && choosingWeapon && r.height > 200)
                starterStyle = Mathf.Clamp(Mathf.RoundToInt((r.x - (w - 1110) / 2) / 224), 0, 4);
            if (layoutOnly) return;
            // Four two-tone corners leave the slot's grade strip visible.
            for (int i = 0; i < 4; i++)
            {
                bool left = i % 2 == 0, top = i < 2;
                float xx = left ? r.xMin - 3 : r.xMax - 11, yy = top ? r.yMin - 3 : r.yMax - 11;
                Box(xx, top ? yy : yy + 10, 14, 4, gold);
                Box(left ? xx : xx + 10, yy, 4, 14, gold);
            }
        }

        // Adjacent row first, then closest column. Wide cards and small slot
        // buttons share the same navigation without a parallel layout table.
        internal void NavigatePad(int dx, int dy)
        {
            if (padIndex < 0) return;
            var start = SelectedPadArea.center;
            float best = float.PositiveInfinity;
            int next = padIndex;
            for (int i = 0; i < padItems.Count; ++i)
            {
                Vector2 gap = padItems[i].area.center - start;
                if (dx != 0 ? dx * gap.x <= 1 || Mathf.Abs(gap.y) > 22 : dy * gap.y <= 22) continue;
                float score = dx != 0 ? Mathf.Abs(gap.x) :
                    Mathf.Round(Mathf.Abs(gap.y) / 24f) * 2000 + Mathf.Abs(gap.x);
                if (score < best) { best = score; next = i; }
            }
            padIndex = next;
            pointer = SelectedPadArea.center;
        }

        internal void MovePadFocus(Gamepad pad)
        {
            var axis = pad.dpad.ReadValue();
            if (axis.sqrMagnitude < .15f) axis = pad.leftStick.ReadValue();
            int direction = axis.sqrMagnitude < .25f ? 0 :
                Mathf.Abs(axis.x) > Mathf.Abs(axis.y) ? (axis.x > 0 ? 1 : -1) : (axis.y > 0 ? -2 : 2);
            if (direction == 0) { heldDirection = 0; return; }
            bool held = direction == heldDirection;
            if (held && Time.unscaledTime < nextRepeat) return;
            nextRepeat = Time.unscaledTime + (held ? .12f : .34f);
            heldDirection = direction;
            NavigatePad(direction % 2, direction / 2);
        }

        internal bool SubmitPad()
        {
            if (padIndex < 0 || padIndex >= padItems.Count) return false;
            var execute = padItems[padIndex].click;
            if (execute == null) return false;
            padItems.Clear();
            padIndex = -1;
            buttons.Clear();
            execute();
            return true;
        }

        internal void PadShopTab(int delta) => OpenTraitShop((shopBar + delta + ShopTabs) % ShopTabs);
    }
}
