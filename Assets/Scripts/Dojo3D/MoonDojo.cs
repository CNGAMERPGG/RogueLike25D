using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Move = Moonwell.Dojo3D.DojoActor.Move;

namespace Moonwell.Dojo3D
{
    [RequireComponent(typeof(Camera))]
    public sealed partial class MoonDojo : MonoBehaviour, IDojoProjectileTarget
    {
        [SerializeField, Tooltip("武器规则 JSON。留空使用太刀，运行时可从组件菜单重新应用。")]
        TextAsset weaponRules;
        [SerializeField,Range(1,12)] int initialDummies=3;
        [SerializeField,Range(270,720)] int pixelHeight=432;
        Camera view;
        RenderTexture screen;
        Transform court,stage;
        FossilRim rim;
        internal bool OnCrag => panel.Crag;
        internal CragBounds Boundary => targets.Boundary;
        AudioSource audioOut;
        readonly Dictionary<string,AudioClip> sounds=new Dictionary<string,AudioClip>();
        DojoActor actor;
        DojoPanel panel;
        DojoTargets targets;
        DojoFX fx;
        DojoCombat combat;
        DojoAffixes active;
        DojoTransitionRules activeTransitions;
        DojoElement readyBlade;
        int armor;
        float soundGate;

        internal int TotalDamageDealt => targets.Total;
        internal DojoElement LastReaction => combat.LastReaction;
        internal int Reactions => combat.Reactions;
        internal int WavesCast => combat.WavesCast;

        public void ProjectileHit(int targetIndex, Vector3 direction, int damage, DojoInfusion payload)
        {
            if (combat != null && !Editing && !Paused && downTime<=0)
                combat.ProjectileHit(targetIndex, direction, damage, payload);
        }
        internal DojoLoadout Loadout {get;private set;}
        internal Vector3 Position => actor.Body.position;
        internal int Hits => targets.Hits;
        internal int Count => targets.Count;
        internal Vector3 FirstTarget => targets.Position(0);
        internal bool Editing => panel.Open;
        internal bool Paused => panel.Paused;
        internal string Active => pose.id;
        internal int AirJumps => airJumps;
        internal float ActionTime => clock;
        internal Vector3 BladeTip => actor.Tip;
        internal float Incoming => guardTap;
        internal bool GuardImpact => guardImpact;

        Move move,pose,air;
        Vector3 cameraFocus,ground,origin,aim,facing,cutStart;
        DojoWaveCast activeWave;
        float returnToReady;
        DojoArtSpec art;
        float leadEnd,leadRate;
        float clock,travel,airTime,airScale,residual,drawHeight,speed,fade,transition,pause,bonus,bonusLife,damageScale;
        int airJumps,serial,nextAction,actionRank,drawRank;
        int lastButton=-1, lastJumpSlot=-1, dashStep, bufferedSteps;
        const float DashCut=.17f;
        float queueTime,guardTap,dashScale,fusedPeak;
        readonly int[] nextSlot=new int[4];
        readonly float[] comboTime=new float[4];
        bool waitForRelease,standing,verifying,guardImpact;
        string label;
        static readonly float[] Stagger={1,1.15f,1.30f,1.50f,1.75f,2};
        // One copy retains the existing base. Every copy adds one full base.
        static float Mobility(int rank) => 1.20f*rank;

        void Awake()
        {
            Time.timeScale=1;
            Cursor.visible=true;Cursor.lockState=CursorLockMode.None;
            court=new GameObject("月泉 · 演武台").transform;
            stage=MoonCourt.Build(court);
            actor=new DojoActor(court);
            targets=new DojoTargets(court,stage);
            targets.SetCount(initialDummies);
            panel=new DojoPanel { SwitchMode=SwitchMode, SwitchArena=SwitchArena };
            fx=new DojoFX(court,GetComponent<Camera>());
            combat=new DojoCombat(targets, fx);
#if DEBUG || UNITY_EDITOR || MOONWELL_DOJO_STANDALONE
            verifying=DojoSmoke.Requested;
#endif
            Loadout=verifying?new DojoLoadout():DojoLoadout.Load(actor);
            if (!verifying && weaponRules) ApplyWeaponRules();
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
            StartTouch();
            Resize();
            if(touchEnabled) ResetCourt();
            else
            {
                rim=new FossilRim(court);
                SwitchArena();
            }
        }

        // Weapon owners may bind another profile between actions. Existing
        // strikes, airborne attacks and projectiles keep their original snapshot.
        public void EquipWeapon(TextAsset asset)
        {
            if (Loadout == null) throw new InvalidOperationException("MoonDojo is not running.");
            var rules = asset ? DojoWeaponRules.FromJson(asset.text) : DojoWeaponRules.Default;
            Loadout.Equip(rules, actor);
            panel.CancelDrag();
            ClearInputs();
            weaponRules = asset;
        }

        [ContextMenu("应用武器规则")]
        void ApplyWeaponRules()
        {
            if (Loadout == null)
            {
                Debug.Log("进入 Play 后再应用武器规则。", this);
                return;
            }
            try
            {
                EquipWeapon(weaponRules);
                Debug.Log("[DojoRules] 已应用 " + Loadout.Profile.Id, this);
            }
            catch (Exception error) when (error is ArgumentException or InvalidOperationException)
            {
                Debug.LogError("[DojoRules] 保留 " + Loadout.Profile.Id + "。请检查武器配置。" + error.Message, this);
            }
        }

        void SwitchArena()
        {
            if(touchEnabled) return;
            panel.CancelDrag();
            panel.Crag=!panel.Crag;
            stage.gameObject.SetActive(!OnCrag);
            rim.Show(OnCrag);
            targets.Boundary=OnCrag ? rim.Bounds : null;
            view.transform.rotation=Quaternion.Euler(OnCrag ? FossilRim.Pitch : 38f,0,0);
            view.orthographicSize=9.2f;
            ResetCourt();
            waitForRelease=true;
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
            if(OnCrag)
            {
                rim.Frame(view,Position,targets,k,ref cameraFocus);
                return;
            }
            var focus=MoonCourt.ClampToFloor(stage,ground+Vector3.forward*.8f,4);
            focus.y=.85f;
            cameraFocus=Vector3.Lerp(cameraFocus,focus,k);
            // Keep the usual framing until an extended dash or stacked jump
            // outruns the camera. Reserve headroom for the ears and the HUD.
            var offset=Position-cameraFocus;
            float x=Vector3.Dot(offset,view.transform.right), y=Vector3.Dot(offset,view.transform.up);
            float limitY=view.orthographicSize*.62f, limitX=limitY*view.aspect;
            cameraFocus.x+=x-Mathf.Clamp(x,-limitX,limitX);
            cameraFocus.y+=(y-Mathf.Clamp(y,-limitY,limitY))/view.transform.up.y;
            view.transform.position=cameraFocus-view.transform.forward*24;
        }

        void ResetCourt()
        {
            ground=OnCrag ? FossilRim.Spawn : new Vector3(0,0,-2.5f);
            facing=aim=Vector3.forward;
            actor.Body.SetPositionAndRotation(ground,Quaternion.identity);
            air=null;airJumps=0;residual=bonus=bonusLife=pause=guardTap=0;
            ClearInputs();
            Begin(actor["idle"],0);
            actor.Sample(move,0,1);
            ResetDuel();
            targets.Reset();targets.Step(0,ground);
            combat.Reset();
            soundGate=0;
            fx.Clear();Follow(1);
        }

        void ClearInputs()
        {
            Array.Clear(comboTime,0,comboTime.Length);
            Array.Clear(nextSlot,0,nextSlot.Length);
            queueTime=0;
            lastButton=lastJumpSlot=nextAction=-1;
            bufferedSteps=dashStep=0;
            drawRank=0;
            readyBlade=ReadyElement();
        }

        DojoElement ReadyElement()
        {
            // Show the next left-hand strike while idle, even after a fresh edit.
            foreach (var slot in Loadout.Bar(0))
                if (slot.Playable) return DojoAffixes.Read(slot).infusion.Mask;
            return DojoElement.None;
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

        void OnApplicationFocus(bool focused)
        {
            if (!focused)
            {
                panel?.CancelDrag();
                if(touchEnabled) OnApplicationPause(true);
            }
        }

        void SetPaused(bool value)
        {
            panel.CancelDrag();
            panel.Paused=value;
            if(!value && touchEnabled) panel.ShowTraining=false;
            // Keep the pose and combo cursor. Drop only unconsumed presses so
            // clicking Resume cannot also swing the weapon.
            nextAction=-1;
            bufferedSteps=0;
            queueTime=0;
            waitForRelease=true;
        }

        void SwitchDisplay()
        {
            if (Application.isEditor || Application.isBatchMode) return;
            panel.CancelDrag();
            var desktop=Screen.currentResolution;
            if (Screen.fullScreen)
            {
                float size=Mathf.Min(1f,desktop.width*.94f/1280f,desktop.height*.88f/720f);
                Screen.SetResolution(Mathf.RoundToInt(1280*size),Mathf.RoundToInt(720*size),FullScreenMode.Windowed);
            }
            else Screen.SetResolution(desktop.width,desktop.height,FullScreenMode.FullScreenWindow);
        }

        void Update()
        {
            Resize();
            if(touchEnabled)
            {
                if(ReadTouch(out var movement,out int pressed)) Simulate(movement,pressed);
                return;
            }
            var kb=Keyboard.current;
            var mouse=Mouse.current;
            if (kb!=null)
            {
                if(kb.escapeKey.wasPressedThisFrame)
                {
                    if(Editing) Toggle(false);
                    else SetPaused(!Paused);
                    return;
                }
                if(kb.f11Key.wasPressedThisFrame) { SwitchDisplay(); return; }
                if(kb.tabKey.wasPressedThisFrame || kb.bKey.wasPressedThisFrame)
                {
                    if(Paused) SetPaused(false);
                    Toggle(!Editing);
                    return;
                }
            }
            if(Paused)
            {
                switch(panel.TickPause(mouse))
                {
                    case DojoPanel.PauseAction.Resume: SetPaused(false); break;
                    case DojoPanel.PauseAction.Edit: SetPaused(false); Toggle(true); break;
                    case DojoPanel.PauseAction.Display: SwitchDisplay(); break;
                    case DojoPanel.PauseAction.Exit: Application.Quit(); break;
                }
                return;
            }
            if(kb!=null && kb.mKey.wasPressedThisFrame){SwitchArena();return;}
            if(kb!=null && kb.gKey.wasPressedThisFrame){SwitchMode();return;}
            if (Editing)
            {
                panel.Tick(Loadout,Count,targets.SetCount,ResetCourt);
                if (!Editing) Toggle(false);
                return;
            }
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

            Simulate(walk,held);
        }

        void Simulate(Vector3 walk,int held)
        {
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
            // Preserve rapid taps only within the authored run. Never carry a tap
            // around to slot zero or into a different attack.
            var bar=Loadout.Sequence(action);
            int at=bar.Count>0 && comboTime[action]>0?nextSlot[action]%bar.Count:0;
            if(nextAction==action && bar.Count>1)
            {
                int following=at+bufferedSteps+1;
                string id=bar[at].id;
                if(following<bar.Count && (id=="jump" || id=="dash") && bar[following].id==id)
                    bufferedSteps++;
            }
            else bufferedSteps=0;
            nextAction=action;queueTime=.32f;
            // A tap that was valid at the old join point survives the extra
            // recovery. Holding, wrapping and switching bars use the same gate.
            if(bar.Count>0 && NeedsRecovery(bar[at]))
                queueTime+=Mathf.Max(0,move.duration-move.join);
        }

        void Begin(Move next,float blend)
        {
            activeWave?.Finish(ground);
            returnToReady=0;
            activeWave=null;
            art=default;
            actor.Capture();
            move=pose=next;
            guardImpact=false;
            active=default;
            armor=0;
            standing=next.id=="idle" || next.id=="run";
            label=standing?(next.id=="run"?"移动":"待机"):next.label;
            clock=travel=fade=0;speed=damageScale=dashScale=1;
            transition=blend;
            origin=cutStart=ground;
            leadEnd=0;
            serial+=8;
        }

        bool GroundPair(DojoSlot next) =>
            !standing && move.cuts.Length>0 && next.HasStrike &&
            air==null && airJumps==0 && Position.y<=.01f;

        bool NeedsRecovery(DojoSlot next) =>
            (next.id=="charge" && !standing && next.Profile.Transitions.FinishBeforeCharge(move.key)) ||
            GroundPair(next) && DojoChain.Lead(move.key,actor[next.Clip].key,next.rank,next.Profile.Transitions)<0;

        bool CanStart(DojoSlot next, bool dashLink)
        {
            if(returnToReady>0) return next.id=="dash" && nextAction>=0;
            if(standing)return true;
            if(move.key=="guard")return clock>=move.join;
            if(dashLink)return clock>=DashCut;
            // Only a deliberate dash can interrupt. A held combo must finish its previous strike.
            if(next.id=="dash" && nextAction>=0)return move.id!="dash" || clock>=move.join;
            if(move.id=="jump")return clock >= (next.First=="jump" ? .20f : .21f);
            // Incompatible cuts return to ready at the end of the clip.
            return !NeedsRecovery(next) && clock>=move.join;
        }

        void Land()
        {
            // Landing partway through a run restores its first take-off. Do not
            // rewind an attack that the player placed after the jump.
            if(lastJumpSlot>=0)
            {
                var chain=Loadout.Sequence(lastButton);
                int next=lastJumpSlot+1;
                if(next<chain.Count && chain[next].id=="jump")
                    nextSlot[lastButton]=next-airJumps;
            }
            airJumps=0;
            lastJumpSlot=-1;
        }

        void TryCast(int button,Vector3 walk)
        {
            var chain=Loadout.Sequence(button);
            if(chain.Count==0){nextAction=-1;return;}
            int index=comboTime[button]>0?nextSlot[button]%chain.Count:0;
            var s=chain[index];
            var authored=s;
            // A held mouse may advance to a different follow-up, but may not
            // replay guard and grant a fresh perfect window every cycle.
            if(nextAction<0 && button==lastButton && s.id=="guard" &&
                (move.id=="guard" || move.id=="perfect")) return;
            bool dashLink=s.id=="dash" && move.id=="dash" && lastButton==button &&
                index>0 && chain[index-1].id=="dash";
            if(!CanStart(s,dashLink))return;

            // Resolve against the actor at execution time, not when the press was
            // queued. A jump attack in midair consumes just the strike, even when
            // all jumps are spent. The next grounded use still gets the fusion.
            bool airborne=airJumps>0 || air!=null || Position.y>.01f;
            if(airborne && s.Fused && s.First=="jump" && s.Second!="dash" && s.Second!="charge")
                s=authored.AirborneStrike();
            bool jumps=s.First=="jump";
            // Only the next distinct slot in the same jump sequence can take
            // off again. Repeating a slot, wrapping or changing keys cannot.
            bool continuesJump=button==lastButton && lastJumpSlot>=0 && index==lastJumpSlot+1;
            if(jumps && airborne && !continuesJump)
            {
                nextAction=-1;
                bufferedSteps=0;
                return;
            }

            var rules=authored.Profile.Transitions;
            string prep=move.id=="JC" && Position.y<=.01f ? "charge" : move.id;
            bool ready=move.key=="charge" && clock>=move.join && drawRank>0 && activeTransitions==rules;
            string drawClip=ready && !s.Fused && !s.IsPair && s.HasStrike
                ? rules.DrawClip(s.id,s.rank,prep) : null;

            // An occupied sheath cannot turn directly into a normal attack.
            // Commit the input but leave its slot unconsumed until ready. A
            // deliberate dodge can still interrupt the return to neutral.
            if (move.key=="charge" && drawClip==null && !(s.id=="dash" && nextAction>=0))
            {
                float delay=activeTransitions.ChargeReset;
                drawRank=0;
                Begin(actor["idle"],Mathf.Min(.19f,delay));
                returnToReady=delay;
                label="回正";
                nextAction=button;
                queueTime=Mathf.Max(queueTime,delay+.10f);
                comboTime[button]=Mathf.Max(comboTime[button],delay+.10f);
                return;
            }

            // Advance this binding only after its slot can actually play.
            if(nextAction==button && bufferedSteps>0)
            {
                bufferedSteps--;
                queueTime=.32f;
            }
            else nextAction=-1;
            nextSlot[button]=(index+1)%chain.Count;
            lastButton=button;
            lastJumpSlot=s.id=="jump"?index:-1;
            Move prior=move;
            bool linked=!standing && clock>=prior.join;
            int oldRank=actionRank;
            actionRank=s.rank;
            Vector3 approach=ground-origin;
            bool draw=drawClip!=null;
            string id=drawClip ?? s.Clip;
            var clip=actor[id];
            float skip=0;
            if(linked && GroundPair(s) && !clip.MobileAttack)
                skip=DojoChain.Trim(prior,clip,oldRank,clock,rules.Blend,rules);
            else if(linked && clip.cuts.Length>0)
                skip=rules.MobileTrim(prior.key,clip.key,oldRank,clip.cuts[0].a);
            Begin(clip,draw?rules.DrawBlend:dashLink?.045f:skip>0?rules.Blend:.075f);
            activeTransitions=rules;
            active=DojoAffixes.Read(s);
            armor=active.poise;
            if (authored.HasStrike)
                readyBlade=active.infusion.Mask;
            comboTime[button]=clip.duration+.46f;
            panel.Selected=button;
            label=(draw?"居合 · ":"")+DojoPanel.Summary(s);
            if(touchEnabled) panel.Playing(button,s,draw);
            bool movement=id is "jump" or "dash" or "JF" or "FC";
            Vector3 priorFacing=facing;
            facing=movement && walk.sqrMagnitude>0?walk:aim;
            if(clip.key=="iaiReturn")
                facing=approach.sqrMagnitude>.0001f ? -approach.normalized : -priorFacing;
            art=s.Profile.ArtFor(clip,active);
            if((active.wave>0 || art.art!=DojoArt.None) && clip.cuts.Length>0)
                activeWave=new DojoWaveCast(clip.key=="iaiReturn" ? ground-approach : ground,facing);
            if(clip.key is "iaiAir" or "iaiDive")
            {
                // The airborne release inherits height, never a second takeoff or dash.
                drawHeight=Position.y;
                air=null;
            }
            dashScale=s.First=="dash" || s.Second=="dash" ? Mobility(s.DashRank) : 1f;
            if(skip>0 && clip.MobileAttack)
            {
                // A mounted attack has root motion from its first frames. Shorten
                // preparation without skipping takeoff or teleporting down the path.
                leadEnd=clip.cuts[0].a;
                leadRate=leadEnd/(leadEnd-Mathf.Min(skip,leadEnd*.35f));
            }
            else if(skip>0)
            {
                clock=skip;
                // Start at the sampled root, spreading the skipped step over
                // the remaining motion instead of teleporting on the first tick.
                travel=clip.TravelAt(skip);
                float distance=clip.TravelAt(clip.duration);
                if(distance>travel+.001f)dashScale*=distance/(distance-travel);
            }
            dashStep=dashLink?dashStep+1:1;
            if(dashLink)
            {
                // Alternate the planted foot, pivot to the new input and push
                // back off without carrying any displacement from the old step.
                if(dashStep%2==0)pose=actor["dashLink"];
                fx.DashLink(Position,priorFacing,facing);
                label=dashStep+" 段闪避";
            }
            if (jumps)
            {
                air=clip;
                airTime=fusedPeak=0;
                airScale=Mobility(s.JumpRank);
                airJumps++;
                if(airJumps>1 && id=="jump")
                {
                    pose=actor["airJump"];
                    label=airJumps+" 段跳";
                    // Skip the grounded crouch, keeping the actual height at take-off.
                    clock=airTime=.061f;
                }
                residual=Mathf.Max(0,Position.y);
            }
            if(s.Fused && !s.RankedMotion && !clip.MobileAttack && clip.cuts.Length>0 && actionRank>1)
            {
                // Custom v1 weapons may still bind a single unranked clip. Only
                // those clips need the legacy total-damage compensation.
                var weapon=s.Profile;
                damageScale=TotalDamage(actor[weapon.Clip(clip.key,actionRank)])/TotalDamage(actor[weapon.Clip(clip.key,1)]);
            }
            if (id=="dash" || jumps || s.Fused)Sound("step");
            if (clip.key=="charge")
            {
                string from=linked && id=="charge" ? prior.key : null;
                speed=clip.duration/rules.ChargeDuration(from,oldRank,actionRank,clip.seat);
                comboTime[button]=clip.duration/speed+rules.ChargeHold+.08f;
                Sound("draw");
            }
            if(draw)
            {
                damageScale=rules.DrawDamage(drawRank);
                Sound("wave");
            }
            if(clip.cuts.Length>0 && bonusLife>0)
            {
                damageScale*=1+bonus;
                bonusLife=0;
            }
            drawRank=0;
        }

        static float TotalDamage(Move clip)
        {
            float total=0;
            foreach(var cut in clip.cuts)total+=cut.damage;
            return Mathf.Max(1,total);
        }

        void Step(float dt,Vector3 walk,int held)
        {
            fx.Step(dt);
            if (targets.Fighting && RecoverPlayer(dt)) return;
            soundGate-=dt;
            for(int i=0;i<comboTime.Length;i++)comboTime[i]-=dt;
            returnToReady=Mathf.Max(0,returnToReady-dt);
            queueTime-=dt;bonusLife-=dt;
            if(queueTime<=0){nextAction=-1;bufferedSteps=0;}
            int input=nextAction>=0?nextAction:held;
            if(input>=0)TryCast(input,walk);
            bool holdingGuard = (move.id=="guard" || move.id=="perfect") && (touchEnabled ? lastButton>=0 && buttons[lastButton]>=0 : lastButton switch
            {
                0 or 1 => held==lastButton,
                2 => Keyboard.current?.spaceKey.isPressed == true,
                3 => Keyboard.current?.leftShiftKey.isPressed == true,
                _ => false
            });
            if(guardTap>0)
            {
                guardTap-=dt;
                if(guardTap<=0)TestGuard(holdingGuard);
            }
            if (standing)
            {
                string locomotion=walk.sqrMagnitude>0 && returnToReady<=0?"run":"idle";
                if(move.id!=locomotion)Begin(actor[locomotion],.12f);
                facing=walk.sqrMagnitude>0?walk:aim;
            }
            float prev=clock;
            if(clock<leadEnd)
            {
                float quick=Mathf.Min(dt,(leadEnd-clock)/leadRate);
                clock+=quick*leadRate+(dt-quick);
            }
            else clock+=dt*speed;
            fade+=dt;
            if(standing)clock%=move.duration;
            if(move.key=="charge" && clock>=move.join)drawRank=actionRank;
            // The baked block includes recoil at contact even when no one
            // attacks. Sample only the raised sword until a real impact.
            // Keep the actual input clock independent of this pose time.
            if(holdingGuard && guardImpact && clock>=move.join) guardImpact=false;
            float poseTime=move.id=="guard" && !guardImpact ? Mathf.Min(clock,.18f) : clock;
            var motion=actor.Sample(pose,poseTime,transition>0?Mathf.SmoothStep(0,1,fade/transition):1,art.art);
            var start=ground;
            if((standing && returnToReady<=0) || move.id=="jump")
                ground+=walk*(4.1f*dt);
            else ground+=facing*((motion.x-travel)*dashScale);
            travel=motion.x;
            ground=OnCrag ? Boundary.Move(start,ground,FossilRim.BodyRadius)
                : MoonCourt.ClampToFloor(stage,ground);
            float y=motion.y;
            bool freeJump=air!=null && air.id=="jump";
            bool followingArc=air!=null && (freeJump || move==air);
            if(freeJump)
            {
                if(move!=air && move.cuts.Length>0 && clock<.25f)airTime+=dt*.55f;
                else airTime+=dt;
                float k=Mathf.Clamp01((airTime-.116f)/.63393f);
                // Each take-off rises its full distance from the current height.
                // Blend the carried height out only on the way back down.
                float carry=1-Mathf.SmoothStep(0,1,2*k-1);
                y=Mathf.Max(y,4.50089f*airScale*k*(1-k)+residual*carry);
                if(k>=1)air=null;
            }
            else if(air!=null)
            {
                // Fused jumps use their own shorter arc. Carry the first jump's height
                // into the second take-off, then shed it on the baked descent.
                if(move!=air)air=null;
                else
                {
                    fusedPeak=Mathf.Max(fusedPeak,y);
                    y=y*airScale+residual*(fusedPeak>0?y/fusedPeak:1);
                    // The baked jump-sheath stops at the apex. Finish the arc in real
                    // time, leaving a short grounded window before the sheath expires.
                    if(move.id=="JC" && clock>=move.join)
                        y*=1-Mathf.SmoothStep(0,1,(clock-move.join)/speed/.31f);
                    if(move.MobileAttack && clock>=move.landing) y=0;
                    if(fusedPeak>0 && y<=0)air=null;
                }
            }
            // Leave an aerial fusion continuously, even when its follow-up begins before landing.
            if(move.key=="iaiDive")
                y=drawHeight*(1-Mathf.SmoothStep(0,1,clock/move.landing));
            else if(move.key=="iaiAir")
                y=drawHeight*(1-Mathf.SmoothStep(0,1,(clock-move.join-.05f)/.19f));
            else if(!followingArc && Position.y>y) y=Mathf.Max(y,Position.y-11*dt);
            if(airJumps>0 && air==null && y<=0)Land();
            actor.Body.position=ground+Vector3.up*y;
            var rot=Quaternion.LookRotation(facing);
            actor.Body.rotation=Quaternion.RotateTowards(actor.Body.rotation,rot,dt*(standing?1000:2700));
            fx.Blade(standing ? readyBlade : active.infusion.Mask, actor.Hilt, actor.Tip);
            fx.Gather(art,move,clock);
            if (activeWave!=null && !activeWave.finished &&
                (art.art==DojoArt.Fan ? clock>=move.landing :
                    clock>=move.join || (clock>=move.cuts[^1].hit && Mathf.Abs(move.TravelAt(move.join)-travel)<.001f)))
                activeWave.Finish(ground);
            combat.Step(dt);
            if (combat.Impact && soundGate <= 0) { Sound("hit"); soundGate=.09f; }
            if(move.id=="jump" || move.id=="dash" || move.key=="charge" || move.id=="guard" || move.id=="perfect" || move.id=="thrust6")
                fx.Move(move.id=="thrust6"?"flight":move.key,Mathf.Clamp01(clock/move.duration),Position,facing);
            else if(move.MobileAttack)
            {
                bool ride=move.key=="thrust" && move.rank==6;
                float end=move.motion=="jump"?move.landing:move.join;
                if(clock<end) fx.Move(ride?"flight":move.motion,clock/end,Position,facing);
            }
            else if(move.id.Length==2)
                fx.Move(move.id[0]=='J'?"jump":"dash",Mathf.Clamp01(clock/move.duration),Position,facing);
            for(int j=0;j<move.cuts.Length;j++)
            {
                var c=move.cuts[j];
                if(clock>=c.a && prev<c.b)
                {
                    if(prev<c.a)Sound(move.key=="thrust"?"stab":actionRank>=3?"spin":"slash");
                    fx.Swing(serial+j,move.key,actionRank,j+1,origin,Position,CutFacing(c),actor.Hilt,actor.Tip,
                        Mathf.InverseLerp(c.a,c.b,clock));
                }
                if(prev<c.hit && clock>=c.hit)Strike(j,c.damage);
            }
            if(targets.Fighting)
            {
                int contact=targets.AdvanceFoes(dt,Position,duelSound);
                if(contact>=0 && grace<=0) TestGuard(holdingGuard,contact);
            }
            targets.Step(dt,Position);
            if(targets.Fighting) targets.PoseFoes(fx);
            if(move.id=="guard" && !guardImpact)
            {
                if(!holdingGuard && clock>=move.join) Begin(actor["idle"],.19f);
                return;
            }
            if(move.id=="perfect" && holdingGuard && clock>=move.join+.07f)
            {
                Begin(actor["guard"],.12f);
                clock=move.join; // back to the brace, outside the perfect window
                return;
            }
            if(!standing && clock>=move.duration)
            {
                // Keep the sheathed pose briefly to allow a second click. Only an explicit
                // preparation can lead to an iai. Waiting returns to an ordinary stance.
                if(move.key=="charge" && clock<move.duration+activeTransitions.ChargeHold*speed)return;
                float recover=move.key=="charge"?activeTransitions.ChargeReset:0;
                drawRank=0;
                Begin(actor["idle"],.155f);
                returnToReady=recover;
            }
        }

        Vector3 CutFacing(DojoActor.Cut cut) =>
            cut.yaw==0 ? facing : Quaternion.AngleAxis(cut.yaw,Vector3.up)*facing;

        partial void ObserveStrike(DojoStrike strike);

        Vector3 WaveProjection(int index,Vector3 direction)
        {
            if (move.LandingSlam(index)) return ground;
            if (move.motion=="jump" && move.key=="thrust")
            {
                var landing=ground+facing*((move.TravelAt(move.landing)-travel)*dashScale);
                return OnCrag ? Boundary.Move(ground,landing,FossilRim.BodyRadius)
                    : MoonCourt.ClampToFloor(stage,landing);
            }
            if (move.key is "cleave" or "b5")
            {
                Vector3 tip=actor.Tip-ground;
                tip.y=0;
                if (Vector3.Dot(tip,direction)>.65f)
                    return ground+Vector3.ClampMagnitude(tip,2.6f);
            }
            return ground+direction*1.42f;
        }

        void Strike(int index,int damage)
        {
            // A thrust only sweeps the distance since its previous beat. A
            // returning edge turns its hitbox and wave, never the locomotion.
            Vector3 direction=CutFacing(move.cuts[index]);
            var strike=new DojoStrike(move,actionRank,index,Mathf.RoundToInt(damage*damageScale*active.PowerScale),
                move.MobileAttack?cutStart:origin,ground,direction,active,activeWave,Position.y,
                activeWave!=null ? WaveProjection(index,direction) : null);
            if(activeWave!=null && move.key=="thrust")
            {
                fx.TipFlash(actor.Tip);
                if (art.art==DojoArt.Wire) activeWave.Mark(actor.Tip);
            }
            cutStart=ground;
            bool airborneImpact=move.motion=="jump" && (move.key is "cleave" or "b5") && index<move.cuts.Length-1;
            if(!airborneImpact) fx.Hit(move.LandingSlam(index)?"JD":move.key,actionRank,origin,Position,direction);
            ObserveStrike(strike);
            if (combat.Strike(strike))
            {
                pause=strike.Heavy?.032f:.017f;
                Sound("hit");
                soundGate=.09f;
            }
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
            string status=guardTap>0?"模拟受击    "+guardTap.ToString("0.00")+" 秒":bonusLife>0?label+"  ·  下一招 +"+Mathf.RoundToInt(100*bonus)+"%":label;
            if (guardTap<=0 && combat.Caption!=null && bonusLife<=0)
                status="反应    "+combat.Caption;
            panel.Health=health;
            if(targets.Fighting) panel.DuelHint=DuelHint();
            if(touchEnabled)
                panel.PaintPhone(Loadout,Count,stick,touchHeld,touchSteer,guardTap>0 || bonusLife>0 || combat.Caption!=null ? status : null,Hits);
            else panel.Draw(Loadout,Count,status,Hits,targets.Total.ToString());
        }

        void OnDestroy()
        {
            if (screen){view.targetTexture=null;screen.Release();Destroy(screen);}
            if(touchEnabled) UnityEngine.InputSystem.EnhancedTouch.EnhancedTouchSupport.Disable();
            rim?.Dispose();actor?.Dispose();fx?.Dispose();targets?.Dispose();panel?.Dispose();
            if(court){Destroy(court.gameObject);MoonCourt.Release();}
        }
    }
}
