using RogueLike25D.Moonwell;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RogueLike25D.GAS
{
    public sealed partial class MoonwellGame
    {
        readonly MoonwellPadFeedback rumble = new MoonwellPadFeedback();
        Gamepad activePad;
        bool focusLost;

        void OnDisable() => rumble.Stop();

        void PauseLocal(bool pause)
        {
            if (view.remote || !InRoom || view.rulesOpen) return;
            view.paused = pause;
            if (!pause) view.padMissing = false;
            view.buttons.Clear();
            controls.Reset(activePad, !pause && Self?.ChargeSlot == 1);
            accumulated = 0;
            rumble.Stop();
        }

        void ChangeInput(Gamepad pad)
        {
            if (pad == activePad && view.padMode == (pad != null)) return;
            rumble.Stop();
            view.CancelWeaveDrag();
            view.ResetPadMenu();
            activePad = pad;
            view.padMode = pad != null;
            if (pad != null) view.padMissing = false;
            if (!ManualClock) Cursor.visible = pad == null;
        }

        void DetectDevice(Keyboard key, Mouse mouse)
        {
            if (activePad != null && (!activePad.added || !activePad.enabled))
            {
                ChangeInput(null);
                if (InRoom && !view.remote && !view.rulesOpen)
                {
                    PauseLocal(true);
                    view.padMissing = true;
                }
            }
            bool pointing = mouse != null && (mouse.delta.ReadValue().sqrMagnitude > 1 ||
                mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame ||
                mouse.scroll.ReadValue().sqrMagnitude > 0);
            SelectDevice(pointing || key?.anyKey.wasPressedThisFrame == true, Gamepad.current);
        }

        void SelectDevice(bool mouseOrKey, Gamepad candidate)
        {
            // A moving mouse must not release a held trigger for one simulation tick.
            if (activePad != null && activePad.enabled && MoonwellInput.PadActive(activePad)) return;
            if (candidate != null && candidate.enabled && MoonwellInput.PadActive(candidate)) ChangeInput(candidate);
            else if (mouseOrKey) ChangeInput(null);
        }

        void BackFromWeave()
        {
            if (view.draft.PickingTraits || view.draft.ViewingPerks) view.draft.CloseTraits();
            else if (view.preBattle) CancelSetup();
            else { view.BeginRules(Self.Forge); ToggleRules(false); }
        }

        // Only one context gets the button edge. In particular A on a menu
        // never becomes an altar press, and LB on a tab never becomes a dodge.
        bool HandlePad(Gamepad pad)
        {
            bool back = pad.buttonEast.wasPressedThisFrame;
            bool menu = pad.startButton.wasPressedThisFrame;
            bool north = pad.buttonNorth.wasPressedThisFrame;
            bool confirm = pad.buttonSouth.wasPressedThisFrame;
            if (InRoom && !view.rulesOpen && !view.shopOpen)
            {
                if (!view.remote && (menu || view.paused && back)) { PauseLocal(!view.paused); return true; }
                if (!view.remote && north && Self.Forge != null) { ToggleRules(true); return true; }
                if (!view.paused)
                {
                    if (pad.selectButton.wasPressedThisFrame) view.wide = !view.wide;
                    return false;
                }
            }
            view.PreparePadMenu();
            if (view.shopOpen)
            {
                if (back) { view.CloseTraitShop(); return true; }
                bool prev = pad.leftShoulder.wasPressedThisFrame;
                if (prev || pad.rightShoulder.wasPressedThisFrame)
                { view.PadShopTab(prev ? -1 : 1); return true; }
            }
            else if (view.rulesOpen)
            {
                if (view.HandleWeavePad(pad)) { PlayPick(); return true; }
                if (back) { BackFromWeave(); return true; }
                if (menu && !view.CarryingPadCard && !view.HoldingCard) { ToggleRules(false); return true; }
            }
            else if (Mode == Phase.Setup)
            {
                if (back) { CancelSetup(); return true; }
                if (menu) { view.AdvanceSetup(); return true; }
            }
            else if (Mode == Phase.Reward && !Self.Chosen)
            {
                if (back && view.replacing >= 0) { view.replacing = -1; return true; }
                if (north && Self.Page == RewardPage.Shop) { Pick(7); return true; }
                if (pad.buttonWest.wasPressedThisFrame && view.replacing < 0) { Skip(); return true; }
            }
            view.MovePadFocus(pad);
            if (confirm)
            {
                bool wasPaused = view.paused;
                if (view.SubmitPad()) PlayPick();
                if (wasPaused && !view.paused && InRoom) PauseLocal(false);
            }
            return true;
        }
    }
}
