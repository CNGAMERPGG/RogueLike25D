using UnityEngine;
namespace RogueLike25D.GAS
{
    public sealed class BossEncounter:MonoBehaviour
    {
        public const string DisplayName="蚀月蛛母";
        public AbilitySystemComponent Actor{get;private set;}public Vector3 Center{get;private set;}public Vector3 ArenaCenter{get;private set;}public bool Defeated=>Actor&&Actor.Model!=null&&Actor.Model.Tags.Has("State.Dead");
        private Material ownedBody;private WoodlandEnvironment world;private bool wasStreaming;private LineRenderer health;private SpiderBossPaper paper;
        public void Initialize(AbilitySystemComponent actor,Vector3 center)
        {
            Actor=actor;Center=center;ArenaCenter=center;ownedBody=GetComponent<Renderer>().sharedMaterial;paper=GetComponent<SpiderBossPaper>();world=WoodlandEnvironment.Current;if(world){wasStreaming=world.streaming;world.streaming=false;foreach(var prop in world.GetComponentsInChildren<WoodlandProp>())if(Vector3.Distance(prop.transform.position,center)<3.2f)prop.gameObject.SetActive(false);}
            gameObject.AddComponent<BossArenaController>().Initialize(this);var camera=Camera.main;if(camera){var ray=camera.ViewportPointToRay(new Vector3(.5f,.60f,0));float distance;if(new Plane(Vector3.up,Vector3.zero).Raycast(ray,out distance))Center=ray.GetPoint(distance);}var body=actor.GetComponent<CharacterController>();if(body)body.enabled=false;transform.position=Center;if(body)body.enabled=true;var go=new GameObject("Moon-Eater health",typeof(LineRenderer));go.transform.SetParent(transform,false);health=go.GetComponent<LineRenderer>();health.sharedMaterial=Resources.Load<Material>("Gameplay/SwordSlash");health.positionCount=2;health.widthMultiplier=.12f;health.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;gameObject.AddComponent<SpiderBossCombat>().Initialize(actor);
        }
        private void LateUpdate(){if(!Actor||Actor.Model==null||!health)return;var camera=Camera.main;var right=camera?camera.transform.right:Vector3.right;var top=paper?paper.OverheadPoint:Center+Vector3.up*4.8f;health.enabled=!Defeated;health.startColor=health.endColor=new Color(.65f,.25f,.17f);float hp=Actor.Model.Attributes.Get("Health")/Actor.Model.Attributes.Get("MaxHealth");health.SetPosition(0,top-right*2.1f);health.SetPosition(1,top+right*Mathf.Lerp(-2.1f,2.1f,hp));}
        public void RestoreWorldStreaming(){if(world)world.streaming=wasStreaming;}
        private void OnDestroy(){if(world)world.streaming=wasStreaming;if(ownedBody)Destroy(ownedBody);}
    }
}