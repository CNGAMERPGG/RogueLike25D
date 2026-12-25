using UnityEngine;using UnityEngine.Rendering;using RogueLike25D.GAS.Core;
namespace RogueLike25D.GAS
{
    [DefaultExecutionOrder(80)]
    public sealed class ElitePaperAnimator:MonoBehaviour
    {
        private AbilitySystemComponent actor;private Transform visual,billboard;private SpriteRenderer sprite;private SortingGroup sorting;private AbilitySystem bound;private Vector3 previous;private float age;private double releaseUntil=-1;private bool preview;private int previewPose;private readonly WardenGait gait=new WardenGait();
        public EliteAppearance Appearance{get;private set;}public EliteArtLibrary Library{get;private set;}public int FacingIndex{get;private set;}public bool Mirrored{get;private set;}public bool IsMoving{get;private set;}public bool IsCasting{get;private set;}public int DisplayedPose{get;private set;}public Transform Visual=>visual;public Transform Billboard=>billboard;public SpriteRenderer MainSprite=>sprite;
        public Vector3 OverheadPoint=>visual&&Library?visual.position+billboard.up*(Library.height*visual.lossyScale.y+.22f):transform.position+Vector3.up*3;
        public Vector3 BurstPoint=>visual&&Library?visual.position+billboard.up*(Library.height*.43f*visual.lossyScale.y):transform.position;
        public static ElitePaperAnimator Attach(AbilitySystemComponent owner,EliteAppearance appearance){var art=owner.gameObject.AddComponent<ElitePaperAnimator>();art.Configure(appearance);return art;}
        private void Awake(){actor=GetComponent<AbilitySystemComponent>();previous=transform.position;}
        private void Configure(EliteAppearance appearance)
        {
            Appearance=appearance;Library=Resources.Load<EliteArtLibrary>(EliteVisualRules.Resource(appearance));if(!Library||!Library.IsReady){Debug.LogError("Elite artwork missing: "+appearance,this);return;}
            visual=new GameObject("Elite Paper Visual").transform;visual.SetParent(transform,false);visual.localPosition=Vector3.down;visual.localScale=new Vector3(1/.65f,1/.8f,1/.65f);
            billboard=new GameObject("Elite billboard",typeof(SpriteRenderer)).transform;billboard.SetParent(visual,false);sprite=billboard.GetComponent<SpriteRenderer>();sprite.sharedMaterial=Library.material;sprite.shadowCastingMode=ShadowCastingMode.Off;sprite.receiveShadows=false;sorting=visual.gameObject.AddComponent<SortingGroup>();GetComponent<Renderer>().enabled=false;bound=actor.Model;bound.AbilityStarted+=Started;bound.AbilityEnded+=Ended;SetFacing(Vector3.back);Display(0);
        }
        private void Started(AbilityActivation activation){var aim=activation.Context.Payload as AbilityTargetData;if(aim!=null)SetFacing(aim.direction);releaseUntil=-1;}
        private void Ended(AbilityActivation activation){releaseUntil=activation.State==ActivationState.Completed?actor.Model.Time+.25:-1;}
        public void SetFacing(Vector3 direction){if(direction.x*direction.x+direction.z*direction.z<.0001f)return;SootPaperAnimator.ResolveFacing(new Vector2(direction.x,direction.z),out int f,out bool mirror);FacingIndex=f;Mirrored=mirror;}
        public void SetPreview(int direction,bool mirror,int pose){preview=true;FacingIndex=Mathf.Clamp(direction,0,4);Mirrored=mirror;previewPose=Mathf.Clamp(pose,0,2);Display(previewPose);}
        public void ClearPreview(){preview=false;ResetMotionOrigin();}
        public void ResetMotionOrigin(){previous=transform.position;gait.Reset();IsMoving=false;}
        private void Display(int pose){DisplayedPose=pose;sprite.sprite=(pose==2?Library.cast:pose==1?Library.walk:Library.idle)[FacingIndex];billboard.localScale=new Vector3(Mirrored?-1:1,1,1);}
        private void LateUpdate()
        {
            if(!Library||!sprite||actor.Model==null)return;var camera=Camera.main;if(camera)billboard.rotation=camera.transform.rotation;sorting.sortingOrder=-Mathf.RoundToInt(transform.position.z*100);var delta=transform.position-previous;delta.y=0;previous=transform.position;if(preview){Display(previewPose);return;}if(PlayerProgression.ChoiceOpen||Time.deltaTime<=0||actor.Model.Tags.Has("State.Dead"))return;
            bool controlled=actor.Model.Tags.Has("State.HitReact")||actor.Model.Tags.Has("State.Stunned");IsCasting=!controlled&&(actor.Model.Tags.Has("State.Casting")||actor.Model.Time<releaseUntil);gait.Advance(Time.deltaTime,delta.magnitude*.6f,!controlled&&!IsCasting);IsMoving=gait.Moving&&!controlled&&!IsCasting;if(IsMoving)SetFacing(delta);Display(IsCasting?2:gait.Frame);age+=Time.deltaTime;float lean=IsCasting?(Appearance==EliteAppearance.HollowBellWarden?-4:2):IsMoving?Mathf.Sin(gait.Phase*Mathf.PI*2)*.65f:Mathf.Sin(age*1.4f)*.25f;if(camera)billboard.rotation=camera.transform.rotation*Quaternion.Euler(0,0,lean);
        }
        private void OnDestroy(){if(bound!=null){bound.AbilityStarted-=Started;bound.AbilityEnded-=Ended;}}
    }
}