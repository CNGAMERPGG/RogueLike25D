using UnityEngine;
using RogueLike25D.GAS.Core;
namespace RogueLike25D.GAS
{
    public enum PlayerActionPose{None,Blade,Whirlwind,Rage,Arc,Charge,ChargedRelease,Dash,DashLand,Invulnerability,Ultimate,Guard}
    [DefaultExecutionOrder(150)]
    [RequireComponent(typeof(AbilitySystemComponent))]
    public sealed class PlayerCombatAnimator:MonoBehaviour
    {
        public PlayerActionPose CurrentPose{get;private set;}
        public float Progress{get;private set;}
        public bool PreviewMode{get;private set;}
        public bool BladeVisible=>blade&&blade.enabled;
        public bool SheathedHiltVisible=>hilt&&hilt.enabled;
        public SpriteRenderer BladeRenderer=>blade;
        public bool IsReady=>paper&&paper.Rig&&weapons&&weapons.IsReady;
        public int UltimateVisualWaves{get;private set;}
        public int ChargedReleases{get;private set;}
        public int Landings{get;private set;}
        public Vector3 Aim=>aim;
        public int ActivationCount(WarriorAction action)=>activations[(int)action];
        public Transform Bone(int index)=>paper.Bone(index);
        private readonly int[] activations=new int[7];
        private AbilitySystemComponent actor;
        private WarriorCombatController combat;
        private SootPaperAnimator paper;
        private PlayerWeaponLibrary weapons;
        private Transform weaponRoot;
        private SpriteRenderer blade,scabbard,hilt;
        private PlayerActionPose transient;
        private float age,duration=1,ultimateAge=10,spin,impactAge=10,releasePower;
        private Vector3 aim=Vector3.back;
        private float previewProgress;
        private PlayerActionPose previewPose;
        private bool previewMoving;

        private void Awake()
        {
            actor=GetComponent<AbilitySystemComponent>();combat=GetComponent<WarriorCombatController>();
            paper=GetComponentInChildren<SootPaperAnimator>();
            weapons=Resources.Load<PlayerWeaponLibrary>("Characters/Soot/Weapons/WeaponLibrary");
            if(!IsReady){Debug.LogError("Player weapon artwork or paper rig missing.",this);return;}
            weaponRoot=new GameObject("Soot weapon rig").transform;weaponRoot.SetParent(paper.Rig,false);
            blade=Part("Katana",weapons.blade,12);scabbard=Part("Scabbard",weapons.scabbard,1);hilt=Part("Sheathed grip",weapons.hilt,2);
            hilt.transform.SetParent(scabbard.transform,false);hilt.transform.localPosition=new Vector3(0,0.025f,-0.003f);
            blade.enabled=false;
        }
        private SpriteRenderer Part(string name,Sprite sprite,int order)
        {
            var item=new GameObject(name,typeof(SpriteRenderer));item.transform.SetParent(weaponRoot,false);
            var renderer=item.GetComponent<SpriteRenderer>();renderer.sprite=sprite;renderer.sharedMaterial=weapons.material;renderer.sortingOrder=order;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;renderer.receiveShadows=false;return renderer;
        }
        public void UpdateAim(Vector3 direction)
        {
            direction.y=0;if(direction.sqrMagnitude>0.001f)aim=direction.normalized;
        }
        public void OnActivated(WarriorAction action,Vector3 direction,bool third=false)
        {
            activations[(int)action]++;UpdateAim(direction);
            if(action==WarriorAction.Ultimate){ultimateAge=0;spin=0;impactAge=0;return;}
            PlayerActionPose pose=action==WarriorAction.Blade?(third?PlayerActionPose.Whirlwind:PlayerActionPose.Blade):
                action==WarriorAction.Rage?PlayerActionPose.Rage:action==WarriorAction.Arc?PlayerActionPose.Arc:
                action==WarriorAction.ChargedArc?PlayerActionPose.Charge:action==WarriorAction.Dash?PlayerActionPose.Dash:PlayerActionPose.Invulnerability;
            float seconds=pose==PlayerActionPose.Blade||pose==PlayerActionPose.Whirlwind?Mathf.Min(0.30f,combat.Cooldown(WarriorAction.Blade)*0.86f):
                pose==PlayerActionPose.Arc?0.34f:pose==PlayerActionPose.Dash?0.18f:pose==PlayerActionPose.Rage?0.42f:0.35f;
            Play(pose,seconds);
        }
        private void Play(PlayerActionPose pose,float seconds){transient=pose;age=0;duration=Mathf.Max(0.05f,seconds);}
        public void ReleaseCharge(float fraction,Vector3 direction)
        {UpdateAim(direction);releasePower=fraction;ChargedReleases++;Play(PlayerActionPose.ChargedRelease,0.44f);}
        public void CancelChargePose(){if(transient==PlayerActionPose.Charge)transient=PlayerActionPose.None;}
        public void DashLanding(){Landings++;Play(PlayerActionPose.DashLand,0.28f);}
        public void UltimatePulse(){UltimateVisualWaves++;impactAge=0;}
        public void ClearAll()
        {
            transient=PlayerActionPose.None;age=0;ultimateAge=10;impactAge=10;PreviewMode=false;CurrentPose=PlayerActionPose.None;
            if(paper)paper.CombatFacingLocked=false;
            if(IsReady){ResetRoot(false);blade.enabled=false;hilt.enabled=true;}
        }
        public void SetPreview(PlayerActionPose pose,float progress,Vector3 direction,bool moving=false)
        {
            PreviewMode=true;previewPose=pose;previewProgress=Mathf.Clamp01(progress);previewMoving=moving;UpdateAim(direction);
            Render(pose,previewProgress,previewProgress*0.7f,previewProgress*420,moving);
        }
        public void ClearPreview(){PreviewMode=false;ClearAll();}
        private void LateUpdate()
        {
            if(!IsReady)return;
            if(Camera.main)paper.transform.rotation=Camera.main.transform.rotation;
            if(PreviewMode){Render(previewPose,previewProgress,previewProgress*0.7f,previewProgress*420,previewMoving);return;}
            if(actor.Model==null)return;
            if(actor.Model.Tags.Has("State.Dead"))
            {
                transient=PlayerActionPose.None;ultimateAge=10;CurrentPose=PlayerActionPose.None;Progress=0;paper.CombatFacingLocked=false;blade.enabled=false;hilt.enabled=true;
                paper.Rig.localPosition=Vector3.zero;paper.Rig.localScale=new Vector3(paper.Mirrored?-1:1,1,1);return;
            }
            if(actor.Model.Tags.Has("State.Stunned")){ClearAll();return;}
            float delta=Time.deltaTime;
            if(!PlayerProgression.ChoiceOpen&&delta>0)
            {
                age+=delta;ultimateAge+=delta;impactAge+=delta;
                if(ultimateAge<0.70f)spin+=delta*720*(impactAge<0.1f?1.15f:1);
            }
            if(age>=duration&&transient!=PlayerActionPose.Charge)transient=PlayerActionPose.None;
            PlayerActionPose pose;float progress;
            if(ultimateAge<0.70f){pose=PlayerActionPose.Ultimate;progress=ultimateAge/0.70f;}
            else if(combat&&combat.IsCharging){pose=PlayerActionPose.Charge;progress=combat.ChargeFraction;}
            else if(transient!=PlayerActionPose.Charge&&transient!=PlayerActionPose.None){pose=transient;progress=age/duration;}
            else if(actor.Model.Tags.Has("Buff.Warrior.Rage")||actor.Model.Tags.Has("State.Invulnerable")){pose=PlayerActionPose.Guard;progress=0;}
            else{pose=PlayerActionPose.None;progress=0;}
            Render(pose,Mathf.Clamp01(progress),paper.AnimationTime,spin,paper.IsMoving);
        }
        private void ResetRoot(bool preserveRotation)
        {
            if(!paper||!paper.Rig)return;
            paper.Rig.localPosition=Vector3.zero;
            if(!preserveRotation)paper.Rig.localRotation=Quaternion.identity;
            paper.Rig.localScale=new Vector3(paper.Mirrored?-1:1,1,1);
        }
        private void Add(int index,Vector2 offset,float angle,float yScale=1)
        {
            var bone=paper.Bone(index);bone.localPosition+=(Vector3)offset;
            bone.localRotation*=Quaternion.Euler(0,0,angle);var scale=bone.localScale;scale.y*=yScale;bone.localScale=scale;
        }
        private void Render(PlayerActionPose pose,float p,float time,float spinAngle,bool moving)
        {
            if(!IsReady)return;CurrentPose=pose;Progress=p;
            bool locked=pose!=PlayerActionPose.None&&pose!=PlayerActionPose.Guard;
            paper.CombatFacingLocked=locked;
            var facing=aim;
            if(pose==PlayerActionPose.Ultimate)facing=Quaternion.AngleAxis(spinAngle,Vector3.up)*aim;
            else if(pose==PlayerActionPose.DashLand)facing=Quaternion.AngleAxis(p*360,Vector3.up)*aim;
            if(locked){SootPaperAnimator.ResolveFacing(new Vector2(facing.x,facing.z),out int face,out bool mirror);paper.SetDirection(face,mirror);}
            ResetRoot(false);paper.SamplePose(time,moving,paper.IsRunning);
            float k=Mathf.Sin(p*Mathf.PI),swing=0,rootTilt=0,crouch=0;bool drawn=pose!=PlayerActionPose.None;
            switch(pose)
            {
                case PlayerActionPose.Blade:
                case PlayerActionPose.Whirlwind:
                    float force=pose==PlayerActionPose.Whirlwind?1.35f:1;
                    Add(4,new Vector2(0.06f*k,0.03f*k),(-95+180*Mathf.SmoothStep(0,1,Mathf.Clamp01(p/0.65f)))*k);
                    Add(3,new Vector2(0,0.02f*k),-25*k);Add(1,Vector2.zero,-7*k*force);Add(0,Vector2.zero,4*k);
                    Add(8,Vector2.zero,25*k*force);Add(2,Vector2.zero,-13*k);rootTilt=-3*k*force;swing=-8+16*p;drawn=p<0.8f;break;
                case PlayerActionPose.Rage:
                    Add(4,new Vector2(-0.02f,0.04f*k),55*k);Add(3,new Vector2(0.02f,0.04f*k),-60*k);
                    Add(0,Vector2.zero,-6*k);Add(8,Vector2.zero,40*k);crouch=0.05f*k;swing=100;break;
                case PlayerActionPose.Arc:
                    Add(4,new Vector2(0.04f*k,0.02f*k),(-90+195*Mathf.SmoothStep(0,1,Mathf.Clamp01(p/0.65f)))*k);Add(3,Vector2.zero,(-35+90*p)*k);
                    Add(1,Vector2.zero,(-15+30*p)*k);Add(0,Vector2.zero,5*k);Add(8,Vector2.zero,-35*k);
                    swing=Mathf.Lerp(-80,80,Mathf.SmoothStep(0,1,Mathf.Clamp01(p/0.78f)));crouch=0.025f*k;break;
                case PlayerActionPose.Charge:
                    Add(4,new Vector2(-0.02f,0.03f),-60-20*p);Add(3,new Vector2(0.02f,0.04f),45+12*p);
                    Add(1,Vector2.zero,-8-6*p);Add(0,Vector2.zero,4*p);Add(8,Vector2.zero,20+10*p);
                    Add(6,new Vector2(0,-0.04f),-5);Add(7,new Vector2(0,-0.04f),5);
                    crouch=0.06f;swing=-125+(p>=0.999f?Mathf.Sin(time*45)*1.5f:0);break;
                case PlayerActionPose.ChargedRelease:
                    float power=PreviewMode?1:releasePower;
                    Add(4,new Vector2(0.04f*k,0.02f*k),(105-180*p)*k);Add(3,Vector2.zero,(-50+100*p)*k);
                    Add(1,Vector2.zero,(-18+36*p)*k);Add(0,Vector2.zero,-6*k);Add(8,Vector2.zero,45*k*(1+0.2f*power));
                    swing=-100+210*Mathf.SmoothStep(0,1,Mathf.Clamp01(p/0.75f));crouch=0.04f*k;rootTilt=-5*k;break;
                case PlayerActionPose.Dash:
                    Add(4,Vector2.zero,20);Add(3,Vector2.zero,-35);Add(1,Vector2.zero,-12);
                    Add(0,new Vector2(0.04f,0),-7);Add(6,Vector2.zero,45,0.8f);Add(7,Vector2.zero,-45,0.8f);
                    Add(8,Vector2.zero,48);Add(2,Vector2.zero,35);crouch=0.12f;rootTilt=-6;swing=0;break;
                case PlayerActionPose.DashLand:
                    Add(4,Vector2.zero,(80-160*p)*k);Add(3,Vector2.zero,(-70+100*p)*k);
                    Add(6,new Vector2(0,-0.08f*(1-p)),-12*(1-p));Add(7,new Vector2(0,-0.08f*(1-p)),12*(1-p));
                    Add(1,Vector2.zero,10*k);Add(8,Vector2.zero,35*k);crouch=0.08f*(1-p);swing=p*360;break;
                case PlayerActionPose.Invulnerability:
                    Add(4,new Vector2(-0.03f,0.04f),60*k);Add(3,new Vector2(0.03f,0.04f),-45*k);
                    Add(0,Vector2.zero,-4*k);crouch=0.05f*k;swing=90;break;
                case PlayerActionPose.Ultimate:
                    Add(4,new Vector2(0.04f,0.04f),80);Add(3,new Vector2(-0.02f,0.02f),-65);
                    Add(1,Vector2.zero,Mathf.Sin(p*Mathf.PI*4)*8);Add(0,Vector2.zero,-5);
                    Add(8,Vector2.zero,55);Add(2,Vector2.zero,-35);crouch=0.06f*(1-p);
                    swing=spinAngle+90;drawn=p<0.9f;break;
                case PlayerActionPose.Guard:
                    Add(4,Vector2.zero,22);Add(3,Vector2.zero,-10);Add(8,Vector2.zero,8);break;
            }
            if(pose==PlayerActionPose.Charge||pose==PlayerActionPose.ChargedRelease)
            {
                var rightWrist=paper.Bone(4).localPosition+paper.Bone(4).localRotation*new Vector3(0,-0.55f,0);
                var offhand=paper.Bone(3);var delta=rightWrist+new Vector3(0.025f,0.015f,0)-offhand.localPosition;
                offhand.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(delta.x,-delta.y)*Mathf.Rad2Deg);
                offhand.localScale=new Vector3(1,Mathf.Clamp(new Vector2(delta.x,delta.y).magnitude/0.55f,0.5f,1.1f),1);
            }
            paper.Rig.localPosition=new Vector3(0,-crouch,0);paper.Rig.localRotation=Quaternion.Euler(0,0,rootTilt);
            paper.Rig.localScale=new Vector3(paper.Mirrored?-1:1,pose==PlayerActionPose.Dash?0.92f:1,1);
            scabbard.transform.localPosition=new Vector3(-0.23f,0.84f,-0.003f);scabbard.transform.localRotation=Quaternion.Euler(0,0,-52);
            scabbard.sortingOrder=paper.FacingIndex>=3?7:1;hilt.sortingOrder=scabbard.sortingOrder+1;
            var wrist=paper.Bone(4).TransformPoint(new Vector3(0,-0.55f,0));
            var local=paper.Rig.InverseTransformPoint(wrist);local.z=-0.035f;blade.transform.localPosition=local;
            if(pose==PlayerActionPose.Guard)blade.transform.localRotation=Quaternion.Euler(0,0,-145);
            else
            {
                var camera=Camera.main;var planeDirection=camera?camera.transform.right*Vector3.Dot(aim,camera.transform.right)+camera.transform.up*Vector3.Dot(aim,camera.transform.up):aim;
                var localAim=paper.Rig.InverseTransformVector(planeDirection);
                blade.transform.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(localAim.y,localAim.x)*Mathf.Rad2Deg-90+swing);
            }
            float length=paper.FacingIndex==0||paper.FacingIndex==4?0.72f:paper.FacingIndex==2?1:0.87f;
            if(pose==PlayerActionPose.Guard)length*=0.75f;
            blade.transform.localScale=new Vector3(1,length,1);
            blade.enabled=drawn;scabbard.enabled=true;hilt.enabled=!drawn;
        }
        private void OnDisable(){ClearAll();}
        private void OnDestroy(){if(weaponRoot)Destroy(weaponRoot.gameObject);}
    }
}
