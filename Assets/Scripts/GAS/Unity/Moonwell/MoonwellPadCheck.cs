using System;
using System.Collections;
using System.Collections.Generic;
using RogueLike25D.Moonwell;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace RogueLike25D.GAS
{
    internal sealed partial class MoonwellView
    {
        // Traverse the actual enabled hit regions, including buttons not present
        // until after buying a trait or selecting a particular type of reward.
        internal void VerifyPadPaths(string name)
        {
            padItems.Clear();
            PreparePadMenu();
            if (padIndex < 0) throw new InvalidOperationException("No pad focus in " + name);
            int original = padIndex;
            var reached = new HashSet<int> { original };
            var pending = new Queue<int>();
            pending.Enqueue(original);
            while (pending.Count > 0)
            {
                int from = pending.Dequeue();
                foreach (int dir in new[] { -2, -1, 1, 2 })
                {
                    padIndex = from;
                    NavigatePad(dir % 2, dir / 2);
                    if (reached.Add(padIndex)) pending.Enqueue(padIndex);
                }
            }
            for (int i = 0; i < padItems.Count; i++)
                if (!reached.Contains(i)) throw new InvalidOperationException("Pad unreachable: " + name + " " + padItems[i].area);
            padIndex = original;
            pointer = SelectedPadArea.center;
        }
    }

    public sealed partial class MoonwellGame
    {
        // Only used by -forge-smoke. No OS-level events or physical controller output.
        IEnumerator PadChecks()
        {
            var pad = InputSystem.AddDevice<Gamepad>();
            void Check(bool result, string step)
            {
                if (!result) throw new InvalidOperationException("Gamepad: " + step);
            }
            void SetPad(GamepadState state)
            {
                // An unfocused batch editor routes queued events to the Editor buffer.
                // Change only the synthetic pad's player buffer, without requiring focus.
                InputState.Change(pad, state, InputUpdateType.Dynamic);
            }
            void Tap(GamepadButton button)
            {
                SetPad(new GamepadState().WithButton(button));
                Check(HandlePad(pad), "unhandled " + button);
                SetPad(new GamepadState());
                view.PreparePadMenu();
            }
            try
            {
                SetPad(default);
                yield return null;
                view.Resize();
                view.ApplyPreset(3);
                view.starterStyle = 0;
                ChangeInput(pad);
                view.VerifyPadPaths("points");
                Tap(GamepadButton.South);
                Check(view.FreePoints == 0, "preset");
                yield return null;
                Tap(GamepadButton.Start);
                Check(view.choosingWeapon, "weapons");
                view.VerifyPadPaths("weapons");
                yield return null;
                Tap(GamepadButton.DpadRight);
                yield return null;
                Tap(GamepadButton.South);
                Check(view.rulesOpen && view.preBattle && Self.Forge.Family == 1, "select twins");
                view.VerifyPadPaths("starter");
                view.NavigatePad(1, 0);
                view.NavigatePad(1, 0);
                yield return null;
                Tap(GamepadButton.South);
                Check(view.draft.Slot == 2 && view.SelectedPadArea == view.PaletteCell(false, (int)WeaveMove.Weapon),
                    "spent sweep focuses visible fallback");
                view.NavigatePad(1, 0);
                yield return null;
                Tap(GamepadButton.South);
                Check(view.draft.Selected.Move == WeaveMove.Thrust && view.PaletteCell(false, (int)WeaveMove.Thrust).width == 0 &&
                    view.SelectedPadArea == view.WeaveCell(0, 2), "focus returns to slot when tile disappears");
                yield return null;
                Tap(GamepadButton.North);
                Check(view.draft.Selected.Move == WeaveMove.Sweep, "undo spent tile");
                view.NavigatePad(-1, 0);
                view.NavigatePad(-1, 0);
                yield return null;
                Tap(GamepadButton.West);
                yield return null;
                Tap(GamepadButton.RightShoulder);
                Check(view.CarryingPadCard && view.draft.Page == 1, "carry to active");
                yield return null;
                Tap(GamepadButton.East);
                Check(!view.CarryingPadCard && view.draft.Page == 0, "cancel carry");
                yield return null;
                Tap(GamepadButton.RightShoulder);
                view.VerifyPadPaths("guard");
                yield return null;
                Tap(GamepadButton.RightShoulder);
                view.VerifyPadPaths("dodge");
                yield return null;
                Tap(GamepadButton.RightShoulder);
                view.VerifyPadPaths("weapon traits");
                yield return null;
                Tap(GamepadButton.RightShoulder);
                Check(view.draft.Page == 0, "tab wrap");
                view.NavigatePad(0, -1);
                view.NavigatePad(0, -1);
                yield return null;
                Tap(GamepadButton.South);
                Check(view.shopOpen, "shop from weave");
                view.VerifyPadPaths("shop");
                yield return null;
                Tap(GamepadButton.South);
                Check(Self.Gold == 75 && view.draft.TraitAt(0, 0) == 4, "buy");
                view.VerifyPadPaths("shop after sale");
                yield return null;
                Tap(GamepadButton.South);
                Check(Self.Gold == 75, "sold item keeps focus");
                yield return null;
                Tap(GamepadButton.LeftShoulder);
                view.VerifyPadPaths("modifiers");
                yield return null;
                Tap(GamepadButton.South);
                Check(view.draft.Available(WeaveMod.Blood) == 2 && Self.Gold == 50, "modifier restock");
                yield return null;
                Tap(GamepadButton.LeftShoulder);
                view.VerifyPadPaths("actions");
                yield return null;
                Tap(GamepadButton.South);
                Check(view.draft.Available(WeaveMove.Sweep) == 1 && Self.Gold == 30, "action restock");
                view.VerifyPadPaths("actions after restock");
                yield return null;
                Tap(GamepadButton.East);
                view.VerifyPadPaths("equipped");
                yield return null;
                Tap(GamepadButton.Start);
                Check(!view.rulesOpen && State.Tick == 0 && Self.Forge.Trait(0, 4), "save");
                yield return null;
                var input = new MoonwellInput();
                input.Reset(pad);
                Command SendPad(GamepadState value)
                {
                    SetPad(value);
                    input.Sample(null, null, pad, true);
                    var result = input.Build(Self, State.Tick + 1, new Vector2(19, 67), null);
                    input.Accepted();
                    return result;
                }
                var firing = new GamepadState { leftStick = Vector2.left, rightStick = Vector2.up, rightTrigger = 1 };
                var shot = SendPad(firing);
                Check(shot.Move.X < -.99f && shot.Aim.Y < -.99f && shot.Buttons == Press.Attack, "independent sticks + RT");
                Advance(shot);
                yield return null;
                firing.rightStick = default;
                Check(SendPad(firing).Aim.Y < -.99f, "strafe while firing");
                yield return null;
                var block = new GamepadState { leftTrigger = 1 };
                var guard = SendPad(block);
                Check(guard.Buttons == Press.Weapon, "LT down");
                SelectDevice(true, pad);
                Check(view.padMode && activePad == pad, "mouse noise during LT");
                Advance(guard);
                Check(Self.Guard > 0, "LT guard");
                yield return null;
                Check(SendPad(block).Buttons == Press.Weapon, "LT hold");
                yield return null;
                Check(SendPad(default).Buttons == 0, "LT release");
                yield return null;
                var dodge = new GamepadState().WithButton(GamepadButton.LeftShoulder);
                SetPad(dodge);
                input.Sample(null, null, pad, true);
                yield return null;
                Check(SendPad(default).Buttons == Press.Dodge, "buffered LB during hit stop");
                yield return null;
                Check(SendPad(new GamepadState().WithButton(GamepadButton.South)).Buttons == Press.Interact, "altar A");
                yield return null;
                input.Reset(pad);
                Check(SendPad(firing).Buttons == Press.Attack, "RT after menu");
                input.Reset(pad);
                Check(SendPad(firing).Buttons == 0, "held RT blocked on resume");
                yield return null;
                SendPad(default);
                var target = new Enemy { Pos = Self.Pos + new V(60, 15), Hp = 100 };
                var state = new Snapshot { Enemies = new[] { target } };
                V Nudge() => MoonwellInput.AssistAim(Self, new V(1, 0), state);
                Check(Nudge().Y > .01f && Nudge().Y < .09f, "mild cone");
                target.Pos = Self.Pos + new V(45, 45);
                Check(Nudge().Y == 0, "outside cone");
                target.Pos = Self.Pos - new V(30, 6);
                Check(Nudge().Y == 0, "no auto turn");
                var feedback = new MoonwellPadFeedback();
                feedback.Cue(new Cue { Kind = "parry", Owner = 1, Value = 1 }, 1, Self);
                Check(feedback.Motors(Self).y > .8f && feedback.Motors(Self, .4f) == Vector2.zero, "parry pulse");
                feedback.Stop();
                Check(feedback.Motors(Self) == Vector2.zero, "stop");
                Tap(GamepadButton.Start);
                Check(view.paused, "pause");
                view.VerifyPadPaths("pause");
                yield return null;
                Tap(GamepadButton.East);
                Check(!view.paused, "resume");
                yield return null;
                Tap(GamepadButton.North);
                Check(view.rulesOpen, "open in battle");
                view.VerifyPadPaths("battle edit");
                yield return null;
                Tap(GamepadButton.Start);
                Check(!view.rulesOpen, "apply");
                InputSystem.RemoveDevice(pad);
                DetectDevice(null, null);
                Check(view.paused && view.padMissing && !view.padMode, "unplug pauses solo");
                InputSystem.AddDevice(pad);
                ChangeInput(pad);
                PauseLocal(false);
                // Use only the detached view for end-of-room layouts.
                State.Phase = Phase.Reward;
                Self.Page = RewardPage.Skills;
                Self.Forge.Deals = new[] { (int)LoomPerk.Reverse, (int)LoomPerk.Polish, LoomDeal.RollWeapon(3, 4, 2) };
                view.VerifyPadPaths("rewards");
                Pick(1);
                view.VerifyPadPaths("polish");
                view.replacing = -1;
                Pick(2);
                view.VerifyPadPaths("equip");
                view.replacing = -1;
                Self.Page = RewardPage.Fork;
                Self.Prize = Loot.Coins;
                view.VerifyPadPaths("healing");
                Self.Page = RewardPage.Shop;
                Self.Gold = 500;
                view.VerifyPadPaths("smith");
                State.Phase = Phase.Won;
                view.VerifyPadPaths("victory");
                State.Phase = Phase.Lost;
                view.VerifyPadPaths("loss");
                yield return null;
                Tap(GamepadButton.South);
                Check(Mode == Phase.Setup, "restart");
                Debug.Log("[PAD] PASS virtual device, sticks, assist, holds, haptics, disconnect and full menu paths");
            }
            finally
            {
                ChangeInput(null);
                if (pad.added) InputSystem.RemoveDevice(pad);
            }
        }
    }
}
