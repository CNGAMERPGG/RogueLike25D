using System;
using RogueLike25D.Moonwell;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RogueLike25D.GAS
{
    public sealed partial class MoonwellGame
    {
        float practiceClock;
        void OpenDojo()
        {
            if (view.Practice != null || view.remote || Mode != Phase.Setup || view.choosingWeapon) return;
            view.Practice = new SwordPractice(ManualClock ? null : (Action<string>)audioBus.Play, !ManualClock);
            view.exitDojo = CloseDojo;
            view.toggleDojo = ToggleDojo;
            view.resetDojo = ResetDojo;
            view.EnterSwordField();
            PracticeInputReset();
        }
        void PracticeInputReset()
        {
            view.CancelPracticeDrag();
            view.ResetPadMenu();
            view.buttons.Clear();
            practiceClock = 0;
            controls.Reset();
            rumble.Stop();
        }
        void ToggleDojo()
        {
            view.Practice.Edit(!view.Practice.Editing);
            PracticeInputReset();
        }
        void ResetDojo()
        {
            view.Practice.Reset();
            view.FollowSword(1);
            PracticeInputReset();
        }
        void CloseDojo()
        {
            PracticeInputReset();
            view.ReleaseSwordAvatar();
            view.Practice?.Dispose();
            view.Practice = null;
            view.LeaveSwordField();
        }
        void UpdateDojo(Keyboard key, Mouse mouse)
        {
            var s=view.Practice;
            var deck=s.Deck;
            var pad=activePad;
            if (key?.escapeKey.wasPressedThisFrame == true || pad?.buttonEast.wasPressedThisFrame == true)
            {
                if (s.Examples) s.Examples=false;
                else if (view.DraggingPractice) view.CancelPracticeDrag();
                else if (s.Editing) ToggleDojo();
                else CloseDojo();
                return;
            }
            if (key?.bKey.wasPressedThisFrame==true || key?.tabKey.wasPressedThisFrame==true ||
                pad?.buttonNorth.wasPressedThisFrame==true || s.Editing && key?.enterKey.wasPressedThisFrame==true)
            { ToggleDojo(); return; }

            if (mouse!=null && pad==null)
            {
                var pos=mouse.position.ReadValue();
                view.pointer=new Vector2(pos.x,Screen.height-pos.y)/view.scale;
                if (!s.Editing && mouse.leftButton.wasPressedThisFrame && view.Click(view.pointer, PlayPick))
                { controls.Reset(); return; }
            }
            if (s.Editing)
            {
                if (pad != null)
                {
                    view.CancelPracticeDrag();
                    view.PreparePadMenu();
                    view.MovePadFocus(pad);
                    if (pad.buttonSouth.wasPressedThisFrame) { if (view.SubmitPad()) PlayPick(); return; }
                    if (pad.leftShoulder.wasPressedThisFrame) deck.Switch((deck.Bar+2)%3);
                    if (pad.rightShoulder.wasPressedThisFrame) deck.Switch((deck.Bar+1)%3);
                    if (pad.buttonWest.wasPressedThisFrame || pad.startButton.wasPressedThisFrame) ToggleDojo();
                    return;
                }
                if (mouse!=null && view.PracticePointer(mouse,PlayPick)) return;
                if (key==null) return;
                if (key.ctrlKey.isPressed && key.zKey.wasPressedThisFrame) deck.Undo();
                else if (key.deleteKey.wasPressedThisFrame) deck.Remove();
                else if (key.leftArrowKey.wasPressedThisFrame) deck.Select(deck.Cursor-1);
                else if (key.rightArrowKey.wasPressedThisFrame) deck.Select(deck.Cursor+1);
                else if (key.upArrowKey.wasPressedThisFrame) deck.Stack(1);
                else if (key.downArrowKey.wasPressedThisFrame) deck.Stack(-1);
                else if (key.digit1Key.wasPressedThisFrame) deck.Switch(0);
                else if (key.digit2Key.wasPressedThisFrame) deck.Switch(1);
                else if (key.digit3Key.wasPressedThisFrame) deck.Switch(2);
                return;
            }

            if (key?.rKey.wasPressedThisFrame==true || pad?.buttonWest.wasPressedThisFrame==true)
            { ResetDojo(); return; }
            if (key?.fKey.wasPressedThisFrame==true || pad?.buttonSouth.wasPressedThisFrame==true) s.ToggleCounter();
            if (key?.pKey.wasPressedThisFrame==true || pad?.startButton.wasPressedThisFrame==true)
            { s.Paused=!s.Paused; PracticeInputReset(); return; }
            if (key?.vKey.wasPressedThisFrame==true || pad?.selectButton.wasPressedThisFrame==true) s.CycleSpeed();
            bool single=key?.periodKey.wasPressedThisFrame==true;
            if (single) s.Paused=true;
            if (s.Paused && !single) return;
            controls.Sample(key, mouse, pad, view.padMode);
            if (mouse?.rightButton.isPressed==true) controls.HoldArt();
            Press held=0;
            if (mouse?.leftButton.isPressed==true || pad?.rightTrigger.isPressed==true) held|=Press.Attack;
            if (mouse?.rightButton.isPressed==true || pad?.leftTrigger.isPressed==true) held|=Press.Weapon;
            if (key?.spaceKey.isPressed==true || pad?.leftShoulder.isPressed==true) held|=Press.Dodge;
            practiceClock = single ? 1 : practiceClock+Mathf.Min(.1f,Time.unscaledDeltaTime)*60*s.Speed;
            while (practiceClock>=1)
            {
                practiceClock-=1;
                Vector2? pointerDelta=mouse==null ? (Vector2?)null : view.pointer-view.ScreenPoint(s.Hero.Pos);
                var command=controls.Build(s.Hero,s.Ticks+1,pointerDelta);
                s.Advance(command,held);
                controls.Accepted();
            }
            view.FollowSword(single ? 1 : 1-Mathf.Exp(-11*Time.unscaledDeltaTime));
        }
    }

    internal sealed partial class MoonwellView
    {
        internal SwordPractice Practice;
        internal Action openDojo, exitDojo, toggleDojo, resetDojo;
        int practiceGrab = -1, grabMove = -1;
        Vector2 dragStart;
        internal bool DraggingPractice => practiceGrab>=0 || grabMove>=0;
        internal void CancelPracticeDrag() { practiceGrab=grabMove=-1; }
        internal bool PracticePointer(Mouse mouse,Action click)
        {
            var deck = Practice.Deck;
            int over = -1;
            for (int i=0;i<SwordDeck.Limit;i++)
                if (PracticeSlot(i).Contains(pointer)) { over=i; break; }
            if (!DraggingPractice)
            {
                if (over>=0 && over<deck.Count && mouse.scroll.y.ReadValue()!=0)
                {
                    deck.Select(over); deck.Stack(mouse.scroll.y.ReadValue()>0?1:-1); return true;
                }
                if (mouse.leftButton.wasPressedThisFrame)
                {
                    dragStart=pointer;
                    if (over>=0 && over<deck.Count) practiceGrab=over;
                    else if (!Practice.Examples)
                    {
                        for(int i=0;i<9;i++) if (PracticeMove(i).Contains(pointer)) { grabMove=i; break; }
                    }
                    if (!DraggingPractice) return Click(pointer,click);
                }
            }
            if (!DraggingPractice) return false;
            if (mouse.leftButton.wasReleasedThisFrame)
            {
                int src=practiceGrab, move=grabMove;
                CancelPracticeDrag();
                bool tap=(dragStart-pointer).sqrMagnitude<49;
                if (tap && src>=0) deck.Select(src);
                else if (tap) deck.Place((SwordMove)move);
                else if (over>=0)
                {
                    if (src>=0) deck.Reorder(src,over);
                    else { deck.Select(over); deck.Place((SwordMove)move); }
                }
                click();
                buttons.Clear();
            }
            else if (!mouse.leftButton.isPressed) CancelPracticeDrag();
            return true;
        }
    }
}
