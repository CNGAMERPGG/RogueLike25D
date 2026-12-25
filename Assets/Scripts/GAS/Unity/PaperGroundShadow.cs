using UnityEngine;
using UnityEngine.Rendering;
namespace RogueLike25D.GAS
{
    // C: an art-directed, camera-aligned soft ink footprint, anchored to the ground.
    // Independent of the character rig and scene light; no anatomical cast geometry.
    [DefaultExecutionOrder(160)]
    public sealed class PaperGroundShadow:MonoBehaviour
    {
        private AbilitySystemComponent actor;private Transform footprint;private MeshRenderer footprintRenderer;private Mesh mesh;
        private MaterialPropertyBlock properties;private float groundHeight,sampleIn;private CharacterController controller;private EnemyPaperAnimator enemyVisual;private EnemyHitReaction reaction;
        private ElitePaperAnimator eliteVisual;private SpiderBossPaper bossVisual;private WardenPaperAnimator wardenVisual;private readonly RaycastHit[] hits=new RaycastHit[24];
        private readonly Vector2 BaseSize=new Vector2(1.16f,.46f);
        public Vector3 Center=>footprint?footprint.position:transform.position;
        public float GroundY{get;private set;}
        public float HeightAboveGround{get;private set;}
        public Vector2 FootprintSize{get;private set;}
        public float Opacity{get;private set;}
        public bool Visible=>footprintRenderer&&footprintRenderer.enabled;
        private void OnEnable(){if(Application.isPlaying)EnsureFootprint();}
        private void Start(){EnsureFootprint();LateUpdate();}
        private void EnsureFootprint()
        {
            actor=GetComponent<AbilitySystemComponent>();controller=GetComponent<CharacterController>();enemyVisual=GetComponent<EnemyPaperAnimator>();wardenVisual=GetComponent<WardenPaperAnimator>();eliteVisual=GetComponent<ElitePaperAnimator>();bossVisual=GetComponent<SpiderBossPaper>();reaction=GetComponent<EnemyHitReaction>();sampleIn=0;
            foreach(var old in GetComponentsInChildren<MeshRenderer>(true))
                if(old.gameObject.name=="Projected ground shadow"&&old.sharedMaterial&&old.sharedMaterial.shader.name=="RogueLike25D/PaperGroundShadow")
                {old.enabled=false;Destroy(old.gameObject);}
            if(footprint&&footprintRenderer)return;
            var material=Resources.Load<Material>("Gameplay/PaperGroundShadow");
            if(!material){Debug.LogError("Soft ink footprint material missing.",this);enabled=false;return;}
            footprint=transform.Find("C soft ink contact shadow");
            if(!footprint){footprint=new GameObject("C soft ink contact shadow",typeof(MeshFilter),typeof(MeshRenderer)).transform;footprint.SetParent(transform,false);}
            var filter=footprint.GetComponent<MeshFilter>();mesh=filter.sharedMesh;
            if(!mesh)
            {
                mesh=new Mesh{name="Single soft ink footprint quad"};
                mesh.vertices=new[]{new Vector3(-.5f,0,-.5f),new Vector3(.5f,0,-.5f),new Vector3(.5f,0,.5f),new Vector3(-.5f,0,.5f)};
                mesh.uv=new[]{new Vector2(0,0),new Vector2(1,0),new Vector2(1,1),new Vector2(0,1)};mesh.triangles=new[]{0,2,1,0,3,2};mesh.RecalculateBounds();filter.sharedMesh=mesh;
            }
            footprintRenderer=footprint.GetComponent<MeshRenderer>();footprintRenderer.sharedMaterial=material;
            footprintRenderer.shadowCastingMode=ShadowCastingMode.Off;footprintRenderer.receiveShadows=false;footprintRenderer.sortingOrder=-30000;
            properties=new MaterialPropertyBlock();
        }
        private void LateUpdate()
        {
            if(!footprint||!footprintRenderer){EnsureFootprint();if(!footprint||!footprintRenderer)return;}
            bool valid=actor&&actor.Model!=null,dead=valid&&actor.Model.Tags.Has("State.Dead");
            float life=dead&&!actor.isPlayer&&reaction&&reaction.Dying?1-Mathf.Clamp01(reaction.DissolveAmount):1;
            bool visible=valid&&(!dead||(!actor.isPlayer&&reaction&&reaction.Dying&&life>.001f));footprintRenderer.enabled=visible;
            if(!visible){Opacity=0;return;}
            // AI roots are at capsule centres; use the transformed capsule bottom even when disabled on death.
            var position=controller?transform.TransformPoint(controller.center+Vector3.down*(controller.height*.5f)):transform.position;
            sampleIn-=Time.unscaledDeltaTime;
            if(actor.isPlayer||sampleIn<=0)
            {
                sampleIn=.12f;float nearest=float.PositiveInfinity;
                int count=Physics.RaycastNonAlloc(position+Vector3.up*2,Vector3.down,hits,7,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
                for(int i=0;i<count;i++)
                {
                    var hit=hits[i];if(!hit.collider||hit.collider.GetComponentInParent<AbilitySystemComponent>()||hit.normal.y<.75f||hit.distance>=nearest)continue;
                    nearest=hit.distance;groundHeight=hit.point.y;
                }
            }
            GroundY=groundHeight;HeightAboveGround=Mathf.Max(0,position.y-GroundY-.10f);
            float visualScale=eliteVisual&&eliteVisual.Visual?Mathf.Abs(eliteVisual.Visual.lossyScale.x)*(eliteVisual.Appearance==RogueLike25D.GAS.Core.EliteAppearance.HollowBellWarden?1.45f:1.05f):bossVisual&&bossVisual.Visual?3.3f*Mathf.Abs(bossVisual.Visual.lossyScale.x):enemyVisual&&enemyVisual.Visual?Mathf.Abs(enemyVisual.Visual.lossyScale.x):wardenVisual&&wardenVisual.Visual?Mathf.Abs(wardenVisual.Visual.lossyScale.x)*1.4f:Mathf.Abs(transform.lossyScale.x);
            float lift=Mathf.Clamp01(HeightAboveGround/1.5f),scale=Mathf.Lerp(1,.82f,lift)*Mathf.Max(.1f,visualScale);
            float width=enemyVisual&&enemyVisual.Library&&enemyVisual.Library.ranged?.88f:1;
            FootprintSize=new Vector2(BaseSize.x*scale*width,BaseSize.y*scale);Opacity=Mathf.Lerp(.58f,.22f,lift)*life;
            footprint.position=new Vector3(position.x,GroundY+.024f,position.z);
            var camera=Camera.main;var forward=camera?camera.transform.forward:Vector3.forward;forward.y=0;
            if(forward.sqrMagnitude<.001f)forward=Vector3.forward;footprint.rotation=Quaternion.LookRotation(forward.normalized,Vector3.up);
            var parentScale=transform.lossyScale;footprint.localScale=new Vector3(FootprintSize.x/Mathf.Max(.001f,Mathf.Abs(parentScale.x)),1/Mathf.Max(.001f,Mathf.Abs(parentScale.y)),FootprintSize.y/Mathf.Max(.001f,Mathf.Abs(parentScale.z)));
            properties.SetFloat("_Opacity",Opacity);properties.SetFloat("_ContactStrength",Mathf.Clamp01(1-HeightAboveGround/.6f));footprintRenderer.SetPropertyBlock(properties);
        }
        private void OnDisable(){if(footprintRenderer)footprintRenderer.enabled=false;}
        private void OnDestroy(){if(footprint)Destroy(footprint.gameObject);if(mesh)Destroy(mesh);}
    }
}