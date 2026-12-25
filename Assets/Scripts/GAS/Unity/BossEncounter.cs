using UnityEngine;
namespace RogueLike25D.GAS
{
    public sealed class BossEncounter:MonoBehaviour
    {
        public const string DisplayName="蚀月蛛母";
        public AbilitySystemComponent Actor{get;private set;}public Vector3 Center{get;private set;}public Vector3 ArenaCenter{get;private set;}public bool Defeated=>Actor&&Actor.Model!=null&&Actor.Model.Tags.Has("State.Dead");
        private Material ownedBody;private WoodlandEnvironment world;private bool wasStreaming;private LineRenderer health,healthBack;private SpiderBossPaper paper;
        public void Initialize(AbilitySystemComponent actor,Vector3 center)
        {
            Actor=actor;Center=center;ArenaCenter=center;ownedBody=GetComponent<Renderer>().sharedMaterial;paper=GetComponent<SpiderBossPaper>();world=WoodlandEnvironment.Current;if(world){wasStreaming=world.streaming;world.streaming=false;foreach(var prop in world.GetComponentsInChildren<WoodlandProp>())if(Vector3.Distance(prop.transform.position,center)<3.2f)prop.gameObject.SetActive(false);}
            gameObject.AddComponent<BossArenaController>().Initialize(this);var camera=Camera.main;if(camera){var ray=camera.ViewportPointToRay(new Vector3(.5f,.63f,0));float distance;if(new Plane(Vector3.up,Vector3.zero).Raycast(ray,out distance))Center=ray.GetPoint(distance);}var body=actor.GetComponent<CharacterController>();if(body)body.enabled=false;transform.position=Center;if(body)body.enabled=true;var go=new GameObject("Moon-Eater health",typeof(LineRenderer));go.transform.SetParent(transform,false);health=go.GetComponent<LineRenderer>();health.sharedMaterial=Resources.Load<Material>("Gameplay/SwordSlash");health.positionCount=2;health.widthMultiplier=.22f;health.numCapVertices=4;health.sortingOrder=9990;health.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;var backing=new GameObject("Moon-Eater health ink border",typeof(LineRenderer));backing.transform.SetParent(transform,false);healthBack=backing.GetComponent<LineRenderer>();healthBack.sharedMaterial=health.sharedMaterial;healthBack.positionCount=2;healthBack.widthMultiplier=.36f;healthBack.numCapVertices=4;healthBack.sortingOrder=9989;healthBack.startColor=healthBack.endColor=InkCombatStyle.Ink;gameObject.AddComponent<SpiderBossCombat>().Initialize(actor);
        }
        private void LateUpdate(){if(!Actor||Actor.Model==null||!health)return;var camera=Camera.main;var right=camera?camera.transform.right:Vector3.right;var top=camera?camera.ViewportToWorldPoint(new Vector3(.5f,.855f,2)):Center+Vector3.up*4.8f;float half=camera?camera.orthographicSize*camera.aspect*.19f:2.1f;health.enabled=!Defeated;if(healthBack){healthBack.enabled=!Defeated;healthBack.SetPosition(0,top-right*half);healthBack.SetPosition(1,top+right*half);}health.startColor=health.endColor=new Color(.65f,.25f,.17f);float hp=Actor.Model.Attributes.Get("Health")/Actor.Model.Attributes.Get("MaxHealth");health.SetPosition(0,top-right*half);health.SetPosition(1,top+right*Mathf.Lerp(-half,half,hp));}
        public void RestoreWorldStreaming(){if(world)world.streaming=wasStreaming;}
        private void OnDestroy(){if(world)world.streaming=wasStreaming;if(ownedBody)Destroy(ownedBody);}
    }
}