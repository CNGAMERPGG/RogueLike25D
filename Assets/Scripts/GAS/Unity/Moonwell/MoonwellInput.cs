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
        bool releaseClick;
        internal bool HasInput => move.Length > 0 || pending != 0;

        internal void Reset()
        {
            pending = held = downAtParry = repeatAfterParry = 0;
            move = bufferedMove = default;
            releaseClick = Mouse.current?.leftButton.isPressed == true;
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


        internal void Sample(Keyboard key, Mouse mouse)
        {
            if (mouse == null || !mouse.leftButton.isPressed) releaseClick = false;
            // A missing device must not stall the simulation or suppress other devices.
            move = Movement(key);
            if (move.Length > 0) bufferedMove = move;
            held = 0;
            if (mouse != null)
            {
                if (!releaseClick && (mouse.leftButton.isPressed || mouse.leftButton.wasPressedThisFrame)) held |= Press.Attack;
                if (mouse.rightButton.wasPressedThisFrame) pending |= Press.Weapon;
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
            pending |= held;
        }

        internal Command Build(Fighter self, int tick, Vector2? pointerDelta)
        {
            var direction = bufferedMove.Length > 0 ? bufferedMove : move;
            var aim = direction.Length > 0 ? direction.Unit : self.Aim;
            if (pointerDelta.HasValue) aim = new V(pointerDelta.Value.x, pointerDelta.Value.y).Unit;
            return new Command { Player = self.Id, Tick = tick, Move = direction, Aim = aim,
                Buttons = (held | pending) & ~repeatAfterParry };
        }

        internal void HoldArt() => held |= Press.Weapon;

        internal void Accepted()
        {
            bufferedMove = default;
            pending = repeatAfterParry;
            downAtParry = repeatAfterParry = 0;
        }

        internal void Parried(Press buttons) => downAtParry = buttons & (Press.E | Press.R);
    }
}
