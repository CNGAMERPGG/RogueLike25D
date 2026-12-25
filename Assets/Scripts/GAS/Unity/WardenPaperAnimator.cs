using UnityEngine;
using UnityEngine.Rendering;using RogueLike25D.GAS.Core;
namespace RogueLike25D.GAS
{
    [DefaultExecutionOrder(80)]
    public sealed class WardenPaperAnimator:MonoBehaviour
    {
        private AbilitySystemComponent actor;private Transform visual,billboard;private SpriteRenderer sprite;private SortingGroup sorting;private Vector3 previous;private float age;private bool preview;private int previewFrame;private EncirclementAgent formation;private readonly WardenGait gait=new WardenGait();public int WalkFrame=>gait.Frame;public float GaitPhase=>gait.Phase;
        public WardenArtLibrary Library{get;private set;}public int FacingIndex{get;private set;}public bool Mirrored{get;private set;}public bool IsMoving{get;private set;}
        public Transform Visual=>visual;public SpriteRenderer MainSprite=>sprite;
        public Vector3 OverheadPoint=>visual?visual.position+billboard.up*(2.85f*visual.lossyScale.y):transform.position+Vector3.up*2;
        public Vector3 BurstPoint=>visual?visual.position+billboard.up*(1.15f*visual.lossyScale.y):transform.position;
        public static WardenPaperAnimator Attach(AbilitySystemComponent actor){var art=actor.gameObject.AddComponent<WardenPaperAnimator>();art.Configure();return art;}
        private void Awake(){actor=GetComponent<AbilitySystemComponent>();previous=transform.position;}
        private void Configure()
        {
            Library=Resources.Load<WardenArtLibrary>(GetComponent<WaveEnemy>().heavy?"Enemies/HollowStump/ArtLibrary":"Enemies/Hollowbark/ArtLibrary");if(!Library||!Library.IsReady){Debug.LogError("Hollowbark artwork missing.",this);return;}
            visual=new GameObject("Hollowbark Paper Visual").transform;visual.SetParent(transform,false);visual.localPosition=Vector3.down;visual.localScale=new Vector3(1/.65f,1/.8f,1/.65f);
            billboard=new GameObject("Billboard",typeof(SpriteRenderer)).transform;billboard.SetParent(visual,false);sprite=billboard.GetComponent<SpriteRenderer>();sprite.sharedMaterial=Library.material;sprite.shadowCastingMode=ShadowCastingMode.Off;sprite.receiveShadows=false;
            sorting=visual.gameObject.AddComponent<SortingGroup>();GetComponent<Renderer>().enabled=false;SetFacing(Vector3.back);Display(0);
        }
        public void SetFacing(Vector3 direction){if(direction.x*direction.x+direction.z*direction.z<.0001f)return;SootPaperAnimator.ResolveFacing(new Vector2(direction.x,direction.z),out int f,out bool mirrored);FacingIndex=f;Mirrored=mirrored;}
        public void SetPreview(int facing,bool mirrored,int frame){preview=true;FacingIndex=Mathf.Clamp(facing,0,4);Mirrored=mirrored;previewFrame=frame;Display(frame);}
        public void ClearPreview(){preview=false;previous=transform.position;gait.Reset();}
        private void Display(int frame){sprite.sprite=(frame==0?Library.idle:Library.walk)[FacingIndex];billboard.localScale=new Vector3(Mirrored?-1:1,1,1);}
        private void LateUpdate()
        {
            if(!Library||!sprite||actor.Model==null)return;var cam=Camera.main;if(cam)billboard.rotation=cam.transform.rotation;sorting.sortingOrder=-Mathf.RoundToInt(transform.position.z*100);
            var delta=transform.position-previous;delta.y=0;previous=transform.position;if(preview){Display(previewFrame);return;}if(actor.Model.Tags.Has("State.Dead")||PlayerProgression.ChoiceOpen||Time.deltaTime<=0)return;
            if(!formation)formation=GetComponent<EncirclementAgent>();bool holding=formation&&formation.Wave&&formation.Wave.IsHolding;
            bool allowed=!holding&&!actor.Model.Tags.Has("State.Airborne")&&!actor.Model.Tags.Has("State.HitReact")&&!actor.Model.Tags.Has("State.Stunned")&&!actor.Model.Tags.Has("State.Casting");
            if(holding)gait.Reset();else gait.Advance(Time.deltaTime,delta.magnitude*(GetComponent<WaveEnemy>().heavy?.5f:1),allowed);IsMoving=gait.Moving&&allowed;
            if(formation)SetFacing(formation.InwardDirection);else if(IsMoving&&delta.magnitude>=WardenGait.MinimumSpeed*Time.deltaTime)SetFacing(delta);age+=Time.deltaTime;
            bool cast=actor.Model.Tags.Has("State.Casting");Display(cast||holding?0:gait.Frame);float lean=cast?-5:IsMoving?Mathf.Sin(gait.Phase*Mathf.PI*2)*.7f:Mathf.Sin(age*1.5f)*.3f;if(cam)billboard.rotation=cam.transform.rotation*Quaternion.Euler(0,0,lean);
        }
    }
}