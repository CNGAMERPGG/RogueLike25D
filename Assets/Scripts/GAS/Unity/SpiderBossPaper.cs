using UnityEngine;
using UnityEngine.Rendering;
namespace RogueLike25D.GAS
{
    public enum SpiderBossPose{Idle,Cast,Windup,Silk,Enraged,Death}
    [DefaultExecutionOrder(80)]
    public sealed class SpiderBossPaper:MonoBehaviour
    {
        private AbilitySystemComponent actor;private Transform visual,billboard;private SpriteRenderer sprite;private SortingGroup sorting;private float age,poseLeft;private SpiderBossPose requested;
        public SpiderBossArt Library{get;private set;}public SpiderBossPose CurrentPose{get;private set;}public Transform Visual=>visual;public SpriteRenderer MainSprite=>sprite;
        private float entranceFraction=1,fitScale=1;public float FitScale=>fitScale;
        public void SetEntranceFraction(float fraction){entranceFraction=Mathf.Clamp01(fraction);}
        public Vector3 OverheadPoint=>visual.position+billboard.up*(4.95f*fitScale);public Vector3 BurstPoint=>visual.position+billboard.up*1.8f;
        public static SpiderBossPaper Attach(AbilitySystemComponent actor){var paper=actor.gameObject.AddComponent<SpiderBossPaper>();paper.Configure();return paper;}
        private void Awake(){actor=GetComponent<AbilitySystemComponent>();}
        private void Configure(){Library=Resources.Load<SpiderBossArt>("Bosses/MoonSpider/ArtLibrary");if(!Library||!Library.IsReady){Debug.LogError("Selected spider boss artwork missing.",this);return;}visual=new GameObject("Moon-Eater Spider Matriarch").transform;visual.SetParent(transform,false);billboard=new GameObject("Spider paper",typeof(SpriteRenderer)).transform;billboard.SetParent(visual,false);sprite=billboard.GetComponent<SpriteRenderer>();sprite.sharedMaterial=Library.material;sprite.shadowCastingMode=ShadowCastingMode.Off;sprite.receiveShadows=false;sorting=visual.gameObject.AddComponent<SortingGroup>();sprite.sprite=Library.poses[0];}
        public void ShowPose(SpiderBossPose pose,float seconds){requested=pose;poseLeft=Mathf.Max(0,seconds);CurrentPose=pose;if(sprite&&Library)sprite.sprite=Library.poses[(int)pose];}
        private void LateUpdate(){if(!Library||!sprite||actor.Model==null)return;var cam=Camera.main;if(cam)billboard.rotation=cam.transform.rotation;sorting.sortingOrder=-Mathf.RoundToInt(transform.position.z*100);if(cam){float widest=0;foreach(var pose in Library.poses)widest=Mathf.Max(widest,pose.bounds.size.x);fitScale=cam.orthographicSize*2*cam.aspect*.56f/Mathf.Max(.1f,widest);}visual.localScale=Vector3.one*fitScale*Mathf.SmoothStep(0,1,entranceFraction);sprite.color=new Color(1,1,1,Mathf.SmoothStep(0,1,entranceFraction));if(Time.deltaTime>0&&!PlayerProgression.ChoiceOpen){age+=Time.deltaTime;poseLeft=Mathf.Max(0,poseLeft-Time.deltaTime);}bool dead=actor.Model.Tags.Has("State.Dead");CurrentPose=dead?SpiderBossPose.Death:poseLeft>0?requested:actor.Model.Attributes.Get("Health")<=actor.Model.Attributes.Get("MaxHealth")*.35f?SpiderBossPose.Enraged:SpiderBossPose.Idle;sprite.sprite=Library.poses[(int)CurrentPose];visual.localPosition=Vector3.up*(-.12f+(dead?0:Mathf.Sin(age*1.25f)*.018f));}
    }
}