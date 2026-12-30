using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Move = Moonwell.Dojo3D.DojoActor.Move;

namespace Moonwell.Dojo3D
{
    [RequireComponent(typeof(Camera))]
    public sealed class MoonDojo : MonoBehaviour
    {
        [SerializeField,Range(1,12)] int initialDummies=3;
        [SerializeField,Range(270,720)] int pixelHeight=432;
        Camera view;
        RenderTexture screen;
        Transform court,stage;
        AudioSource audioOut;
        readonly Dictionary<string,AudioClip> sounds=new Dictionary<string,AudioClip>();
        DojoActor actor;
        DojoPanel panel;
        DojoTargets targets;
        DojoFX fx;
        internal DojoLoadout Loadout {get;private set;}
        internal Vector3 Position => actor.Body.position;
        internal int Hits => targets.Hits;
        internal int Count => targets.Count;
        internal Vector3 FirstTarget => targets.Position(0);
        internal bool Editing => panel.Open;
        internal string Active => move.id;

        Move move,air;
        Vector3 cameraFocus,ground,origin,aim,facing;
        float clock,travel,airTime,airScale,residual,speed,fade,transition,pause,bonus,bonusLife,damageScale;
        int airJumps,serial,lastBar,slot,nextAction,actionRank,drawRank;
        float queueTime,comboTime,guardTap;
        bool closedByMouse,waitForRelease,returning,standing,verifying;
        string label;
        static readonly float[] Stagger={1,1.15f,1.30f,1.50f,1.75f,2};
        static float Mobility(int rank) => 1+(rank-1)*.15f;

        void Awake()
        {
            Time.timeScale=1;
            Cursor.visible=true;Cursor.lockState=CursorLockMode.None;
            court=new GameObject("月泉 · 演武台").transform;
            stage=MoonCourt.Build(court);
            actor=new DojoActor(court);
            targets=new DojoTargets(court);
            targets.SetCount(initialDummies);
            panel=new DojoPanel();
            fx=new DojoFX(court);
#if DEBUG || UNITY_EDITOR
            verifying=Array.IndexOf(Environment.GetCommandLineArgs(),"-dojo3dVerify")>=0;
#endif
            Loadout=verifying?new DojoLoadout():DojoLoadout.Load(actor);
            audioOut=gameObject.AddComponent<AudioSource>();
            audioOut.playOnAwake=false;
            foreach (var name in new[]{"slash","stab","draw","spin","hit","step","guard","parry","warn","hurt","wave"})
                sounds[name]=Resources.Load<AudioClip>("Moonwell/Audio/"+name);
            view=GetComponent<Camera>();
            view.orthographic=true;
            view.nearClipPlane=.1f;view.farClipPlane=70;
            view.cullingMask=~0;view.allowHDR=view.allowMSAA=false;
            view.clearFlags=CameraClearFlags.SolidColor;
            view.backgroundColor=new Color(.034f,.054f,.102f);
            view.transform.rotation=Quaternion.Euler(38f,0,0);
            view.depth=-5;
            // The world is pixelated. IMGUI compositing and menus keep the native resolution.
            var display=new GameObject("Presentation").AddComponent<Camera>();
            display.transform.SetParent(court,false);
            display.cullingMask=0;display.depth=0;
            display.clearFlags=CameraClearFlags.SolidColor;display.backgroundColor=Color.black;
            Resize();
            ResetCourt();
        }

        void Resize()
        {
            float aspect=(float)Mathf.Max(1,Screen.width)/Mathf.Max(1,Screen.height);
            int w=Mathf.Clamp(Mathf.RoundToInt(aspect*pixelHeight),128,2560);
            if (screen && screen.width==w && screen.height==pixelHeight)return;
            if (screen){view.targetTexture=null;screen.Release();Destroy(screen);}
            screen=new RenderTexture(w,pixelHeight,24,RenderTextureFormat.ARGB32)
                {filterMode=FilterMode.Point,antiAliasing=1,name="Moonwell • pixel view"};
            screen.Create();
            view.targetTexture=screen;view.aspect=(float)w/pixelHeight;
            view.orthographicSize=9.2f;
        }

        void Follow(float k)
        {
            var focus=MoonCourt.ClampToFloor(stage,ground+Vector3.forward*.8f,4);
            focus.y=.85f;
            cameraFocus=Vector3.Lerp(cameraFocus,focus,k);
            view.transform.position=cameraFocus-view.transform.forward*24;
        }

        void ResetCourt()
        {
            ground=new Vector3(0,0,-2.5f);
            facing=aim=Vector3.forward;
            actor.Body.SetPositionAndRotation(ground,Quaternion.identity);
            air=null;airJumps=0;residual=bonus=bonusLife=pause=guardTap=0;
            ClearInputs();
            Begin(actor["idle"],0);
            actor.Sample(move,0,1);
            targets.Reset();targets.Step(0,ground);
            fx.Clear();Follow(1);
        }

        void ClearInputs()
        {
            comboTime=queueTime=0;
            slot=lastBar=nextAction=-1;
            drawRank=0;
        }

        void Toggle(bool open)
        {
            panel.Open=open;
            if (!open)
            {
                ClearInputs();
                waitForRelease=true;
                if(!verifying)Loadout.Save();
            }
        }

        void Update()
        {
            if (returning)return;
            Resize();
            var kb=Keyboard.current;
            var mouse=Mouse.current;
            if (closedByMouse){closedByMouse=false;Toggle(false);return;}
            if (kb!=null)
            {
                if(kb.tabKey.wasPressedThisFrame || kb.bKey.wasPressedThisFrame || Editing && kb.escapeKey.wasPressedThisFrame)
                {Toggle(!Editing);return;}
                if(!Editing && kb.escapeKey.wasPressedThisFrame)
                {returning=true;RogueLike25D.GAS.MoonwellGame.Open();return;}
            }
            if (Editing)return;
            Vector3 walk=Vector3.zero;
            if(kb!=null)
            {
                if (kb.tKey.wasPressedThisFrame) targets.SetCount(Mathf.Min(12,Count+1));
                if (kb.rKey.wasPressedThisFrame){ResetCourt();return;}
                if (kb.fKey.wasPressedThisFrame && guardTap<=0){guardTap=.65f;Sound("warn");}
                walk=new Vector3((kb.dKey.isPressed?1:0)-(kb.aKey.isPressed?1:0),0,
                    (kb.wKey.isPressed?1:0)-(kb.sKey.isPressed?1:0)).normalized;
            }
            int held=-1;
            if(mouse!=null)
            {
                var cursor=mouse.position.ReadValue();
                var ray=view.ViewportPointToRay(new Vector3(cursor.x/Mathf.Max(Screen.width,1),cursor.y/Mathf.Max(Screen.height,1),0));
                if(new Plane(Vector3.up,Vector3.zero).Raycast(ray,out float d))
                {
                    var delta=ray.GetPoint(d)-ground;delta.y=0;
                    if(delta.sqrMagnitude>.015f)aim=delta.normalized;
                }
                bool l=mouse.leftButton.isPressed,r=mouse.rightButton.isPressed;
                if(!l&&!r)waitForRelease=false;
                if(!waitForRelease)
                {
                    if(mouse.rightButton.wasPressedThisFrame)Queue(1);
                    else if(mouse.leftButton.wasPressedThisFrame)Queue(0);
                    held=r?1:l?0:-1;
                }
            }
            if(kb!=null)
            {
                if(kb.spaceKey.wasPressedThisFrame)Queue(2);
                if(kb.leftShiftKey.wasPressedThisFrame)Queue(3);
            }

            float dt=Mathf.Min(.10f,Time.deltaTime);
            // Resolve every blade even on a slow frame. Consume a press once per simulation.
            while(dt>.00001f)
            {
                float step=Mathf.Min(dt,1f/90);
                dt-=step;
                if (pause>0){pause-=step;continue;}
                Step(step,walk,held);
            }
            fx.Flush();
            Follow(1-Mathf.Exp(-7*Time.deltaTime));
        }

        void Queue(int action)
        {
            nextAction=action;queueTime=.32f;
        }

        void Begin(Move next,float blend)
        {
            actor.Capture();
            move=next;
            standing=next.id=="idle" || next.id=="run";
            label=standing?(next.id=="run"?"移动":"待机"):next.label;
            clock=travel=fade=0;speed=damageScale=1;
            transition=blend;
            origin=ground;
            serial+=8;
        }

        bool CanStart(int input)
        {
            if(standing)return true;
            if(move.id=="miss" || move.key=="guard")return clock>=move.join;
            if(input==3)return move.id!="dash" || clock>=move.join;
            if(input==2 && move.id=="jump")return clock>=.20f;
            if(move.id=="jump")return clock>=.21f;
            return clock>=move.join;
        }

        void Cast(int button,Vector3 walk)
        {
            Move prior=move;
            bool linked=!standing && clock>=prior.join;
            int oldRank=actionRank;
            string id;
            if(button<2)
            {
                var chain=button==0?Loadout.left:Loadout.right;
                slot=lastBar==button && comboTime>0 ? (slot+1)%chain.Count : 0;
                lastBar=button;
                var s=chain[slot];
                actionRank=s.rank;
                id=s.Clip;
            }
            else
            {
                id=button==2?"jump":"dash";
                actionRank=button==2?Loadout.jump:Loadout.dash;
            }
            if((id=="jump" || id.StartsWith("J",StringComparison.Ordinal)) && airJumps>=2)return;
            if(drawRank>0 && (id.StartsWith("reverse",StringComparison.Ordinal) || id.StartsWith("rise",StringComparison.Ordinal)))
                id=(id.StartsWith("reverse",StringComparison.Ordinal)?"iaiWide":"iaiUp")+actionRank;
            var clip=actor[id];
            bool draw=clip.key=="iaiWide" || clip.key=="iaiUp";
            bool natural=linked && (prior.key=="slash" && clip.key=="reverse" || prior.key=="reverse" && clip.key=="slash"
                || prior.key=="rise" && clip.key=="cleave" || prior.key=="cleave" && clip.key=="rise");
            Begin(clip,draw?.035f:natural?.095f:.075f);
            if (natural)
            {
                float skip=oldRank>=6?.05f:oldRank>=3?.10f:.17f;
                clock=Mathf.Min(skip,clip.cuts[0].a*.56f);
            }
            if (button<2)
            {
                comboTime=clip.duration+.46f;
                if (!Editing)panel.Selected=button;
            }
            bool movement=clip.id=="jump"||clip.id=="dash"||clip.id=="JF";
            facing=movement && walk.sqrMagnitude>0?walk:aim;
            if (id=="jump")
            {
                air=clip;airTime=0;
                airScale=Mobility(actionRank);airJumps++;
                if(airJumps==2)label="二段跳";
                residual=Mathf.Max(0,Position.y);
            }
            if (id=="dash" || id=="jump" || id.Length==2)Sound("step");
            if (clip.key=="charge")
            {
                float seat=clip.seat;
                if (linked && id=="charge")
                {
                    int tier=oldRank>=6?2:oldRank>=3?1:0;
                    if(prior.key=="slash")seat=tier==0?.18f:tier==1?.24f:.32f;
                    if(prior.key=="cleave")seat=tier==0?.20f:tier==1?.26f:.34f;
                    if(prior.key=="thrust")seat=tier==0?.32f:tier==1?.38f:.55f;
                }
                float target=Mathf.Max(.1f,seat*(1-(actionRank-1)*.10f));
                speed=clip.duration/(target+.072f);
                Sound("draw");
            }
            if(draw)
            {
                damageScale=drawRank==6?1.6f:1+(drawRank-1)*.1f;
                Sound("wave");
            }
            if(clip.cuts.Length>0 && bonusLife>0)
            {
                damageScale*=1+bonus;
                bonusLife=0;
            }
            drawRank=0;
        }

        void Step(float dt,Vector3 walk,int held)
        {
            fx.Step(dt);
            comboTime-=dt;queueTime-=dt;bonusLife-=dt;
            if(queueTime<=0)nextAction=-1;
            int input=nextAction>=0?nextAction:held;
            if(input>=0 && CanStart(input))
            {
                nextAction=-1;
                Cast(input,walk);
            }
            if(guardTap>0)
            {
                guardTap-=dt;
                if(guardTap<=0)TestGuard();
            }
            if (standing)
            {
                string locomotion=walk.sqrMagnitude>0?"run":"idle";
                if(move.id!=locomotion)Begin(actor[locomotion],.12f);
                facing=walk.sqrMagnitude>0?walk:aim;
            }
            float prev=clock;
            clock+=dt*speed;fade+=dt;
            if(standing)clock%=move.duration;
            if(move.key=="charge" && clock>=move.join)drawRank=actionRank;
            var motion=actor.Sample(move,clock,transition>0?Mathf.SmoothStep(0,1,fade/transition):1);
            if(standing || move.id=="jump")
                ground+=walk*(4.1f*dt);
            else
            {
                float scale=move.id=="dash"?Mobility(actionRank):1;
                if(move.id.Length==2 && move.id.Contains("F"))scale=Mobility(Loadout.dash);
                ground+=facing*((motion.x-travel)*scale);
            }
            travel=motion.x;
            ground=MoonCourt.ClampToFloor(stage,ground);
            float y=motion.y;
            if(air!=null)
            {
                if(move!=air && move.cuts.Length>0 && clock<.25f)airTime+=dt*.55f;
                else airTime+=dt;
                float k=Mathf.Clamp01((airTime-.116f)/.63393f);
                y=Mathf.Max(y,4.50089f*airScale*k*(1-k)+residual*(1-k*k));
                if(k>=1){air=null;airJumps=0;residual=0;}
            }
            else if(move.id.Length==2 && move.id[0]=='J')y*=Mobility(Loadout.jump);
            // Leave an aerial fusion continuously, even when its follow-up begins before landing.
            if (Position.y>y) y=Mathf.Max(y,Position.y-11*dt);
            actor.Body.position=ground+Vector3.up*y;
            var rot=Quaternion.LookRotation(facing);
            actor.Body.rotation=Quaternion.RotateTowards(actor.Body.rotation,rot,dt*(standing?1000:2700));
            if(move.id=="jump" || move.id=="dash" || move.key=="charge" || move.key=="guard" || move.id=="thrust6")
                fx.Move(move.id=="thrust6"?"flight":move.key,Mathf.Clamp01(clock/move.duration),Position,facing);
            else if(move.id.Length==2)
                fx.Move(move.id[0]=='J'?"jump":"dash",Mathf.Clamp01(clock/move.duration),Position,facing);
            for(int j=0;j<move.cuts.Length;j++)
            {
                var c=move.cuts[j];
                if(clock>=c.a && prev<c.b)
                {
                    if(prev<c.a)Sound(move.key=="thrust"?"stab":actionRank>=3?"spin":"slash");
                    fx.Swing(serial+j,move.key,actionRank,j+1,origin,Position,facing,actor.Hilt,actor.Tip,
                        Mathf.InverseLerp(c.a,c.b,clock));
                }
                if(prev<c.hit && clock>=c.hit)Strike(j,c.damage);
            }
            targets.Step(dt,Position);
            if(!standing && clock>=move.duration)
            {
                // Keep the sheathed pose briefly to allow a second click. Only an explicit
                // preparation can lead to an iai. Waiting returns to an ordinary stance.
                if(move.key=="charge" && clock<move.duration+.38f*speed)return;
                drawRank=0;
                Begin(actor["idle"],.155f);
            }
        }

        void TestGuard()
        {
            bool blocked=move.id=="guard" && clock>=.045f && clock<=.43f;
            bool perfect=blocked && clock<=.205f;
            if(blocked)
            {
                bonus=(actionRank==6?40:5+5*actionRank)*.01f;
                bonusLife=2.5f;
                if(perfect){ Begin(actor["perfect"],.045f);clock=.145f; }
                label=perfect?"完美格挡":"格挡成功";
                fx.Hit(perfect?"perfect":"guard",actionRank,origin,Position,facing);
                Sound(perfect?"parry":"guard");pause=perfect?.065f:.035f;
                for(int i=0;i<Count;i++)
                    if((targets.Position(i)-ground).sqrMagnitude<6.25f)
                    {
                        targets.Deflect(i,facing,.21f*Stagger[actionRank-1]);
                        fx.Impact(targets.Position(i)+Vector3.up,perfect);
                    }
            }
            else if(!((move.id=="dash" && clock<=.164f) || (move.id.Length==2 && move.id.Contains("F") && clock<=.09f)))
            {
                Begin(actor["miss"],.045f);label="受击僵直";Sound("hurt");
                ClearInputs();
            }
        }

        bool InArc(Vector3 target,int index)
        {
            Vector3 delta=target-ground;
            float reach=2.05f*Mathf.Max(1,move.reach)+.44f;
            float angle=110;
            switch(move.key)
            {
                case "iaiUp":
                    Vector3 path=target-origin;
                    float along=Vector3.Dot(path,facing);
                    return along>=-.4f && along<=(ground-origin).magnitude+.75f &&
                        (path-facing*along).magnitude<=move.width*.6f+.45f;
                case "iaiWide":reach=1.2f*move.radius+.44f;angle=move.angle;break;
                case "thrust":
                    float z=Vector3.Dot(delta,facing);
                    return z>=-.64f && z<=reach+.25f && (delta-z*facing).sqrMagnitude<.82f;
                case "slash":angle=actionRank==6 && index>0?360:actionRank>=4?282:actionRank>=3?270:actionRank==2?132:120;break;
                case "reverse":angle=index==3?165:index==2?147:actionRank>=3?139:actionRank==2?128:120;break;
                case "rise":angle=82;break;
                case "cleave":angle=move.id=="JD"?360:actionRank>=3?142:96;break;
            }
            return delta.magnitude<=reach && (delta.sqrMagnitude<.5f || Vector3.Angle(facing,delta)<=angle*.5f+7);
        }

        void Strike(int index,int damage)
        {
            bool heavy=actionRank>=3 || move.key=="iaiUp" || move.key=="iaiWide" || move.id=="JD";
            fx.Hit(move.id=="JD"?"JD":move.key,actionRank,origin,Position,facing);
            bool hit=false;
            for(int i=0;i<Count;i++)
            {
                if(!InArc(targets.Position(i),index))continue;
                hit=true;
                bool upper=move.key=="rise" || move.key=="iaiUp";
                targets.Hit(i,Mathf.RoundToInt(damage*damageScale),facing,
                    upper?Mathf.Max(move.lift,.45f):0,upper?Mathf.Max(move.hang,.48f):0,move.key=="cleave");
                fx.Impact(targets.Position(i)+Vector3.up*1.22f,heavy);
            }
            if(hit){pause=heavy?.032f:.017f;Sound("hit");}
        }

        void Sound(string id)
        {
            if(sounds.TryGetValue(id,out var clip) && clip)audioOut.PlayOneShot(clip,.44f);
        }

        void OnGUI()
        {
            if(!screen || panel==null || move==null)return;
            if(Event.current.type==EventType.Repaint)
            {
                GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),screen,ScaleMode.StretchToFill,false);
                targets.Draw(view);
            }
            bool before=Editing;
            string status=guardTap>0?"试挡  "+guardTap.ToString("0.00"):bonusLife>0?label+"  ·  下一招 +"+Mathf.RoundToInt(100*bonus)+"%":label;
            panel.Draw(Loadout,Count,status,Hits,targets.Total.ToString(),targets.SetCount,ResetCourt);
            if(before && !Editing)closedByMouse=true;
        }

        void OnDestroy()
        {
            if (screen){view.targetTexture=null;screen.Release();Destroy(screen);}
            actor?.Dispose();fx?.Dispose();targets?.Dispose();panel?.Dispose();
            if(court){Destroy(court.gameObject);MoonCourt.Release();}
        }
    }
}
