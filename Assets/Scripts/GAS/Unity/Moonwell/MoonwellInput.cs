using RogueLike25D.Moonwell;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RogueLike25D.GAS
{
    // Keep button edges until the next accepted simulation command, including during solo hit stop.
    internal sealed class MoonwellInput
    {
        Press held, pending, downAtParry, repeatAfterParry;
        V move, bufferedMove;
        Press blockedPad;
        bool releaseClick, releaseRight, padAim;
        V stickAim, manualAim, unassistedAim;

        // Apply a small drift floor after the device's radial stick-deadzone processor.
        const float StickFloor = .10f;
        const float AssistRange = 180f;
        static readonly float AssistCos = Mathf.Cos(20 * Mathf.Deg2Rad);
        internal bool HasInput => move.Length > 0 || pending != 0;

        internal void Reset() => Reset(Gamepad.current);

        internal void Reset(Gamepad pad, bool continueCharge = false)
        {
            pending = held = downAtParry = repeatAfterParry = 0;
            move = bufferedMove = stickAim = manualAim = unassistedAim = default;
            padAim = false;
            releaseClick = Mouse.current?.leftButton.isPressed == true;
            releaseRight = !continueCharge && Mouse.current?.rightButton.isPressed == true;
            blockedPad = pad != null && pad.added ? PadButtons(pad, false) : 0;
            if (continueCharge) blockedPad &= ~Press.Weapon;
        }

        static V Stick(Vector2 value) => value.sqrMagnitude <= StickFloor * StickFloor
            ? default : new V(value.x, -value.y).Unit;

        static Press PadButtons(Gamepad pad, bool edges)
        {
            bool Read(UnityEngine.InputSystem.Controls.ButtonControl button) =>
                edges ? button.wasPressedThisFrame : button.isPressed;
            Press result = 0;
            if (Read(pad.rightTrigger)) result |= Press.Attack;
            if (Read(pad.leftTrigger)) result |= Press.Weapon;
            if (Read(pad.leftShoulder)) result |= Press.Dodge;
            if (Read(pad.buttonSouth)) result |= Press.Interact;
            return result;
        }

        internal static bool PadActive(Gamepad pad)
        {
            if (pad == null || !pad.added) return false;
            return Stick(pad.leftStick.ReadValue()).Length > 0 || Stick(pad.rightStick.ReadValue()).Length > 0 ||
                pad.dpad.ReadValue().sqrMagnitude > 0 || PadButtons(pad, false) != 0 || PadButtons(pad, true) != 0 ||
                pad.buttonEast.isPressed || pad.buttonNorth.isPressed || pad.buttonWest.isPressed ||
                pad.rightShoulder.isPressed || pad.startButton.isPressed || pad.selectButton.isPressed ||
                pad.leftStickButton.isPressed || pad.rightStickButton.isPressed;
        }

        static V Movement(Keyboard keyboard)
        {
            if (keyboard == null) return default;
            bool right = keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed;
            bool left = keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed;
            bool down = keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed;
            bool up = keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed;
            return new V((right ? 1 : 0) - (left ? 1 : 0), (down ? 1 : 0) - (up ? 1 : 0));
        }

        internal void Sample(Keyboard key, Mouse mouse) => Sample(key, mouse, null, false);

        internal void Sample(Keyboard key, Mouse mouse, Gamepad pad, bool preferPad)
        {
            if (mouse == null || !mouse.leftButton.isPressed) releaseClick = false;
            if (mouse == null || !mouse.rightButton.isPressed) releaseRight = false;
            bool connected = pad != null && pad.added;
            if (padAim != (connected && preferPad))
            {
                padAim = connected && preferPad;
                bufferedMove = manualAim = unassistedAim = default;
            }
            move = Movement(key);
            stickAim = default;
            held = 0;
            if (connected)
            {
                var analog = Stick(pad.leftStick.ReadValue());
                if (analog.Length > 0 && (padAim || move.Length == 0)) move = analog;
                if (padAim)
                {
                    stickAim = Stick(pad.rightStick.ReadValue());
                    if (stickAim.Length > 0) manualAim = stickAim;
                }
                var down = PadButtons(pad, false);
                var pressed = PadButtons(pad, true);
                blockedPad &= down | pressed;
                pending |= pressed & ~blockedPad;
                held |= down & ~blockedPad & (Press.Attack | Press.Weapon);
            }
            if (move.Length > 0) bufferedMove = move;
            if (mouse != null)
            {
                if (!releaseClick && (mouse.leftButton.isPressed || mouse.leftButton.wasPressedThisFrame)) held |= Press.Attack;
                if (!releaseRight && mouse.rightButton.wasPressedThisFrame) pending |= Press.Weapon;
            }
            if (key != null)
            {
                if (key.fKey.wasPressedThisFrame) pending |= Press.Interact;
                if (key.spaceKey.wasPressedThisFrame) pending |= Press.Dodge;
                if (key.eKey.wasPressedThisFrame) { pending |= Press.E; repeatAfterParry |= downAtParry & Press.E; }
                if (key.rKey.wasPressedThisFrame) { pending |= Press.R; repeatAfterParry |= downAtParry & Press.R; }
                if (key.eKey.isPressed) held |= Press.E;
                if (key.rKey.isPressed) held |= Press.R;
            }
            // Only the initial LT edge is buffered. A release must end the hold even
            // if the trigger was down earlier in a frame containing multiple samples.
            pending |= held & ~Press.Weapon;
        }

        internal Command Build(Fighter self, int tick, Vector2? pointerDelta) =>
            Build(self, tick, pointerDelta, null);

        internal Command Build(Fighter self, int tick, Vector2? pointerDelta, Snapshot state)
        {
            var direction = bufferedMove.Length > 0 ? bufferedMove : move;
            var aim = direction.Length > 0 ? direction.Unit : self.Aim;
            var buttons = (held | pending) & ~repeatAfterParry;
            if (padAim)
            {
                bool engaged = (buttons & (Press.Attack | Press.Weapon)) != 0 || self.InBasic ||
                    self.Guard > 0 || self.ChargeSlot >= 0 || self.ArtTime > 0;
                if (!engaged && direction.Length > 0 && stickAim.Length == 0) manualAim = default;
                if (manualAim.Length > 0) aim = manualAim;
                else if (direction.Length == 0 && unassistedAim.Length > 0) aim = unassistedAim;
                // Never feed the previous tick's correction back into the next cone.
                unassistedAim = aim;
                var left = self.Forge?.Weave;
                bool guard = left?.Cards != null && (uint)left.Cursor < left.Cards.Length &&
                    left.Cards[left.Cursor].Move == WeaveMove.Parry;
                if ((buttons & (Press.Attack | Press.Weapon | Press.Dodge)) == Press.Attack &&
                    !guard && self.Guard <= 0 && self.Dash <= 0 && self.ChargeSlot < 0 && self.ArtTime <= 0)
                    aim = AssistAim(self, aim, state);
            }
            else if (pointerDelta.HasValue) aim = new V(pointerDelta.Value.x, pointerDelta.Value.y).Unit;
            return new Command { Player = self.Id, Tick = tick, Move = direction, Aim = aim, Buttons = buttons };
        }

        // A small correction to the attack direction, never a target lock or an auto-turn.
        internal static V AssistAim(Fighter self, V direction, Snapshot state)
        {
            if (state?.Enemies == null || direction.Length < .001f) return direction;
            var forward = direction.Unit;
            V target = default;
            float best = -1;
            foreach (var enemy in state.Enemies)
            {
                if (enemy == null || enemy.Hp <= 0) continue;
                var delta = enemy.Pos - self.Pos;
                float range = delta.Length;
                if (range > AssistRange || range < .001f) continue;
                var candidate = delta * (1f / range);
                float dot = forward.Dot(candidate);
                float score = dot - .025f * range / AssistRange;
                if (dot < AssistCos || score <= best || !Court.Clear(self.Pos, enemy.Pos)) continue;
                best = score;
                target = candidate;
            }
            return best < 0 ? forward : (forward * .75f + target * .25f).Unit;
        }

        internal void HoldArt()
        {
            if (!releaseRight) held |= Press.Weapon;
        }

        internal void Accepted()
        {
            bufferedMove = default;
            pending = repeatAfterParry;
            downAtParry = repeatAfterParry = 0;
        }

        internal void Parried(Press buttons) => downAtParry = buttons & (Press.E | Press.R);
    }
}
