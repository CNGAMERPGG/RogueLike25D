using UnityEngine;
using UnityEngine.Rendering;
using RogueLike25D.GAS.Core;
namespace RogueLike25D.GAS
{
    public enum EnemyPaperMotion{Idle,Walk,Attack,Cast,Dead}
    [DefaultExecutionOrder(80)]
    public sealed class EnemyPaperAnimator:MonoBehaviour
    {
        public EnemyAnimationLibrary Library{get;private set;}
        public int FacingIndex{get;private set;}
        public bool Mirrored{get;private set;}
        public bool IsMoving{get;private set;}
        public EnemyPaperMotion Motion{get;private set;}
        public bool PreviewMode{get;private set;}
        public SpriteRenderer MainSprite=>parts!=null?parts[0]:null;
        public Transform Visual=>visual;
        public Vector3 OverheadPoint=>visual&&billboard?visual.position+billboard.up*(Library.ranged?2.6f:2.45f)*visual.lossyScale.y:transform.position+Vector3.up*1.9f;
        public Vector3 BurstPoint=>visual&&billboard?visual.position+billboard.up*1.1f*visual.lossyScale.y:transform.position+Vector3.up*0.35f;
        public Transform Billboard=>billboard;
        public Transform Bone(int index)=>bones[index];
        private AbilitySystemComponent actor;
        private AbilitySystem bound;
        private Transform visual,billboard,mirror;
        private Transform[] bones;
        private SpriteRenderer[] parts;
        private SortingGroup sorting;
        private Vector3 previous;
        private float age,walkAge;public float PlaybackRate=1;
        private double castStart=-100,releaseAt=-100;
        private float castDuration;
        private bool actionRanged;
        private int displayed=-1;
        private float previewTime;
        private EnemyPaperMotion previewMotion;
        public static EnemyPaperAnimator Attach(AbilitySystemComponent owner,bool ranged)
        {
            var animator=owner.GetComponent<EnemyPaperAnimator>();
            if(!animator)animator=owner.gameObject.AddComponent<EnemyPaperAnimator>();
            animator.Configure(ranged);return animator;
        }
        private void Awake(){actor=GetComponent<AbilitySystemComponent>();previous=transform.position;}
        private void Configure(bool ranged)
        {
            Library=Resources.Load<EnemyAnimationLibrary>(ranged?"Enemies/EmberCrow/AnimationLibrary":"Enemies/ThornHound/AnimationLibrary");
            if(!Library||!Library.IsReady){Debug.LogError("Enemy paper library missing: "+(ranged?"R1":"M1"),this);return;}
            if(!visual)
            {
                visual=new GameObject("Enemy Paper Visual").transform;visual.SetParent(transform,false);
                visual.localPosition=new Vector3(0,-1,0);visual.localScale=new Vector3(1/0.65f,1/0.8f,1/0.65f);
                billboard=new GameObject("Billboard").transform;billboard.SetParent(visual,false);
                mirror=new GameObject("Paper parts").transform;mirror.SetParent(billboard,false);
                sorting=visual.gameObject.AddComponent<SortingGroup>();
                bones=new Transform[9];parts=new SpriteRenderer[9];
                string[] names={"Head","Torso","TailOrStaff","LeftArm","RightArm","Collar","LeftLeg","RightLeg","ManeOrEmber"};
                for(int i=0;i<9;i++)
                {
                    bones[i]=new GameObject(names[i],typeof(SpriteRenderer)).transform;bones[i].SetParent(mirror,false);
                    parts[i]=bones[i].GetComponent<SpriteRenderer>();parts[i].shadowCastingMode=ShadowCastingMode.Off;parts[i].receiveShadows=false;
                }
                if(ranged)bones[2].SetParent(bones[4],false);
            }
            var placeholder=GetComponent<MeshRenderer>();if(placeholder)placeholder.enabled=false;
            if(bound!=actor.Model)
            {
                Unbind();bound=actor.Model;
                if(bound!=null){bound.AbilityStarted+=Started;bound.AbilityEnded+=Ended;}
            }
            displayed=-1;SetFacing(Vector3.back);Sample(0,EnemyPaperMotion.Idle);
        }
        private void Started(AbilityActivation activation)
        {
            actionRanged=Library.ranged;castStart=actor.Model.Time;castDuration=Mathf.Max(0.01f,activation.Context.Definition.CastSeconds);releaseAt=-100;
            var aim=activation.Context.Payload as AbilityTargetData;
            var target=AbilitySystemComponent.Find(activation.Context.Target);
            if(aim!=null)SetFacing(aim.direction);else if(target)SetFacing(target.transform.position-transform.position);
        }
        private void Ended(AbilityActivation activation)
        {
            if(activation.State==ActivationState.Completed)releaseAt=actor.Model.Time;
            else{releaseAt=-100;castStart=-100;}
        }
        public void SetFacing(Vector3 direction)
        {
            if(direction.x*direction.x+direction.z*direction.z<0.0001f)return;
            SootPaperAnimator.ResolveFacing(new Vector2(direction.x,direction.z),out int facing,out bool mirrorImage);
            SetDirection(facing,mirrorImage);
        }
        public void SetDirection(int facing,bool mirrorImage)
        {
            FacingIndex=Mathf.Clamp(facing,0,4);Mirrored=mirrorImage;
            if(!Library||parts==null)return;
            mirror.localScale=new Vector3(mirrorImage?-1:1,1,1);
            if(displayed==FacingIndex)return;
            var direction=Library.directions[FacingIndex];
            for(int i=0;i<9;i++){parts[i].sprite=direction.parts[i];parts[i].sharedMaterial=direction.material;}
            displayed=FacingIndex;
        }
        public void SetPreview(int facing,bool mirrored,float time,EnemyPaperMotion motion)
        {PreviewMode=true;SetDirection(facing,mirrored);previewTime=time;previewMotion=motion;Sample(time,motion);}
        public void ResetMotionOrigin(){previous=transform.position;}public void ClearPreview(){PreviewMode=false;previous=transform.position;castStart=-100;releaseAt=-100;}
        private void LateUpdate()
        {
            if(!Library||!Library.IsReady||actor.Model==null||!visual)return;
            var camera=Camera.main;if(camera)billboard.rotation=camera.transform.rotation;
            sorting.sortingOrder=-Mathf.RoundToInt(transform.position.z*100);
            var delta=transform.position-previous;delta.y=0;previous=transform.position;
            if(PreviewMode){Sample(previewTime,previewMotion);return;}
            if(actor.Model.Tags.Has("State.Dead")){Motion=EnemyPaperMotion.Dead;IsMoving=false;return;}
            if(PlayerProgression.ChoiceOpen||Time.deltaTime<=0)return;
            age+=Time.deltaTime;
            bool casting=actor.Model.Tags.Has("State.Casting");
            IsMoving=delta.sqrMagnitude>0.000003f&&!actor.Model.Tags.Has("State.Airborne")&&!actor.Model.Tags.Has("State.HitReact");
            if(!casting&&!actor.Model.Tags.Has("State.HitReact"))
            {
                var target=AbilitySystemComponent.Actors.Find(unit=>unit&&unit.isPlayer);
                if(Library.ranged&&target)SetFacing(target.transform.position-transform.position);
                else if(IsMoving)SetFacing(delta);
            }
            if(casting){Sample((float)(actor.Model.Time-castStart),actionRanged?EnemyPaperMotion.Cast:EnemyPaperMotion.Attack);return;}
            if(actor.Model.Time-releaseAt<0.23)
            {
                Sample(castDuration+(float)(actor.Model.Time-releaseAt),actionRanged?EnemyPaperMotion.Cast:EnemyPaperMotion.Attack);return;
            }
            if(IsMoving)walkAge+=Time.deltaTime*PlaybackRate;
            Sample(IsMoving?walkAge:age,IsMoving?EnemyPaperMotion.Walk:EnemyPaperMotion.Idle);
        }
        public void Sample(float time,EnemyPaperMotion motion)
        {
            if(bones==null||!Library)return;Motion=motion;
            bool ranged=Library.ranged,walking=motion==EnemyPaperMotion.Walk;
            float phase=time*Mathf.PI*2/(ranged?0.85f:0.66f),step=Mathf.Sin(phase),breath=Mathf.Sin(time*3.1f);
            float bob=walking?(1-Mathf.Cos(phase*2))*0.025f:breath*0.012f;
            float side=FacingIndex==2?1:FacingIndex==1||FacingIndex==3?0.7f:0;
            float spread=Mathf.Lerp(ranged?0.14f:0.19f,0.08f,side);
            float shoulder=Mathf.Lerp(ranged?0.26f:0.33f,0.1f,side);
            float arms=walking?step*(ranged?12:25):breath*2;
            float legs=walking?step*(ranged?17:26):0;
            float attack=0,windup=0;
            if(motion==EnemyPaperMotion.Attack||motion==EnemyPaperMotion.Cast)
            {
                float duration=PreviewMode?(ranged?0.45f:0.3f):Mathf.Max(0.01f,castDuration);
                windup=Mathf.Clamp01(time/duration);
                attack=time<duration?0:Mathf.Sin(Mathf.Clamp01((time-duration)/0.23f)*Mathf.PI);
                if(time>=duration+0.23f)windup=0;
            }
            float hunch=!ranged?attack*0.09f:0;
            Pose(1,new Vector2(0,(ranged?0.65f:0.68f)+bob),-hunch*30,4);
            Pose(6,new Vector2(-spread,0.76f+Mathf.Max(0,step)*(walking?0.04f:0)),-legs,2);
            Pose(7,new Vector2(spread,0.76f+Mathf.Max(0,-step)*(walking?0.04f:0)),legs,3);
            if(ranged)
            {
                Pose(3,new Vector2(shoulder,1.36f+bob),arms+60*windup+25*attack,7);
                Pose(4,new Vector2(-shoulder,1.36f+bob),-arms*0.5f+8*windup,5);
                Pose(2,new Vector2(0,-0.60f),-8,1);
                Pose(5,new Vector2(0,1.39f+bob),breath,8);
                Pose(0,new Vector2(side*0.06f,1.48f+bob),breath*1.3f-attack*4,9);
                Pose(8,new Vector2(shoulder+0.16f+0.38f*windup+0.10f*attack,0.91f+bob+0.39f*windup+0.15f*attack),time*15,10);
                bones[8].localScale=Vector3.one*(0.68f+0.15f*breath+0.35f*windup+0.2f*attack);
            }
            else
            {
                Pose(3,new Vector2(-shoulder,1.34f+bob),arms-38*windup+110*attack,6);
                Pose(4,new Vector2(shoulder,1.34f+bob),-arms+28*windup-95*attack,5);
                Pose(2,new Vector2(-0.03f,0.85f+bob),step*(walking?14:4),0);
                Pose(5,new Vector2(0,0.93f+bob),0,8);
                Pose(8,new Vector2(0,1.15f+bob),breath*2,1);
                Pose(0,new Vector2(side*0.13f,1.46f+bob-hunch),breath-attack*9,9);
            }
            mirror.localPosition=new Vector3((FacingIndex==1||FacingIndex==2?attack*0.08f:0),0,0);
        }
        private void Pose(int index,Vector2 position,float angle,int order)
        {
            bones[index].localPosition=new Vector3(position.x,position.y,-order*0.002f);
            bones[index].localRotation=Quaternion.Euler(0,0,angle);bones[index].localScale=Vector3.one;parts[index].sortingOrder=order;
        }
        private void Unbind(){if(bound!=null){bound.AbilityStarted-=Started;bound.AbilityEnded-=Ended;bound=null;}}
        private void OnDestroy(){Unbind();}
    }
}
