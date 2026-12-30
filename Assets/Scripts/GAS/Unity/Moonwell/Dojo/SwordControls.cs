using System;
using RogueLike25D.Moonwell;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RogueLike25D.GAS
{
    public sealed partial class MoonwellGame
    {
        void OpenDojo()
        {
            if (view.Practice != null || view.remote || Mode != Phase.Setup || view.choosingWeapon) return;
            view.Practice = new SwordPractice(ManualClock ? null : (Action<string>)audioBus.Play, !ManualClock);
            view.exitDojo = CloseDojo;
            view.ResetPadMenu();
            view.buttons.Clear();
            controls.Reset();
            rumble.Stop();
        }

        void CloseDojo()
        {
            view.CancelPracticeDrag();
            view.Practice?.Dispose();
            view.Practice = null;
            view.buttons.Clear();
            view.ResetPadMenu();
            controls.Reset();
        }

        void UpdateDojo(Keyboard key, Mouse mouse)
        {
            var session = view.Practice;
            var deck = session.Deck;
            var pad = activePad;
            var input = Vector2.zero;
            if (key?.escapeKey.wasPressedThisFrame == true || pad?.buttonEast.wasPressedThisFrame == true)
            {
                if (session.Examples) session.Examples = false;
                else if (view.DraggingPractice) view.CancelPracticeDrag();
                else CloseDojo();
                return;
            }
            if (pad != null)
            {
                view.CancelPracticeDrag();
                view.PreparePadMenu();
                view.MovePadFocus(pad);
                if (pad.buttonSouth.wasPressedThisFrame) { if (view.SubmitPad()) PlayPick(); return; }
                if (pad.leftShoulder.wasPressedThisFrame) deck.Switch((deck.Bar+2)%3);
                if (pad.rightShoulder.wasPressedThisFrame) deck.Switch((deck.Bar+1)%3);
                if (pad.buttonWest.wasPressedThisFrame || pad.startButton.wasPressedThisFrame) session.Start(deck.Bar,true);
                if (pad.buttonNorth.wasPressedThisFrame) session.Reset();
                input=pad.rightStick.ReadValue(); input.y=-input.y;
            }
            else
            {
                bool over = false;
                if (mouse != null)
                {
                    var pos = mouse.position.ReadValue();
                    view.pointer = new Vector2(pos.x,Screen.height-pos.y)/view.scale;
                    over = view.DojoStage.Contains(view.pointer);
                    if (view.PracticePointer(mouse,PlayPick)) return;
                }
                if (key != null)
                {
                    if (key.ctrlKey.isPressed && key.zKey.wasPressedThisFrame) deck.Undo();
                    else if (key.rKey.wasPressedThisFrame) session.Reset();
                    else if (key.enterKey.wasPressedThisFrame) session.Start(deck.Bar,true);
                    else if (key.pKey.wasPressedThisFrame && session.Playing) session.Paused = !session.Paused;
                    else if (key.periodKey.wasPressedThisFrame) session.SingleStep();
                    else if (key.deleteKey.wasPressedThisFrame) deck.Remove();
                    else if (key.leftArrowKey.wasPressedThisFrame) deck.Select(deck.Cursor-1);
                    else if (key.rightArrowKey.wasPressedThisFrame) deck.Select(deck.Cursor+1);
                    else if (key.upArrowKey.wasPressedThisFrame) deck.Stack(1);
                    else if (key.downArrowKey.wasPressedThisFrame) deck.Stack(-1);
                    else if (key.digit1Key.wasPressedThisFrame) deck.Switch(0);
                    else if (key.digit2Key.wasPressedThisFrame) deck.Switch(1);
                    else if (key.digit3Key.wasPressedThisFrame) deck.Switch(2);
                    input = new Vector2((key.dKey.isPressed?1:0)-(key.aKey.isPressed?1:0),
                                        (key.sKey.isPressed?1:0)-(key.wKey.isPressed?1:0));
                }
                if (!session.Playing)
                {
                    int bar = key?.spaceKey.wasPressedThisFrame==true ? 2 :
                        over && mouse.rightButton.wasPressedThisFrame ? 1 :
                        over && mouse.leftButton.isPressed ? 0 : -1;
                    if (bar>=0) session.Start(bar,false);
                }
            }
            float dt=Mathf.Min(Time.unscaledDeltaTime,.1f);
            session.Walk(input,dt);
            session.Tick(dt);
        }
    }

    internal sealed partial class MoonwellView
    {
        internal SwordPractice Practice;
        internal Action openDojo, exitDojo;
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
