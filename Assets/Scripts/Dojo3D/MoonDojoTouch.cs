using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using FingerTouch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using Phase = UnityEngine.InputSystem.TouchPhase;

namespace Moonwell.Dojo3D
{
    public sealed partial class MoonDojo
    {
        internal static bool TouchMode => Application.platform==RuntimePlatform.Android || SimulateTouch;
        static readonly bool SimulateTouch = Array.IndexOf(Environment.GetCommandLineArgs(),"-dojo3dTouchOnly")>=0;
        bool touchEnabled;
        int stickId=-1, menuId=-1;
        readonly int[] buttons={-1,-1,-1,-1};
        readonly int[] priority=new int[4];
        readonly Vector2[] anchor=new Vector2[4], deflect=new Vector2[4];
        int sequenceNumber;
        int touchHeld=-1;
        Vector2 stick;
        Vector2 touchSteer;
        Rect lastSafe;
        internal string MobileFeedback=>panel.TouchFeedback;
        internal Vector3 MobileAim=>aim;
        internal DojoPanel MobilePanel=>panel;

        void StartTouch()
        {
            if(!TouchMode) return;
            EnhancedTouchSupport.Enable();
            touchEnabled=true;
            panel.InitTouchLayout();
            if(Application.platform==RuntimePlatform.Android)
            {
                Application.targetFrameRate=60;
                Screen.sleepTimeout=SleepTimeout.NeverSleep;
            }
        }
        void ReleaseFingers()
        {
            if(!touchEnabled) return;
            Array.Fill(buttons,-1);
            stickId=menuId=touchHeld=-1;
            stick=touchSteer=Vector2.zero;
            panel.StopGesture();
        }
        void OnApplicationPause(bool lost)
        {
            if(!lost || !touchEnabled || verifying) return;
            ReleaseFingers();
            Loadout.Save();
            if(!Editing && !Paused) SetPaused(true);
        }
        void TouchCommand(DojoPanel.PhoneCommand cmd)
        {
            if(cmd==DojoPanel.PhoneCommand.None) return;
            ReleaseFingers();
            switch(cmd)
            {
                case DojoPanel.PhoneCommand.Back:
                    if(Editing) Toggle(false);
                    else SetPaused(!Paused);
                    break;
                case DojoPanel.PhoneCommand.Weave:
                    if(Paused) SetPaused(false);
                    Toggle(true);
                    break;
                case DojoPanel.PhoneCommand.Training:
                    SetPaused(true);panel.ShowTraining=true;break;
                case DojoPanel.PhoneCommand.Close: panel.ShowTraining=false;SetPaused(false);break;
                case DojoPanel.PhoneCommand.Mode: SwitchMode();break;
                case DojoPanel.PhoneCommand.Reset: ResetCourt();SetPaused(false);break;
                case DojoPanel.PhoneCommand.Simulate:
                    SetPaused(false);guardTap=.65f;Sound("warn");break;
                case DojoPanel.PhoneCommand.More: targets.SetCount(Count+1);break;
                case DojoPanel.PhoneCommand.Less: targets.SetCount(Count-1);break;
                case DojoPanel.PhoneCommand.Exit: Application.Quit();break;
            }
        }
        Vector3 TouchDirection(Vector2 v)
        {
            return new Vector3(v.x,0,-v.y/Mathf.Max(.3f,view.transform.up.z)).normalized;
        }
        Vector3 Assist(Vector3 walk)
        {
            float best=float.PositiveInfinity;
            Vector3 preferred=walk.sqrMagnitude>.01f ? walk.normalized : facing;
            var result=preferred;
            for(int i=0;i<Count;i++)
            {
                if(!targets.CanHit(i)) continue;
                var delta=targets.Position(i)-ground;
                delta.y=0;
                float dist=delta.sqrMagnitude;
                if(dist<.002f || dist>144) continue;
                var screenPos=view.WorldToViewportPoint(targets.Position(i));
                if(screenPos.x<0 || screenPos.x>1 || screenPos.y<0 || screenPos.y>1) continue;
                float score=dist*(1.15f-.56f*Vector3.Dot(preferred,delta.normalized));
                if(score>=best) continue;
                best=score;
                result=delta.normalized;
            }
            return result;
        }
        bool ReadTouch(out Vector3 walk,out int held)
        {
            walk=Vector3.zero;held=-1;
            var safe=Screen.safeArea;
            if(safe!=lastSafe)
            {
                ReleaseFingers();
                lastSafe=safe;
            }
            panel.PhoneSize(safe);
            if(Keyboard.current?.escapeKey.wasPressedThisFrame==true)
            {
                TouchCommand(panel.MobileBack());
                return false;
            }
            foreach(var touch in FingerTouch.activeTouches)
            {
                int id=touch.touchId;
                var p=panel.FromPhone(touch.screenPosition);
                bool end=touch.phase==Phase.Ended || touch.phase==Phase.Canceled;
                if(touch.phase==Phase.Began)
                {
                    if(Editing || Paused || panel.HudMenu(p))
                    {
                        if(menuId<0) {menuId=id;panel.StartGesture(Loadout,p);}
                    }
                    else if(stickId<0 && panel.OnStick(p)) stickId=id;
                    else
                    {
                        int key=panel.TouchKey(p);
                        if(key<0 || buttons[key]>=0) continue;
                        buttons[key]=id;
                        priority[key]=++sequenceNumber;
                        anchor[key]=p;
                        deflect[key]=Vector2.zero;
                        Queue(key);
                    }
                }
                if(menuId==id)
                {
                    if(touch.phase==Phase.Canceled) panel.StopGesture();
                    else if(end)
                    {
                        menuId=-1;
                        var cmd=panel.FinishGesture(Loadout,p,Count);
                        if(cmd!=DojoPanel.PhoneCommand.None)
                        {
                            TouchCommand(cmd);
                            return false;
                        }
                    }
                    else panel.MoveGesture(p);
                    if(end) menuId=-1;
                    continue;
                }
                if(stickId==id)
                {
                    if(end) {stickId=-1;stick=Vector2.zero;}
                    else stick=Vector2.ClampMagnitude((p-panel.StickCenter)/panel.StickTravel,1);
                }
                for(int i=0;i<4;i++)
                {
                    if(buttons[i]!=id) continue;
                    deflect[i]=p-anchor[i];
                    if(end) buttons[i]=-1;
                }
            }
            if(Editing || Paused) return false;
            for(int i=0;i<4;i++)
                if(buttons[i]>=0 && (held<0 || priority[i]>priority[held])) held=i;
            touchHeld=held;
            if(stick.magnitude>.11f) walk=TouchDirection(stick)*Mathf.InverseLerp(.11f,.88f,stick.magnitude);
            int input=nextAction>=0?nextAction:held;
            touchSteer=input>=0 && deflect[input].sqrMagnitude>18*18 ? deflect[input] : Vector2.zero;
            if(touchSteer!=Vector2.zero)
            {
                aim=TouchDirection(touchSteer);
                // During the windup the thumb can still correct a stationary cut.
                if(input==lastButton && move.cuts.Length>0 && clock<move.cuts[0].a && travel<.01f
                    && !move.MobileAttack && !move.key.StartsWith("iai",StringComparison.Ordinal))
                {
                    facing=aim;
                    if(activeWave!=null) activeWave=new DojoWaveCast(ground,facing);
                }
            }
            else if(input>=0) aim=Assist(walk);
            else if(walk.sqrMagnitude>.01f) aim=walk.normalized;
            return true;
        }
    }
}
